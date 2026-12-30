# Unity setup

- Required editor: Unity 5.6.7f1 with Android build support.
- Local discovery found activated Unity 5.6.5f1. Its isolated batch import, generators and asset validators passed. Install 5.6.7f1 before final compatibility testing; the existing ProjectVersion remains 5.6.7f1.
- Open the repository root as a Unity project.
- **UAV Simulator > Setup Project** writes the Android settings (API 24, ARMv7, landscape) and puts the four app scenes first in Build Settings. Scenes you added stay in the list. Run it only once, or review the settings first if you changed them.
- **UAV Simulator > Validate Project** checks the result.
- Use the built-in rendering pipeline and legacy input manager.

## Test without a controller

Open `Assets/Scenes/SimulatorHub.unity` and press Play. Choose an aircraft, a location and an exercise, type the launch pad position and press **START FLIGHT**. The flight starts on the launch pad with the keyboard; no Bluetooth connection is made. The keyboard arms the motors by itself: hold the Up arrow to raise the throttle. All keys are listed in [HOW_TO_EDIT.md](../HOW_TO_EDIT.md) and in the pause menu.

To test the touch sticks with a mouse, choose **Touch sticks** in the pause menu and press **ARM** on the flight screen. Controller Setup is only needed for Bluetooth hardware.

## Graphics levels

| | Low | Medium (default) | High |
| --- | --- | --- | --- |
| Screen size in the app | 640 x 360 | 960 x 540 | 1280 x 720 |
| Textures | half size | full | full |
| Shadows | none | up to 30 m | up to 60 m |
| Fog hides everything beyond | 170 m | 260 m | 260 m |
| Hangars, control tower, two city buildings | simple shapes | detailed models | detailed models |

The Unity Editor does not change the Game view size. The real resolution and frame rate must be checked on the target phone.
