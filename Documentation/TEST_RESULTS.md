# Test results

| Check | Result | Evidence |
|---|---|---|
| Workspace inspection | Passed | Workspace was empty before Phase 1. |
| Unity 5.6 API documentation review | Passed | Checked API 24 enum, Android target device and persistent event listener against versioned Unity documentation. This is a static compatibility check only. |
| Editor configuration validator | Passed in 5.6.5f1 | Full project validator passed after isolated generation and setup. Required 5.6.7f1 remains untested. |
| Unity 5.6 compilation | Passed in 5.6.5f1 | Isolated batch import produced Assembly-CSharp and Assembly-CSharp-Editor without compiler errors. Required 5.6.7f1 remains untested. |
| Scene generation | Passed in 5.6.5f1 | Eleven scenes generated in an isolated copy and copied to the workspace. Required 5.6.7f1 import remains untested. |
| Main menu Play Mode | Not tested | No interactive Play Mode test performed. |
| Keyboard input and physics | Not tested | No interactive Play Mode test performed. |
| Android APK build and launch | Not tested | Installed editor has no Android playback module. |
| Aircraft and environment runtime acceptance | Not tested | Requires Unity Play Mode and Android hardware. |
| Phase 2 Java SPP plugin compilation | Passed | `Tools/Bluetooth/BuildPlugin.ps1` completed with JDK 17 and Android API 36 stubs, producing a Java 7 JAR. This is not an API 24 or Unity build. |
| Phase 2 packet validation | Passed | `PacketTest.java`: 7 valid/invalid packet cases passed. |
| Phase 2 C# packet parsing | Passed | `dotnet run --project Tools/Bluetooth/PacketSmoke.csproj`: 4 packet cases passed. This does not compile against Unity assemblies. |
| Java bytecode target | Passed | `javap` reported major version 51 (Java 7) for the SPP JAR. |
| Phase 2 Unity C# compilation and scene generation | Passed in 5.6.5f1 | Controller Lab and Touch Test scene generators completed in an isolated copy; Play Mode and device behavior remain untested. |
| Android 7 SPP connection, reconnection and signal loss | Not tested | No target device or paired module tested. |
| Calibration UI, eight-channel monitor and touch sticks | Not tested | Require Unity Play Mode and device checks. |
| Phase 3 source structure review | Passed | Confirmed distinct Rigidbody flight components, shared input manager references, non-overwriting scene/profile generation, and legacy API usage in source. Static check only. |
| Multirotor/fixed-wing Unity compilation | Passed in 5.6.5f1 | Unity batch import compiled the scripts. Play Mode physics remains untested. |
| Prototype scene generation and Play Mode | Partial | Both prototype scenes generated in 5.6.5f1; Play Mode untested. |
| Keyboard/Bluetooth flight response | Not tested | Requires Unity Play Mode and paired SPP hardware for Bluetooth. |
| Camera, collision, crash and reset | Not tested | Requires Unity Play Mode. |
| Phase 4 source structure | Passed | Checked eight aircraft identifiers, three LOD setup, non-overwriting prefab creation and balanced source braces. Static check only. |
| Phase 4 Unity compilation and asset generation | Passed in 5.6.5f1 | Eight aircraft prefabs, 32 texture maps and 15 shared mesh assets generated in an isolated copy. |
| Eight prefab geometry, UVs, textures and LOD counts | Passed in 5.6.5f1 | Aircraft validator logged eight LOD triangle counts within its targets and found meshes, UVs and textures. Visual inspection remains open. |
| Moving components, lights and pivots | Not tested | Requires Unity Scene view and Play Mode. |
| Android draw calls, triangles and memory | Not tested | Requires target device profiling. |
| Phase 5 source structure | Passed | Confirmed four scene names, shared module generation, UV terrain mesh, colliders, weather presets and non-overwriting scene paths in source. Static check only. |
| Phase 5 Unity compilation and scene generation | Passed in 5.6.5f1 | Four scenes generated; environment asset validator passed. Visual and collision testing remains open. |
| City, airport, countryside and training visuals | Not tested | Scenes must be generated and inspected in Unity. |
| Ground/building/obstacle collisions | Not tested | Requires Unity Play Mode. |
| Weather, lights, graphics and scene switching | Not tested | Requires Unity Play Mode and Android device. |
| Android FPS, draw calls, triangle count and memory | Not tested | No target device profiling performed. |
| Phase 6 source structure | Passed | Checked hub generator, eight runtime prefab names, four scene names, nine exercises, settings persistence and runtime UI references. Static check only. |
| Phase 6 Unity compilation and UI generation | Passed in 5.6.5f1 | SimulatorHub and eight runtime prefabs generated; UI asset validator passed. Play Mode remains untested. |
| Aircraft/environment selection and runtime prefab loading | Not tested | Requires generated assets and Unity Play Mode. |
| Flight HUD, camera, touch, Bluetooth and pause flows | Not tested | Requires Unity Play Mode and Android hardware for Bluetooth. |
| Audio, training scoring and local result saving | Not tested | Requires Unity Play Mode. |
| Phase 7 C# 6 syntax parse | Passed | `dotnet run --project Tools/Validation/SourceSyntax.csproj -- Assets`: 45 source files, zero syntax diagnostics. Unity type/API binding was not checked. |
| Phase 7 Java packet tests | Passed | `java -cp Tools/Bluetooth/build PacketTest`: seven cases passed using existing compiled test classes. |
| Phase 7 C# packet tests | Passed | `dotnet run --project Tools/Bluetooth/PacketSmoke.csproj`: four cases passed. |
| Phase 7 Unity compilation and project validator | Passed in 5.6.5f1 | After activation, isolated batch import and full project validator passed. Required 5.6.7f1 remains untested. |
| Blender executable | Passed | Blender 5.3.1 printed its version. No FBX export or Unity import test was performed. |
| Phase 7 Android APK build | Not tested | Unity 5.6 Android build support unavailable locally; no APK was produced. |
| Phase 7 Android FPS, draw calls and memory | Not tested | No Android 7 ARMv7 target device profiling. |

