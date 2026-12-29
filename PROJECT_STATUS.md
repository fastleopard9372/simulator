# Project status

## Phase 1: foundation — implemented, awaiting Unity execution

- Added Unity 5.6.7f1 project structure, legacy keyboard input, Rigidbody test craft, uGUI main menu and test-scene generator.
- Configured landscape, Android API 24 minimum, ARMv7, 1280 x 720 defaults and a 30 FPS runtime target.
- Later recheck generated the Phase 1 scenes and compiled the project in an isolated Unity 5.6.5f1 copy. Play Mode and required 5.6.7f1 remain untested.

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
- Later recheck generated eight aircraft prefabs, meshes and 32 textures in an isolated Unity 5.6.5f1 copy and ran the asset validator successfully. Visual quality, Play Mode animation, exact 5.6.7f1 and Android performance remain untested.

## Phase 5: environment pipeline — implemented, generation pending in Unity

- Added non-overwriting scene generation for ModernCity, CivilianAirport, Countryside and TrainingCenter, plus seven shared modular prefabs and four original texture themes.
- Added UV terrain/road/river meshes, terrain and structure colliders, LOD trees/buildings, static batching flags, six drifting clouds and single-scene asynchronous switching.
- Added day/sunset/night lighting, fog, procedural skybox fallback, emissive street/runway/checkpoint lights, adjustable wind and low/medium/high graphics presets.
- Later recheck generated all four environment scenes, shared modules and textures in an isolated Unity 5.6.5f1 copy and ran the environment validator successfully. Scene appearance, collisions, lighting and Android performance remain untested.

## Phase 6: simulator UI and training — implemented, generation pending in Unity

- Added a non-overwriting **Generate UI** editor command for a simulator hub with eight aircraft, four environments, nine exercises and saved graphics, audio, camera and shake settings. It copies generated aircraft prefabs into Resources for runtime selection when those prefabs exist.
- Added a runtime flight session with scene loading, aircraft spawning, keyboard/touch/Bluetooth input, five-mode camera controls, telemetry HUD, pause/crash/restart controls, and controller selection. Existing calibration and channel-monitor scenes remain available from the hub.
- Added virtual training for takeoff, hover, landing, checkpoints, obstacle avoidance, FPV, fixed-wing runway exercises and free flight. Duration, checkpoints, crashes and landing error save to PlayerPrefs.
- Added procedural original motor, propeller-like, wind, ambient, collision and UI audio. These clips are generated in memory at runtime.
- Later recheck generated the simulator hub and copied all eight runtime aircraft prefabs in an isolated Unity 5.6.5f1 copy; the UI asset validator passed. UI layout, prefab loading in Play Mode, audio, training and Android behavior remain untested.

## Phase 7: editor generation validated in 5.6.5f1; Android build pending

- Parsed all 45 Unity C# source files with a C# 6 parser: zero syntax errors. Re-ran seven Java and four C# packet cases successfully. This does not verify Unity type/API binding or runtime behavior.
- Fixed aircraft visual rig input binding after runtime prefab spawn. Reduced low/medium graphics cloud visibility and far clipping distance; performance benefit is unmeasured.
- Added **Validate Project** preflight for generated scenes, runtime aircraft prefabs, Android plugin, manifest, API 24, ARMv7 and landscape; added **Build Android APK** menu command that preserves an existing APK.
- Unity **5.6.5f1** and Blender **5.3.1** are installed. The project requires **5.6.7f1**. After Unity activation, an isolated 5.6.5f1 batch import compiled without script errors. Aircraft, environment, UI, controller, touch and prototype generators completed; their asset validators and the full project validator passed. Generated files and metadata were copied into the workspace without replacing existing files. The installed editor has no Android playback module, so no APK was built or profiled.

## Current next step

Open the generated project in the required Unity 5.6.7f1 editor and resolve any version-specific import errors. Run Play Mode acceptance tests, install compatible Android build support, use **Build Android APK**, and profile on Android 7 ARMv7 hardware. Blender 5.3.1 is available for optional asset work; the current Unity procedural pipeline remains the project source.

## Latest task: graphics selection and device-free test path

- The hub now names Low/Medium/High pixel presets and the flight HUD shows the active choice. Presets request 640 x 360, 960 x 540, or 1280 x 720 in player builds, and adjust texture mip level and anisotropic filtering in addition to the existing environment settings.
- Documented a Unity Play Mode route through Simulator Hub using keyboard or touch without a Bluetooth device.
- C# 6 syntax check passed for 45 files. Unity Play Mode, display resolution on Android, visual quality and FPS were not measured in this task.
- Arduino simulator packet sender remains present. PIC-specific firmware requires the actual PIC board, oscillator and pin mapping; no PIC program is claimed complete.

## Git line-ending warning

- Expanded `.gitattributes` to preserve LF for repository text files under Windows Git settings, including C# and Unity `.meta` files. Common binary formats are excluded. Verified Git resolves `eol: lf` for the reported files and diff output no longer shows the line-ending warning; no Unity source behavior changed. Git staging was not attempted because the repository index is read-only in this environment.

## Latest task: licensed visual model library

- Downloaded six CC0 civilian drone, aircraft and scenery FBX assets with 2048 x 2048 diffuse and normal textures into separate `Assets/ThirdParty` folders. Source pages and SHA-256 hashes are recorded in `Documentation/ASSET_LICENSES.md`.
- Added a non-overwriting Unity editor command that creates six Standard material visual preview prefabs. An isolated Unity 5.6.5f1 batch import compiled with zero C# errors and created all six previews. The required 5.6.7f1 editor and visual Play Mode inspection remain untested.
- Downloaded a seventh drone source with three LODs, but its KTX2 textures did not decode; it remains outside Unity in `SourceAssets/ThirdParty`.
- These new static visuals are not yet connected to flight simulation, moving aircraft parts or environment scene placement. Android 7 appearance and 30 FPS performance remain unmeasured.

## Latest task: runtime visual integration

- Added Resources copies of the six licensed visual prefabs and a runtime visual replacement component. On Medium and High, the hub flight session displays downloaded CameraDrone, SurveyDrone or VtolDrone meshes on the existing simulated aircraft bodies; the city and airport replace selected procedural building, hangar and tower renderers while keeping their colliders. Low restores the original visuals. New installs default to Medium; saved settings remain.
- Isolated Unity 5.6.5f1 batch import compiled with zero C# errors and generated six runtime prefab copies. An editor scene validation found one camera drone and two city buildings in ModernCity, one survey drone, three hangars and one control tower in CivilianAirport, and verified Medium/Low/Medium detail toggling. Required Unity 5.6.7f1, interactive Play Mode, model orientation, static rotor appearance and Android 7 performance remain untested.
