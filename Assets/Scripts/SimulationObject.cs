using UnityEngine;

public enum SimulationObjectType
{
    Furniture,
    Machine,
    Zone,
    Door,
    Item,
    Other
}

public class SimulationObject : MonoBehaviour
{
    [Header("Simulation Metadata")]
    public string id;
    [TextArea]
    public string description;
    public SimulationObjectType type;
    
    [Header("State Effects")]
    [Tooltip("Change in pleasure when NPC is near this object (+10 for coffee, -3 for work)")]
    public float pleasureEffect = 0f;
    
    [Tooltip("Work progress % added when using this object (10-15% for work stations)")]
    public float workProgressEffect = 0f;
    
    [Tooltip("Radius within which this object affects NPC state")]
    public float effectRadius = 2f;
    
    [Tooltip("How often effects are applied (seconds). 0 = only once when reached.")]
    public float effectInterval = 0f;
    
    [Header("Effect Settings")]
    [Tooltip("Apply effect continuously while NPC is in range")]
    public bool continuousEffect = false;
    
    [Tooltip("Apply effect only once per visit")]
    public bool oncePerVisit = true;
    
    private System.Collections.Generic.HashSet<NPCState> affectedNPCs = new System.Collections.Generic.HashSet<NPCState>();

    private void Start()
    {
        // If ID is not set, use object name
        if (string.IsNullOrEmpty(id))
        {
            id = gameObject.name.ToLower().Replace(" ", "_");
        }
    }
    
    private void Update()
    {
        if (!continuousEffect) return;
        
        // Find all NPCs in range and apply continuous effects
        NPCState[] allNPCs = FindObjectsByType<NPCState>(FindObjectsSortMode.None);
        foreach (var npcState in allNPCs)
        {
            float distance = Vector3.Distance(transform.position, npcState.transform.position);
            if (distance <= effectRadius)
            {
                ApplyContinuousEffect(npcState);
            }
            else
            {
                // NPC left range
                affectedNPCs.Remove(npcState);
            }
        }
    }
    
    public void ApplyEffectTo(NPCState npcState)
    {
        var identity = npcState.GetComponent<NPCIdentity>();
        string npcId = identity ? identity.npcId : "unknown";
        
        SimulationLogger.Instance?.Log($"[{id}] ApplyEffectTo called for {npcId} - oncePerVisit={oncePerVisit}, alreadyAffected={affectedNPCs.Contains(npcState)}, pleasureEffect={pleasureEffect}, workProgressEffect={workProgressEffect}");
        
        if (oncePerVisit && affectedNPCs.Contains(npcState))
        {
            SimulationLogger.Instance?.Log($"EFFECT [{id}]: Already applied to {npcId} this visit - skipping");
            return; // Already affected this visit
        }
        
        bool effectApplied = false;
        
        if (pleasureEffect != 0f)
        {
            npcState.AddPleasure(pleasureEffect);
            effectApplied = true;
        }
        
        if (workProgressEffect != 0f)
        {
            // Apply work capacity multiplier to progress
            float effectiveProgress = workProgressEffect * (npcState.workCapacity / 100f);
            
            if (npcState.workCapacity < 50f)
            {
                SimulationLogger.Instance?.LogWarning($"WORK CAPACITY LOW [{id}]: {npcId} at {npcState.workCapacity:F0}% capacity - only +{effectiveProgress:F1}% of {workProgressEffect:F1}% counted");
            }
            
            npcState.AddWorkProgress(effectiveProgress);
            effectApplied = true;
            
            SimulationLogger.Instance?.Log($"WORK ADDED [{id}]: +{effectiveProgress:F1}% ({workProgressEffect:F1}% * {npcState.workCapacity:F0}% capacity) to {npcId}, total: {npcState.workProgress:F1}%");
        }
        
        // Mark as affected for this visit and log
        if (effectApplied)
        {
            if (oncePerVisit)
            {
                affectedNPCs.Add(npcState);
                SimulationLogger.Instance?.Log($"EFFECT [{id}]: Marked {npcId} as affected this visit");
            }
            LogEffect(npcState);
        }
    }
    
    private void ApplyContinuousEffect(NPCState npcState)
    {
        // Apply scaled-down continuous effects
        float deltaTime = Time.deltaTime;
        float scaledPleasure = pleasureEffect * deltaTime / (effectInterval > 0 ? effectInterval : 1f);
        float scaledWork = workProgressEffect * deltaTime / 10f; // scaled per second
        
        // Apply work capacity multiplier to work progress
        if (scaledWork != 0f)
        {
            scaledWork *= (npcState.workCapacity / 100f);
            
            // Stop work completely if capacity is too low
            if (npcState.workCapacity < 10f)
            {
                scaledWork = 0f;
            }
        }
        
        // Log every few seconds to avoid spam but show it's working
        var identity = npcState.GetComponent<NPCIdentity>();
        string npcId = identity ? identity.npcId : "unknown";
        
        if (Time.frameCount % 300 == 0 && (scaledPleasure != 0f || scaledWork != 0f)) // Every ~5 sec at 60fps
        {
            SimulationLogger.Instance?.Log($"[{id}] CONTINUOUS: {npcId} in range - applying pleasure:{scaledPleasure:+0.3}/frame work:{scaledWork:+0.3}/frame (capacity:{npcState.workCapacity:F0}%)");
        }
        
        // Use silent mode to prevent log spam
        if (scaledPleasure != 0f) npcState.AddPleasure(scaledPleasure, true);
        if (scaledWork != 0f) npcState.AddWorkProgress(scaledWork, true);
    }
    
    private void LogEffect(NPCState npcState)
    {
        var identity = npcState.GetComponent<NPCIdentity>();
        string npcId = identity ? identity.npcId : "unknown";
        SimulationLogger.Instance?.Log($"EFFECT [{id}]: Applied to {npcId} - Pleasure: {pleasureEffect:+0.0}, Work: {workProgressEffect:+0.0}%");
    }
    
    // Called when NPC moves away - reset for next visit
    public void OnNPCExit(NPCState npcState)
    {
        if (affectedNPCs.Remove(npcState))
        {
            var identity = npcState.GetComponent<NPCIdentity>();
            string npcId = identity ? identity.npcId : "unknown";
            SimulationLogger.Instance?.Log($"NPC EXIT [{id}]: {npcId} can now reuse this object");
        }
    }
    
    // Public method to reset visit tracking for all NPCs
    public void ResetVisitTracking()
    {
        affectedNPCs.Clear();
        SimulationLogger.Instance?.Log($"RESET [{id}]: Visit tracking cleared");
    }
    
    private void OnDrawGizmosSelected()
    {
        // Visualize effect radius in editor
        if (effectRadius > 0f)
        {
            Gizmos.color = pleasureEffect > 0 ? Color.green : (pleasureEffect < 0 ? Color.red : Color.gray);
            Gizmos.DrawWireSphere(transform.position, effectRadius);
        }
    }
}