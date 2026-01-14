using UnityEngine;
using DG.Tweening;

public class WorldController : MonoBehaviour
{
    [Header("Target-Based Movement")]
    [Tooltip("Target object that NPC follows. Move this to control NPC indirectly.")]
    public Transform movementTarget;
    
    [Tooltip("Use target-based movement instead of direct NavMesh control")]
    public bool useTargetMovement = true;
    
    [Header("Timing Configuration")]
    [Tooltip("Reference to TimingConfig. If null, uses default 0.3s rotation.")]
    public TimingConfig timingConfig;
    
    public string ProcessAction(string npcId, string action, string targetId)
    {
        NPCAgent agent = FindAgent(npcId);
        if (agent == null) return "{\"error\":\"agent_not_found\"}";
        
        // Intercept move_to actions for target-based movement
        if (useTargetMovement && action == "move_to" && !string.IsNullOrEmpty(targetId))
        {
            return MoveTargetTo(agent, targetId);
        }
        
        // Intercept rotation actions for smooth DOTween rotation
        if (useTargetMovement && action.StartsWith("look_around"))
        {
            return RotateWithDOTween(agent, action, targetId);
        }
        
        // Skip actions that would interfere with target-based movement
        if (useTargetMovement && (action == "wait" || action.StartsWith("step_")))
        {
            string npcIdentityId = agent.GetComponent<NPCIdentity>()?.npcId ?? "unknown";
            Debug.Log($"WorldController: Skipping {action} during target-based movement");
            return $"{{\"npc_id\":\"{npcIdentityId}\",\"status\":\"skipped\",\"reason\":\"target_based_movement\"}}";
        }
        
        return agent.ExecuteAction(action, targetId);
    }

    public string GetPerception(string npcId)
    {
        NPCAgent agent = FindAgent(npcId);
        if (agent == null) return "{\"error\":\"agent_not_found\"}";
        return agent.GetPerceptionJson();
    }

    private NPCAgent FindAgent(string npcId)
    {
        NPCAgent[] agents = FindObjectsByType<NPCAgent>(FindObjectsSortMode.None);
        foreach (var a in agents)
        {
            if (a.GetComponent<NPCIdentity>().npcId == npcId) return a;
        }
        return null;
    }
    
    private string MoveTargetTo(NPCAgent agent, string targetId)
    {
        if (movementTarget == null)
        {
            Debug.LogWarning("WorldController: movementTarget not assigned! Falling back to direct movement.");
            return agent.ExecuteAction("move_to", targetId);
        }
        
        // Find the SimulationObject
        SimulationObject[] allObjects = FindObjectsByType<SimulationObject>(FindObjectsSortMode.None);
        SimulationObject targetObject = null;
        
        foreach (var obj in allObjects)
        {
            if (obj.id == targetId)
            {
                targetObject = obj;
                break;
            }
        }
        
        if (targetObject == null)
        {
            return "{\"error\":\"target_not_found\"}";
        }
        
        // Move the Target to the object's position
        Vector3 oldPosition = movementTarget.position;
        movementTarget.position = targetObject.transform.position;
        
        string npcId = agent.GetComponent<NPCIdentity>()?.npcId ?? "unknown";
        Debug.Log($"WorldController: Target moved from {oldPosition} to {targetObject.transform.position} for {targetId}");
        SimulationLogger.Instance?.Log($"MOVING TARGET: {targetId} at {targetObject.transform.position}, NPC will follow");
        
        // Check if NPC is close enough to apply effects
        float distance = Vector3.Distance(agent.transform.position, targetObject.transform.position);
        float effectRadius = Mathf.Max(targetObject.effectRadius, 2f);
        
        if (distance <= effectRadius)
        {
            // Already close - apply effects immediately
            var npcState = agent.GetComponent<NPCState>();
            if (npcState != null)
            {
                targetObject.ApplyEffectTo(npcState);
                agent.SetLastInteractedObject(targetObject);
                
                // Immediately reduce punishment when entering work zone
                bool isWorkZone = (targetObject.type == SimulationObjectType.Machine || 
                                   targetObject.type == SimulationObjectType.Zone) && 
                                  targetObject.workProgressEffect > 0;
                
                if (isWorkZone && npcState.punishment > 0)
                {
                    int reduction = agent.punishmentReductionOnEntry;
                    npcState.AddPunishment(-reduction);
                    SimulationLogger.Instance?.Log($"[{npcId}] ENTERED work zone {targetId} - Immediate punishment -{reduction}");
                }
                // Continuous punishment reduction handled by CheckAndApplyIdlePunishment() every 5s
            }
            return $"{{\"npc_id\":\"{npcId}\",\"status\":\"reached\",\"reason\":\"none\"}}";
        }
        else
        {
            // Moving towards object - set it as target even before reaching
            agent.SetLastInteractedObject(targetObject);
            return $"{{\"npc_id\":\"{npcId}\",\"status\":\"moving\",\"reason\":\"following_target\"}}";
        }
    }
    
    private string RotateWithDOTween(NPCAgent agent, string action, string targetId)
    {
        string npcId = agent.GetComponent<NPCIdentity>()?.npcId ?? "unknown";
        
        // Parse rotation angle from targetId or use defaults
        float rotationAngle = 0f;
        
        if (action == "look_around_left")
        {
            if (!string.IsNullOrEmpty(targetId) && float.TryParse(targetId, out float customAngle))
            {
                rotationAngle = -Mathf.Abs(customAngle);
            }
            else
            {
                rotationAngle = -90f;
            }
        }
        else if (action == "look_around_right")
        {
            if (!string.IsNullOrEmpty(targetId) && float.TryParse(targetId, out float customAngle))
            {
                rotationAngle = Mathf.Abs(customAngle);
            }
            else
            {
                rotationAngle = 90f;
            }
        }
        else if (action == "look_around_back")
        {
            if (!string.IsNullOrEmpty(targetId) && float.TryParse(targetId, out float customAngle))
            {
                rotationAngle = customAngle;
            }
            else
            {
                rotationAngle = 180f;
            }
        }
        
        // Kill any existing rotation tweens on this transform
        agent.transform.DOKill();
        
        // Get rotation duration from config
        float rotationDuration = timingConfig != null ? timingConfig.rotationDuration : 0.3f;
        
        // Smooth rotation using DOTween
        Vector3 currentRotation = agent.transform.eulerAngles;
        Vector3 targetRotation = new Vector3(currentRotation.x, currentRotation.y + rotationAngle, currentRotation.z);
        
        agent.transform.DORotate(targetRotation, rotationDuration, RotateMode.FastBeyond360)
            .SetEase(Ease.OutCubic)
            .OnComplete(() => {
                SimulationLogger.Instance?.Log($"ROTATION COMPLETE [{npcId}]: {action} finished at yaw {agent.transform.eulerAngles.y:F0}°");
            });
        
        // Increment rotation counter
        agent.IncrementRotationCounterAndPunishment();
        
        Debug.Log($"WorldController: Rotating {action} by {rotationAngle}° over {rotationDuration}s (DOTween)");
        SimulationLogger.Instance?.Log($"ROTATION START [{npcId}]: {action} {rotationAngle}° → target yaw {targetRotation.y:F0}°");
        
        return $"{{\"npc_id\":\"{npcId}\",\"status\":\"rotating\",\"duration\":{rotationDuration}}}";
    }
}