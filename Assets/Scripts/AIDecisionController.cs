using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

[System.Serializable]
public class AIIntent
{
    public string npc_id;
    public string action;
    public string target_id;
    public string reasoning;
}

[System.Serializable]
public class AIResponseWrapper
{
    public AIIntent output;
}

[System.Serializable]
public class N8NPayload
{
    public string session_id;
    public string system_prompt;
    public string user_prompt;
}

// Sends perception + prompts to external LLM orchestrator (n8n) and returns decision intent.
public class AIDecisionController : MonoBehaviour
{
    [Header("n8n Endpoint")]
    [Tooltip("Full URL of the n8n webhook handling decision logic.")]
    public string decisionUrl = "https://n8n.acebox.eu/webhook/simulation-npc";

    [Header("Timing Configuration")]
    [Tooltip("Reference to TimingConfig ScriptableObject. If null, will load from Resources.")]
    public TimingConfig timingConfig;

    [Header("Networking")]
    public bool verboseLogs = true;

    [Header("Auto Execute")]
    [Tooltip("Automatically execute the intent returned by AI.")]
    public bool autoExecute = true;

    [Header("Error Handling")]
    [Tooltip("Maximum retry attempts on format errors.")]
    public int maxRetries = 2;

    private WorldController _world;
    private string _sessionId;
    private int _retryCount = 0;

    void Awake()
    {
        _world = FindFirstObjectByType<WorldController>();
        
        // Load TimingConfig if not assigned
        if (timingConfig == null)
        {
            timingConfig = TimingConfig.Instance;
        }
        
        // Generate random 10-digit session ID
        _sessionId = GenerateSessionId();
        Debug.Log($"AIDecisionController: New session started - {_sessionId}");
        SimulationLogger.Instance?.Log($"SESSION STARTED: {_sessionId}");
    }
    
    private string GenerateSessionId()
    {
        // Generate random 10-digit number (1000000000 to 9999999999)
        long min = 1000000000L;
        long max = 9999999999L;
        System.Random random = new System.Random();
        long sessionNumber = min + (long)(random.NextDouble() * (max - min));
        return sessionNumber.ToString();
    }

    public void RequestDecision(NPCAgent agent, string userPrompt, Action<string> onComplete = null)
    {
        if (agent == null)
        {
            Debug.LogError("AIDecisionController: agent is null");
            onComplete?.Invoke("{\"error\":\"agent_null\"}");
            return;
        }
        string npcId = agent.GetComponent<NPCIdentity>()?.npcId ?? "npc_1";
        string perception = agent.GetPerceptionJson();
        string summary = agent.GetPerceptionSummary();
        _retryCount = 0; // Reset retry counter
        string payload = BuildPayload(agent, perception, userPrompt, false);
        
        // Detailed logging
        Debug.Log($"AIDecisionController: Full Perception JSON:\n{perception}");
        SimulationLogger.Instance?.Log($"PERCEPTION SUMMARY: {summary}");
        SimulationLogger.Instance?.Log($"FULL PERCEPTION: {perception}");
        if (verboseLogs) Debug.Log($"Perception Summary: {summary}");

        StartCoroutine(Post(decisionUrl, payload, npcId, agent, perception, userPrompt, onComplete));
    }

