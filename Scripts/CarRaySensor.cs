using UnityEngine;

public class CarRaySensor : MonoBehaviour
{
    [Header("Ray Settings")]
    public int rayCount = 16;
    public float rayLength = 6f;
    public LayerMask obstacleMask;

    [Header("Danger Zones")]
    public float dangerDistance = 0.5f;
    public float warningDistance = 1.5f;

    [Header("Debug")]
    public bool drawRays = true;

    private float[] rayDistances;
    private float[] rayAngles;

    void Awake()
    {
        rayDistances = new float[rayCount];
        rayAngles = new float[rayCount];
        
        // Pre-calculate ray angles
        float angleStep = 360f / rayCount;
        for (int i = 0; i < rayCount; i++)
        {
            rayAngles[i] = -180f + i * angleStep;
        }
    }

    void Update()
    {
        Sense();
    }

    void Sense()
    {
        Vector3 origin = transform.position + Vector3.up * 0.2f;
        float angleStep = 360f / rayCount;

        for (int i = 0; i < rayCount; i++)
        {
            float angle = -180f + i * angleStep;
            Vector3 direction = Quaternion.Euler(0f, angle, 0f) * transform.forward;

            if (Physics.Raycast(origin, direction, out RaycastHit hit, rayLength, obstacleMask))
            {
                rayDistances[i] = hit.distance / rayLength;

                if (drawRays)
                {
                    Color rayColor;
                    if (hit.distance < dangerDistance)
                        rayColor = Color.red;
                    else if (hit.distance < warningDistance)
                        rayColor = Color.yellow;
                    else
                        rayColor = Color.cyan;

                    Debug.DrawRay(origin, direction * hit.distance, rayColor, 0.1f);
                }
            }
            else
            {
                rayDistances[i] = 1f;

                if (drawRays)
                    Debug.DrawRay(origin, direction * rayLength, Color.green, 0.1f);
            }
        }
    }

    public float[] GetObservations()
    {
        return rayDistances;
    }
    
    public float[] GetRayAngles()
    {
        return rayAngles;
    }
    
    // Gets the closest obstacle in a direction cone
    public float GetClosestInDirection(float centerAngle, float coneWidth = 45f)
    {
        float minDist = 1f;
        float halfCone = coneWidth * 0.5f;
        
        for (int i = 0; i < rayCount; i++)
        {
            float angleDiff = Mathf.DeltaAngle(centerAngle, rayAngles[i]);
            if (Mathf.Abs(angleDiff) <= halfCone)
            {
                minDist = Mathf.Min(minDist, rayDistances[i]);
            }
        }
        
        return minDist;
    }
}