No functional or performance acceptance criterion is marked passed without execution.

## Latest task

| Check | Result | Evidence |
| --- | --- | --- |
| C# 6 syntax after graphics changes | Passed | `dotnet run --project Tools/Validation/SourceSyntax.csproj -- Assets`: 45 files, zero errors. |
| Device-free keyboard or touch Play Mode | Not tested | Documented procedure; no interactive Unity Play Mode run in this task. |
| Low/Medium/High player resolution and FPS | Not tested | Requires player build and target hardware for performance claims. |
| PIC firmware | Done later | See the last section. |

## Licensed models task

| Check | Result | Evidence |
| --- | --- | --- |
| Downloaded model files | Passed | Six FBX files checked for FBX signature and hashed; six color maps measured at 2048 x 2048. |
| Geometry inspection | Passed | Blender 5.3 imported all six meshes; triangle counts recorded in `ASSET_LICENSES.md`. |
| Unity import and preview generation | Passed in 5.6.5f1 | Isolated batch import: zero C# compiler errors, six preview prefabs created. Required 5.6.7f1 remains untested. |
| Visual quality in scene / moving parts | Not tested | Requires scene inspection and integration; the downloaded FBX models are static. |
| Android FPS and memory | Not tested | Requires target hardware profiling. |

## Runtime model integration

| Check | Result | Evidence |
| --- | --- | --- |
| Unity compile and runtime prefab copies | Passed in 5.6.5f1 | Isolated batch import produced zero C# compiler errors and six Resources visual prefabs. |
| City and airport replacement anchors | Passed in 5.6.5f1 editor scene validation | Found one drone and two detailed buildings in ModernCity; one aircraft, three hangars and one control tower in CivilianAirport. |
| Medium/Low/Medium detail switch | Passed in 5.6.5f1 editor scene validation | Downloaded aircraft stayed active; detailed scenery became inactive at Low and active again at Medium. |
| Flight appearance and handling | Not tested | Interactive Play Mode and 5.6.7f1 remain to be checked. |
| Android 7 performance | Not tested | No hardware profiling. |

