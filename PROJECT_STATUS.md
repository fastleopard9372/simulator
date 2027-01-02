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
- Added simulator-only Arduino firmware. PIC18F2550 and STM32 firmware was added later; see the newest task at the end of this file.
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

1. Write `CONTROLLER=RC` in `Assets/StreamingAssets/simulator.env` and connect the real remote control to a Windows computer. This tests it in the Unity Editor, without a phone.
2. Open the project in Unity 5.6.7f1 with Android build support, run **Validate Project** and **Build Android APK**, and test on the Android 7 ARMv7 phone: frame rate, memory and the Bluetooth connection. If it is too slow, choose **Low** in the settings.

See the newest task at the end of this file.

## Latest task: graphics selection and device-free test path

- The hub now names Low/Medium/High pixel presets and the flight HUD shows the active choice. Presets request 640 x 360, 960 x 540, or 1280 x 720 in player builds, and adjust texture mip level and anisotropic filtering in addition to the existing environment settings.
- Documented a Unity Play Mode route through Simulator Hub using keyboard or touch without a Bluetooth device.
- C# 6 syntax check passed for 45 files. Unity Play Mode, display resolution on Android, visual quality and FPS were not measured in this task.
- Arduino simulator packet sender remains present. PIC and STM32 programs were added later; see the newest task at the end of this file.

## Git line-ending warning

- Expanded `.gitattributes` to preserve LF for repository text files under Windows Git settings, including C# and Unity `.meta` files. Common binary formats are excluded. Verified Git resolves `eol: lf` for the reported files and diff output no longer shows the line-ending warning; no Unity source behavior changed. Git staging was not attempted because the repository index is read-only in this environment.

## Latest task: licensed visual model library

- Downloaded six CC0 civilian drone, aircraft and scenery FBX assets with 2048 x 2048 diffuse and normal textures into separate `Assets/ThirdParty` folders. Source pages and SHA-256 hashes are recorded in `Documentation/ASSET_LICENSES.md`.
- Added a non-overwriting Unity editor command that creates six Standard material visual preview prefabs. An isolated Unity 5.6.5f1 batch import compiled with zero C# errors and created all six previews. The required 5.6.7f1 editor and visual Play Mode inspection remain untested.
- Downloaded a seventh drone source with three LODs, but its KTX2 textures did not decode; its unused files were later removed.
- These new static visuals are not yet connected to flight simulation, moving aircraft parts or environment scene placement. Android 7 appearance and 30 FPS performance remain unmeasured.

## Latest task: runtime visual integration

- Added Resources copies of the six licensed visual prefabs and a runtime visual replacement component. The hub flight session displays downloaded CameraDrone, SurveyDrone or VtolDrone meshes on the existing simulated aircraft bodies; the city and airport replace selected procedural building, hangar and tower renderers at Medium and High while keeping their colliders. Low retains the downloaded aircraft and uses lighter scenery. New installs default to Medium; saved settings remain.
- Isolated Unity 5.6.5f1 batch import compiled with zero C# errors and generated six runtime prefab copies. An editor scene validation found one camera drone and two city buildings in ModernCity, one survey drone, three hangars and one control tower in CivilianAirport, and verified Medium/Low/Medium detail toggling. Required Unity 5.6.7f1, interactive Play Mode, model orientation, static rotor appearance and Android 7 performance remain untested.

## Latest task: downloaded-only catalog and asset cleanup

- Hub aircraft options now cycle only Camera Drone, Survey Aircraft and VTOL with downloaded visuals. Environment options are Modern City and Civilian Airport. Checkpoint and FPV exercises that require the removed Training Center are no longer offered. The five app build scenes are Simulator Hub, City, Airport, Controller Lab and Touch Test.
- Removed 67 unused generated asset files and their metadata: five retired aircraft sets, the Countryside and Training Center scenes, their dedicated terrain/road/river meshes, the unused training gate and country water material. An additional unusable recon source was removed. The three original aircraft physics prefabs and shared geometry remain because they are still used. Country and Training theme materials/textures remain because City/Airport props reference them; Unity's dependency audit found 22 such references.
- The six downloaded visuals remain selectable during flight. Low graphics keeps the downloaded aircraft at reduced texture quality and uses lightweight environment visuals. Medium/High show the downloaded city and airport scenery.
- An isolated Unity 5.6.5f1 copy passed project, environment, UI and integration validators after pruning. The City/Airport scene menus were cleaned, and Setup Project was verified with only the five intended build scenes. Interactive Play Mode, exact 5.6.7f1 and Android performance remain untested.

