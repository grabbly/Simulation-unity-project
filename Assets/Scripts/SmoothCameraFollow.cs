using UnityEngine;
using DG.Tweening;

// Smooth camera that follows NPC with damped rotation using DOTween
public class SmoothCameraFollow : MonoBehaviour
{
    [Header("Target")]
    [Tooltip("The NPC transform to follow")]
    public Transform target;
    
    [Header("Position Settings")]
    [Tooltip("Offset from target in local space")]
    public Vector3 offset = new Vector3(0f, 5f, -10f);
    
    [Tooltip("Position follow smoothness (lower = smoother)")]
    public float positionSmoothing = 0.125f;
    
    [Header("Rotation Settings")]
    [Tooltip("Should camera rotate to match target's rotation")]
    public bool followRotation = true;
    
    [Tooltip("Rotation animation duration in seconds (0.3-0.8 recommended)")]
    public float rotationDuration = 0.5f;
    
    [Tooltip("Should camera look at target instead of matching rotation")]
    public bool lookAtTarget = false;
    
    private Quaternion _targetRotation;
    private Tween _rotationTween;
    
    private void Start()
    {
        // Auto-find NPC if not assigned
        if (target == null)
        {
            var npc = FindFirstObjectByType<NPCAgent>();
            if (npc != null)
            {
                target = npc.transform;
                Debug.Log($"SmoothCameraFollow: Auto-assigned target to {npc.name}");
            }
            else
            {
                Debug.LogWarning("SmoothCameraFollow: No target assigned and no NPCAgent found!");
            }
        }
        
        // Initialize target rotation
        if (target != null)
        {
            _targetRotation = followRotation ? target.rotation : transform.rotation;
        }
    }
    
    private void OnDestroy()
    {
        // Kill any active tweens when destroyed
        _rotationTween?.Kill();
    }
    
    private void LateUpdate()
    {
        if (target == null) return;
        
        // Calculate desired position
        Vector3 desiredPosition = target.position + target.TransformDirection(offset);
        
        // Smooth position with frame-independent interpolation
        float positionStep = positionSmoothing * Time.deltaTime * 10f;
        Vector3 smoothedPosition = Vector3.Lerp(transform.position, desiredPosition, positionStep);
        transform.position = smoothedPosition;
        
        // Handle rotation with DOTween for smooth animation
        Quaternion desiredRotation;
        
        if (lookAtTarget)
        {
            // Look at target
            desiredRotation = Quaternion.LookRotation(target.position - transform.position);
        }
        else if (followRotation)
        {
            // Match target's rotation
            desiredRotation = target.rotation;
        }
        else
        {
            return; // No rotation update
        }
        
        // Only start new tween if rotation changed significantly (> 1 degree)
        if (Quaternion.Angle(_targetRotation, desiredRotation) > 1f)
        {
            _targetRotation = desiredRotation;
            
            // Kill previous tween and start new smooth rotation
            _rotationTween?.Kill();
            _rotationTween = transform.DORotateQuaternion(desiredRotation, rotationDuration)
                .SetEase(Ease.OutCubic);
        }
    }
}