## Downloaded-only catalog cleanup

| Check | Result | Evidence |
| --- | --- | --- |
| Retired asset dependency audit | Passed in 5.6.5f1 | Unity reported 22 retained references to Country/Training theme materials and textures; those files were kept. |
| Retired generated asset cleanup | Passed | 67 unused files plus their `.meta` files removed after isolated validation. Selected aircraft physics assets remain. |
| Scene and build catalog | Passed in 5.6.5f1 | Removed two retired navigation buttons from each City/Airport scene. Setup Project retained Hub, City, Airport, Controller Lab and Touch Test in Build Settings. |
| Project, environment, UI, model integration checks | Passed in 5.6.5f1 | Isolated `UnityCatalogValidation.Run`: all checks passed after pruning. |
| Updated hub choices and aircraft visuals in Play Mode | Not tested | Requires interactive Unity Play Mode. |
| Downloaded aircraft propeller rotation | Passed in 5.6.5f1 Play Mode | Isolated run in City and Airport: 4/4, 1/1 and 5/5 propellers rotated at 60% throttle, none at zero throttle. 5.6.7f1 and Android untested. |
| City spawn with no input | Failed, fixed in the next task | All three aircraft fell from 12 m and crashed after 1.5-1.8 s. Flights now start on a launch pad. |
| Camera Drone pitch direction | Failed, fixed on 2026-12-31 | Full positive pitch (W / stick-up) raised the nose and moved the drone backward. See the last section. |

## New aircraft, surfaces, launch pads, coordinates and interface (2026-12-31)

All rows: Unity 5.6.5f1 in isolated copies on a Windows PC. Flights were flown by a test script in Play Mode.

| Check | Result | Evidence |
| --- | --- | --- |
| First opening of a copy of this project with its own Library | Passed | No compiler, shader or import errors. |
| C# 6 syntax | Passed | 64 files, 0 errors. |
| Start on the launch pad | Passed | Three aircraft in both locations rest on the pad without moving or crashing. |
| Takeoff | Passed | Camera Drone lifts off after 0.8 s; Survey Plane after 26-28 m; VTOL Plane after 36-38 m. |
| Moving parts | Passed | Every propeller, aileron, elevator, rudder and gimbal of the three aircraft moved. |
| Landing | Passed | Camera Drone landing exercise and runway landings of both aeroplanes completed without a crash. |
| Crash and restart | Passed | R and RESTART return the aircraft to the pad with a full battery; it flies again. Tipped over, left the area and battery empty are detected. |
| Interface | Passed | Menu choices, coordinate check, settings, flight, camera, map, touch ARM, pause, resume, crash message, restart and exit; 0 errors. |
| Screen shapes | Passed | 16:9, 16:10 and 4:3 screenshots inspected. |
| Coordinates | Passed | Compared with WGS84 from 89 S to 89 N: relative error below 0.000001. Date line, poles and typed text checked. |
| Graphics levels and time of day | Passed | Low, Medium and High, day, sunset and night screenshots inspected in both locations. |
| Controller Setup screen | Passed | Layout inspected and Back button works. Without hardware. |
| Menus keep hand edits | Passed | Edited material, prefab, flight screen, texture size and launch pad position survived a second run; it changed 0 files. |
| Blender and Photoshop sources | Passed, except Photoshop | Edited and new models reached Unity through `ExportToUnity.bat`. The PSD files were read by two other programs, not opened in Photoshop. |
| Steps for a new aircraft, location and checkpoints | Passed | The copied aircraft flew in the copied scene and completed two checkpoints. |
| Camera Drone pitch direction | Failed, fixed in the next section | W and stick-up moved it backward. |
| Unity 5.6.7f1, APK, phone frame rate, real touch screen, Bluetooth | Not tested | Not available on this PC. |

## Real controls, effects, aircraft and controller programs (2026-12-31)

### Simulator

All rows: Unity 5.6.5f1 in isolated copies on a Windows PC. Flights were flown by a test script in Play Mode.

