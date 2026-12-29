# Civilian UAV Flight Simulator

Unity 5.6.7f1 project for civilian virtual flight training. Phase 1 provides a keyboard input provider, a Rigidbody test craft, a main menu, and a repeatable editor command that generates both scenes.

## Open and test

1. Open this directory in Unity **5.6.7f1**. Install Unity's Android build support if building for Android.
2. Wait for script import. Resolve any compiler errors before continuing.
3. Choose **UAV Simulator > Setup Project**. This creates `Assets/Scenes/MainMenu.unity` and `PhaseOneTest.unity` and adds them to Build Settings. Existing scene files are preserved.
4. Open `Assets/Scenes/MainMenu.unity`, press Play, and choose **Start flight test**.
5. In the test scene, use W/A/S/D for horizontal movement, Q/E for yaw, Up/Down for throttle, and R to reset.

The test craft is a primitive physics fixture, not one of the requested finished aircraft. No Bluetooth, touchscreen, or Android runtime functionality is included in Phase 1.

## Phase 2 input labs

Run **UAV Simulator > Generate Controller Lab** and **Generate Touch Test**. Open the generated scenes from `Assets/Scenes`. Controller Lab lists paired SPP devices, displays eight raw and calibrated channels, and provides calibration controls. Touch Test has Mode 1/2 virtual sticks and a keyboard toggle. Scene generation preserves files already present at those paths. The Java plugin JAR is included, but Android hardware behavior has not been tested.

## Phase 3 flight prototypes

Run **UAV Simulator > Generate Flight Prototypes** in Unity 5.6. It creates two scenes, two ScriptableObject profiles, and shared primitive materials without replacing existing files. Open `MultirotorPrototype.unity` or `FixedWingPrototype.unity` and press Play. Use W/S for pitch, A/D for roll, Q/E for yaw, Up/Down for throttle, 1/2/3 for training/stabilized/manual mode, C for camera, Z/X for zoom, and R for reset. The bottom panel can connect a paired SPP device or return to keyboard control. Bluetooth CH5 arms the virtual aircraft, CH6 selects mode, CH7 cycles camera, and CH8 resets. Physics and handling require Unity Play Mode testing and tuning.

## Phase 4 aircraft assets

Eight aircraft prefabs with UV meshes, four 512 x 512 texture maps each, materials, moving parts and three LODs were generated and validated in an isolated Unity 5.6.5f1 copy. Existing files are preserved by the generator. See [asset generation](Documentation/ASSET_GENERATION.md) for details. Visual quality and required 5.6.7f1 import remain unverified.

## Phase 5 environments

`ModernCity`, `CivilianAirport`, `Countryside`, and `TrainingCenter` scenes, shared prop prefabs, texture atlases and UV terrain meshes were generated and asset-validated in Unity 5.6.5f1. Open a scene and press Play to fly the preview camera with WASD, Q/E and arrow keys. The uGUI buttons switch scenes, time of day, graphics preset and wind. Only one environment loads at a time. Visuals, collisions and device performance remain untested.

## Phase 6 simulator

The generated `Assets/Scenes/SimulatorHub.unity` selects an aircraft, environment and exercise. The hub also opens the generated Controller Lab and Touch Test scenes. The flight overlay provides camera, zoom, keyboard, touch and paired Bluetooth controls, pause, restart, safe resume and settings. Training results and settings use PlayerPrefs. **Validate UI** passed in Unity 5.6.5f1; Play Mode behavior remains untested.

## Phase 7 validation and Android build

Run `dotnet run --project Tools/Validation/SourceSyntax.csproj -- Assets` for a C# 6 syntax check. Unity 5.6.5f1 batch import and all asset validators passed on an isolated copy, and generated assets were copied into the workspace. The required Unity 5.6.7f1 and Android playback module are not installed, so exact-version import and APK creation remain untested. See [Android build instructions](Documentation/ANDROID_BUILD.md).

See [PROJECT_STATUS.md](PROJECT_STATUS.md), [implementation plan](Documentation/IMPLEMENTATION_PLAN.md), and [test results](Documentation/TEST_RESULTS.md).

