using UnityEngine;
using Unity.MLAgents;
using Unity.MLAgents.Sensors;
using Unity.MLAgents.Actuators;

public class ParkingAgent : Agent
{
    [Header("References")]
    public KinematicCarController carController;
    public EmptySpaceDetector spaceDetector;
    public ParkingSuccessChecker successChecker;
    public CollisionTracker collisionTracker;
    public Transform parkingTarget;
    public ParkingLayoutRandomizer parkingLayoutRandomizer;
    public CarRaySensor raySensor;

    [Header("Action Scaling")]
    public float steerScale = 1f;
    public float throttleScale = 1f;

    [Header("Car Limits")]
    public float maxSpeed = 10f;

    [Header("Base Spawn")]
    public Vector3 baseSpawnPosition = new Vector3(4.3f, 0f, -11.85f);
    public Vector3 baseSpawnRotation = new Vector3(0f, 90f, 0f);

    [Header("Spawn Randomization")]
    public float forwardRange = 8f;
    public float sidewaysRange = 3f;
    public float yawNoise = 25f;

    [Header("Reward Shaping")]
    public float distanceRewardScale = 0.02f;
    public float alignmentRewardScale = 0.02f;
    public float approachAngleRewardScale = 0.008f;
    public float insideSpotReward = 0.003f;
    public float forwardDrivingReward = 0.003f;
    public float stoppedWhenParkedReward = 0.01f;
    public float straightParkingBonus = 1.0f;
    public float centeredParkingBonus = 1.0f;
    public float stepPenalty = -0.0005f;
    public float collisionPenalty = -1f;
    public float successReward = 3f;
    
    [Header("Anti-Oscillation")]
    [Tooltip("Penalty for moving too much when very close to target")]
    public float oscillationPenalty = -0.005f;
    [Tooltip("Distance threshold below which oscillation penalty applies")]
    public float oscillationDistanceThreshold = 3.0f;
    [Tooltip("Speed threshold for determining if agent is settling down")]
    public float settlingSpeedThreshold = 0f;
    [Tooltip("Reward for being nearly stopped and well-positioned")]
    public float settlingReward = 0.008f;
    [Tooltip("Minimum steering threshold - penalize small steering corrections when close")]
    public float microSteeringPenalty = -0.003f;
    
    [Header("Debug")]
    public bool showDebugLogs = false;

    [Header("Parking Box")]
    public Vector3 parkingBoxHalfExtents = new Vector3(0.9f, 0.5f, 2.0f);
    
    [Header("Target Adjustment")]
    [Tooltip("Push target point deeper into parking spot (0 = center, positive = toward back)")]
    public float targetDepthOffset = 0.5f;

    private float prevDistance;
    private int episodeStepCount;
    
    private Vector3 GetAdjustedTargetPosition()
    {
        if (parkingTarget == null)
            return Vector3.zero;
        
        return parkingTarget.position + parkingTarget.forward * targetDepthOffset;
    }

    public override void OnEpisodeBegin()
    {
        episodeStepCount = 0;

        if (collisionTracker != null)
            collisionTracker.ResetCollision();

        if (carController != null)
            carController.ResetSpeed();

        if (successChecker != null)
            successChecker.ResetSettlingTimer();

        // Randomize spawn position and rotation
        Quaternion baseRot = Quaternion.Euler(baseSpawnRotation);
        Vector3 forward = baseRot * Vector3.forward;
        Vector3 right = baseRot * Vector3.right;

        Vector3 offset =
            forward * Random.Range(-forwardRange, forwardRange) +
            right * Random.Range(-sidewaysRange, sidewaysRange);

        float yaw = baseSpawnRotation.y + Random.Range(-yawNoise, yawNoise);

        transform.position = baseSpawnPosition + offset;
        transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        if (parkingLayoutRandomizer != null)
            parkingLayoutRandomizer.Randomize();

        if (spaceDetector != null)
        {
            spaceDetector.ResetSpot();
            spaceDetector.ChooseClosestFreeSpot();

            if (spaceDetector.CurrentChosenSpot != null)
                parkingTarget = spaceDetector.CurrentChosenSpot;
            else
                parkingTarget = null;
        }

        if (parkingTarget != null)
        {
            prevDistance = GetDistanceToBox(transform.position);
        }
        else
        {
            prevDistance = 0f;
        }
    }

