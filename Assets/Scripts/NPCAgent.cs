using UnityEngine;
using UnityEngine.AI;
using System.Collections.Generic;

[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(NPCIdentity))]
public class NPCAgent : MonoBehaviour
{
    private NavMeshAgent _agent;
    private NPCIdentity _identity;
    private NPCState _npcState;

    private int _consecutiveRotations;
    private SimulationObject _lastInteractedObject;
    
    private float _lastPunishmentCheckTime;
    private float _lastFineCheckTime;

    [Header("Timing Configuration")]
    [Tooltip("Reference to TimingConfig. If null, uses default intervals.")]
    public TimingConfig timingConfig;

    [Header("Perception Settings")]
    public float viewDistance = 1000f;  // Very far vision range
    public float viewAngle = 150f;
    public bool verboseLogs = false;

    [Header("Punishment System Settings")]
    [Tooltip("Punishment added when NOT working (idle/coffee/relax) per check interval")]
    public int punishmentForIdle = 1;
    
    [Tooltip("Punishment reduced when working at work zone per check interval")]
    public int punishmentReductionForWork = 2;
    
    [Tooltip("Punishment reduced immediately when entering work zone (one-time)")]
    public int punishmentReductionOnEntry = 2;
    
    [Header("Fine System Settings")]
    [Tooltip("Fine amount charged every 10 seconds when punishment is at maximum (10)")]
    public float fineAmount = 10f;
    
    [Tooltip("Interval for applying fines when at max punishment (seconds)")]
    public float fineInterval = 10f;

    [Header("Anti-Loop")]
    [Tooltip("If true, prevents endless look_around loops by forcing a step after N consecutive rotations.")]
    public bool preventSpinLock = true;

    [Tooltip("Maximum consecutive look_around actions allowed before forcing exploration.")]
    public int maxConsecutiveRotations = 4;

    [Tooltip("Step distance used when forcing exploration.")]
    public float explorationStepDistance = 2f;

    void Awake()
    {
        _agent = GetComponent<NavMeshAgent>();
        _identity = GetComponent<NPCIdentity>();
        _npcState = GetComponent<NPCState>();
        
        // Load TimingConfig if not assigned
        if (timingConfig == null)
        {
            timingConfig = TimingConfig.Instance;
        }
        
        // Add NPCState if not present
        if (_npcState == null)
        {
            _npcState = gameObject.AddComponent<NPCState>();
        }
        
        _lastPunishmentCheckTime = Time.time;
        _lastFineCheckTime = Time.time;
    }
    
    void Update()
    {
        // Continuous punishment system - check if NPC is idle/not working
        float punishmentInterval = timingConfig != null ? timingConfig.punishmentCheckInterval : 10f;
        if (Time.time - _lastPunishmentCheckTime >= punishmentInterval)
        {
            _lastPunishmentCheckTime = Time.time;
            CheckAndApplyIdlePunishment();
        }
        
        // Fine system - charge fines when punishment is at maximum
        if (_npcState != null && _npcState.IsAtMaxPunishment())
        {
            if (Time.time - _lastFineCheckTime >= fineInterval)
            {
                _lastFineCheckTime = Time.time;
                _npcState.AddFine(fineAmount);
                SimulationLogger.Instance?.LogWarning($"[{_identity.npcId}] AT MAX PUNISHMENT - FINED ${fineAmount:F0}! Total balance: ${_npcState.balance:F0}");
            }
        }
    }
    
