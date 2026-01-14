using UnityEngine;

/// <summary>
/// Centralized configuration for all timing, delays, and intervals in the simulation.
/// Edit these values to control the pacing of AI decisions, actions, and UI feedback.
/// </summary>
[CreateAssetMenu(fileName = "TimingConfig", menuName = "Simulation/Timing Config")]
public class TimingConfig : ScriptableObject
{
    [Header("AI Decision Timing")]
    [Tooltip("Time to wait AFTER showing reasoning subtitle before executing action (seconds)")]
    public float delayBeforeActionExecution = 1.0f;
    
    [Tooltip("Time to wait AFTER action execution before making next AI decision request (seconds)")]
    public float delayBeforeNextDecision = 2.0f;
    
    [Tooltip("Interval between automatic AI decision requests when enabled (seconds)")]
    public float aiDecisionInterval = 5.0f;
    
    [Header("Subtitle Timing")]
    [Tooltip("How long reasoning subtitles stay on screen (seconds)")]
    public float subtitleDisplayDuration = 5.0f;
    
    [Tooltip("Fade out duration for subtitles (seconds)")]
    public float subtitleFadeOutDuration = 0.5f;
    
    [Header("Rotation Animation")]
    [Tooltip("Duration of smooth rotation animation (seconds)")]
    public float rotationDuration = 0.3f;
    
    [Header("Camera Follow")]
    [Tooltip("Camera smooth follow duration (seconds)")]
    public float cameraFollowDuration = 0.5f;
    
    [Header("Punishment System")]
    [Tooltip("Interval between punishment checks when NPC is idle (seconds)")]
    public float punishmentCheckInterval = 5.0f;
    
    [Header("Stats Display")]
    [Tooltip("Update interval for NPC stats display (seconds)")]
    public float statsDisplayUpdateInterval = 0.5f;
    
    [Header("Network Timeouts")]
    [Tooltip("HTTP request timeout for AI decisions (seconds)")]
    public int httpRequestTimeout = 20;
    
    [Header("UI Updates")]
    [Tooltip("Minimum time between consecutive UI updates (seconds)")]
    public float uiUpdateThrottle = 0.1f;
    
    // Singleton instance for easy access
    private static TimingConfig _instance;
    public static TimingConfig Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = Resources.Load<TimingConfig>("TimingConfig");
                if (_instance == null)
                {
                    Debug.LogWarning("TimingConfig not found in Resources folder! Using default values.");
                    _instance = CreateInstance<TimingConfig>();
                }
            }
            return _instance;
        }
    }
}
