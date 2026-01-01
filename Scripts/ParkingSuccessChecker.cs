using UnityEngine;

public class ParkingSuccessChecker : MonoBehaviour
{
    [Header("Parking Spot Size (meters)")]
    public float spotWidth = 2.5f;
    public float spotLength = 4.15f;

    [Header("Success Conditions")]
    [Range(0f, 1f)]
    public float requiredOverlapPercent = 0.80f;
    public float maxStopSpeed = 0.05f;
    public float maxAngleError = 20f;
    
    [Header("Centering (Optional Strictness)")]
    [Tooltip("If > 0, car must be this centered (0-1) to succeed")]
    [Range(0f, 1f)]
    public float requiredCenteredness = 0.0f;

    [Header("Settling Validation")]
    [Tooltip("Require the car to be parked correctly for this many seconds before success")]
    [Range(0f, 3f)]
    public float requiredSettlingTime = 0.8f;

    [Header("Demo Mode")]
    [Tooltip("Enable to pause for a few seconds when successfully parked (useful for recording)")]
    public bool demoMode = false;
    [Tooltip("How long to pause after successful parking (seconds)")]
    [Range(1f, 5f)]
    public float demoPauseDuration = 2.0f;

    private KinematicCarController controller;
    private ParkingAgent agent;
    private Collider carCollider;
    private float timeInValidPosition = 0f;
    private bool isShowcasing = false;

    void Awake()
    {
        controller = GetComponent<KinematicCarController>();
        agent = GetComponent<ParkingAgent>();
        carCollider = GetComponentInChildren<Collider>();
    }

    public void ResetSettlingTimer()
    {
        timeInValidPosition = 0f;
        isShowcasing = false;
    }

    public bool IsShowcasing()
    {
        return isShowcasing;
    }

    public void StartDemoShowcase()
    {
        if (demoMode && !isShowcasing)
        {
            StartCoroutine(DemoShowcaseCoroutine());
        }
    }

    private System.Collections.IEnumerator DemoShowcaseCoroutine()
    {
        isShowcasing = true;
        Debug.Log($"Demo mode: Showcasing parking for {demoPauseDuration} seconds...");
        yield return new WaitForSeconds(demoPauseDuration);
        isShowcasing = false;
        Debug.Log("Demo mode: Showcase complete, ending episode.");
        
        if (agent != null)
        {
            agent.EndEpisode();
        }
    }

    public bool IsParked()
    {
        if (agent == null || agent.parkingTarget == null)
            return false;

        Transform spot = agent.parkingTarget;

        // Transform car position to parking spot's local space
        Vector3 localCarPos = spot.InverseTransformPoint(transform.position);

        float halfWidth = spotWidth * 0.5f;
        float halfLength = spotLength * 0.5f;

        bool withinBounds =
            Mathf.Abs(localCarPos.x) <= halfWidth &&
            Mathf.Abs(localCarPos.z) <= halfLength;

        float overlapPercent = 0f;
        float centeredness = 0f;
        
        if (withinBounds)
        {
            float xOverlap = 1f - (Mathf.Abs(localCarPos.x) / halfWidth);
            float zOverlap = 1f - (Mathf.Abs(localCarPos.z) / halfLength);
            overlapPercent = (xOverlap + zOverlap) * 0.5f;
            
            centeredness = 1f - (Mathf.Abs(localCarPos.x) / halfWidth);
        }

        // Check orientation (allow forward or backward parking)
        float angleError = Mathf.Abs(Mathf.DeltaAngle(
            transform.eulerAngles.y,
            spot.eulerAngles.y
        ));
        
        float forwardAlignment = angleError;
        float backwardAlignment = Mathf.Abs(180f - angleError);
        angleError = Mathf.Min(forwardAlignment, backwardAlignment);

        // Check speed
        float speed = controller != null ? Mathf.Abs(controller.CurrentSpeed) : 0f;

        // Evaluate success conditions
        bool isAligned = angleError <= maxAngleError;
        bool isStopped = speed <= maxStopSpeed;
        bool isOverlapping = overlapPercent >= requiredOverlapPercent && withinBounds;
        bool isCentered = requiredCenteredness <= 0f || centeredness >= requiredCenteredness;

        bool success = isAligned && isStopped && isOverlapping && isCentered;

        // Require car to stay in valid position for settling time
        if (success)
        {
            timeInValidPosition += Time.fixedDeltaTime;
            
            if (timeInValidPosition >= requiredSettlingTime)
            {
                string direction = forwardAlignment < backwardAlignment ? "forward" : "backward";
                Debug.Log($"Parking success ({direction}) - overlap:{overlapPercent:P0} angle:{angleError:F1}° speed:{speed:F2}m/s centered:{centeredness:P0} (settled for {timeInValidPosition:F1}s)");
                return true;
            }
            else
            {
                Debug.Log($"Settling... {timeInValidPosition:F1}s / {requiredSettlingTime:F1}s");
                return false;
            }
        }
        else
        {
            timeInValidPosition = 0f;
            
            string centeredCheck = requiredCenteredness > 0f ? $" | centered:{centeredness:P0} {(isCentered ? "pass" : "fail")}" : "";
            Debug.Log(
                $"Parking check - overlap:{overlapPercent:P0} {(isOverlapping ? "pass" : "fail")} | " +
                $"angle:{angleError:F1}° {(isAligned ? "pass" : "fail")} | " +
                $"speed:{speed:F2}m/s {(isStopped ? "pass" : "fail")}" +
                centeredCheck
            );
            return false;
        }
    }

    // Debug visualization
    void OnDrawGizmosSelected()
    {
        if (agent == null || agent.parkingTarget == null)
            return;

        Transform spot = agent.parkingTarget;

        // Draw parking spot bounds
        Gizmos.color = Color.green;
        Gizmos.matrix = Matrix4x4.TRS(
            spot.position + Vector3.up * 0.1f,
            spot.rotation,
            Vector3.one
        );
        Gizmos.DrawWireCube(Vector3.zero, new Vector3(spotWidth, 0.2f, spotLength));

        Gizmos.matrix = Matrix4x4.identity;

        // Draw forward direction indicator
        Gizmos.color = Color.yellow;
        Vector3 forwardIndicator = spot.position + spot.forward * (spotLength * 0.5f);
        Gizmos.DrawLine(spot.position, forwardIndicator);
        Gizmos.DrawSphere(forwardIndicator, 0.2f);
    }
}