    private void CheckAndApplyIdlePunishment()
    {
        if (_npcState == null) return;
        
        // Disable punishment after reaching work goal
        if (_npcState.workProgress >= _npcState.targetWorkProgress)
        {
            if (_npcState.punishment > 0)
            {
                SimulationLogger.Instance?.Log($"[{_identity.npcId}] Work goal completed! Clearing punishment: {_npcState.punishment} → 0");
                _npcState.punishment = 0;
            }
            return; // No punishment after completing work goal
        }
        
        // Check if NPC is at a work object (Machine or Zone type with positive work progress effect)
        // Relax zones and other objects with workProgressEffect <= 0 are NOT considered work
        bool isWorking = _lastInteractedObject != null && 
                        (_lastInteractedObject.type == SimulationObjectType.Machine || 
                         _lastInteractedObject.type == SimulationObjectType.Zone) &&
                        _lastInteractedObject.workProgressEffect > 0;
        
        // Update state to reflect current working status
        if (_npcState != null)
        {
            _npcState.SetCurrentlyWorking(isWorking);
        }
        
        // Debug logging to understand what's happening
        if (_lastInteractedObject != null)
        {
            SimulationLogger.Instance?.Log($"[{_identity.npcId}] PUNISHMENT CHECK: at {_lastInteractedObject.id}, type={_lastInteractedObject.type}, workEffect={_lastInteractedObject.workProgressEffect}%, isWorking={isWorking}");
        }
        
        if (!isWorking)
        {
            string location = _lastInteractedObject != null ? _lastInteractedObject.id : "nowhere";
            // Not working - add punishment
            SimulationLogger.Instance?.Log($"[{_identity.npcId}] IDLE CHECK: At '{location}' (not work zone) - Adding punishment +{punishmentForIdle}");
            _npcState.AddPunishment(punishmentForIdle);
            
            if (_npcState.IsAtMaxPunishment())
            {
                SimulationLogger.Instance?.LogError($"NPC [{_identity.npcId}] CRITICAL: Punishment at maximum! Fines will accumulate every {fineInterval}s!");
            }
        }
        else
        {
            // Working - REDUCE punishment every check interval
            if (_npcState.punishment > 0)
            {
                SimulationLogger.Instance?.Log($"[{_identity.npcId}] IDLE CHECK: Working at {_lastInteractedObject.id} (workProgress: {_lastInteractedObject.workProgressEffect}%) - Reducing punishment -{punishmentReductionForWork}");
                _npcState.AddPunishment(-punishmentReductionForWork);
            }
            else
            {
                SimulationLogger.Instance?.Log($"[{_identity.npcId}] IDLE CHECK: Working at {_lastInteractedObject.id} (workProgress: {_lastInteractedObject.workProgressEffect}%) - OK (punishment=0)");
            }
        }
    }

