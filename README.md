# Civilian UAV Flight Simulator

Unity 5.6.7f1 project for civilian virtual flight training on Android 7 phones and in the Unity Editor. It works fully offline.

**To change anything by hand, read [HOW_TO_EDIT.md](HOW_TO_EDIT.md).**

## Open and test

1. Open this folder in Unity **5.6.7f1**. Install Unity's Android build support if you build for Android.
2. Wait until all files are imported. The Console must show no red errors.
3. Open `Assets/Scenes/SimulatorHub.unity` and press Play.
4. Choose an aircraft, a location and a training exercise. Type the latitude and longitude of the launch pad, then press **START FLIGHT**.
5. Hold **W** to take off. Let go, and the drone stays where it is.

## How to fly

The keys work like the two sticks of a remote control. The left hand has W A S D, the right hand has the arrow keys. Both sticks are drawn on the screen and move with the keys.

| | Drone and VTOL Plane in hover | Aeroplane |
| --- | --- | --- |
| W, S | Climb, sink. Released: keeps its height | Throttle up, down. It stays where you leave it |
| A, D | Turn on the spot | Rudder |
| Arrow keys | Fly forward, back, left, right. Released: brakes and stops | Nose down, nose up, bank left, bank right |

To land a drone, hold S until the propellers stop. An aeroplane lands with little throttle and brakes on the ground when the throttle is closed.

| Key | Camera Drone | Survey Plane | VTOL Plane |
| --- | --- | --- | --- |
| 1 | GPS HOLD: holds place and height | ASSISTED: keeps its height and flies clean turns | HOVER: like the drone |
| 2 | STABILIZED: levels itself, but drifts | STABILIZED: only levels the wings | FORWARD FLIGHT: speeds up and flies like an aeroplane |
| 3 | MANUAL: no help, can fly upside down | MANUAL: no help | MANUAL: forward flight without help |

Other keys: C camera, T and G tilt the Belly camera, Z and X zoom, M map, R restart on the launch pad, Esc pause. If you prefer to steer with W A S D, change **Settings > Keyboard**.

## What is in the app

- **Aircraft:** Camera Drone, Survey Plane and VTOL Plane. Propellers, control surfaces, camera gimbal and lights move. The VTOL Plane takes off vertically and then flies on its wing.
- **Effects:** dust under the propellers, wheel smoke on touchdown, smoke after a crash, camera shake, and motor sound that follows the throttle.
- **Locations:** Modern City and Civilian Airport, each with a launch pad where every flight starts.
- **Training:** takeoff, hover, landing, runway takeoff, runway landing, obstacle avoidance and free flight. The menu lists only the exercises that the chosen aircraft and location allow.
- **Flight screen:** coordinates, compass, speed, height, throttle, battery, both sticks, and a map with a fine latitude and longitude grid (a line every 11 m, bold lines with numbers).
- **Pause menu:** controller, time of day, wind, graphics, volume and camera settings.

## Controllers

Keyboard, touch sticks and a self-built Bluetooth controller can be chosen in the pause menu.

There is a complete program for three boards. All three work the same way and send only to this simulator:

| Board | Program |
| --- | --- |
| Arduino Uno or Nano | `Firmware/Arduino` |
| PIC18F2550 | `Firmware/PIC18F2550`, with a ready `.hex` file |
| STM32F103C8 ("Blue Pill") | `Firmware/STM32`, with a ready `.hex` file |

[Hardware setup](Documentation/HARDWARE_SETUP.md) shows parts, wiring and programming. The [Bluetooth protocol](Documentation/BLUETOOTH_PROTOCOL.md) is for your own boards. The programs were tested in simulation, not yet on real chips, Bluetooth modules or phones.

## Checks and Android build

- **UAV Simulator > Validate Project** checks scenes, aircraft, screens and Android settings.
- `dotnet run --project Tools/Validation/SourceSyntax.csproj -- Assets` checks the C# syntax without Unity.
- **UAV Simulator > Build Android APK** builds the app. See [Android build](Documentation/ANDROID_BUILD.md).

The project was tested in Unity 5.6.5f1. The required 5.6.7f1, an APK and real Android hardware remain untested.

## Development scenes

These scenes are not part of the app: `TouchTest`, `MultirotorPrototype`, `FixedWingPrototype`, `MainMenu` and `PhaseOneTest`.

## Documents

- [How to edit by hand](HOW_TO_EDIT.md)
- [Project status](PROJECT_STATUS.md) and [test results](Documentation/TEST_RESULTS.md)
- [Unity setup](Documentation/UNITY_SETUP.md) and [architecture](Documentation/ARCHITECTURE.md)
- [Asset generation](Documentation/ASSET_GENERATION.md) and [asset licenses](Documentation/ASSET_LICENSES.md)
- [Implementation plan](Documentation/IMPLEMENTATION_PLAN.md)