| Check | Result | Evidence |
| --- | --- | --- |
| First opening of a copy of this project with its own Library | Passed | No compiler, shader or import errors. **Validate Project** passed. |
| C# 6 syntax | Passed | 71 files, 0 errors. |
| Start, takeoff, height hold and moving parts | Passed | Three aircraft in both locations. After the stick is released the height changes by at most 0.01 m in 2 s. Every propeller, control surface and gimbal moved. |
| Camera Drone handling | Passed | Climbs 3.8 m/s, flies 9.9 m/s forward with the stick forward, stops within 13.4 m, turns 89 degrees per second, holds its place in wind. |
| Survey Plane handling | Passed | Lifts off after 30 m, banks 46 degrees and keeps its height, does not fall out of the air with the throttle closed. |
| VTOL Plane handling | Passed | Lifts off vertically, reaches forward flight in 7 s and hovers again after 9 s. Lands 0.1 m from the centre of the pad. |
| Landing | Passed | Landing exercise and runway landing completed without a crash. Drone motors stop after landing. |
| Crash and restart | Passed | Crash, tipped over, left the area and battery empty are detected. After a restart the motors wait for the throttle stick. |
| Gimbal camera | Passed | Level within 0.01 degrees at 47 degrees of bank; tilts from 0 to 90 degrees; no jump during a full roll and a full loop. |
| Calibration | Passed | Buttons act with the first packet. A throttle that rests at 545 of 1000 gives exactly 50 %. |
| Effects | Passed | Dust, touchdown smoke, crash smoke and propeller discs appeared; pictures inspected at Medium and High. |
| Reflections | Passed | Low, Medium and High, day and night. No dark frame at any change. |
| Interface | Passed | Menu, settings, map, touch ARM, pause, resume, crash message, restart and exit; 0 errors. Pictures inspected at 1280 x 720, 1600 x 720 and 1024 x 768. |
| Menus keep hand edits | Passed | Edited material, prefab, flight screen, texture size and launch pad position survived; the second run changed 0 files. |
| Steps for a new aircraft and location | Passed | The copied aircraft flew in the copied scene. |
| Blender export | Passed | `ExportToUnity.bat` ran 15 times in a row with complete reports. The result equals the models in the project. |
| Photoshop files | Passed, except Photoshop | Read by another program; the picture differs from the PNG by at most 2 of 255. Not opened in Photoshop. |
| Unity 5.6.7f1, APK, phone frame rate, real touch screen, Bluetooth | Not tested | Not available on this PC. |

### Controller programs

Each program was built without warnings and ran in a simulator of its chip with moving sticks and switches. Every packet then went through both packet readers of the app, Java and C#.

| Board and speed | Result | Packets per second | Refused packets | Largest stick error |
| --- | --- | ---: | ---: | ---: |
| Arduino, 9600 baud | Passed | 16.6 | 0 | 0.1 % |
| Arduino, 57600 baud | Passed | 50.0 | 0 | 0.1 % |
| PIC18F2550, 9600 baud, no crystal | Passed | 16.7 | 0 | 0.0 % |
| PIC18F2550, 57600 baud, with crystal | Passed | 50.1 | 0 | 0.0 % |
| PIC18F2550, 57600 baud, no crystal | Passed | 50.1 | 0 | 0.0 % |
| STM32F103, 9600 baud | Passed | 16.7 | 0 | 0.1 % |
| STM32F103, 57600 baud | Passed | 50.0 | 0 | 0.1 % |
| STM32F103, 9600 baud, crystal broken | Passed | 16.5 | 0 | 0.1 % |
| Earlier Arduino program, for comparison | Failed | | all 86 | |

Compilers used: avr-gcc, SDCC and arm-none-eabi-gcc. Real chips, Bluetooth modules, Microchip XC8, STM32CubeIDE and Keil were not tested.

## Settings file, large world, weather and camera (2026-12-31)

All rows: Unity 5.6.5f1 in isolated copies on a Windows PC. Flights were flown by a test script in Play Mode.

