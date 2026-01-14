using System;
using System.IO;
using UnityEngine;

public class SimulationLogger : MonoBehaviour
{
    public static SimulationLogger Instance { get; private set; }

    [Header("Settings")]
    public bool enableFileLogging = true;
    public bool logToConsole = true;
    public string logFileName = "simulation.log";

    private StreamWriter _writer;
    private string _logPath;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        if (enableFileLogging)
        {
            _logPath = Path.Combine(Application.persistentDataPath, logFileName);
            try
            {
                _writer = new StreamWriter(_logPath, append: true);
                _writer.AutoFlush = true;
                Log("=== Simulation Started ===");
                Log($"Time: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            }
            catch (Exception ex)
            {
                Debug.LogAssertion($"SimulationLogger: Failed to open log file: {ex.Message}");
                enableFileLogging = false;
            }
        }
    }

    void OnDestroy()
    {
        if (_writer != null)
        {
            Log("=== Simulation Ended ===");
            _writer.Close();
            _writer = null;
        }
    }

    public void Log(string message)
    {
        string timestamp = $"[{Time.time:F2}s]";
        string fullMessage = $"{timestamp} {message}";

        if (logToConsole)
        {
            Debug.Log(fullMessage);
        }

        if (enableFileLogging && _writer != null)
        {
            try
            {
                _writer.WriteLine($"[{DateTime.Now:HH:mm:ss.fff}] {message}");
            }
            catch (Exception ex)
            {
                Debug.LogAssertion($"SimulationLogger: Write error: {ex.Message}");
            }
        }
    }

    public void LogWarning(string message)
    {
        string fullMessage = $"WARNING: {message}";
        Log(fullMessage);
        if (logToConsole) Debug.LogWarning(message);
    }

    public void LogError(string message)
    {
        string fullMessage = $"ERROR: {message}";
        Log(fullMessage);
        if (logToConsole) Debug.LogAssertion(message);
    }

    public string GetLogPath()
    {
        return _logPath;
    }
}