    private float GetDistanceToBox(Vector3 worldPoint)
    {
        if (parkingTarget == null)
            return 0f;

        Vector3 adjustedTarget = GetAdjustedTargetPosition();
        return Vector3.Distance(worldPoint, adjustedTarget);
    }

    private Vector3 GetDirectionToBox(Vector3 worldPoint)
    {
        if (parkingTarget == null)
            return Vector3.forward;

        Vector3 adjustedTarget = GetAdjustedTargetPosition();
        return (adjustedTarget - worldPoint).normalized;
    }

    public override void CollectObservations(VectorSensor sensor)
    {
        if (parkingTarget == null || carController == null)
        {
            // Pad with zeros if references missing
            for (int i = 0; i < 11; i++)
                sensor.AddObservation(0f);

            if (raySensor != null)
            {
                float[] rays = raySensor.GetObservations();
                for (int i = 0; i < rays.Length; i++)
                {
                    sensor.AddObservation(0f);
                }
                for (int i = 0; i < 4; i++)
                    sensor.AddObservation(0f);
            }
            return;
        }

        // Distance to target
        float distanceToBox = GetDistanceToBox(transform.position);
        sensor.AddObservation(distanceToBox / 10f);

        // Direction to target in local space
        Vector3 dirToBox = GetDirectionToBox(transform.position);
        Vector3 localDirToBox = transform.InverseTransformDirection(dirToBox);
        sensor.AddObservation(localDirToBox.x);
        sensor.AddObservation(localDirToBox.z);

        // Lateral offset from spot center
        Vector3 localPosInSpot = parkingTarget.InverseTransformPoint(transform.position);
        float lateralOffset = localPosInSpot.x / 2.5f;
        sensor.AddObservation(lateralOffset);

        // Heading alignment with spot
        float headingAlignment = Vector3.Dot(
            transform.forward,
            parkingTarget.forward
        );
        sensor.AddObservation(headingAlignment);

        // Current speed
        sensor.AddObservation(carController.CurrentSpeed / maxSpeed);
        
        // Velocity direction
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            Vector3 localVelocity = transform.InverseTransformDirection(rb.velocity);
            sensor.AddObservation(localVelocity.x / maxSpeed);
            sensor.AddObservation(localVelocity.z / maxSpeed);
        }
        else
        {
            sensor.AddObservation(0f);
            sensor.AddObservation(0f);
        }
        
        // Current steering angle
        float currentSteer = carController.GetCurrentSteeringInput();
        sensor.AddObservation(currentSteer);
        
        // Wheels aligned indicator
        float wheelsAligned = Mathf.Abs(currentSteer) < 0.1f ? 1f : 0f;
        sensor.AddObservation(wheelsAligned);
        
        // Angular velocity
        if (rb != null)
        {
            float angularSpeed = rb.angularVelocity.y / 90f;
            sensor.AddObservation(Mathf.Clamp(angularSpeed, -1f, 1f));
        }
        else
        {
            sensor.AddObservation(0f);
        }

