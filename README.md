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

In Unity 5.6.7f1, run **UAV Simulator > Generate Aircraft Models**, then **Validate Aircraft Assets**. The generator creates eight aircraft prefabs with UV meshes, four 512 x 512 texture maps per aircraft, materials, moving parts and three LODs. It preserves files already at generated paths. See [asset generation](Documentation/ASSET_GENERATION.md) for details and known limits. The Unity editor has not been available locally, so generated prefabs and their visual quality are not yet verified.

## Phase 5 environments

Run **UAV Simulator > Generate Environments**, then **Validate Environments** in Unity 5.6. The command creates `ModernCity`, `CivilianAirport`, `Countryside`, and `TrainingCenter` scenes plus shared prop prefabs, texture atlases and UV terrain meshes. Existing assets at generated paths are preserved. Open a scene and press Play to fly the preview camera with WASD, Q/E and arrow keys; the uGUI buttons switch scenes, time of day, graphics preset and wind. Only one environment is loaded at a time. These scenes have not been generated or profiled locally.

## Phase 6 simulator

In Unity 5.6, run **Generate Aircraft Models**, **Generate Environments**, then **Generate UI**. Open `Assets/Scenes/SimulatorHub.unity`. Select an aircraft, environment and exercise, then start flight. The hub also opens the existing Controller Lab and Touch Test screens. The flight overlay provides camera, zoom, keyboard, touch and paired Bluetooth controls, along with pause, restart, safe resume and settings. Training results and settings use PlayerPrefs. Run **Validate UI** to check required runtime prefabs. Generation and Play Mode behavior have not been tested locally because Unity 5.6 is unavailable.

## Phase 7 validation and Android build

Run `dotnet run --project Tools/Validation/SourceSyntax.csproj -- Assets` for a C# 6 syntax check. In Unity 5.6.7f1, run **Validate Project**, then **Build Android APK** after generating the required assets. The local machine has no Unity editor or compatible Android build toolchain, so Unity compilation and APK creation remain untested. See [Android build instructions](Documentation/ANDROID_BUILD.md).

See [PROJECT_STATUS.md](PROJECT_STATUS.md), [implementation plan](Documentation/IMPLEMENTATION_PLAN.md), and [test results](Documentation/TEST_RESULTS.md).

