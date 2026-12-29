# Project status

## Phase 1: foundation — implemented, awaiting Unity execution

- Added Unity 5.6.7f1 project structure, legacy keyboard input, Rigidbody test craft, uGUI main menu and test-scene generator.
- Configured landscape, Android API 24 minimum, ARMv7, 1280 x 720 defaults and a 30 FPS runtime target.
- Unity compilation, scene generation and Play Mode remain untested because Unity 5.6 is unavailable locally.

## Phase 2: controller input — implemented, awaiting Unity and device verification

- Added a Java Bluetooth Classic SPP receiver with paired-device listing, background connection, reconnect on stream failure, packet validation and error reporting. Packaged `Assets/Plugins/Android/uav-spp.jar` with Java 7 bytecode.
- Added the `UAV1` eight-channel packet protocol, Unity bridge, sequence and timeout handling, signal-loss pause and guarded resume.
- Added saved calibration for channel mapping, min/center/max, reversing, dead zone, sensitivity, smoothing and Mode 1/2.
- Added non-overwriting Controller Lab and Touch Test scene generators with channel monitor, device selection, calibration controls and virtual sticks.
- Added simulator-only Arduino firmware. PIC18F2550 and STM32 board-specific firmware remains open because pinouts and toolchains are unspecified.
- Local Java compilation, seven Java packet cases, four C# packet cases and Java 7 bytecode inspection passed. Unity compilation, generated scenes, Android build, Bluetooth hardware and UI behavior remain untested.

## Phase 3: flight prototypes — implemented, awaiting Unity and device verification

- Added separate Rigidbody multirotor and fixed-wing simulations with profile-driven thrust, lift, drag, angular control, wind, motor response, virtual battery, crash and reset.
- Added training, stabilized and manual mode selection, a five-mode camera rig, and a compact panel for keyboard/Bluetooth selection and flight status.
- Added repeatable editor generation for two primitive aircraft scenes, shared materials, motor-driven prototype propellers and ScriptableObject profiles. Existing assets at those paths are preserved.
- Unity 5.6 compilation, scene generation, Play Mode physics tuning, keyboard flight and Bluetooth flight remain **not tested** in this environment.

## Phase 4: aircraft asset pipeline — implemented, generation pending in Unity

- Added a repeatable Unity 5.6 procedural mesh generator for UV boxes, spheres, cylinders and propeller guards at three subdivision levels.
- Added original 512 x 512 albedo, normal, specular and emission atlas generation, plus built-in render pipeline materials. Android material cost is unmeasured.
- Defined eight distinct aircraft hierarchies with independent rotors or control surfaces, speed-dependent propeller blur, gimbals, folding arms, guards, landing gear, navigation lights and VTOL visual tilt.
- Added prefab and per-aircraft profile generation, simplified colliders, LODGroups and a validator for meshes, UVs, texture presence, animation rigs and triangle targets.
- Source checks passed. **No generated mesh, texture or prefab has been executed or inspected** because Unity 5.6 is unavailable locally. Unity compilation, regeneration, Play Mode animation, LOD behavior and Android performance are not tested.

## Phase 5: environment pipeline — implemented, generation pending in Unity

- Added non-overwriting scene generation for ModernCity, CivilianAirport, Countryside and TrainingCenter, plus seven shared modular prefabs and four original texture themes.
- Added UV terrain/road/river meshes, terrain and structure colliders, LOD trees/buildings, static batching flags, six drifting clouds and single-scene asynchronous switching.
- Added day/sunset/night lighting, fog, procedural skybox fallback, emissive street/runway/checkpoint lights, adjustable wind and low/medium/high graphics presets.
- Source structure was inspected. **No environment scene, texture or prefab has been generated or profiled** because Unity 5.6 is unavailable locally. Compilation, scene appearance, collisions, lighting and Android performance remain untested.

## Phase 6: simulator UI and training — implemented, generation pending in Unity

- Added a non-overwriting **Generate UI** editor command for a simulator hub with eight aircraft, four environments, nine exercises and saved graphics, audio, camera and shake settings. It copies generated aircraft prefabs into Resources for runtime selection when those prefabs exist.
- Added a runtime flight session with scene loading, aircraft spawning, keyboard/touch/Bluetooth input, five-mode camera controls, telemetry HUD, pause/crash/restart controls, and controller selection. Existing calibration and channel-monitor scenes remain available from the hub.
- Added virtual training for takeoff, hover, landing, checkpoints, obstacle avoidance, FPV, fixed-wing runway exercises and free flight. Duration, checkpoints, crashes and landing error save to PlayerPrefs.
- Added procedural original motor, propeller-like, wind, ambient, collision and UI audio. These clips are generated in memory at runtime.
- Source checks only. **No Phase 6 scene has been generated or run** because Unity 5.6 is unavailable locally. UI layout, prefab loading, audio, training and Android behavior remain untested.

## Current next step

Open in Unity 5.6.7f1, resolve any compiler errors, run **Generate Aircraft Models**, **Generate Environments**, then **Generate UI** and their validators. Open `Assets/Scenes/SimulatorHub.unity` and inspect every aircraft/environment, camera, input path, exercise and audio in Play Mode. Profile Android 7 ARMv7 hardware before claiming performance targets.
