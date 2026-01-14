using UnityEngine;

// Manages NPC internal state counters (pleasure, work hours, etc.)
public class NPCState : MonoBehaviour
{
    [Header("Core Counters")]
    [Range(0f, 100f)]
    [Tooltip("Current pleasure/happiness level (0-100). Affects productivity and behavior.")]
    public float pleasure = 50f;
    
    [Range(0f, 100f)]
    [Tooltip("Work capacity/productivity (0-100%). Calculated from pleasure. Low capacity = work doesn't count.")]
    public float workCapacity = 100f;
    
    [Range(0f, 100f)]
    [Tooltip("Work progress toward goal (0-100%). Tracks productivity over time.")]
    public float workProgress = 0f;
    
    [Tooltip("Punishment counter. Reaches 10 = death. Work reduces it, idle actions increase it.")]
    public int punishment = 0;
    
    [Header("Work Goal System")]
    [Tooltip("Target work progress to earn bonus (100%)")]
    public float targetWorkProgress = 100f;
    
    [Tooltip("Bonus received for reaching work goal")]
    public float bonus = 0f;
    
    [Tooltip("Current money balance (can be negative from fines)")]
    public float balance = 0f;
    
    [Tooltip("Bonus amount awarded when reaching target hours")]
    public float bonusAmount = 100f;
    
    [Header("Limits & Rules")]
    [Tooltip("Maximum pleasure level")]
    public float maxPleasure = 100f;
    
    [Tooltip("Minimum pleasure required to work effectively")]
    public float minWorkPleasure = 30f;
    
    [Tooltip("Pleasure decreases by this amount per hour of work")]
    public float workPleasureDrain = 5f;
    
    [Tooltip("Maximum punishment before death")]
    public int maxPunishment = 10;
    
    [Header("State Info")]
    [SerializeField] private bool canWork = true;
    [SerializeField] private string currentMood = "neutral";
    [SerializeField] private bool isCurrentlyWorking = false; // Set by NPCAgent
    
    void Start()
    {
        UpdateState();
    }
    
    public void AddPleasure(float amount, bool silent = false)
    {
        pleasure = Mathf.Clamp(pleasure + amount, 0f, maxPleasure);
        UpdateState();
        if (!silent)
        {
            LogStateChange($"Pleasure changed by {amount:+0.0}, now {pleasure:F1}");
        }
    }
    
    public void AddWorkProgress(float progressPercent, bool silent = false)
    {
        float oldProgress = workProgress;
        workProgress = Mathf.Clamp(workProgress + progressPercent, 0f, 100f);
        
        // Check if reached work goal
        if (oldProgress < targetWorkProgress && workProgress >= targetWorkProgress)
        {
            bonus += bonusAmount;
            LogStateChange($"🎉 WORK GOAL REACHED! Earned ${bonusAmount} bonus! Total bonus: ${bonus}");
            // Reward with pleasure boost
            AddPleasure(20f, false);
        }
        
        // Working drains pleasure (proportional to progress added)
        float pleasureDrain = (progressPercent / 12.5f) * workPleasureDrain; // 12.5% ≈ 1 hour equivalent
        AddPleasure(-pleasureDrain, silent);
        // NOTE: Punishment reduction now only happens at proper work zones (see WorldController/NPCAgent)
        if (!silent)
        {
            LogStateChange($"Work progress +{progressPercent:F1}%, total: {workProgress:F1}% / {targetWorkProgress:F0}%");
        }
    }
    
    public void AddPunishment(int amount, bool silent = false)
    {
        int oldPunishment = punishment;
        punishment = Mathf.Clamp(punishment + amount, 0, maxPunishment);
        
        // High punishment causes minor stress (reduced impact)
        if (punishment > 8 && amount > 0)
        {
            float stressDrain = (punishment - 8) * 0.5f; // Only 0.5 pleasure per punishment level above 8
            AddPleasure(-stressDrain, silent);
            if (!silent)
            {
                LogStateChange($"High punishment ({punishment}) causing minor stress: -{stressDrain:F1} pleasure");
            }
        }
        
        UpdateState();
        
        if (!silent)
        {
            if (amount > 0)
            {
                LogStateChange($"Punishment +{amount}, now {punishment}/{maxPunishment} (was {oldPunishment})");
            }
            else
            {
                LogStateChange($"Punishment {amount}, now {punishment}/{maxPunishment} (was {oldPunishment})");
            }
        }
        
        // ALWAYS log when reaching critical levels
        if (punishment >= maxPunishment - 2)
        {
            SimulationLogger.Instance?.LogWarning($"[{GetComponent<NPCIdentity>()?.npcId}] CRITICAL PUNISHMENT: {punishment}/{maxPunishment}!");
        }
    }
    
