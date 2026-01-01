using UnityEngine;

public class ParkingSpot : MonoBehaviour
{
    [Header("Spot Size (meters)")]
    public Vector3 spotHalfExtents = new Vector3(1.25f, 0.5f, 2.075f);

    [Tooltip("Lift overlap box slightly above ground")]
    public float heightOffset = 0.5f;

    [Header("Agent Parking")]
    [Range(0f, 1f)]
    public float requiredOverlapPercent = 0.8f;

    private Transform agent;

    void Awake()
    {
        GameObject aiCar = GameObject.FindWithTag("Player");
        if (aiCar != null)
            agent = aiCar.transform;
    }

    public bool IsPhysicallyFree()
    {
        Vector3 center = transform.position + Vector3.up * heightOffset;

        Collider[] hits = Physics.OverlapBox(
            center,
            spotHalfExtents,
            transform.rotation,
            ~0,
            QueryTriggerInteraction.Ignore
        );

        foreach (Collider hit in hits)
        {
            if (agent != null && hit.transform.IsChildOf(agent))
                continue;

            if (hit.transform == transform)
                continue;

            return false;
        }

        return true;
    }

    float GetAgentOverlapPercent()
    {
        if (agent == null)
            return 0f;

        Vector3 localPos = transform.InverseTransformPoint(agent.position);

        float x = Mathf.Abs(localPos.x) / spotHalfExtents.x;
        float z = Mathf.Abs(localPos.z) / spotHalfExtents.z;

        if (x >= 1f || z >= 1f)
            return 0f;

        return (1f - x) * (1f - z);
    }

    void OnDrawGizmos()
    {
        bool physicallyFree = Application.isPlaying ? IsPhysicallyFree() : true;
        float overlap = Application.isPlaying ? GetAgentOverlapPercent() : 0f;

        if (overlap >= requiredOverlapPercent)
            Gizmos.color = Color.red;
        else if (!physicallyFree)
            Gizmos.color = Color.red;
        else
            Gizmos.color = Color.green;

        Gizmos.matrix = Matrix4x4.TRS(
            transform.position + Vector3.up * heightOffset,
            transform.rotation,
            Vector3.one
        );

        Gizmos.DrawWireCube(Vector3.zero, spotHalfExtents * 2f);
    }
}