| Check | Result | Evidence |
| --- | --- | --- |
| First opening of a copy of this project with its own Library | Passed | No compiler, shader or import errors. **Validate Project** passed. |
| C# 6 syntax | Passed | 102 files, 0 errors. |
| Settings file | Passed | `RC`, `KEYBOARD` and `TOUCH` each show only their own parts in the menu, during the flight and in the pause menu. A saved change acts during a flight. A wrong word is reported, a missing file gives `RC`. |
| Remote control | Passed, with a simulated remote control | A program on the computer sent the packets of the controller programs through the serial port code: search, connection, check of the switches, take-off, both sticks, flight modes, short and long CAMERA press, lost signal, continuing after one second, restart, Controller Setup. |
| Flights in the new world | Passed | Take-off, height hold, handling, landing, crash and restart of the three aircraft repeated in both locations. |
| Long flights | Passed | 9.2 km and 8.6 km at 60 m/s, 8.4 km at 90 m/s. There was land or city below the aircraft all the time. |
| Time for one frame in the editor on this PC | Measured | Usually 6 ms, 99 of 100 frames below 9.1 ms, slowest 25.6 ms. A phone is much slower; see the last row. |
| Flickering surfaces | Passed | City and airport compared from two almost equal places with the depth accuracy of a phone: only edges differ. Ten buildings with two roof faces at the same height were corrected. |
| Weather and time of day | Passed | Clear, cloudy, windy, rain, wet and snow by day, at sunset and at night. Pictures inspected in both locations. |
| Interface | Passed | Menu, settings, map, touch ARM, pause, crash message, restart and exit; 0 errors. |
| Steps of `HOW_TO_EDIT.md` | Passed | New city block, new location on a hill, Blender export with baking, deleted world files and scenes created again. The menus kept all existing files. |
| Without the old scenery and aircraft files | Passed | A copy without the 69 MB listed in `PROJECT_STATUS.md` passed the validation, the flights and the interface test. |
| Unity 5.6.7f1, APK, phone frame rate, real touch screen, real remote control and Bluetooth | Not tested | Not available on this PC. |

Work for the graphics chip, with all of the world in view:

| | Low | Medium | High |
| --- | --- | --- | --- |
| City, draw calls | 93-129 | 120-177 | 196-250 |
| City, triangles | 200,000-247,000 | 321,000-388,000 | 440,000-506,000 |
| Airport, draw calls | 155-162 | 170-176 | 201-207 |
| Airport, triangles | 200,000-203,000 | 223,000-232,000 | 319,000-335,000 |

## Fewer choices on the screens (2026-12-31)

All rows: Unity 5.6.5f1 in isolated copies on a Windows PC. Flights were flown by a test script in Play Mode.

| Check | Result | Evidence |
| --- | --- | --- |
| C# 6 syntax | Passed | 102 files, 0 errors. |
| Compilation and **Validate Project** | Passed | No compiler errors or warnings. |
| Nothing else changed on the screens | Passed | All values of the main menu and of the flight screen compared before and after. Different are only the removed parts, the places of the launch pad position and the weather, the renamed box of the remote control, the height of the settings window and the crash message. |
| Interface | Passed | Menu, settings, flight, pause, crash, restart and exit. Pictures inspected at 1280 x 720, 1600 x 720 and 1024 x 768 for `KEYBOARD`, `TOUCH` and `RC`. |
| `TRAINING` in the settings file | Passed | Every word, small letters and a change during the flight. Hover with an aeroplane becomes a takeoff. Two checkpoints placed in a scene were flown. |
| Wrong words | Passed | `CONTROLLER`, `WEATHER`, `CAMERA` and `TRAINING` are reported in the menu. The message disappears after the correction. |
| Remote control | Passed, with a simulated remote control | The same test as in the section above. |
| Flights | Passed | Take-off, moving parts, landing, crash and restart of the three aircraft; water, towers and hills; tours through city and airport; weather. |
| Fresh copy of this project | Passed | Import without errors, **Validate Project**, interface, settings file, remote control and flights. |
| Keys pressed by hand, Unity 5.6.7f1, APK, phone, real touch screen, real remote control and Bluetooth | Not tested | Not available on this PC, or needs a person at the keyboard. |

