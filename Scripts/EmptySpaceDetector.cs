using UnityEngine;

public class EmptySpaceDetector : MonoBehaviour
{
    [Header("Detection")]
    [Tooltip("Layer(s) that block parking spots (parked cars, obstacles)")]
    public LayerMask obstacleMask;

    [Header("Results")]
    public Transform CurrentChosenSpot;

    [Header("Visualization")]
    [Tooltip("Show target spot visualization even when not selected")]
    public bool alwaysShowTarget = true;
    
    [Tooltip("Draw line from agent to target spot")]
    public bool showLineToTarget = true;
    
    public Color targetSpotColor = Color.cyan;
    public Color lineColor = Color.magenta;

    private ParkingSpot[] allSpots;

    void Awake()
    {
        allSpots = FindObjectsOfType<ParkingSpot>();
    }

    public void ResetSpot()
    {
        CurrentChosenSpot = null;
    }

    public void ChooseClosestFreeSpot()
    {
        float bestDist = float.MaxValue;
        ParkingSpot bestSpot = null;

        foreach (ParkingSpot spot in allSpots)
        {
            if (!spot.IsPhysicallyFree())
                continue;

            float d = Vector3.Distance(transform.position, spot.transform.position);

            if (d < bestDist)
            {
                bestDist = d;
                bestSpot = spot;
            }
        }

        if (bestSpot != null)
        {
            CurrentChosenSpot = bestSpot.transform;
            Debug.Log($"Chosen spot: {bestSpot.name}");
        }
        else
        {
            Debug.LogWarning("No physically free parking spot found!");
        }
    }

    void OnDrawGizmos()
    {
        if (!alwaysShowTarget || CurrentChosenSpot == null)
            return;

        // Get adjusted target position
        ParkingAgent agent = FindObjectOfType<ParkingAgent>();
        float targetOffset = agent != null ? 0.5f : 0f;
        
        Vector3 adjustedTarget = CurrentChosenSpot.position + CurrentChosenSpot.forward * targetOffset;

        // Draw sphere at target
        Gizmos.color = targetSpotColor;
        Gizmos.DrawSphere(adjustedTarget + Vector3.up * 0.5f, 0.4f);
        Gizmos.DrawWireSphere(adjustedTarget + Vector3.up * 0.5f, 0.6f);

        // Draw line from agent to target
        if (showLineToTarget)
        {
            Gizmos.color = lineColor;
            Gizmos.DrawLine(transform.position + Vector3.up * 0.5f, adjustedTarget + Vector3.up * 0.5f);
        }
        
        // Draw offset direction
        Gizmos.color = Color.white;
        Gizmos.DrawLine(CurrentChosenSpot.position, adjustedTarget);
    }

    void OnDrawGizmosSelected()
    {
        if (alwaysShowTarget || CurrentChosenSpot == null)
            return;

        Gizmos.color = targetSpotColor;
        Gizmos.DrawSphere(CurrentChosenSpot.position + Vector3.up * 0.5f, 0.4f);
    }
}
