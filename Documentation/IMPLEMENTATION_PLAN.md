# Implementation plan

1. **Foundation:** project structure, settings, keyboard provider, uGUI menu and physics test scene. Verify in Unity 5.6.
2. **Bluetooth:** versioned eight-channel input protocol; Android API 24 SPP bridge; connection handling, calibration, monitor and firmware examples. Test with paired HC-05/HC-06 hardware.
3. **Flight prototype:** modular multirotor and fixed-wing Rigidbody simulation, profiles, camera, collisions and reset. Verify keyboard and Bluetooth control.
4. **Aircraft assets:** generate eight original mesh hierarchies, textures, materials, LODs, colliders and prefabs with movable parts.
5. **Environments:** generate four selectable scenes with colliders, lighting and distance culling.
6. **Simulator:** selection, HUD, touchscreen provider, audio, training tasks and local saves.
7. **Optimization and delivery:** profile on target Android 7 ARMv7 device, fix compatibility, build APK and record all acceptance tests.

Each phase depends on successful compilation of the prior phase. Asset generation commands must preserve manual edits. Performance figures are targets until measured on device.