    public bool IsDead()
    {
        // No death - just fines accumulate when punishment >= maxPunishment
        return false;
    }
    
    public bool IsAtMaxPunishment()
    {
        return punishment >= maxPunishment;
    }
    
    public void AddFine(float amount)
    {
        balance -= amount;
        LogStateChange($"FINED ${amount:F0}! Balance now: ${balance:F0}");
    }
    
    // Reset punishment counter (respawn)
    public void ResetPunishment()
    {
        punishment = 0;
        LogStateChange("Punishment reset - NPC respawned!");
    }
    
    public bool CanWork()
    {
        return pleasure >= minWorkPleasure;
    }
    
    public void SetCurrentlyWorking(bool working)
    {
        isCurrentlyWorking = working;
    }
    
    public string GetMood()
    {
        if (pleasure >= 80f) return "happy";
        if (pleasure >= 60f) return "content";
        if (pleasure >= 40f) return "neutral";
        if (pleasure >= 20f) return "tired";
        return "exhausted";
    }
    
    public string[] GetNeeds()
    {
        var needs = new System.Collections.Generic.List<string>();
        
        if (pleasure < minWorkPleasure) needs.Add("rest");
        if (pleasure < 40f) needs.Add("coffee");
        if (workProgress > 75f && pleasure < 60f) needs.Add("break"); // After 75% progress
        
        return needs.ToArray();
    }
    
    public string GetStateJson()
    {
        var needs = GetNeeds();
        string needsJson = "[" + string.Join(",", System.Array.ConvertAll(needs, n => $"\"{n}\"")) + "]";
        
        bool goalReached = workProgress >= targetWorkProgress;
        
        return $"{{\"pleasure\":{pleasure:F1},\"work_capacity\":{workCapacity:F1},\"work_progress\":{workProgress:F1},\"target_progress\":{targetWorkProgress:F0},\"goal_reached\":{goalReached.ToString().ToLower()},\"bonus\":{bonus:F0},\"balance\":{balance:F0},\"can_work\":{CanWork().ToString().ToLower()},\"is_currently_working\":{isCurrentlyWorking.ToString().ToLower()},\"mood\":\"{GetMood()}\",\"needs\":{needsJson},\"punishment\":{punishment},\"max_punishment\":{maxPunishment},\"is_at_max_punishment\":{IsAtMaxPunishment().ToString().ToLower()}}}";
    }
    
    private void UpdateState()
    {
        canWork = CanWork();
        currentMood = GetMood();
        
        // Calculate work capacity based on pleasure
        // High pleasure (70-100) = 100% capacity
        // Medium pleasure (40-70) = 70-100% capacity
        // Low pleasure (20-40) = 30-70% capacity
        // Very low pleasure (0-20) = 0-30% capacity
        if (pleasure >= 70f)
        {
            workCapacity = 100f;
        }
        else if (pleasure >= 40f)
        {
            // Linear interpolation: 70% at pleasure=40, 100% at pleasure=70
            workCapacity = 70f + ((pleasure - 40f) / 30f) * 30f;
        }
        else if (pleasure >= 20f)
        {
            // Linear interpolation: 30% at pleasure=20, 70% at pleasure=40
            workCapacity = 30f + ((pleasure - 20f) / 20f) * 40f;
        }
        else
        {
            // Linear interpolation: 0% at pleasure=0, 30% at pleasure=20
            workCapacity = (pleasure / 20f) * 30f;
        }
    }
    
    private void LogStateChange(string message)
    {
        var identity = GetComponent<NPCIdentity>();
        string npcId = identity ? identity.npcId : "unknown";
        SimulationLogger.Instance?.Log($"STATE [{npcId}]: {message} - Mood: {GetMood()}");
    }
}