## Choosing an aircraft, small sign for the remote control (2026-12-31)

All rows: Unity 5.6.5f1 in isolated copies on a Windows PC. A test script pressed the buttons and flew the aircraft in Play Mode.

| Check | Result | Evidence |
| --- | --- | --- |
| C# 6 syntax | Passed | 105 files, 0 errors. |
| Compilation and **Validate Project** | Passed | No compiler errors. |
| Aircraft cards | Passed | Every card pressed in both places: frame, text, values and model belong together. With five aircraft the row can be dragged and the last card works. A card without a picture shows its name. |
| Aircraft stays in the free space | Passed | A whole turn of every aircraft measured on the screen at 1280 x 720, 1600 x 720, 2160 x 1080, 1200 x 620 and 1024 x 768. It touches neither the panel nor the edge. |
| Turning by hand | Passed, with simulated dragging | 30 % of the screen width turns the aircraft 90 degrees. It rests for 2 seconds, then turns on. |
| Sign of the remote control | Passed, with a simulated remote control | No signal, weak signal and full signal. Pressing it opens Controller Setup with port, packets and ARM. Hidden with `KEYBOARD` and `TOUCH`. |
| Mistakes in the settings file | Passed | One line of text, as wide as its words, also for a very long word. It disappears after the correction. |
| Flight screen | Unchanged | 13,106 values compared before and after, no difference. |
| **Take Picture Of Selected Aircraft** | Passed | Taken twice in a row after a new colour. Only this picture changes, and the open scene comes back. |
| Adding an aircraft and a location as `HOW_TO_EDIT.md` describes it | Passed | The copied aircraft got its card and its picture, and flew at the copied location. |
| Fresh copy of this project | Passed | Import, **Validate Project**, and twelve tests: interface, cards, settings file, remote control, flights of the three aircraft, tours through city and airport, camera tilt, weather. |
| Unity 5.6.7f1, APK, phone, real touch screen, real remote control and Bluetooth | Not tested | Not available on this PC. |

## A crash is a failure, no exercise box (2026-12-31)

All rows: Unity 5.6.5f1 in isolated copies on a Windows PC, flown by a test script in Play Mode.

| Check | Result | Evidence |
| --- | --- | --- |
| Crash on the ground, against a tower and into the river | Passed | **FLIGHT FAILED** with the right reason, motors off. |
| Exercise after a crash | Passed | Failed, also when it was complete before. It begins again after the restart. |
| Exercise box and its message | Passed | Hidden with `SHOW_TRAINING=OFF`. |
| Other endings: tipped over, left the area, battery empty, no RC signal | Passed | Messages as before. |
| Interface, settings file, flights of the three aircraft, simulated remote control | Passed | Seven tests, 0 errors. |
| Sound during a flight | Passed, with two faults | Recorded at the listener: motors follow the power. The wind goes on in the pause menu, and `Ready` is never played. |
| Unity 5.6.7f1, APK, phone, real remote control | Not tested | Not available on this PC. |

## Faster, fewer buildings and trees, plain map (2026-12-31)

All rows: Unity 5.6.5f1 in isolated copies on a Windows PC (i9-12900F, GTX 1660), graphics level Medium. The times are for this PC. **The phone was not measured.**

| Measured | Before | Now |
| --- | ---: | ---: |
| Houses in the world | 10,056 | 4,003 |
| Trees, bushes and hedges in the city | 162,541 | 42,586 |
| Trees in the woods | 2,604,722 | 1,054,865 |
| Points in one picture, launch pad in the city | 797,000 | 461,000 |
| Triangles in one picture, launch pad in the city | 496,000 | 327,000 |
| Drawing one picture at 1280 x 720, average of six places | 1.47 ms | 1.16 ms |
| Flight screen, script time for each picture | 1.13 ms | 0.04 ms |
| Memory waste of the flight screen for each picture | 13,190 bytes | 297 bytes |
| Meshes in the memory during a flight | 151 MB | 85 MB |
| Windows program: menu to first flight | 247 ms | 116 ms |
| Windows program: back to the menu | 295 to 363 ms | 177 to 214 ms |
| Windows program: first picture of the menu | 0.57 s | 0.52 s |
| Size of the Windows program | 247 MB | 175 MB |

