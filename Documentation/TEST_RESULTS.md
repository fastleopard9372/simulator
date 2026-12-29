# Test results

| Check | Result | Evidence |
|---|---|---|
| Workspace inspection | Passed | Workspace was empty before Phase 1. |
| Unity 5.6 API documentation review | Passed | Checked API 24 enum, Android target device and persistent event listener against versioned Unity documentation. This is a static compatibility check only. |
| Editor configuration validator | Not tested | Command added, but Unity editor unavailable locally. |
| Unity 5.6 compilation | Not tested | Editor unavailable locally. |
| Scene generation | Not tested | Editor unavailable locally. |
| Main menu Play Mode | Not tested | Editor unavailable locally. |
| Keyboard input and physics | Not tested | Editor unavailable locally. |
| Android APK build and launch | Not tested | Unity/compatible build toolchain unavailable. |
| Aircraft and environment runtime acceptance | Not tested | Requires Unity Play Mode and Android hardware. |
| Phase 2 Java SPP plugin compilation | Passed | `Tools/Bluetooth/BuildPlugin.ps1` completed with JDK 17 and Android API 36 stubs, producing a Java 7 JAR. This is not an API 24 or Unity build. |
| Phase 2 packet validation | Passed | `PacketTest.java`: 7 valid/invalid packet cases passed. |
| Phase 2 C# packet parsing | Passed | `dotnet run --project Tools/Bluetooth/PacketSmoke.csproj`: 4 packet cases passed. This does not compile against Unity assemblies. |
| Java bytecode target | Passed | `javap` reported major version 51 (Java 7) for the SPP JAR. |
| Phase 2 Unity C# compilation and scene generation | Not tested | Unity 5.6 unavailable locally. |
| Android 7 SPP connection, reconnection and signal loss | Not tested | No target device or paired module tested. |
| Calibration UI, eight-channel monitor and touch sticks | Not tested | Require Unity Play Mode and device checks. |
| Phase 3 source structure review | Passed | Confirmed distinct Rigidbody flight components, shared input manager references, non-overwriting scene/profile generation, and legacy API usage in source. Static check only. |
| Multirotor/fixed-wing Unity compilation | Not tested | Unity 5.6 unavailable locally. |
| Prototype scene generation and Play Mode | Not tested | Unity editor unavailable locally. |
| Keyboard/Bluetooth flight response | Not tested | Requires Unity Play Mode and paired SPP hardware for Bluetooth. |
| Camera, collision, crash and reset | Not tested | Requires Unity Play Mode. |
| Phase 4 source structure | Passed | Checked eight aircraft identifiers, three LOD setup, non-overwriting prefab creation and balanced source braces. Static check only. |
| Phase 4 Unity compilation and asset generation | Not tested | Unity 5.6 unavailable locally; no generated assets claimed. |
| Eight prefab geometry, UVs, textures and LOD counts | Not tested | Run **Generate Aircraft Models** and **Validate Aircraft Assets** in Unity. |
| Moving components, lights and pivots | Not tested | Requires Unity Scene view and Play Mode. |
| Android draw calls, triangles and memory | Not tested | Requires target device profiling. |
| Phase 5 source structure | Passed | Confirmed four scene names, shared module generation, UV terrain mesh, colliders, weather presets and non-overwriting scene paths in source. Static check only. |
| Phase 5 Unity compilation and scene generation | Not tested | Unity 5.6 unavailable locally. |
| City, airport, countryside and training visuals | Not tested | Scenes must be generated and inspected in Unity. |
| Ground/building/obstacle collisions | Not tested | Requires Unity Play Mode. |
| Weather, lights, graphics and scene switching | Not tested | Requires Unity Play Mode and Android device. |
| Android FPS, draw calls, triangle count and memory | Not tested | No target device profiling performed. |
| Phase 6 source structure | Passed | Checked hub generator, eight runtime prefab names, four scene names, nine exercises, settings persistence and runtime UI references. Static check only. |
| Phase 6 Unity compilation and UI generation | Not tested | Unity 5.6 unavailable locally. |
| Aircraft/environment selection and runtime prefab loading | Not tested | Requires generated assets and Unity Play Mode. |
| Flight HUD, camera, touch, Bluetooth and pause flows | Not tested | Requires Unity Play Mode and Android hardware for Bluetooth. |
| Audio, training scoring and local result saving | Not tested | Requires Unity Play Mode. |
| Phase 7 C# 6 syntax parse | Passed | `dotnet run --project Tools/Validation/SourceSyntax.csproj -- Assets`: 45 source files, zero syntax diagnostics. Unity type/API binding was not checked. |
| Phase 7 Java packet tests | Passed | `java -cp Tools/Bluetooth/build PacketTest`: seven cases passed using existing compiled test classes. |
| Phase 7 C# packet tests | Passed | `dotnet run --project Tools/Bluetooth/PacketSmoke.csproj`: four cases passed. |
| Phase 7 Unity compilation and project validator | Not tested | Unity 5.6 editor unavailable locally; generated scenes and runtime prefabs are absent. |
| Phase 7 Android APK build | Not tested | Unity 5.6 Android build support unavailable locally; no APK was produced. |
| Phase 7 Android FPS, draw calls and memory | Not tested | No Android 7 ARMv7 target device profiling. |

No functional or performance acceptance criterion is marked passed without execution.
