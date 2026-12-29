# Unity setup

- Required editor: Unity 5.6.7f1 with Android build support.
- Local discovery found activated Unity 5.6.5f1. Its isolated batch import, generators and asset validators passed. Install 5.6.7f1 before final compatibility testing; the existing ProjectVersion remains 5.6.7f1.
- Open the repository root as a Unity project.
- Run **UAV Simulator > Setup Project** after import.
- Confirm Android API 24 minimum, ARMv7, landscape and scene order in Build Settings.
- The setup menu currently writes project settings; run it in a clean project or review settings first if you have customized them.
- Use the built-in rendering pipeline and legacy input manager.

## Test without a controller

Open `Assets/Scenes/SimulatorHub.unity` and press Play. Select an aircraft, environment and free flight, then press **START FLIGHT**. The session starts with Keyboard input and does not connect to Bluetooth. Hold Space to arm; use Up/Down to change throttle, A/D for roll, W/S for pitch, Q/E for yaw, 1/2/3 for flight mode, Left/Right for camera input, R for auxiliary, and Escape for the pause menu. Select Touch in the pause menu to test the virtual sticks with a mouse in Play Mode. The Controller Lab is only needed for hardware calibration.

The hub's Graphics control cycles Low (640 x 360), Medium (960 x 540), and High (1280 x 720). The flight pause menu can change the same saved setting. In the Unity Editor, the preset changes texture mip level, shadows, LOD, fog, clouds and antialiasing; Game view size remains under editor control. In a player build, it also requests the listed display resolution. Actual Android resolution and FPS must be checked on the target device. The current generated texture atlases are 512 x 512, so High does not add detail beyond those assets.

Medium is the default for new installs. With Medium or High selected, Camera Drone, Survey Aircraft and VTOL use the downloaded 2K textured visual models during flight. Modern City shows two detailed buildings; Civilian Airport shows three detailed hangars and a control tower. Low restores the original lightweight visuals. Previously saved graphics settings remain in effect. The downloaded meshes are static; their propellers and control surfaces do not animate yet.
