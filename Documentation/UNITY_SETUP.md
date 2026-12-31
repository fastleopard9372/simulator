# Unity setup

- Required editor: Unity 5.6.7f1 with Android build support.
- Local discovery found activated Unity 5.6.5f1. Its isolated batch import, generators and asset validators passed. Install 5.6.7f1 before final compatibility testing; the existing ProjectVersion remains 5.6.7f1.
- Open the repository root as a Unity project.
- **UAV Simulator > Setup Project** writes the Android settings (API 24, ARMv7, landscape) and puts the four app scenes first in Build Settings. Scenes you added stay in the list. Run it only once, or review the settings first if you changed them.
- **UAV Simulator > Validate Project** checks the result.
- Use the built-in rendering pipeline and legacy input manager.

## Test without a remote control

1. Write `CONTROLLER=KEYBOARD` in `Assets/StreamingAssets/simulator.env`. For the touch sticks write `CONTROLLER=TOUCH`; the mouse works as a finger.
2. Open `Assets/Scenes/SimulatorHub.unity` and press Play.
3. Choose an aircraft, a location, the weather and an exercise, type the launch pad position and press **START FLIGHT**.

The keyboard arms the motors by itself: hold W to take off. With touch sticks press **ARM** first. How to fly is described in [README.md](../README.md#how-to-fly); the keys are also in the pause menu.

## Test with the remote control

Write `CONTROLLER=RC`. On a Windows computer the Unity Editor receives the real remote control over a COM port: see [HARDWARE_SETUP.md](HARDWARE_SETUP.md#connect-it-to-the-simulator). The menu **CONTROLLER SETUP** exists only with this setting.

## Look at the world in the editor

The flight scenes look empty until the program runs. **UAV Simulator > World > Show Or Hide World In Scene** shows the world around the Scene camera. If it is too dark or too bright in the Scene window, use **UAV Simulator > World > Daylight In Editor**.

## Graphics levels

| | Low | Medium (default) | High |
| --- | --- | --- | --- |
| Screen size in the app | 640 x 360 | 960 x 540 | 1280 x 720 |
| Textures | half size | full | full |
| Complete buildings up to | 90 m | 160 m | 240 m |
| Trees as models / as pictures up to | 40 / 320 m | 70 / 600 m | 110 / 1000 m |
| Low houses up to | 1.2 km | 2.2 km | 3.5 km |
| High buildings, land and mountains | always | always | always |
| Rain and snow | near | near and far | near and far |
| Aircraft mirrors | sky | surroundings | surroundings, more often |

The Unity Editor does not change the Game view size. The real resolution and frame rate must be checked on the target phone.