    private IEnumerator Post(string url, string jsonPayload, string npcId, NPCAgent agent, string perceptionJson, string userPrompt, Action<string> onComplete)
    {
        if (verboseLogs) 
        {
            Debug.Log($"AIDecisionController POST {url}\n{jsonPayload}");
            SimulationLogger.Instance?.Log($"AI REQUEST: {jsonPayload}");
        }
        byte[] body = System.Text.Encoding.UTF8.GetBytes(jsonPayload);
        var req = new UnityWebRequest(url, "POST");
        req.uploadHandler = new UploadHandlerRaw(body);
        req.downloadHandler = new DownloadHandlerBuffer();
        req.SetRequestHeader("Content-Type", "application/json");
        req.timeout = timingConfig != null ? timingConfig.httpRequestTimeout : 20;

        yield return req.SendWebRequest();

        if (req.result == UnityWebRequest.Result.Success)
        {
            string txt = req.downloadHandler.text;
            if (verboseLogs) 
            {
                Debug.Log($"AIDecisionController response: {txt}");
                SimulationLogger.Instance?.Log($"AI RESPONSE: {txt}");
            }
            
            // Check for n8n format error
            if (txt.Contains("errorMessage") && txt.Contains("Model output doesn't fit required format"))
            {
                SimulationLogger.Instance?.LogError($"AI FORMAT ERROR detected. Retry {_retryCount + 1}/{maxRetries}");
                
                if (_retryCount < maxRetries)
                {
                    _retryCount++;
                    yield return new WaitForSeconds(1f);
                    string retryPayload = BuildPayload(agent, perceptionJson, userPrompt, true);
                    StartCoroutine(Post(url, retryPayload, npcId, agent, perceptionJson, userPrompt, onComplete));
                    yield break;
                }
                else
                {
                    SimulationLogger.Instance?.LogError("Max retries reached. Using fallback action.");
                    AIIntent fallback = CreateFallbackAction(agent);
                    if (fallback != null && autoExecute && _world != null)
                    {
                        string result = _world.ProcessAction(fallback.npc_id, fallback.action, fallback.target_id ?? string.Empty);
                        SimulationLogger.Instance?.Log($"FALLBACK ACTION RESULT: {result}");
                    }
                    onComplete?.Invoke(txt);
                    yield break;
                }
            }
            
            // Parse response and optionally auto-execute
            AIIntent intent = ParseResponse(txt, npcId);
            if (intent != null && autoExecute && _world != null)
            {
                _retryCount = 0; // Reset on success
                string reasoning = intent.reasoning ?? "(no reasoning provided)";
                SimulationLogger.Instance?.Log($"AI REASONING: {reasoning}");
                
                // STEP 1: Show reasoning subtitle FIRST
                if (SubtitleManager.Instance != null)
                {
                    float duration = timingConfig != null ? timingConfig.subtitleDisplayDuration : 5f;
                    SubtitleManager.Instance.ShowSubtitle($"💭 {reasoning}", duration);
                }
                
                // STEP 2: Wait before executing action
                float delayBeforeAction = timingConfig != null ? timingConfig.delayBeforeActionExecution : 1f;
                yield return new WaitForSeconds(delayBeforeAction);
                
                // STEP 3: Execute action
                SimulationLogger.Instance?.Log($"EXECUTING: npc={intent.npc_id}, action={intent.action}, target={intent.target_id}");
                string result = _world.ProcessAction(intent.npc_id, intent.action, intent.target_id ?? string.Empty);
                if (verboseLogs) Debug.Log($"AIDecisionController executed: {result}");
                SimulationLogger.Instance?.Log($"ACTION RESULT: {result}");
                
                // STEP 4: Wait before next decision can be requested
                float delayBeforeNext = timingConfig != null ? timingConfig.delayBeforeNextDecision : 2f;
                yield return new WaitForSeconds(delayBeforeNext);
            }
            else if (intent == null)
            {
                // Parsing failed - use fallback
                SimulationLogger.Instance?.LogError("Parsing failed. Using fallback action.");
                AIIntent fallback = CreateFallbackAction(agent);
                if (fallback != null && autoExecute && _world != null)
                {
                    string result = _world.ProcessAction(fallback.npc_id, fallback.action, fallback.target_id ?? string.Empty);
                    SimulationLogger.Instance?.Log($"FALLBACK ACTION RESULT: {result}");
                }
            }
            
            onComplete?.Invoke(txt);
        }
        else
        {
            string responseText = req.downloadHandler != null ? req.downloadHandler.text : string.Empty;
            string err = $"{{\"error\":\"{req.result}\",\"message\":\"{req.error}\",\"body\":\"{responseText?.Replace("\\", "\\\\")?.Replace("\"", "\\\"")?.Replace("\n", "\\n")?.Replace("\r", "") ?? string.Empty}\"}}";
            Debug.LogError($"AIDecisionController failed: {req.result} {req.error}\nBody: {responseText}");
            SimulationLogger.Instance?.LogError($"AI REQUEST FAILED: {req.error} BODY: {responseText}");
            onComplete?.Invoke(err);
        }
    }

    private AIIntent ParseResponse(string json, string fallbackNpcId)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            SimulationLogger.Instance?.LogError("ParseResponse: Empty response");
            return null;
        }

        SimulationLogger.Instance?.Log($"PARSING: {json}");

        // Try to extract JSON from text that may contain markdown or extra content
        json = ExtractJsonFromText(json);
        
        // Normalize JSON: Unity's JsonUtility can be sensitive to formatting
        // Remove excessive whitespace while preserving string content
        json = NormalizeJson(json);
        
        SimulationLogger.Instance?.Log($"NORMALIZED: {json}");

        try
        {
            json = json.Trim();

            // Format 1: [{"output":{...}}]
            if (json.StartsWith("["))
            {
                int start = json.IndexOf('{');
                int end = json.LastIndexOf('}');
                if (start >= 0 && end > start)
                {
                    string objJson = json.Substring(start, end - start + 1);
                    var wrapper = JsonUtility.FromJson<AIResponseWrapper>(objJson);
                    if (wrapper?.output != null)
                    {
                        CleanIntent(wrapper.output, fallbackNpcId);
                        SimulationLogger.Instance?.Log($"PARSED (format 1): action={wrapper.output.action}, target={wrapper.output.target_id}, reasoning={wrapper.output.reasoning ?? "none"}");
                        return wrapper.output;
                    }
                }
            }

            // Format 2: {"answer":{...}} or {"output":{...}}
            if (json.Contains("\"answer\"") || json.Contains("\"output\""))
            {
                var wrapper = JsonUtility.FromJson<AIResponseWrapper>(json);
                if (wrapper?.output != null)
                {
                    CleanIntent(wrapper.output, fallbackNpcId);
                    SimulationLogger.Instance?.Log($"PARSED (format 2): action={wrapper.output.action}, target={wrapper.output.target_id}, reasoning={wrapper.output.reasoning ?? "none"}");
                    return wrapper.output;
                }
                
                // Try answer field
                var answerJson = ExtractField(json, "answer");
                if (!string.IsNullOrEmpty(answerJson))
                {
                    var intent = JsonUtility.FromJson<AIIntent>(answerJson);
                    if (intent != null)
                    {
                        CleanIntent(intent, fallbackNpcId);
                        SimulationLogger.Instance?.Log($"PARSED (answer field): action={intent.action}, target={intent.target_id}, reasoning={intent.reasoning ?? "none"}");
                        return intent;
                    }
                }
            }

            // Format 3: Direct {npc_id, action, target_id}
            var directIntent = JsonUtility.FromJson<AIIntent>(json);
            if (directIntent?.action != null)
            {
                CleanIntent(directIntent, fallbackNpcId);
                SimulationLogger.Instance?.Log($"PARSED (direct): action={directIntent.action}, target={directIntent.target_id}, reasoning={directIntent.reasoning ?? "none"}");
                return directIntent;
            }
        }
        catch (Exception ex)
        {
            SimulationLogger.Instance?.LogError($"ParseResponse exception: {ex.Message}");
        }

        SimulationLogger.Instance?.LogError("ParseResponse: Could not parse any known format");
        return null;
    }

    private void CleanIntent(AIIntent intent, string fallbackNpcId)
    {
        if (intent.npc_id == "self" || string.IsNullOrEmpty(intent.npc_id))
        {
            intent.npc_id = fallbackNpcId;
        }
        if (intent.target_id == "empty" || intent.target_id == "null")
        {
            intent.target_id = string.Empty;
        }
        
        // Trim whitespace only - DO NOT normalize case/spaces!
        // Objects in scene have original IDs like "Work Zone"
        if (!string.IsNullOrEmpty(intent.target_id))
        {
            intent.target_id = intent.target_id.Trim();
        }
    }

    private string ExtractField(string json, string fieldName)
    {
        var pattern = "\"" + fieldName + "\"";
        var idx = json.IndexOf(pattern);
        if (idx < 0) return null;
        
        var colonIdx = json.IndexOf(':', idx);
        if (colonIdx < 0) return null;
        
        var startIdx = json.IndexOf('{', colonIdx);
        if (startIdx < 0) return null;
        
        int braceCount = 1;
        int endIdx = startIdx + 1;
        while (endIdx < json.Length && braceCount > 0)
        {
            if (json[endIdx] == '{') braceCount++;
            else if (json[endIdx] == '}') braceCount--;
            endIdx++;
        }
        
        if (braceCount == 0)
        {
            return json.Substring(startIdx, endIdx - startIdx);
        }
        return null;
    }

    private string BuildPayload(NPCAgent agent, string perceptionJson, string userPrompt, bool isRetry)
    {
        NPCIdentity identity = agent != null ? agent.GetComponent<NPCIdentity>() : null;
        string systemPrompt = identity != null ? identity.GetFullPrompt() : "You are an NPC.";

        string safeUserPrompt = string.IsNullOrWhiteSpace(userPrompt) ? "Act according to the situation." : userPrompt;
        string safePerception = string.IsNullOrWhiteSpace(perceptionJson) ? "{}" : perceptionJson;

        string summary = agent != null ? agent.GetPerceptionSummary() : string.Empty;

        // Add explicit JSON instruction on retry
        if (isRetry)
        {
            safeUserPrompt = "IMPORTANT: Respond with ONLY valid JSON. No markdown, no explanation.\n\n" + safeUserPrompt;
        }

        var payload = new N8NPayload
        {
            session_id = _sessionId,
            system_prompt = systemPrompt,
            user_prompt = $"{safeUserPrompt}\n\nPerceptionSummary: {summary}\n\nPerception: {safePerception}"
        };

        // JsonUtility will correctly escape quotes/newlines/backslashes.
        return JsonUtility.ToJson(payload);
    }

    private string ExtractJsonFromText(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return text;
        
        text = text.Trim();
        
        // Remove markdown code blocks (```json or ```)
        if (text.Contains("```"))
        {
            // Find first ``` and last ```
            int firstMarker = text.IndexOf("```");
            int lastMarker = text.LastIndexOf("```");
            
            if (firstMarker >= 0 && lastMarker > firstMarker)
            {
                // Extract content between markers
                int start = text.IndexOf('\n', firstMarker) + 1;
                if (start > 0 && start < lastMarker)
                {
                    text = text.Substring(start, lastMarker - start).Trim();
                }
            }
        }
        
        // Try to find JSON object boundaries
        int firstBrace = text.IndexOf('{');
        int firstBracket = text.IndexOf('[');
        
        if (firstBrace >= 0 || firstBracket >= 0)
        {
            int startIdx = -1;
            char startChar = ' ';
            
            if (firstBrace >= 0 && (firstBracket < 0 || firstBrace < firstBracket))
            {
                startIdx = firstBrace;
                startChar = '{';
            }
            else if (firstBracket >= 0)
            {
                startIdx = firstBracket;
                startChar = '[';
            }
            
            if (startIdx >= 0)
            {
                int depth = 0;
                int endIdx = -1;
                char endChar = startChar == '{' ? '}' : ']';
                
                for (int i = startIdx; i < text.Length; i++)
                {
                    if (text[i] == startChar) depth++;
                    else if (text[i] == endChar)
                    {
                        depth--;
                        if (depth == 0)
                        {
                            endIdx = i;
                            break;
                        }
                    }
                }
                
                if (endIdx > startIdx)
                {
                    return text.Substring(startIdx, endIdx - startIdx + 1);
                }
            }
        }
        
        return text;
    }

    private string NormalizeJson(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return json;
        
        // Simple normalization: remove extra spaces/newlines outside of strings
        // This helps Unity's JsonUtility which can be sensitive to formatting
        var result = new System.Text.StringBuilder(json.Length);
        bool inString = false;
        bool escaped = false;
        
        for (int i = 0; i < json.Length; i++)
        {
            char c = json[i];
            
            // Track if we're inside a string
            if (c == '"' && !escaped)
            {
                inString = !inString;
                result.Append(c);
            }
            else if (inString)
            {
                // Inside string - keep everything including whitespace
                result.Append(c);
                escaped = (c == '\\' && !escaped);
            }
            else
            {
                // Outside string - normalize whitespace
                if (c == '\n' || c == '\r' || c == '\t')
                {
                    // Skip newlines, carriage returns, tabs
                    continue;
                }
                else if (c == ' ')
                {
                    // Keep single space, skip multiple
                    if (i > 0 && result.Length > 0)
                    {
                        char prev = result[result.Length - 1];
                        // Don't add space after { [ : , or before } ] ,
                        if (prev != '{' && prev != '[' && prev != ':' && prev != ',')
                        {
                            char next = i + 1 < json.Length ? json[i + 1] : ' ';
                            if (next != '}' && next != ']' && next != ',' && next != ':')
                            {
                                result.Append(c);
                            }
                        }
                    }
                }
                else
                {
                    result.Append(c);
                    escaped = false;
                }
            }
        }
        
        return result.ToString();
    }

    private AIIntent CreateFallbackAction(NPCAgent agent)
    {
        if (agent == null) return null;
        
        var state = agent.GetComponent<NPCState>();
        var identity = agent.GetComponent<NPCIdentity>();
        if (state == null || identity == null) return null;
        
        // Choose safe action based on state
        string action = "wait";
        string targetId = "";
        string reasoning = "AI response failed - using safe fallback action";
        
        // If stuck rotating, force turn_around to reset view
        string perceptionJson = agent.GetPerceptionJson();
        int consecutiveRotations = 0;
        var match = System.Text.RegularExpressions.Regex.Match(perceptionJson, @"""consecutive_rotations"":(\d+)");
        if (match.Success)
        {
            consecutiveRotations = int.Parse(match.Groups[1].Value);
        }
        
        if (consecutiveRotations >= 3)
        {
            action = "turn_around";
            reasoning = "Stuck rotating - forcing turn_around to reset (fallback)";
            SimulationLogger.Instance?.LogWarning($"[{identity.npcId}] FALLBACK: Using turn_around due to high consecutive_rotations={consecutiveRotations}");
        }
        // If pleasure is very low, try to find coffee/rest
        else if (state.pleasure < 30)
        {
            var objects = FindObjectsByType<SimulationObject>(FindObjectsSortMode.None);
            SimulationObject bestObject = null;
            float maxPleasure = 0f;
            
            foreach (var obj in objects)
            {
                if (obj.pleasureEffect > maxPleasure)
                {
                    maxPleasure = obj.pleasureEffect;
                    bestObject = obj;
                }
            }
            
            if (bestObject != null)
            {
                action = "move_to";
                targetId = bestObject.id;
                reasoning = "Low pleasure - moving to recovery object (fallback)";
            }
        }
        // If punishment is high, try to find work
        else if (state.punishment >= 5)
        {
            var objects = FindObjectsByType<SimulationObject>(FindObjectsSortMode.None);
            SimulationObject bestObject = null;
            float maxWork = 0f;
            
            foreach (var obj in objects)
            {
                if (obj.workProgressEffect > maxWork)
                {
                    maxWork = obj.workProgressEffect;
                    bestObject = obj;
                }
            }
            
            if (bestObject != null)
            {
                action = "move_to";
                targetId = bestObject.id;
                reasoning = "High punishment - moving to work object (fallback)";
            }
        }
        
        return new AIIntent
        {
            npc_id = identity.npcId,
            action = action,
            target_id = targetId,
            reasoning = reasoning
        };
    }
}
