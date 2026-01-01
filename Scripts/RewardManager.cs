using UnityEngine;

public class RewardManager : MonoBehaviour
{
    public Transform parkingTarget;

    [Header("Reward Weights")]
    public float distanceWeight = -1.0f;
    public float angleWeight = -0.2f;
    public float speedWeight = -0.1f;

    public float successReward = 10f;
    public float collisionPenalty = -10f;
    public float timeoutPenalty = -5f;

    private float previousDistance;

    void Start()
    {
        previousDistance = Vector3.Distance(
            transform.position,
            parkingTarget.position
        );
    }

    public float StepReward()
    {
        float distance = Vector3.Distance(
            transform.position,
            parkingTarget.position
        );

        float angle = Quaternion.Angle(
            transform.rotation,
            parkingTarget.rotation
        );

        float reward =
            distanceWeight * (distance - previousDistance) +
            angleWeight * angle;

        previousDistance = distance;

        return reward;
    }

    public float SuccessReward()
    {
        return successReward;
    }

    public float CollisionPenalty()
    {
        return collisionPenalty;
    }

    public float TimeoutPenalty()
    {
        return timeoutPenalty;
    }

    public void ResetReward()
    {
        previousDistance = Vector3.Distance(
            transform.position,
            parkingTarget.position
        );
    }
}