## Latest task: spinning propellers on downloaded aircraft

- Cause: each downloaded aircraft FBX is one fused mesh, and its visual replaced the animated procedural rotors. Added `FusedRotorSplitter`, which cuts the blades out at load time and drives them with the existing `AircraftMovingPart`. FBX files, prefabs and physics are unchanged. The cut positions are measured per model and must be re-measured if a model is replaced.
- Isolated Unity 5.6.5f1 Play Mode run in City and Airport: Camera Drone 4/4, Survey Aircraft 1/1 and VTOL 5/5 propellers rotated at 60% throttle and stayed still at zero throttle. Screenshots of each aircraft were inspected. Unity 5.6.7f1 and Android remain untested.
- Replaced by the next task: `FusedRotorSplitter` was removed together with the downloaded aircraft visuals.
- Open, found in the same run (the City spawn is fixed in the next task): with no input, all three aircraft fall from the 12 m City spawn and crash in 1.5-1.8 s, which stops the motors. W / stick-up pitches the Camera Drone nose up and moves it backward. The VTOL uses fixed-wing physics and has no vertical lift. None of these were changed.

## Latest task: new aircraft, real surfaces, launch pads, coordinates and game interface (2026-12-31)

- **Aircraft:** three original Blender models with separate named materials replace the downloaded ones. Propellers, ailerons, elevators, rudders, gimbals and lights move.
- **Surfaces:** City and Airport have textured roads, grass, runway, facades and sky. Three causes made them look plain before: scenery used flat colours only, ambient light was black because the code set a value that Unity ignores in that lighting mode, and the downloaded models had no roughness or metal maps.
- **Start on the ground:** each scene has a launch pad. After a crash, tipping over, leaving the area or an empty battery, RESTART or R puts the aircraft back on the pad with a full battery. The motors wait until the throttle is lowered.
- **Coordinates:** latitude and longitude are typed in the menu and belong to the launch pad. The flight screen shows the current position and a map with a coordinate grid. The map button or M shows and hides it.
- **Interface:** new main menu, loading screen, flight screen, pause menu, settings and Controller Setup. Touch Test is no longer in the menu or the build list; its scene file remains.
- **Physics:** aeroplanes roll on the ground (new low-friction material on their collider) and climb steadily instead of shooting upwards (`wingAngleEffect` in the flight profile; 0 gives the old behaviour).
- **Editing by hand:** `HOW_TO_EDIT.md`, Blender and Photoshop sources in `Tools/AircraftModels`, and menus that keep edited files. The scripts `LicensedVisualIntegration`, `FusedRotorSplitter`, `SimulatorUiFactory` and `SimulatorSplash` were replaced and removed.
- **Backup:** `Backup/before_2026-12-31.zip` holds the previous version of every changed file.
- **Git:** this version and all earlier uncommitted changes (the removed aircraft, scenes and textures listed above) are committed together on 2026-12-31.
- **Tested** in isolated copies with Unity 5.6.5f1; details are in `Documentation/TEST_RESULTS.md`. Unity 5.6.7f1, an APK, frame rate on the phone, touch on a real screen and Bluetooth hardware remain untested.
- **Open:** the pitch direction and the missing vertical takeoff of the VTOL Plane are solved in the next task. The downloaded CameraDrone, SurveyDrone and VtolDrone files and `Assets/Resources/VisualUpgrades` are unused but still in the project. No scene has checkpoints, so those two exercises are not offered.

## Latest task: real controls, effects, realistic aircraft, finer map grid and all controller programs (2026-12-31)