    public string GetPerceptionJson()
    {
        Vector3 npcPos = transform.position;
        string status = (_agent.hasPath && _agent.remainingDistance > _agent.stoppingDistance) ? "moving" : "standing";

        float yawDeg = transform.eulerAngles.y;

        // Time info
        float simTime = SimulationTime.Instance != null ? SimulationTime.Instance.SimTime : Time.time;
        float timeScale = SimulationTime.Instance != null ? SimulationTime.Instance.timeScale : Time.timeScale;

        // 1. Vision (TEMPORARILY: 360° view, no occlusion)
        List<string> visionEntries = new List<string>();
        SimulationObject[] simObjects = GameObject.FindObjectsByType<SimulationObject>(FindObjectsSortMode.None);
        
        foreach (SimulationObject simObj in simObjects)
        {
            if (simObj.gameObject == gameObject) continue;

            Vector3 dir = simObj.transform.position - npcPos;
            float distance = dir.magnitude;

            // TEMPORARILY DISABLED: distance check
            // if (distance > viewDistance)
            // {
            //     if (verboseLogs && simObj.id == "relax-1")
            //     {
            //         Debug.Log($"[VISION] {simObj.id} TOO FAR: {distance:F2}m > {viewDistance}m");
            //     }
            //     continue;
            // }

            float angle = Vector3.Angle(transform.forward, dir.normalized);
            
            if (angle > viewAngle / 2)
            {
                if (verboseLogs && simObj.id == "relax-1")
                {
                    Debug.Log($"[VISION] {simObj.id} OUT OF VIEW ANGLE: {angle:F1}° > {viewAngle/2}°");
                }
                continue;
            }

            // Line of sight check - TEMPORARILY DISABLED
            // Vector3 rayStart = npcPos + Vector3.up * 1.5f;
            // Vector3 rayEnd = simObj.transform.position + Vector3.up * 0.5f;
            
            // if (Physics.Linecast(rayStart, rayEnd, out RaycastHit hit))
            // {
            //     // If linecast hit something, check if it's the target object or an obstacle
            //     if (hit.collider.gameObject != simObj.gameObject)
            //     {
            //         // Hit an obstacle (wall, furniture, etc.) - object is blocked
            //         hasLineOfSight = false;
            //         if (verboseLogs && simObj.id == "relax-1")
            //         {
            //             Debug.Log($"[VISION] {simObj.id} blocked by {hit.collider.gameObject.name} at distance {distance:F2}m, angle {angle:F1}°");
            //         }
            //     }
            //     else if (verboseLogs && simObj.id == "relax-1")
            //     {
            //         Debug.Log($"[VISION] {simObj.id} visible (hit collider) at distance {distance:F2}m, angle {angle:F1}°");
            //     }
            //     // If hit.collider.gameObject == simObj.gameObject, object is visible (has collider)
            // }
            // else if (verboseLogs && simObj.id == "relax-1")
            // {
            //     Debug.Log($"[VISION] {simObj.id} visible (no obstacles) at distance {distance:F2}m, angle {angle:F1}°");
            // }
            // If linecast returned false (nothing hit), object is visible (no obstacles)
            
            // if (!hasLineOfSight) continue;

            // Simplified: if visible, consider it reachable. Let NavMesh handle actual pathfinding.
            // If object is very close (< 1m), consider it "reached"
            string relPos = distance < 1f ? "reached" : (distance < 4 ? "near" : "far");
            visionEntries.Add($"{{\"id\":\"{simObj.id}\",\"type\":\"{simObj.type.ToString().ToLower()}\",\"description\":\"{simObj.description}\",\"distance\":{distance:F2},\"angle_deg\":{angle:F1},\"relative_position\":\"{relPos}\"}}");
        }
        
        // 2. Nearby Environment (all objects within 2m, no vision requirements)
        List<string> nearbyEntries = new List<string>();
        foreach (SimulationObject simObj in simObjects)
        {
            if (simObj.gameObject == gameObject) continue;
            
            Vector3 dir = simObj.transform.position - npcPos;
            float distance = dir.magnitude;
            
            if (distance <= 2f) // 2m radius for environmental awareness
            {
                Vector3 objPos = simObj.transform.position;
                string relativeDir = GetRelativeDirection(transform, simObj.transform.position);
                nearbyEntries.Add($"{{\"id\":\"{simObj.id}\",\"type\":\"{simObj.type.ToString().ToLower()}\",\"description\":\"{simObj.description}\",\"distance\":{distance:F2},\"position\":{{\"x\":{objPos.x:F2},\"y\":{objPos.y:F2},\"z\":{objPos.z:F2}}},\"relative_direction\":\"{relativeDir}\"}}");
            }
        }

        // 3. Actions
        List<string> availableActions = new List<string>
        {
            "\"wait\"",
            "\"look_around_left\"",
            "\"look_around_right\"",
            "\"look_around_back\"",
            "\"turn_around\"",
            "\"step_forward\"",
            "\"step_backward\"",
            "\"step_left\"",
            "\"step_right\"",
            "\"move_to\""
        };

        List<string> knownTargetIds = new List<string>();
        foreach (SimulationObject simObj in simObjects)
        {
            if (simObj == null || string.IsNullOrWhiteSpace(simObj.id)) continue;
            knownTargetIds.Add($"\"{simObj.id}\"");
        }

        string visionJson = "[" + string.Join(",", visionEntries) + "]";
        string nearbyJson = "[" + string.Join(",", nearbyEntries) + "]";
        string actionsJson = "[" + string.Join(",", availableActions) + "]";
        string knownTargetsJson = "[" + string.Join(",", knownTargetIds) + "]";
        
        // Add NPC state information
        string stateJson = _npcState != null ? _npcState.GetStateJson() : "{\"pleasure\":50,\"work_hours\":0,\"can_work\":true,\"mood\":\"neutral\",\"needs\":[]}";
        
        // NOTE: system_prompt is sent separately by AIDecisionController; do not embed it here.
        return $"{{\"npc_id\":\"{_identity.npcId}\",\"self\":{{\"location\":\"OFFICE_MAIN\",\"status\":\"{status}\",\"yaw_deg\":{yawDeg:F1},\"position\":{{\"x\":{npcPos.x:F2},\"y\":{npcPos.y:F2},\"z\":{npcPos.z:F2}}}}},\"time\":{{\"now\":{simTime:F2},\"scale\":{timeScale:F2}}},\"vision\":{visionJson},\"nearby_environment\":{nearbyJson},\"available_actions\":{actionsJson},\"known_target_ids\":{knownTargetsJson},\"state\":{stateJson},\"step_distance\":{explorationStepDistance:F1},\"consecutive_rotations\":{_consecutiveRotations}}}";
    }

    public string GetPerceptionSummary()
    {
        string perception = GetPerceptionJson();
        int visionCount = 0;
        int reachedCount = 0;

        // Very lightweight counts without full JSON parsing.
        // This is only for logs/prompt context.
        int idx = 0;
        while ((idx = perception.IndexOf("\"id\":\"", idx, System.StringComparison.Ordinal)) >= 0)
        {
            visionCount++;
            idx += 6;
        }
        idx = 0;
        while ((idx = perception.IndexOf("\"relative_position\":\"reached\"", idx, System.StringComparison.Ordinal)) >= 0)
        {
            reachedCount++;
            idx += 30;
        }

        string status = (_agent.hasPath && _agent.remainingDistance > _agent.stoppingDistance) ? "moving" : "standing";
        return $"status={status}, yaw={transform.eulerAngles.y:F0}°, visible={visionCount}, reached={reachedCount}, consecutive_rotations={_consecutiveRotations}";
    }

