using UnityEngine;

// Test script to send a sample request with session_id
public class TestSessionRequest : MonoBehaviour
{
    [Header("Test Settings")]
    public string testUrl = "https://n8n.acebox.eu/webhook/simulation-npc";
    public bool sendOnStart = false;
    
    [Header("Test Data")]
    [TextArea(3, 10)]
    public string testSessionId = "1234567890";
    
    [TextArea(3, 10)]
    public string testSystemPrompt = "You are a test NPC in a simulated office environment.";
    
    [TextArea(3, 10)]
    public string testUserPrompt = "Test request with session_id parameter. Respond with action: wait";
    
    void Start()
    {
        if (sendOnStart)
        {
            SendTestRequest();
        }
    }
    
    [ContextMenu("Send Test Request")]
    public void SendTestRequest()
    {
        var payload = new N8NPayload
        {
            session_id = testSessionId,
            system_prompt = testSystemPrompt,
            user_prompt = testUserPrompt
        };
        
        string json = JsonUtility.ToJson(payload, true);
        
        Debug.Log("=== TEST REQUEST ===");
        Debug.Log($"URL: {testUrl}");
        Debug.Log($"Payload:\n{json}");
        Debug.Log("===================");
        
        SimulationLogger.Instance?.Log($"TEST REQUEST SENT:\n{json}");
        
        // Actually send the request
        StartCoroutine(SendRequest(json));
    }
    
    private System.Collections.IEnumerator SendRequest(string jsonPayload)
    {
        byte[] body = System.Text.Encoding.UTF8.GetBytes(jsonPayload);
        
        using (UnityEngine.Networking.UnityWebRequest req = new UnityEngine.Networking.UnityWebRequest(testUrl, "POST"))
        {
            req.uploadHandler = new UnityEngine.Networking.UploadHandlerRaw(body);
            req.downloadHandler = new UnityEngine.Networking.DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json");
            req.timeout = 20;
            
            Debug.Log($"Sending test request to {testUrl}...");
            
            yield return req.SendWebRequest();
            
            if (req.result == UnityEngine.Networking.UnityWebRequest.Result.Success)
            {
                string response = req.downloadHandler.text;
                Debug.Log($"=== TEST RESPONSE ===\n{response}\n====================");
                SimulationLogger.Instance?.Log($"TEST RESPONSE:\n{response}");
            }
            else
            {
                Debug.LogError($"Test request failed: {req.result} {req.error}");
                SimulationLogger.Instance?.LogError($"TEST REQUEST FAILED: {req.error}");
            }
        }
    }
}