- **Controls:** the sticks work like those of a real remote control. Forward is forward. A drone with released sticks brakes, holds its place and keeps its height, also in wind. The VTOL Plane takes off vertically and changes to forward flight. Aeroplanes have an autopilot for height and clean turns. Three flight modes each; see `README.md`.
- **Keys:** the left hand (W A S D) climbs and turns, the right hand (arrow keys) moves. **Settings > Keyboard** swaps the two (removed again in the newest task). Both sticks are shown on the screen.
- **Belly camera:** works like a gimbal. Its picture stays level, and T and G tilt it from straight ahead to straight down.
- **Real controller:** buttons act at once instead of being smoothed, and the measured centre of the throttle stick is used.
- **Effects:** dust under the propellers, wheel smoke, crash smoke, vibration, camera shake, propeller blades that turn into a blurred disc, flashing lights, and new sound files.
- **Aircraft:** all three models and their paint were made again with panel gaps, screws, rivets, warning texts, bare metal, carbon, dirt and scratches. They mirror the ground and buildings around them.
- **Map:** a thin grid line every 0.0001 degrees (11 m) and bold lines with coordinates.
- **Controller programs:** complete programs for Arduino, PIC18F2550 and STM32F103C8 in `Firmware`, with ready `.hex` files for the PIC and the STM32. The earlier Arduino program could not work: it ended every line with a character that the simulator refuses, and it sent more than twice as much as 9600 baud can carry.
- **Tested** in isolated copies with Unity 5.6.5f1 and with chip simulators; details are in `Documentation/TEST_RESULTS.md`.
- **Not tested:** Unity 5.6.7f1, an APK, frame rate on the phone, touch on a real screen, the real boards and Bluetooth modules, Microchip XC8, STM32CubeIDE, Keil and Photoshop.
- **Earlier version:** git commit `d19fa03` holds every changed file as it was before this task.
- **Open:** the downloaded CameraDrone, SurveyDrone and VtolDrone files and `Assets/Resources/VisualUpgrades` are unused but still in the project. No scene has checkpoints, so those two exercises are not offered.

## Latest task: settings file for the controller, large world, weather and mountains (2026-12-31)

- **Settings file:** `Assets/StreamingAssets/simulator.env` chooses the controller, and only the interface for this controller is shown. `RC` is the finished product; `KEYBOARD` and `TOUCH` are only for testing. The file also sets camera, weather, wind and time at the start, and which parts of the flight screen are shown. The file is delivered with `KEYBOARD`.
- **Remote control:** connects by itself in the menu and during the flight. It now also works on a Windows computer and in the Unity Editor, over a COM port. The switches are checked before take-off. After a lost signal a flight goes on by itself.
- **World:** one world of 20 x 20 km with city, old town, suburbs, factories, villages, airport, river, lakes, fields and forests, and snowy mountains all around. It is loaded around the aircraft. Distant parts get simpler but do not disappear.
- **Buildings:** 72 new models in real size with real floors, windows, shops and roofs, in 33 city blocks with cars, trees and lamps.
- **Weather:** clear, cloudy, windy, rain, wet and snow, by day, at sunset and at night. Wet and snow-covered ground, drops on the camera, wind that pushes the aircraft, and batteries that last shorter in the cold.
- **Camera:** a flight starts with the picture of the aircraft's own camera, held level by its gimbal.
- **Editing by hand:** Blender files in `Tools/WorldModels`, city blocks as prefabs, the city as one map picture, the land with the Unity terrain brushes. See `HOW_TO_EDIT.md`.
- **Tested** in isolated copies with Unity 5.6.5f1; details are in `Documentation/TEST_RESULTS.md`.
- **Not tested:** Unity 5.6.7f1, an APK, frame rate on the phone, touch on a real screen, a real remote control and real Bluetooth modules.
- **Earlier version:** git commit `6516d40` holds every changed file as it was before this task.
- **Open:** the app no longer uses these files (69 MB). They are still in the project: `CameraDrone`, `SurveyDrone`, `VtolDrone`, `AircraftHangar`, `CityBuilding`, `ControlTower` and `Surfaces` in `Assets/ThirdParty`, `Assets/Resources/VisualUpgrades`, and the folder `Environment` in `Assets/Prefabs`, `Assets/Materials`, `Assets/Textures` and `Assets/Models`. No scene has checkpoints, so those two exercises are not offered.