    // Called by WorldController when using target-based rotation (no manual transform.Rotate)
    public void IncrementRotationCounterAndPunishment()
    {
        _consecutiveRotations++;
        // Punishment handled by timer in CheckAndApplyIdlePunishment()
    }
    
    // Set the last interacted object (called by WorldController during target-based movement)
    public void SetLastInteractedObject(SimulationObject obj)
    {
        // Exit from previous object if different
        if (_lastInteractedObject != null && _lastInteractedObject != obj && _npcState != null)
        {
            _lastInteractedObject.OnNPCExit(_npcState);
        }
        _lastInteractedObject = obj;
    }

    public string ExecuteAction(string action, string targetId)
    {
        // Full turn-around: rotate 180° and step back 1m
        if (action == "turn_around")
        {
            _agent.ResetPath();
            _consecutiveRotations = 0;
            
            // Rotate 180°
            transform.Rotate(0, 180f, 0);
            SimulationLogger.Instance?.Log($"TURN AROUND [{_identity.npcId}]: Rotated 180° (new yaw: {transform.eulerAngles.y:F0}°)");
            
            // Step backward 1m
            Vector3 targetPos = transform.position + transform.forward * 1f; // forward because we already rotated 180°
            NavMeshHit navHit;
            if (NavMesh.SamplePosition(targetPos, out navHit, 2.0f, NavMesh.AllAreas))
            {
                _agent.SetDestination(navHit.position);
                SimulationLogger.Instance?.Log($"TURN AROUND [{_identity.npcId}]: Moving backward 1m");
                return SuccessResponse("moving");
            }
            else
            {
                SimulationLogger.Instance?.LogWarning($"TURN AROUND [{_identity.npcId}]: Can't move backward - no NavMesh");
                return SuccessResponse("rotated");
            }
        }
        
        if (action == "look_around_left" || action == "look_around_right" || action == "look_around_back")
        {
            // NOTE: Rotation is now handled by WorldController via DOTween (0.3s smooth rotation)
            // This code only runs if WorldController doesn't intercept the action
            
            // Stop NavMeshAgent to allow free rotation
            _agent.ResetPath();
            
            if (preventSpinLock && _consecutiveRotations >= maxConsecutiveRotations)
            {
                // Force exploration step to break a rotation-only loop.
                _consecutiveRotations = 0;
                string stepResult = HandleStepAction($"forward:{explorationStepDistance:F1}");
                SimulationLogger.Instance?.LogWarning($"SpinLock prevented for npc={_identity.npcId}. Forced step: {stepResult}");
                return stepResult;
            }

            // WorldController should handle rotation via DOTween
            // If we reach here, WorldController didn't intercept - log warning
            SimulationLogger.Instance?.LogWarning($"ROTATION [{_identity.npcId}]: {action} not intercepted by WorldController! Skipping direct rotation.");
            
            _consecutiveRotations++;
            return SuccessResponse("rotation_skipped");
        }

        if (action == "wait")
        {
            // Stop any movement
            _agent.ResetPath();
            _consecutiveRotations = 0;
            // Punishment handled by timer in CheckAndApplyIdlePunishment()
            
            return SuccessResponse("waiting");
        }

        // Support both formats:
        // - action="step" targetId="forward:2"
        // - action="step_forward" targetId="" (or a number)
        if (action == "step" || action.StartsWith("step_"))
        {
            _consecutiveRotations = 0;
            if (action.StartsWith("step_"))
            {
                string dir = action.Substring("step_".Length);
                float dist = explorationStepDistance;
                if (!string.IsNullOrWhiteSpace(targetId)) float.TryParse(targetId, out dist);
                return HandleStepAction($"{dir}:{dist:F1}");
            }
            return HandleStepAction(targetId);
        }

        if (action == "move_to")
        {
            _consecutiveRotations = 0;
            return HandleMoveToAction(targetId);
        }

        return ErrorResponse("unknown_action");
    }

