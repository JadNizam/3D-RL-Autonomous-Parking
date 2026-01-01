# 3D Reinforcement Learning Autonomous Parking

A reinforcement learning project that teaches an AI agent to park a car in a 3D environment using Unity ML-Agents. The agent learns to navigate and perform forward parking maneuvers while avoiding obstacles in a realistic parking lot simulation.

![Unity Version](https://img.shields.io/badge/Unity-2022.3+-blue)
![ML-Agents](https://img.shields.io/badge/ML--Agents-Release%2020-green)
![License](https://img.shields.io/badge/license-MIT-blue)

## Features

- **Forward Parking**: Agent learns perpendicular parking through trial and error
- **Dynamic Environment**: Randomized obstacle placement for generalized learning
- **Sensor System**: 16-ray detection providing 360-degree spatial awareness
- **Realistic Controls**: Kinematic car model with speed-dependent steering behavior
- **Quality Assessment**: Tracks parking precision including alignment, centering, and overlap
- **Debug Tools**: Visual feedback system and demo mode for testing

## Table of Contents

- [Installation](#installation)
- [Project Structure](#project-structure)
- [How It Works](#how-it-works)
- [Training Configuration](#training-configuration)
- [Usage](#usage)
- [Observation Space](#observation-space)
- [Action Space](#action-space)
- [Reward Structure](#reward-structure)
- [Customization](#customization)
- [Contributing](#contributing)
- [License](#license)

## Installation

### Prerequisites

- Unity 2022.3 LTS or newer
- Python 3.8 or higher
- ML-Agents Release 20

### Setup Steps

1. Clone the repository:
   ```bash
   git clone https://github.com/JadNizam/3D-RL-Autonomous-Parking.git
   cd 3D-RL-Autonomous-Parking
   ```

2. Install ML-Agents Python package:
   ```bash
   pip install mlagents==0.30.0
   ```

3. Open the project in Unity:
   - Launch Unity Hub
   - Click "Add" and select the project folder
   - Open with Unity 2022.3 LTS or newer

4. Install the ML-Agents Unity package:
   - Go to Window ? Package Manager
   - Click the "+" button
   - Select "Add package from git URL"
   - Enter: `com.unity.ml-agents`

## Project Structure

```
Scripts/
??? ParkingAgent.cs              # Main RL agent implementation
??? KinematicCarController.cs    # Vehicle physics and movement logic
??? CarRaySensor.cs              # Ray-based obstacle detection system
??? ParkingSuccessChecker.cs     # Validates successful parking conditions
??? ParkingSpot.cs               # Manages parking spot occupancy
??? EmptySpaceDetector.cs        # Finds available parking spots
??? ParkingLayoutRandomizer.cs   # Randomizes environment layout
??? CollisionTracker.cs          # Detects collisions with obstacles
??? WheelVisualController.cs     # Animates wheel rotation (visual only)
??? EpisodeManager.cs            # Handles episode lifecycle (legacy)
```

## How It Works

The agent learns through repeated parking attempts, gradually improving its ability to navigate and park correctly.

### Training Loop

1. **Initialization**: Agent spawns at a random position with random rotation
2. **Environment Randomization**: Parked cars are randomly placed to vary difficulty
3. **Target Assignment**: System identifies the nearest available parking spot
4. **Navigation**: Agent uses sensor data to approach and align with the target
5. **Validation**: System checks if parking meets success criteria
6. **Reset**: Episode ends on success, collision, or timeout

### Core Components

**ParkingAgent**  
The decision-making component that processes observations and outputs actions. It uses a phase-based reward system that changes behavior based on distance from the target.

**CarRaySensor**  
Provides spatial awareness through 16 raycasts evenly distributed around the vehicle. Rays are color-coded based on distance: red for immediate danger (under 0.5m), yellow for caution (under 1.5m), and green for clear paths.

**ParkingSuccessChecker**  
Evaluates whether a parking attempt meets the required standards:
- Position: 90% of the car must be within spot boundaries
- Alignment: Maximum 10 degrees off from spot orientation
- Speed: Must be nearly stopped (under 0.1 m/s)
- Centering: At least 70% centered laterally (optional)
- Stability: Must maintain position for 0.3 seconds

## Training Configuration

### Recommended Hyperparameters

The project uses PPO (Proximal Policy Optimization) with the following configuration:

```yaml
behaviors:
  ParkingPPO:
    trainer_type: ppo

    hyperparameters:
      batch_size: 2048
      buffer_size: 20480
      learning_rate: 3.0e-4
      beta: 5.0e-3
      epsilon: 0.2
      lambd: 0.95
      num_epoch: 3

    network_settings:
      normalize: true
      hidden_units: 256
      num_layers: 2
      vis_encode_type: simple

    reward_signals:
      extrinsic:
        gamma: 0.99
        strength: 1.0

    keep_checkpoints: 15
    max_steps: 15000000
    time_horizon: 128
    summary_freq: 10000
    checkpoint_interval: 500000
```

Save this as `config/parking_config.yaml` in your project directory.

### Success Criteria

The agent must meet all of these conditions simultaneously to successfully complete a parking episode:

| Parameter | Value | Description |
|-----------|-------|-------------|
| Required Overlap | 90% | Percentage of car within spot boundaries |
| Max Angle Error | 10 degrees | Maximum misalignment from spot orientation |
| Max Stop Speed | 0.1 m/s | Maximum speed to be considered stopped |
| Required Centeredness | 70% | How centered the car must be laterally |
| Settling Time | 0.3 seconds | Duration to maintain valid position |

## Usage

### Training a New Model

Start training from scratch:
```bash
mlagents-learn config/parking_config.yaml --run-id=parking_v1
```

Resume training from a checkpoint:
```bash
mlagents-learn config/parking_config.yaml --run-id=parking_v1 --resume
```

Monitor training progress with TensorBoard:
```bash
tensorboard --logdir results
```

Then open your browser to `http://localhost:6006` to view:
- Episode reward over time
- Success rate
- Loss curves
- Policy entropy

**Note**: Make sure your Unity scene's Behavior Name in the Behavior Parameters component matches `ParkingPPO` (the name in the YAML config).

### Testing a Trained Model

1. In Unity, select your agent GameObject
2. Find the Behavior Parameters component
3. Drag your trained `.onnx` model into the Model field
4. Change Behavior Type to "Inference Only"
5. Press Play to watch the agent park

### Manual Control

You can manually control the car to test the environment:

1. Select the agent GameObject
2. Set Behavior Type to "Heuristic Only"
3. Press Play
4. Use keyboard controls:
   - Arrow keys or WASD to drive
   - Up/W: Accelerate forward
   - Down/S: Reverse
   - Left/A: Steer left
   - Right/D: Steer right

## Observation Space

The agent receives 31 observations each step:

| Category | Count | Description |
|----------|-------|-------------|
| Target distance | 1 | Distance to parking spot (normalized) |
| Target direction | 2 | Direction vector in local space (X and Z) |
| Lateral offset | 1 | Side offset from spot center |
| Heading alignment | 1 | How aligned the car is with the spot |
| Current speed | 1 | Vehicle speed (normalized) |
| Velocity components | 2 | Lateral and forward velocity |
| Steering state | 1 | Current steering input |
| Wheel alignment | 1 | Whether wheels are straight |
| Turn rate | 1 | Angular velocity |
| Ray sensors | 16 | Distance readings from all directions |
| Spatial awareness | 4 | Minimum distance per quadrant (front/right/back/left) |

**Total: 31 observations**

## Action Space

The agent outputs 2 continuous actions:

| Action | Range | Description |
|--------|-------|-------------|
| Steering | -1.0 to 1.0 | Turn left (negative) or right (positive) |
| Throttle | -1.0 to 1.0 | Reverse (negative) or forward (positive) |

## Reward Structure

The reward system is designed to guide the agent through three phases of parking.

### Phase-Based Learning

**Phase 1: Approach (distance > 5m)**
- Reward for pointing toward the target
- Light reward for proper orientation

**Phase 2: Alignment (2m - 5m)**
- Strong reward for heading alignment
- Reward for forward movement when aligned

**Phase 3: Final Positioning (< 2m)**
- Heavy emphasis on straight alignment
- Penalty for unnecessary steering adjustments
- Reward for committed forward motion

### Continuous Feedback

| Behavior | Reward | Purpose |
|----------|--------|---------|
| Moving closer | +0.02 per step | Encourage approach |
| Being stopped when positioned | +0.01 | Encourage stopping in spot |
| Staying in spot bounds | +0.001 | Discourage leaving spot |
| Time passing | -0.0005 | Encourage efficiency |

### Episode Completion

| Outcome | Reward | Notes |
|---------|--------|-------|
| Successful park | +3.0 | Base success reward |
| Speed bonus | +0.0 to +1.0 | Faster parking gets higher bonus |
| Good centering | +0.5 to +1.0 | Graduated based on precision |
| Good alignment | +0.5 to +1.0 | Graduated based on angle |
| Perfect parking | +2.0 | Both centering and alignment perfect |
| Collision | -1.0 | Hit an obstacle |

## Customization

### Adjusting Difficulty

You can make parking easier or harder by modifying `ParkingSuccessChecker.cs`:

```csharp
// Easier parking
public float requiredOverlapPercent = 0.8f;   // 80% instead of 90%
public float maxAngleError = 15f;             // 15° instead of 10°
public float requiredCenteredness = 0.5f;     // 50% instead of 70%

// Harder parking
public float requiredOverlapPercent = 0.95f;  // 95% instead of 90%
public float maxAngleError = 5f;              // 5° instead of 10°
public float requiredCenteredness = 0.85f;    // 85% instead of 70%
```

### Modifying Vehicle Behavior

Change car handling in `KinematicCarController.cs`:

```csharp
public float maxSteerAngle = 45f;  // Steering sharpness
public float maxSpeed = 2f;        // Maximum velocity
public float accel = 3f;           // Acceleration rate
public float deceleration = 5f;    // Braking strength
```

### Adjusting Sensors

Modify sensor configuration in `CarRaySensor.cs`:

```csharp
public int rayCount = 16;           // Number of detection rays
public float rayLength = 6f;        // Detection range in meters
public float dangerDistance = 0.5f; // Close obstacle threshold
public float warningDistance = 1.5f;// Medium distance threshold
```

## Contributing

Contributions are welcome. If you'd like to improve this project:

1. Fork the repository
2. Create a feature branch (`git checkout -b feature/improvement`)
3. Make your changes
4. Commit your changes (`git commit -m 'Add improvement'`)
5. Push to the branch (`git push origin feature/improvement`)
6. Open a Pull Request

## License

This project is licensed under the MIT License. See the [LICENSE](LICENSE) file for details.

## Acknowledgments

- Unity ML-Agents team for the reinforcement learning framework
- Unity Technologies for the game engine

## Contact

Created by Jad Nizam - [@JadNizam](https://github.com/JadNizam)

Project: [https://github.com/JadNizam/3D-RL-Autonomous-Parking](https://github.com/JadNizam/3D-RL-Autonomous-Parking)