## Latest task: fewer choices on the screens (2026-12-31)

- **Removed:** the row **Keyboard** in the settings and in the pause menu, and the boxes **Training** and **Keyboard / Only for testing** in the main menu. What the settings file decides is no longer offered as a choice on the screen.
- **Keys:** always like the hands on a remote control: W and S climb and sink, A and D turn, the arrow keys move.
- **Training:** every flight begins with the takeoff exercise. The new line `TRAINING` in `simulator.env` can choose another one, or none with `FREE`. `SHOW_TRAINING=OFF` hides the exercise during the flight.
- **Main menu:** the weather stands beside the launch pad position. With `CONTROLLER=RC` the box for the connection of the remote control is still there (a small sign since the newest task).
- **Mistakes in the settings file:** the menu shows a message before the flight, now also for the lines `CAMERA` and `TRAINING`.
- **Crash message:** its text has room for two lines. Before, it touched the title and the RESTART button.
- **Tested** in isolated copies with Unity 5.6.5f1, at the end in a fresh copy of this project; details are in `Documentation/TEST_RESULTS.md`.
- **Not tested:** keys pressed by hand, Unity 5.6.7f1, an APK, the phone, a real touch screen, a real remote control and real Bluetooth modules.
- **Earlier version:** git commit `a3fe73d` holds every changed file as it was before this task.
- **Open:** the 69 MB of unused files listed in the task before are still in the project. No scene has checkpoints; `HOW_TO_EDIT.md` explains how to add them.

## Latest task: choosing an aircraft, small sign for the remote control (2026-12-31)

- **Choosing an aircraft:** the main menu shows a card with a picture and a name for every aircraft, like the cards of the locations. One press chooses it. The two arrows and the number "1 / 3" are gone.
- **Aircraft in the menu:** it stands larger and in the middle of the free space, on the last launch pad, so no other pad is behind it. A finger or the mouse turns it. The camera keeps every aircraft inside the free space.
- **Remote control:** the wide box in the main menu is now a small sign: `RC` with signal bars, as on the flight screen. A red cross means no signal. Pressing the sign opens Controller Setup, where the port and the reason stand. A mistake in `simulator.env` gives one line of text, only while the mistake is there.
- **Pictures:** `Assets/Resources/Aircraft/Pictures`. The new menu **UAV Simulator > Take Picture Of Selected Aircraft** takes them. The main menu makes the card of a new aircraft by itself; see `HOW_TO_EDIT.md`.
- **Tested** in isolated copies with Unity 5.6.5f1, at the end in a fresh copy of this project; details are in `Documentation/TEST_RESULTS.md`.
- **Not tested:** Unity 5.6.7f1, an APK, the phone, a real touch screen, a real remote control and real Bluetooth modules.
- **Earlier version:** git commit `19fbf1a` holds every changed file as it was before this task.
- **Open:** the 69 MB of unused files listed two tasks before are still in the project.

## Latest task: a crash is a failure, no exercise box (2026-12-31)

- **Crash:** the message is now **FLIGHT FAILED** with the reason: the impact was too fast, or the aircraft fell into the water. Before, "Exercise complete" could stand next to "CRASHED".
- **Exercise box:** hidden on the flight screen, together with the message "EXERCISE COMPLETE". `SHOW_TRAINING=ON` in `simulator.env` shows both again. A crash then makes the exercise failed until the restart.
- **Tested** in isolated copies with Unity 5.6.5f1; details are in `Documentation/TEST_RESULTS.md`.
- **Not tested:** Unity 5.6.7f1, an APK, the phone, a real remote control.
- **Earlier version:** git commit `c60fee3` holds every changed file as it was before this task.
- **Open:** two small faults in the sound. The wind goes on in the pause menu, and the sound `Ready` is never played.

