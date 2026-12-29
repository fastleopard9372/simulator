# Android build

Android packaging is scheduled after Bluetooth and touch input are implemented. Target Android 7/API 24, ARMv7, landscape, OpenGL ES 2/3 and 30 FPS. A Unity 5.6 compatible Android SDK/JDK toolchain and an Android 7 device are required. The local Java 17 installation has not been validated for Unity 5.6. No APK has been built.

Phase 2 includes a Java 7 bytecode SPP JAR under `Assets/Plugins/Android` and a custom Android manifest with Classic Bluetooth permissions. Java source lives under `Tools/Bluetooth/src` to avoid duplicate plugin classes during Unity import. To rebuild the JAR, run `Tools/Bluetooth/BuildPlugin.ps1` with an Android SDK containing API 24 or 36 and a JDK. The source uses API 24 Bluetooth classes, but the local compile used an API 36 SDK stub; on-device API 24 compatibility still requires testing. Unity 5.6 Android build toolchain compatibility remains unverified.
