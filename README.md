# Civilian UAV Flight Simulator

Unity 5.6.7f1 project for civilian virtual flight training on Android 7 phones and in the Unity Editor. It works fully offline.

**To change anything by hand, read [HOW_TO_EDIT.md](HOW_TO_EDIT.md).**

## Open and test

1. Open this folder in Unity **5.6.7f1**. Install Unity's Android build support if you build for Android.
2. Wait until all files are imported. The Console must show no red errors.
3. Open `Assets/Scenes/SimulatorHub.unity` and press Play.
4. Choose an aircraft, a location and a training exercise. Type the latitude and longitude of the launch pad, then press **START FLIGHT**.
5. Hold the Up arrow to raise the throttle. W/S is pitch, A/D is roll, Q/E turns, M shows or hides the map, R restarts on the launch pad, and Esc opens the pause menu.

## What is in the app

- **Aircraft:** Camera Drone, Survey Plane and VTOL Plane. Propellers, control surfaces, camera gimbal and lights move. The VTOL Plane flies like an aeroplane; vertical takeoff is not simulated.
- **Locations:** Modern City and Civilian Airport, each with a launch pad where every flight starts.
- **Training:** takeoff, hover, landing, runway takeoff, runway landing, obstacle avoidance and free flight. The menu lists only the exercises that the chosen aircraft and location allow.
- **Flight screen:** coordinates, compass, speed, height, throttle, battery, and a map with a latitude and longitude grid.
- **Pause menu:** controller, time of day, wind, graphics, volume and camera settings.

## Controllers

Keyboard, touch sticks and a paired Bluetooth controller (HC-05 or HC-06) can be chosen in the pause menu. **Settings > Controller Setup** in the main menu lists paired devices, shows all eight channels and calibrates them. Channel 5 arms the virtual aircraft, 6 selects the flight mode, 7 changes the camera and 8 restarts. See the [Bluetooth protocol](Documentation/BLUETOOTH_PROTOCOL.md) and [hardware setup](Documentation/HARDWARE_SETUP.md). Android and Bluetooth hardware have not been tested yet.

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