## Latest task: faster, fewer buildings and trees, plain map (2026-12-31)

- **Fewer things:** the city is smaller and has more parks. 4,003 houses instead of 10,056, 42,586 plants in the city instead of 162,541, and 42 trees on a field of forest instead of 105. The size of the world, the mountains and the airport are the same.
- **Loading:** the world is built once and kept between the menu and the flights. The parts of the city are joined in a faster way.
- **Flight screen:** it read the stored stick layout 43 values at a time, twice in every picture. Now it reads it once. Grid and compass are drawn again only when needed.
- **Map:** pressing it changes between the picture of the land and one plain colour. Pressing the strip at its top changes its size.
- **Smaller program:** `VisualUpgrades` (old models that nothing uses) was moved from `Assets/Resources` to `Assets/ThirdParty`, because Unity packs everything in `Resources` into the app. Nothing was deleted.
- **New menu:** **UAV Simulator > World > Thin Out Trees In Selected Blocks**. See `HOW_TO_EDIT.md`.
- **Tested** in isolated copies with Unity 5.6.5f1; numbers before and after are in `Documentation/TEST_RESULTS.md`.
- **Not tested:** Unity 5.6.7f1, an APK, the phone. Frame rate and loading time on the phone are not known.
- **Earlier version:** git commit `c60fee3` holds every changed file as it was before this task and the task before. Both are in commit `7bc5c96`.
- **Open:** the 69 MB of unused files are still in the project, but no longer in the app. Two small faults in the sound: see the task before.

## Latest task: new README (2026-12-31)

- **README:** shorter and in a new order: pictures, quick start, how to fly, settings file, remote control, features, Android build, problems, folders, documents. It now has one table with the same controls for remote control, keyboard and touch.
- **All functions:** the README lists every function of the menu, flight, cameras, flight screen, weather, sound, exercises, remote control and Unity tools. The list was made from the scripts.
- **Pictures:** four screenshots of the simulator in `Documentation/Pictures`. They are not part of the app.
- **Checked:** every link in the README leads to an existing file or section. No scene or setting was changed.
- **Pause menu with `TOUCH`:** the help text now says that touching the map changes its background and touching its top strip changes its size. Tested in an isolated copy with Unity 5.6.5f1.
- **Open:** the onboard camera tilts up and down, but does not turn left and right. Touch cannot tilt it.

## Latest task: turning the camera, Onboard view for every aircraft (2026-12-31)

- **Turning the camera:** up, down, left and right, in the views Onboard and FPV. Remote control: hold CAMERA and move the right stick; a short press brings a turned camera back to the front. Keyboard: T, G, F, H, and V for the front. Touch: drag the picture, tap twice for the front.
- **Angle:** the scale at the left edge shows `L` or `R` with the degrees while the camera is turned. The camera of the aircraft model turns too.
- **Start view:** all three aircraft now start with Onboard, as on a real drone or unmanned aeroplane. The Survey Plane started with FPV before. Its **Belly view** was moved in front of the nose wheel.
- **Firmware:** not changed. The three controller programs already send everything that is needed.
- **Tested** in isolated copies with Unity 5.6.5f1; details are in `Documentation/TEST_RESULTS.md`.
- **Not tested:** keys pressed by hand, Unity 5.6.7f1, an APK, the phone, a real touch screen, a real remote control.
- **Earlier version:** git commit `3ac9e96` holds every changed file as it was before this task.

## Latest task: picture of a real camera (2026-12-31)

- **Onboard and FPV** now look like the video of a real camera: lens, automatic exposure, glare of the sun, noise, motion blur, drops in rain and snow, and a weak video link far from the launch pad (blocks in Onboard, lines and snow in FPV).
- **Camera values** on the flight screen: ISO, shutter time, lens and zoom, and a small cross in the middle.
- **Settings file:** `CAMERA_EFFECTS=OFF` gives the clean picture, `SHOW_CAMERA=OFF` hides the camera values.
- **Low graphics** leaves out noise, colour fringes and motion blur.
- **By hand:** the sliders of the materials `OnboardPicture` and `FpvPicture`; see `HOW_TO_EDIT.md`.
- **README:** the pictures of the Onboard camera and of the snow are new.
- **Tested** in isolated copies with Unity 5.6.5f1, at the end in a fresh copy of this project; details are in `Documentation/TEST_RESULTS.md`.
- **Not tested:** Unity 5.6.7f1, an APK, the phone. The effect covers the whole screen, so the frame rate on the phone must be measured.
- **Earlier version:** git commit `09e219a` holds every changed file as it was before this task.

