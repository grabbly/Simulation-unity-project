using UnityEngine;

// Simple test controller to trigger AI decision loop for NPCs
public class SimulationManager : MonoBehaviour
{
    [Header("References")]
    public NPCAgent npcAgent;
    public AIDecisionController aiController;
    
    [Header("Test Settings")]
    public string initialPrompt = "Осмотрись и действуй по обстановке.";
    public float decisionInterval = 5f;
    public bool autoLoop = true;
    
    private float _timer = 0f;
    private bool _waiting = false;

    void Start()
    {
        if (npcAgent == null) npcAgent = FindFirstObjectByType<NPCAgent>();
        if (aiController == null) aiController = FindFirstObjectByType<AIDecisionController>();
        
        if (npcAgent == null || aiController == null)
        {
            Debug.LogError("SimulationManager: missing NPCAgent or AIDecisionController");
            SimulationLogger.Instance?.LogError("SimulationManager: missing NPCAgent or AIDecisionController");
            enabled = false;
            return;
        }
        
        SimulationLogger.Instance?.Log($"SimulationManager started. NPC: {npcAgent.GetComponent<NPCIdentity>()?.npcId}, AutoLoop: {autoLoop}, Interval: {decisionInterval}s");
        
        // Trigger first decision
        RequestAIDecision();
    }

    void Update()
    {
        if (!autoLoop || _waiting) return;
        
        _timer += Time.deltaTime;
        if (_timer >= decisionInterval)
        {
            RequestAIDecision();
        }
    }

    public void RequestAIDecision()
    {
        _waiting = true;
        aiController.RequestDecision(npcAgent, initialPrompt, (response) => {
            _waiting = false;
            _timer = 0f; // Reset timer AFTER receiving response
            Debug.Log($"SimulationManager: AI decision completed. Response: {response}");
        });
    }
}