| Check | Result | Evidence |
| --- | --- | --- |
| Pressing the map | Passed | Picture, plain colour, picture. The strip at the top still changes the size. |
| Interface at 1280 x 720, 1600 x 720 and 1024 x 768 | Passed | 0 errors. |
| Flights, tours, weather, camera tilt, sound, effects, simulated remote control, settings file | Passed | 0 errors. |
| Fast flight, 9 km at 60 to 90 m/s | Passed | No place without ground. Slowest picture 28.5 ms, before 30.0 ms. |
| **Thin Out Trees In Selected Blocks** | Passed | 27 trees became 19. Everything else stayed. |
| Fresh copy of this project | Passed | Import, **Validate Project**, C# syntax (106 files) and twelve tests, 0 errors. |
| Unity 5.6.7f1, APK, phone (frame rate and loading), real touch screen, real remote control | Not tested | Not available on this PC. |

## Turning the camera, Onboard view for every aircraft (2026-12-31)

Unity 5.6.5f1, isolated copies on a Windows computer.

| Check | Result | Evidence |
| --- | --- | --- |
| Onboard camera to the sides | Passed | 45, 90, 175 and -90 degrees reached within 0.1 degrees. Level within 0.01 degrees while the drone leans 28 degrees. |
| FPV camera | Passed | Turns 50 degrees, stops near 90 degrees. The angle scale is shown only while it is turned. |
| Remote control | Passed, with a simulated remote control | Hold CAMERA and move the right stick: the camera turns, the drone moves 0.1 m at most. A short press brings it back to the front. |
| Touch | Passed, with simulated fingers | Moving a finger turns the camera, two taps bring it back. Sticks, map and buttons still get their own touches. |
| Restart | Passed | The camera looks to the front again. |
| Start view | Passed | Camera Drone, Survey Plane and VTOL Plane start with Onboard. Pictures inspected: no wheel in front of the camera. |
| Fresh copy of this project | Passed | Import, **Validate Project**, C# syntax (107 files) and fifteen tests, 0 errors. |
| Keys pressed by hand, Unity 5.6.7f1, APK, phone, real touch screen, real remote control | Not tested | Not available on this PC, or needs a person at the keyboard. |

## Picture of a real camera (2026-12-31)

Unity 5.6.5f1, isolated copies on a Windows computer.

| Check | Result | Evidence |
| --- | --- | --- |
| Look of the picture | Passed | Pictures inspected: day, sunset, night, sun, rain, snow, looking up and down, far from the launch pad, Onboard and FPV. |
| Settings `CAMERA_EFFECTS` and `SHOW_CAMERA` | Passed | Both can be switched off. |
| Time for one picture at 1280 x 720 on this PC | Measured | 1.07 to 1.13 ms without the effects, 1.22 to 1.27 ms with them. This says nothing about the phone. |
| Fresh copy of this project | Passed | Import, **Validate Project**, C# syntax (110 files) and eighteen tests, 0 errors. |
| Unity 5.6.7f1, APK, phone (frame rate), real remote control | Not tested | Not available on this PC. |

## Inertia of the camera, guide for changing the code (2026-12-31)

Unity 5.6.5f1, isolated copies on a Windows computer.

| Check | Result | Evidence |
| --- | --- | --- |
| Quick turn of the drone, 88 degrees per second | Passed | Onboard is 9 to 12 degrees behind, and less than 0.3 degrees one second after the stop. |
| Quick change of the lean, drone and plane | Passed | The horizon tips 0.9 to 1.2 degrees, and at most 0.1 degrees when it is quiet again. |
| Quiet flight | Passed | At most 0.13 degrees behind. |
| FPV | Passed | No delay: 0.02 degrees. |
| Examples in `CAMERA_AND_FLIGHT_CONTROL.md` | Passed | Each of the 29 code pieces was found once in the scripts. With all changes together the project still compiles. How each change feels in flight was not tested. |
| Fresh copy of this project | Passed | Import, **Validate Project** and eighteen tests, 0 errors. |
| Unity 5.6.7f1, APK, phone, real remote control | Not tested | Not available on this PC. |