        // Ray sensor observations
        if (raySensor != null)
        {
            float[] rayDistances = raySensor.GetObservations();
            foreach (float distance in rayDistances)
            {
                sensor.AddObservation(distance);
            }
            
            // Minimum distance per quadrant
            float[] quadrantMins = GetQuadrantMinDistances(rayDistances);
            foreach (float minDist in quadrantMins)
            {
                sensor.AddObservation(minDist);
            }
        }
    }
    
    
    private float[] GetQuadrantMinDistances(float[] rayDistances)
    {
        if (rayDistances == null || rayDistances.Length != 16)
            return new float[] { 1f, 1f, 1f, 1f };
        
        float frontMin = Mathf.Min(rayDistances[0], rayDistances[1], rayDistances[2], rayDistances[3]);
        float rightMin = Mathf.Min(rayDistances[4], rayDistances[5], rayDistances[6], rayDistances[7]);
        float backMin = Mathf.Min(rayDistances[8], rayDistances[9], rayDistances[10], rayDistances[11]);
        float leftMin = Mathf.Min(rayDistances[12], rayDistances[13], rayDistances[14], rayDistances[15]);
        
        return new float[] { frontMin, rightMin, backMin, leftMin };
    }

    public override void OnActionReceived(ActionBuffers actions)
    {
        if (parkingTarget == null || carController == null)
        {
            Debug.LogWarning("NO TARGET OR NO CAR CONTROLLER!");
            return;
        }
        
        // Freeze agent during demo showcase
        if (successChecker != null && successChecker.IsShowcasing())
        {
            carController.SetInputs(0f, 0f);
            return;
        }

        episodeStepCount++;

        float steer = Mathf.Clamp(actions.ContinuousActions[0], -1f, 1f);
        float throttle = Mathf.Clamp(actions.ContinuousActions[1], -1f, 1f);

        float currentDistance = GetDistanceToBox(transform.position);

        carController.SetInputs(
            throttle * throttleScale,
            steer * steerScale
        );

        if (showDebugLogs)
        {
            Debug.Log($"Action: throttle={throttle:F2}, steer={steer:F2} | Distance: {currentDistance:F2}m | Speed: {carController.CurrentSpeed:F2}m/s");
        }

        // Reward getting closer to target
        float deltaDist = prevDistance - currentDistance;
        deltaDist = Mathf.Clamp(deltaDist, -0.1f, 0.1f);
        AddReward(deltaDist * distanceRewardScale);
        prevDistance = currentDistance;

        // Calculate position relative to parking spot
        Vector3 localPos = parkingTarget.InverseTransformPoint(transform.position);
        float lateralOffset = Mathf.Abs(localPos.x);
        float longitudinalOffset = Mathf.Abs(localPos.z);
        float spotHalfWidth = 2.5f * 0.5f;
        float spotHalfLength = 4.15f * 0.5f;
        bool insideSpotBounds = lateralOffset < spotHalfWidth && longitudinalOffset < spotHalfLength;
        
        float alignment = Vector3.Dot(transform.forward, parkingTarget.forward);
        float absAlignment = Mathf.Abs(alignment);
        float speed = Mathf.Abs(carController.CurrentSpeed);
        
        // Phase 1: Far away - focus on approach angle
        if (currentDistance > 5.0f)
        {
            Vector3 adjustedTarget = GetAdjustedTargetPosition();
            Vector3 toSpot = (adjustedTarget - transform.position).normalized;
            float approachAlignment = Vector3.Dot(transform.forward, toSpot);
            
            if (approachAlignment > 0f)
            {
                AddReward(approachAlignment * approachAngleRewardScale * Time.fixedDeltaTime);
            }
            
            AddReward(absAlignment * alignmentRewardScale * 0.3f * Time.fixedDeltaTime);
        }
        // Phase 2: Medium range - transition to alignment
        else if (currentDistance > 2.0f)
        {
            AddReward(absAlignment * alignmentRewardScale * Time.fixedDeltaTime);
            
            if (alignment > 0.7f && carController.CurrentSpeed > 0.1f)
            {
                AddReward(forwardDrivingReward);
            }
        }
        // Phase 3: Close range - commit to straight entry
        else
        {
            AddReward(absAlignment * alignmentRewardScale * 2.0f * Time.fixedDeltaTime);
            
            float steerInput = Mathf.Abs(actions.ContinuousActions[0]);
            if (steerInput > 0.1f && absAlignment > 0.8f)
            {
                AddReward(microSteeringPenalty * steerInput * Time.fixedDeltaTime);
            }
            
            if (alignment > 0.8f && carController.CurrentSpeed > 0.1f)
            {
                AddReward(forwardDrivingReward * 2.0f);
            }
        }

        // Reward being inside parking spot bounds
        if (insideSpotBounds && absAlignment > 0.7f)
        {
            AddReward(0.001f * Time.fixedDeltaTime);
        }

        // Reward stopping when well-positioned
        if (currentDistance < 1.5f && insideSpotBounds && absAlignment > 0.9f)
        {
            if (speed < settlingSpeedThreshold)
            {
                AddReward(stoppedWhenParkedReward);
            }
            else
            {
                AddReward(oscillationPenalty * Time.fixedDeltaTime);
            }
        }

        // Penalize excessive speed when close
        if (currentDistance < oscillationDistanceThreshold && !insideSpotBounds)
        {
            if (speed > 2.0f)
            {
                AddReward(-0.001f * Time.fixedDeltaTime);
            }
        }

        if (collisionTracker != null && collisionTracker.HasCollided)
        {
            AddReward(collisionPenalty);
            if (showDebugLogs) Debug.Log($"Collision! Reward: {collisionPenalty}");
            EndEpisode();
            return;
        }

        if (successChecker != null && successChecker.IsParked())
        {
            if (successChecker.IsShowcasing())
                return;
            
            float totalReward = successReward;
            
            // Efficiency bonus for faster parking
            float efficiencyBonus = Mathf.Clamp01(1f - (episodeStepCount / 1000f));
            totalReward += efficiencyBonus;
            
            // Quality bonuses
            if (parkingTarget != null)
            {
                float centeredness = Mathf.Clamp01(1f - (lateralOffset / spotHalfWidth));
                
                float angleError = Mathf.Abs(Mathf.DeltaAngle(
                    transform.eulerAngles.y,
                    parkingTarget.eulerAngles.y
                ));
                
                bool isPerfectlyCentered = centeredness > 0.95f;
                bool isPerfectlyAligned = angleError < 5f;
                bool isPerfectParking = isPerfectlyCentered && isPerfectlyAligned;
                
                if (isPerfectParking)
                {
                    totalReward += 2.0f;
                    if (showDebugLogs) Debug.Log($"PERFECT PARKING! Centeredness: {centeredness:P0}, Angle: {angleError:F1}°");
                }
                else
                {
                    if (centeredness > 0.95f)
                    {
                        totalReward += centeredParkingBonus;
                        if (showDebugLogs) Debug.Log($"Perfect centering bonus! Centeredness: {centeredness:P0}");
                    }
                    else if (centeredness > 0.85f)
                    {
                        totalReward += centeredParkingBonus * 0.75f;
                        if (showDebugLogs) Debug.Log($"Good centering bonus! Centeredness: {centeredness:P0}");
                    }
                    else if (centeredness > 0.70f)
                    {
                        totalReward += centeredParkingBonus * 0.5f;
                        if (showDebugLogs) Debug.Log($"Decent centering bonus! Centeredness: {centeredness:P0}");
                    }
                    
                    if (angleError < 5f)
                    {
                        totalReward += straightParkingBonus;
                        if (showDebugLogs) Debug.Log($"Perfect angle bonus! Angle error: {angleError:F1}°");
                    }
                    else if (angleError < 10f)
                    {
                        totalReward += straightParkingBonus * 0.75f;
                        if (showDebugLogs) Debug.Log($"Good angle bonus! Angle error: {angleError:F1}°");
                    }
                    else if (angleError < 15f)
                    {
                        totalReward += straightParkingBonus * 0.5f;
                        if (showDebugLogs) Debug.Log($"Decent angle bonus! Angle error: {angleError:F1}°");
                    }
                }
            }
            
            AddReward(totalReward);
            if (showDebugLogs) Debug.Log($"Success! Total reward: {totalReward:F2}");
            
            if (successChecker.demoMode)
            {
                successChecker.StartDemoShowcase();
                return;
            }
            
            EndEpisode();
            return;
        }

        AddReward(stepPenalty);
    }

    public override void Heuristic(in ActionBuffers actionsOut)
    {
        var a = actionsOut.ContinuousActions;
        a[0] = Input.GetAxis("Horizontal");
        a[1] = Input.GetAxis("Vertical");
    }
}