using UnityEngine;

public class KinematicCarController : MonoBehaviour
{
    [Header("Driving")]
    public float maxSteerAngle = 45f;
    public float maxSpeed = 2f;
    public float accel = 3f;
    
    [Header("Steering Behavior")]
    [Tooltip("Allow steering even when stopped (helps with sharp turns)")]
    public bool allowStationarySteering = true;
    
    [Tooltip("Minimum speed for full steering effect")]
    public float minSteeringSpeed = 0.1f;
    
    [Tooltip("Steering multiplier at low speeds (helps tight maneuvers)")]
    public float lowSpeedSteeringBoost = 1.5f;
    
    [Header("Friction/Damping")]
    [Tooltip("How quickly the car slows down when no throttle (higher = more friction)")]
    public float deceleration = 5f;
    
    [Tooltip("Minimum speed threshold - car stops completely below this")]
    public float minSpeedThreshold = 0.05f;

    [Header("Collision")]
    public LayerMask obstacleMask;
    public float skinWidth = 0.02f;

    private float currentSpeed;
    public float CurrentSpeed => Mathf.Abs(currentSpeed);

    private float inputThrottle;
    private float inputSteer;

    private Rigidbody rb;
    private BoxCollider boxCol;
    private CollisionTracker collisionTracker;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        boxCol = GetComponent<BoxCollider>();
        collisionTracker = GetComponent<CollisionTracker>();

        rb.isKinematic = true;
        rb.useGravity = false;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
    }

    void FixedUpdate()
    {
        // Apply acceleration or friction
        if (Mathf.Abs(inputThrottle) > 0.01f)
        {
            currentSpeed += inputThrottle * accel * Time.fixedDeltaTime;
        }
        else
        {
            if (Mathf.Abs(currentSpeed) > minSpeedThreshold)
            {
                float decelerationAmount = deceleration * Time.fixedDeltaTime;
                currentSpeed = Mathf.MoveTowards(currentSpeed, 0f, decelerationAmount);
            }
            else
            {
                currentSpeed = 0f;
            }
        }
        
        currentSpeed = Mathf.Clamp(currentSpeed, -maxSpeed, maxSpeed);

        // Calculate steering based on speed
        float steerAngle = inputSteer * maxSteerAngle;
        float steeringFactor;
        float absSpeed = Mathf.Abs(currentSpeed);
        
        if (absSpeed < 0.001f && !allowStationarySteering)
        {
            steeringFactor = 0f;
        }
        else if (absSpeed < minSteeringSpeed)
        {
            float speedRatio = absSpeed / minSteeringSpeed;
            steeringFactor = Mathf.Lerp(lowSpeedSteeringBoost, 1f, speedRatio) * (absSpeed + 0.3f);
        }
        else
        {
            steeringFactor = absSpeed;
        }
        
        float rotationAmount = steerAngle * steeringFactor * Time.fixedDeltaTime;
        
        rb.MoveRotation(
            rb.rotation *
            Quaternion.Euler(0f, rotationAmount, 0f)
        );

        // Move car forward with collision detection
        Vector3 move = transform.forward * currentSpeed * Time.fixedDeltaTime;
        float distance = move.magnitude;

        if (distance < 0.0001f)
            return;

        Vector3 origin = rb.position + boxCol.center;

        bool blocked = Physics.BoxCast(
            origin,
            boxCol.size * 0.45f,
            move.normalized,
            out RaycastHit hit,
            rb.rotation,
            distance + skinWidth,
            obstacleMask,
            QueryTriggerInteraction.Ignore
        );

        if (!blocked)
        {
            rb.MovePosition(rb.position + move);
        }
        else
        {
            currentSpeed = 0f;

            if (collisionTracker != null && !collisionTracker.HasCollided)
            {
                collisionTracker.TriggerCollision(hit.collider.gameObject);
            }
        }
    }

    public void SetInputs(float throttle, float steer)
    {
        inputThrottle = Mathf.Clamp(throttle, -1f, 1f);
        inputSteer = Mathf.Clamp(steer, -1f, 1f);
    }
    
    public float GetCurrentSteeringInput()
    {
        return inputSteer;
    }

    public void ResetSpeed()
    {
        currentSpeed = 0f;
        inputThrottle = 0f;
        inputSteer = 0f;
    }
}
