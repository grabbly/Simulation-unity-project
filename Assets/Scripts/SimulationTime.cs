using UnityEngine;

// Centralized simulation time controller. Keeps logical simulation time and allows time scaling.
public class SimulationTime : MonoBehaviour
{
    public static SimulationTime Instance { get; private set; }

    [Header("Time Settings")]
    [Tooltip("Current time scale for the simulation. 1 = realtime, 2 = 2x faster, 0.5 = half speed.")]
    [Range(0f, 10f)]
    public float timeScale = 1f;

    // Logical simulation time in seconds (scaled by timeScale).
    public float SimTime { get; private set; }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        Time.timeScale = timeScale;
        SimTime = 0f;
    }

    void Update()
    {
        // Advance logical time using scaled deltaTime
        SimTime += Time.deltaTime;

        // Keep Unity's global timeScale in sync with the desired value
        if (!Mathf.Approximately(Time.timeScale, timeScale))
        {
            Time.timeScale = timeScale;
        }
    }

    public void SetTimeScale(float newScale)
    {
        timeScale = Mathf.Max(0f, newScale);
        Time.timeScale = timeScale;
    }
}
