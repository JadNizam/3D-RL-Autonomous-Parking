using UnityEngine;

// Handles visual rotation and steering of car wheels
public class WheelVisualController : MonoBehaviour
{
    [Header("Wheel References")]
    public Transform frontLeftWheel;
    public Transform frontRightWheel;
    public Transform rearLeftWheel;
    public Transform rearRightWheel;

    [Header("Settings")]
    [Tooltip("Wheel radius in meters (used to calculate rotation from speed)")]
    public float wheelRadius = 0.45f;
    [Tooltip("Maximum steering angle in degrees")]
    public float maxSteerAngle = 30f;
    [Tooltip("How fast wheels turn to target steering angle")]
    public float steeringSpeed = 5f;

    [Header("References")]
    public KinematicCarController carController;

    private float currentSteerAngle = 0f;
    private float wheelRotation = 0f;

    void Update()
    {
        if (carController == null)
            return;

        // Calculate wheel rotation from speed
        float speed = carController.CurrentSpeed;
        float rotationSpeed = (speed / (2f * Mathf.PI * wheelRadius)) * 360f;
        wheelRotation += rotationSpeed * Time.deltaTime;

        // Rotate wheels (rolling motion)
        if (frontLeftWheel != null)
            frontLeftWheel.localRotation = Quaternion.Euler(wheelRotation, currentSteerAngle, 0f);
        if (frontRightWheel != null)
            frontRightWheel.localRotation = Quaternion.Euler(wheelRotation, currentSteerAngle, 0f);
        if (rearLeftWheel != null)
            rearLeftWheel.localRotation = Quaternion.Euler(wheelRotation, 0f, 0f);
        if (rearRightWheel != null)
            rearRightWheel.localRotation = Quaternion.Euler(wheelRotation, 0f, 0f);

        // Smoothly interpolate steering angle for front wheels
        float targetSteerAngle = carController.GetCurrentSteeringInput() * maxSteerAngle;
        currentSteerAngle = Mathf.Lerp(currentSteerAngle, targetSteerAngle, steeringSpeed * Time.deltaTime);
    }
}