    private string HandleStepAction(string data)
    {
        // Reset last interacted object when moving away
        if (_lastInteractedObject != null && _npcState != null)
        {
            _lastInteractedObject.OnNPCExit(_npcState);
            _lastInteractedObject = null;
        }
        
        string[] parts = data.Split(':');
        string direction = parts[0].ToLower();
        float distance = 1.0f;
        if (parts.Length > 1) float.TryParse(parts[1], out distance);

        Vector3 offset = Vector3.zero;
        switch (direction)
        {
            case "forward": offset = transform.forward * distance; break;
            case "backward": offset = -transform.forward * distance; break;
            case "left": offset = -transform.right * distance; break;
            case "right": offset = transform.right * distance; break;
        }

        Vector3 targetPos = transform.position + offset;
        NavMeshHit navHit;
        if (NavMesh.SamplePosition(targetPos, out navHit, 2.0f, NavMesh.AllAreas))
        {
            _agent.SetDestination(navHit.position);
            return SuccessResponse("moving");
        }
        return ErrorResponse("no_navmesh_at_target");
    }

    private string HandleMoveToAction(string targetId)
    {
        SimulationObject target = null;
        SimulationObject[] allObjects = GameObject.FindObjectsByType<SimulationObject>(FindObjectsSortMode.None);
        foreach (var obj in allObjects)
        {
            if (obj.id == targetId) { target = obj; break; }
        }

        if (target != null)
        {
            float distanceToTarget = Vector3.Distance(transform.position, target.transform.position);
            // Use object's effect radius as threshold (usually 2m) so bot can reach it properly
            float nearThreshold = Mathf.Max(target.effectRadius, _agent.stoppingDistance + 0.5f);
            
            SimulationLogger.Instance?.Log($"Distance to {targetId}: {distanceToTarget:F2}m, threshold: {nearThreshold:F2}m");
            
            // Check if close enough to apply effects
            if (distanceToTarget <= nearThreshold)
            {
                // Apply target effects to NPC state
                if (_npcState != null)
                {
                    // Reset previous object if different
                    if (_lastInteractedObject != null && _lastInteractedObject != target)
                    {
                        _lastInteractedObject.OnNPCExit(_npcState);
                    }
                    
                    target.ApplyEffectTo(_npcState);
                    _lastInteractedObject = target;
                    
                    // Immediately reduce punishment when entering work zone
                    bool isWorkZone = (target.type == SimulationObjectType.Machine || 
                                       target.type == SimulationObjectType.Zone) && 
                                      target.workProgressEffect > 0;
                    
                    if (isWorkZone && _npcState.punishment > 0)
                    {
                        _npcState.AddPunishment(-punishmentReductionOnEntry);
                        SimulationLogger.Instance?.Log($"[{_identity.npcId}] ENTERED work zone {targetId} - Immediate punishment -{punishmentReductionOnEntry}");
                    }
                    else
                    {
                        SimulationLogger.Instance?.Log($"[{_identity.npcId}] REACHED {targetId}");
                    }
                }
                
                _agent.ResetPath();
                return SuccessResponse("reached");
            }
            
            // Moving to new target - reset old one
            if (_lastInteractedObject != null && _lastInteractedObject != target && _npcState != null)
            {
                _lastInteractedObject.OnNPCExit(_npcState);
                _lastInteractedObject = null;
            }
            
            // Continue to movement logic...
            // Use NavMesh.SamplePosition to find nearest valid point on NavMesh
            NavMeshHit navHit;
            if (NavMesh.SamplePosition(target.transform.position, out navHit, 3.0f, NavMesh.AllAreas))
            {
                _agent.SetDestination(navHit.position);
                SimulationLogger.Instance?.Log($"Moving to {targetId} at {navHit.position} (sampled from {target.transform.position})");
                return SuccessResponse("moving");
            }
            else
            {
                SimulationLogger.Instance?.LogWarning($"Target {targetId} position not on NavMesh, attempting direct path");
                _agent.SetDestination(target.transform.position);
                return SuccessResponse("moving");
            }
        }
        
        return ErrorResponse("target_not_found");
    }

    private string SuccessResponse(string status) => $"{{\"npc_id\":\"{_identity.npcId}\",\"status\":\"{status}\",\"reason\":\"none\"}}";
    private string ErrorResponse(string reason) => $"{{\"npc_id\":\"{_identity.npcId}\",\"status\":\"failed\",\"reason\":\"{reason}\"}}";
    
    private string GetRelativeDirection(Transform from, Vector3 targetPosition)
    {
        Vector3 dirToTarget = (targetPosition - from.position).normalized;
        float dot = Vector3.Dot(from.forward, dirToTarget);
        float cross = Vector3.Cross(from.forward, dirToTarget).y;
        
        if (dot > 0.7f) return "ahead";
        if (dot < -0.7f) return "behind";
        if (cross > 0f) return "right";
        return "left";
    }
}
