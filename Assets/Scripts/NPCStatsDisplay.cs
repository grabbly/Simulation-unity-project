using UnityEngine;
using TMPro;

// Displays NPC statistics in real-time on screen
public class NPCStatsDisplay : MonoBehaviour
{
    [Header("References")]
    [Tooltip("The NPC to monitor")]
    public NPCState npcState;
    
    [Tooltip("The NPC identity for name")]
    public NPCIdentity npcIdentity;
    
    [Header("UI Elements")]
    [Tooltip("TextMeshPro component for displaying stats")]
    public TextMeshProUGUI statsText;
    
    [Header("Timing Configuration")]
    [Tooltip("Reference to TimingConfig. If null, uses default 0.5s interval.")]
    public TimingConfig timingConfig;
    
    [Header("Display Options")]
    public bool showName = true;
    public bool showPunishment = true;
    public bool showPleasure = true;
    public bool showWorkHours = true;
    public bool showMood = true;
    public bool showNeeds = true;
    
    private float _lastUpdateTime;
    
    void Start()
    {
        // Load TimingConfig if not assigned
        if (timingConfig == null)
        {
            timingConfig = TimingConfig.Instance;
        }
        
        // Try to find references if not set
        if (npcState == null)
        {
            npcState = FindFirstObjectByType<NPCState>();
        }
        
        if (npcIdentity == null)
        {
            npcIdentity = FindFirstObjectByType<NPCIdentity>();
        }
        
        if (statsText == null)
        {
            Debug.LogError("NPCStatsDisplay: statsText is not assigned!");
        }
        
        UpdateDisplay();
    }
    
    void Update()
    {
        float updateInterval = timingConfig != null ? timingConfig.statsDisplayUpdateInterval : 0.5f;
        if (Time.time - _lastUpdateTime >= updateInterval)
        {
            UpdateDisplay();
            _lastUpdateTime = Time.time;
        }
    }
    
    private void UpdateDisplay()
    {
        if (statsText == null || npcState == null) return;
        
        string display = "";
        
        // NPC Name
        if (showName && npcIdentity != null)
        {
            display += $"<b>{npcIdentity.displayName}</b> ({npcIdentity.npcId})\n";
        }
        
        // Punishment (critical metric)
        if (showPunishment)
        {
            string punishmentColor = GetPunishmentColor(npcState.punishment, npcState.maxPunishment);
            display += $"<color={punishmentColor}>⚠️ Punishment: {npcState.punishment}/{npcState.maxPunishment}</color>";
            
            if (npcState.IsAtMaxPunishment())
            {
                display += " <color=red><b>[FINED!]</b></color>";
            }
            display += "\n";
        }
        
        // Balance
        string balanceColor = npcState.balance >= 0 ? "#00FF00" : "#FF0000";
        display += $"<color={balanceColor}>💰 Balance: ${npcState.balance:F0}</color>\n";
        
        // Pleasure
        if (showPleasure)
        {
            string pleasureColor = GetPleasureColor(npcState.pleasure);
            int pleasurePercent = Mathf.RoundToInt(npcState.pleasure);
            display += $"<color={pleasureColor}>😊 Pleasure: {pleasurePercent}%</color>\n";
        }
        
        // Work Capacity (Productivity)
        if (showWorkHours) // Show with work stats
        {
            string capacityColor = GetCapacityColor(npcState.workCapacity);
            display += $"<color={capacityColor}>⚡ Capacity: {npcState.workCapacity:F0}%</color>\n";
        }
        
        // Work Progress
        if (showWorkHours)
        {
            float progress = npcState.workProgress;
            string progressColor = progress >= 100f ? "#00FF00" : (progress >= 75f ? "#FFFF00" : "#FFFFFF");
            display += $"<color={progressColor}>💼 Work: {progress:F1}%</color>\n";
            
            if (npcState.workProgress >= npcState.targetWorkProgress && npcState.bonus > 0)
            {
                display += $"<color=#FFD700>🎉 GOAL REACHED! Bonus: ${npcState.bonus:F0}</color>\n";
            }
        }
        
        // Mood
        if (showMood)
        {
            string moodEmoji = GetMoodEmoji(npcState.GetMood());
            display += $"{moodEmoji} Mood: {npcState.GetMood()}\n";
        }
        
        // Needs
        if (showNeeds)
        {
            string[] needs = npcState.GetNeeds();
            if (needs.Length > 0)
            {
                display += $"<color=yellow>⚡ Needs: {string.Join(", ", needs)}</color>\n";
            }
            else
            {
                display += "✅ All needs satisfied\n";
            }
        }
        
        statsText.text = display.TrimEnd('\n');
    }
    
    private string GetPunishmentColor(int current, int max)
    {
        float ratio = (float)current / max;
        
        if (ratio >= 0.8f) return "#FF0000"; // Red - critical
        if (ratio >= 0.6f) return "#FF6600"; // Orange - danger
        if (ratio >= 0.4f) return "#FFAA00"; // Yellow - warning
        return "#00FF00"; // Green - safe
    }
    
    private string GetPleasureColor(float pleasure)
    {
        if (pleasure >= 80f) return "#00FF00"; // Green - happy
        if (pleasure >= 60f) return "#88FF00"; // Light green - content
        if (pleasure >= 40f) return "#FFFF00"; // Yellow - neutral
        if (pleasure >= 20f) return "#FF8800"; // Orange - tired
        return "#FF0000"; // Red - exhausted
    }
    
    private string GetCapacityColor(float capacity)
    {
        if (capacity >= 90f) return "#00FF00"; // Green - excellent
        if (capacity >= 70f) return "#88FF00"; // Light green - good
        if (capacity >= 50f) return "#FFFF00"; // Yellow - reduced
        if (capacity >= 30f) return "#FF8800"; // Orange - poor
        return "#FF0000"; // Red - critical
    }
    
    private string GetMoodEmoji(string mood)
    {
        switch (mood)
        {
            case "happy": return "😄";
            case "content": return "🙂";
            case "neutral": return "😐";
            case "tired": return "😰";
            case "exhausted": return "😵";
            default: return "❓";
        }
    }
}