## Less memory, fewer trees and buildings, flight mode hidden (2026-12-31)

Unity 5.6.5f1, isolated copies on a Windows PC (i9-12900F, GTX 1660), graphics level Medium, measured in the editor. **The phone was not measured.**

| Measured | Before | Now |
| --- | ---: | ---: |
| Pictures in the memory during a flight | 289 MB | 147 MB |
| Models in the memory, city | 88 MB | 68 MB |
| Models in the memory, airport | 75 MB | 62 MB |
| Triangles in one picture, launch pad in the city | 327,000 | 268,000 |
| Points in one picture, launch pad in the city | 461,000 | 384,000 |
| Drawing one picture at 1280 x 720, average of six places | 1.12 ms | 1.13 ms |
| Drawing one picture at 3840 x 2160, average of six places | 2.49 ms | 2.26 ms |
| Start of a flight in the city | 85 ms | 87 ms |
| Start of a flight at the airport | 130 ms | 130 ms |

At 1280 x 720 this PC is not faster than before: its time goes into the number of objects, which did not change.

| Check | Result | Evidence |
| --- | --- | --- |
| Look of the world | Passed | City, park, airport and launch pad compared before and after. No visible loss of sharpness. |
| `SHOW_MODE`, `FLIGHT_MODE`, `STICK_MODE` | Passed | Eleven checks. The row of values closes up without the mode and returns to its old size with it. |
| Fresh copy of this project | Passed | Import, **Validate Project** and twenty-one tests, 0 errors. |
| Unity 5.6.7f1, APK, phone, real remote control | Not tested | Not available on this PC. |

## No wind at the start; cameras, aircraft, trees and buildings in the settings file (2027-01-02)

Unity 5.6.5f1, isolated copies on a Windows PC, graphics level Medium, measured in the editor at one place in the city. **The phone was not measured.**

| `TREES`, `BUILDINGS` | Trees in the woods | Trees and hedges in the city | Models in the memory | Triangles around the aircraft |
| --- | ---: | ---: | ---: | ---: |
| 100, 100 | 453,911 | 24,802 | 65 MB | 521,000 |
| 50, 100 | 226,998 | 19,183 | 62 MB | 489,000 |
| 100, 50 | 453,911 | 19,655 | 59 MB | 480,000 |
| 50, 50 | 226,998 | 14,442 | 56 MB | 447,000 |
| 10, 10 | 45,394 | 3,420 | 45 MB | 362,000 |
| 0, 0 | 0 | 0 | 41 MB | 334,000 |

Building the world again after a change takes 0.10 to 0.13 seconds on this PC.

| Check | Result | Evidence |
| --- | --- | --- |
| Wind 0 | Passed | No push of the air on the drone and the plane, the drone moves 0.01 m in 6 seconds. It stays 0 after another time of day. |
| `CAMERA_VIEWS`, `CAMERA` | Passed | Lists of five, two and one view, changed during a flight; a view that is no longer allowed is left at once. |
| `AIRCRAFT` | Passed | One, two and all aircraft; a wrong name is reported in the menu. |
| Width of the aircraft cards | Passed | One, two and three cards fill the panel; pictures inspected. Four menu tests, 0 errors, in an isolated copy. |
| `TREES`, `BUILDINGS` | Passed | Pictures inspected. Near models, pictures of trees and collision boxes leave out the same trees. |
| Fresh copy of this project | Passed | Import, **Validate Project** and twenty-four tests, 0 errors. The test of the settings file did not start the first time, when four copies of Unity started together, and passed when it was started again. |
| Unity 5.6.7f1, APK, phone, real remote control | Not tested | Not available on this PC. |
