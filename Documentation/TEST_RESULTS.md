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
| PIC firmware | Blocked on board details | PIC model, oscillator, pinout and toolchain must be specified. |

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
| Camera Drone pitch direction | Failed | Full positive pitch (W / stick-up) raised the nose and moved the drone backward. Not fixed. |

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
| Camera Drone pitch direction | Failed | W and stick-up still move it backward. Not changed. |
| Unity 5.6.7f1, APK, phone frame rate, real touch screen, Bluetooth | Not tested | Not available on this PC. |