## Latest task: inertia of the camera, guide for changing the code (2026-12-31)

- **Onboard camera:** it follows a quick turn of the aircraft a moment later and settles softly. When the aircraft changes its lean quickly, the horizon tips by about 1 degree for a moment. Turning the camera with the stick starts and stops softly.
- **FPV:** fixed to the aircraft, so it has no delay.
- **Camera shake off** in the settings keeps the horizon exactly level.
- **New guide:** `Documentation/CAMERA_AND_FLIGHT_CONTROL.md` explains the camera and flight code, with 29 examples to change by hand.
- **Tested** in isolated copies with Unity 5.6.5f1, at the end in a fresh copy of this project; details are in `Documentation/TEST_RESULTS.md`.
- **Not tested:** Unity 5.6.7f1, an APK, the phone, a real remote control.
- **Earlier version:** git commit `fdc258f` holds every changed file as it was before this task.

## Latest task: less memory, fewer trees and buildings, flight mode hidden (2026-12-31)

- **Memory:** pictures need 147 MB instead of 289 MB, models 68 MB instead of 88 MB (Medium graphics, Unity editor on a PC). Only the sky in use is loaded, the five largest pictures have 2048 x 2048 points, and the shadow map of the aircraft is smaller.
- **Fewer trees and buildings:** 453,911 trees in the woods instead of 1,054,865, 24,886 trees and hedges in the city instead of 42,586, and 3,468 buildings instead of 4,003. More blocks are small parks.
- **One world for both locations:** kept. It is in the memory only once, and the second location starts as fast as the first.
- **Flight mode:** no longer on the flight screen; `SHOW_MODE=ON` shows it again. `FLIGHT_MODE` can fix one mode. `STICK_MODE` chooses the stick of the throttle, and its row in the settings page and its button in Controller Setup are hidden. With an empty `STICK_MODE` they come back.
- **Moved:** the sky pictures are now in `Assets/Resources/Sky`.
- **Tested** in isolated copies with Unity 5.6.5f1, at the end in a fresh copy of this project; details are in `Documentation/TEST_RESULTS.md`.
- **Not tested:** Unity 5.6.7f1, an APK, the phone (memory, loading and frame rate), a real remote control.
- **Earlier version:** git commit `0db4959` holds every changed file as it was before this task.

## Latest task: no wind at the start; cameras, aircraft, trees and buildings in the settings file (2027-01-02)

- **Wind:** `WIND=0` is the first value. Wind 0 now also has no gusts, and another time of day no longer brings the usual wind back. Choosing another weather in a menu still brings the wind of that weather.
- **`CAMERA_VIEWS`:** the views that the camera button goes through. `CAMERA` is the first one. With only one view the camera button is hidden.
- **`AIRCRAFT`:** the aircraft that the menu shows. One, two or three cards fill the whole width of the panel, and the whole aircraft stays visible.
- **`TREES`, `BUILDINGS`:** 0 to 100 percent. Parks take the place of missing buildings. A running program builds the world again after a change. Hedges stay whole and go away only at 0.
- **Baked again:** the blocks in `Assets/World/Baked`, because every tree now has a fixed number that decides when it is left out.
- **Tested** in isolated copies with Unity 5.6.5f1, at the end in a fresh copy of this project; details are in `Documentation/TEST_RESULTS.md`.
- **Not tested:** Unity 5.6.7f1, an APK, the phone, a real remote control.
- **Earlier version:** git commit `fa19c9d` holds every changed file as it was before this task; the wind change is already in `d601541`.
