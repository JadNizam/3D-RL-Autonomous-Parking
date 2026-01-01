using UnityEngine;

public class EpisodeManager : MonoBehaviour
{
    [Header("Agent")]
    public Transform aiCar;

    [Header("Base Spawn")]
    public Vector3 baseSpawnPosition = new Vector3(4.3f, 0f, -11.85f);
    public Vector3 baseSpawnRotation = new Vector3(0f, 90f, 0f);

    [Header("Spawn Randomization")]
    public float forwardRange = 10.0f;   // meters forward/back
    public float sidewaysRange = 4.0f;   // meters left/right
    public float yawNoise = 30f;          // degrees

    [Header("Episode")]
    public float maxEpisodeTime = 30f;

    private float timer;
    private float totalReward;

    private CollisionTracker collisionTracker;
    private ParkingSuccessChecker successChecker;
    private RewardManager rewardManager;
    private Rigidbody carRb;
    private KinematicCarController carController;
    private EmptySpaceDetector spaceDetector;
    private ParkingLayoutRandomizer layoutRandomizer;

    void Awake()
    {
        collisionTracker = aiCar.GetComponent<CollisionTracker>();
        successChecker = aiCar.GetComponent<ParkingSuccessChecker>();
        rewardManager = aiCar.GetComponent<RewardManager>();
        carRb = aiCar.GetComponent<Rigidbody>();
        carController = aiCar.GetComponent<KinematicCarController>();
        spaceDetector = aiCar.GetComponent<EmptySpaceDetector>();

        layoutRandomizer = FindObjectOfType<ParkingLayoutRandomizer>();
    }

    void Start()
    {
        ResetEpisode();
    }

    void FixedUpdate()
    {
        timer += Time.fixedDeltaTime;

        if (rewardManager != null)
            totalReward += rewardManager.StepReward();

        // Check collision
        if (collisionTracker != null && collisionTracker.HasCollided)
        {
            Debug.Log($"Collision | Reward: {totalReward:F2}");
            ResetEpisode();
            return;
        }

        // Check success
        if (successChecker != null && successChecker.IsParked())
        {
            Debug.Log($"Parked | Reward: {totalReward:F2}");
            ResetEpisode();
            return;
        }

        // Check timeout
        if (timer >= maxEpisodeTime)
        {
            Debug.Log($"Timeout | Reward: {totalReward:F2}");
            ResetEpisode();
        }
    }

    void ResetEpisode()
    {
        timer = 0f;
        totalReward = 0f;

        if (collisionTracker != null)
            collisionTracker.ResetCollision();

        // Randomize parked cars
        if (layoutRandomizer != null)
            layoutRandomizer.Randomize();

        // Calculate spawn position
        Quaternion baseRot = Quaternion.Euler(baseSpawnRotation);

        Vector3 forward = baseRot * Vector3.forward;
        Vector3 right = baseRot * Vector3.right;

        float fOffset = Random.Range(-forwardRange, forwardRange);
        float sOffset = Random.Range(-sidewaysRange, sidewaysRange);

        Vector3 spawnPos =
            baseSpawnPosition +
            forward * fOffset +
            right * sOffset;

        float yaw =
            baseSpawnRotation.y +
            Random.Range(-yawNoise, yawNoise);

        aiCar.SetPositionAndRotation(
            spawnPos,
            Quaternion.Euler(0f, yaw, 0f)
        );

        // Reset physics state
        if (carRb != null)
        {
            carRb.velocity = Vector3.zero;
            carRb.angularVelocity = Vector3.zero;
        }

        if (carController != null)
            carController.ResetSpeed();

        if (rewardManager != null)
            rewardManager.ResetReward();

        Debug.Log($"Episode reset | Spawn: {spawnPos}");
    }
}