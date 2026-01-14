using UnityEngine;
using UnityEngine.AI;

// Target-based NPC control - NPC follows target object automatically
public class PlayerController : MonoBehaviour
{
    public Transform target; // Target to move to
    [Tooltip("Enable this for target-based AI control")]
    public bool enableManualControl = true; // MUST be true for target-based movement
    public bool debugMode = true; // Enable diagnostic logging
    
    private NavMeshAgent agent;
    private Vector3 _lastTargetPosition;

    void Start()
    {
        Debug.Log($"[DIAGNOSTIC] PlayerController.Start() called on {gameObject.name}");
        
        agent = GetComponent<NavMeshAgent>();
        
        if (agent == null)
        {
            Debug.LogError($"PlayerController: NavMeshAgent not found on {gameObject.name}!");
            enabled = false;
            return;
        }
        
        Debug.Log($"[DIAGNOSTIC] NavMeshAgent found: enabled={agent.enabled}, hasPath={agent.hasPath}");
        
        if (target == null)
        {
            Debug.LogWarning($"PlayerController: Target not assigned on {gameObject.name}! Please assign in Inspector.");
        }
        else
        {
            Debug.Log($"PlayerController: Initialized. Target={target.name}, EnableManualControl={enableManualControl}, TargetPos={target.position}");
            _lastTargetPosition = target.position;
        }
    }

    void Update()
    {
        if (!enableManualControl)
        {
            if (debugMode) Debug.Log("[DIAGNOSTIC] enableManualControl is FALSE");
            return;
        }
        
        if (target == null)
        {
            if (debugMode) Debug.Log("[DIAGNOSTIC] target is NULL");
            return;
        }
        
        if (agent == null)
        {
            if (debugMode) Debug.Log("[DIAGNOSTIC] agent is NULL");
            return;
        }
        
        // Always update destination to target (every frame for now)
        agent.SetDestination(target.position);
        
        // Check if target moved significantly
        if (Vector3.Distance(_lastTargetPosition, target.position) > 0.1f)
        {
            _lastTargetPosition = target.position;
            Debug.Log($"PlayerController: Target moved! New position: {target.position}, distance: {Vector3.Distance(transform.position, target.position):F2}m");
        }
        
        if (debugMode && Time.frameCount % 60 == 0) // Log every 60 frames
        {
            Debug.Log($"[DIAGNOSTIC] Following target: hasPath={agent.hasPath}, remaining={agent.remainingDistance:F2}, target={target.position}");
        }
    }
}