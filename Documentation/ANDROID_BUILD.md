# Android build

Target Android 7/API 24, ARMv7, landscape, OpenGL ES 2/3 and 30 FPS. A Unity 5.6 compatible Android SDK/JDK toolchain and an Android 7 device are required. The local Java 17 installation has not been validated for Unity 5.6. No APK has been built.

**For the finished product write `CONTROLLER=RC` in `Assets/StreamingAssets/simulator.env` before the build.** The file is packed into the app. **Validate Project** shows a warning when another controller is set. On the phone, a file with the same name in `Android/data/com.uavsimulator.training/files` replaces it without a new build.

In Unity 5.6.7f1, run **UAV Simulator > Validate Project**. After resolving compiler and Play Mode issues, run **UAV Simulator > Build Android APK**. The command writes `Builds/Android/UAVSimulator.apk` or a timestamped filename if that path exists. It checks required assets and settings before invoking Unity's Android BuildPipeline. Test the APK on Android 7 ARMv7 hardware and record actual FPS, draw calls, memory, Bluetooth behavior and crashes.

Phase 2 includes a Java 7 bytecode SPP JAR under `Assets/Plugins/Android` and a custom Android manifest with Classic Bluetooth permissions. Java source lives under `Tools/Bluetooth/src` to avoid duplicate plugin classes during Unity import. To rebuild the JAR, run `Tools/Bluetooth/BuildPlugin.ps1` with an Android SDK containing API 24 or 36 and a JDK. The source uses API 24 Bluetooth classes, but the local compile used an API 36 SDK stub; on-device API 24 compatibility still requires testing. Unity 5.6 Android build toolchain compatibility remains unverified.
