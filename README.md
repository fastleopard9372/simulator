# Civilian UAV Flight Simulator

Unity 5.6.7f1 project for civilian virtual flight training on Android 7 phones and in the Unity Editor. It works fully offline.

**To change anything by hand, read [HOW_TO_EDIT.md](HOW_TO_EDIT.md).**

## Open and test

1. Open this folder in Unity **5.6.7f1**. Install Unity's Android build support if you build for Android.
2. Wait until all files are imported. The Console must show no red errors.
3. Open `Assets/Scenes/SimulatorHub.unity` and press Play.
4. Choose an aircraft, a location and the weather. Type the latitude and longitude of the launch pad, then press **START FLIGHT**.
5. Hold **W** to take off. Let go, and the drone stays where it is.

## Settings file

`Assets/StreamingAssets/simulator.env` is a text file with one setting in each line. Save it, and the running program changes at once.

**`CONTROLLER` chooses the interface.** Only the parts for this controller are shown, in the menu, during the flight and in the pause menu.

| Value | Use | What the screens show |
| --- | --- | --- |
| `RC` | **Finished product:** real remote control | Signal of the remote control, Controller Setup, a check of the switches before take-off |
| `KEYBOARD` | Only for testing on a computer | Keys |
| `TOUCH` | Only for testing on a phone or tablet | Two touch sticks and an ARM button |

The file is delivered with `CONTROLLER=KEYBOARD`, so the project can be tested without a remote control. **Write `CONTROLLER=RC` for the finished product.** If the file is missing, RC is used.

| Other settings | Values |
| --- | --- |
| `RC_DEVICE`, `RC_PORT`, `RC_BAUD` | Name of the Bluetooth module on a phone, COM port and speed on a computer. Empty: the program searches by itself |
| `CAMERA` | View at the start: `ONBOARD` (camera of the aircraft, as on the screen of a real remote control; the Survey Plane uses the camera in its nose), `FPV`, `FOLLOW`, `GROUND` |
| `WEATHER` | `CLEAR`, `CLOUDY`, `WINDY`, `RAIN`, `WET`, `SNOW` |
| `WIND` | `AUTO`, or 0 to 12 metres per second |
| `TIME` | `DAY`, `SUNSET`, `NIGHT` |
| `TRAINING` | Exercise of every flight: `TAKEOFF`, `HOVER` (not for aeroplanes), `LANDING`, `DISTANCE`, or `FREE` for none |
| `SHOW_MAP`, `SHOW_STICKS`, `SHOW_COMPASS`, `SHOW_TRAINING`, `SHOW_HINTS`, `SHOW_BUTTONS` | `ON` or `OFF`: parts of the flight screen |

On a phone the file is inside the app. To change it there without a new build, copy a file with the same name into the data folder of the app: `Android/data/com.uavsimulator.training/files/simulator.env`.

## How to fly

A remote control has two sticks. For testing, the keys work in the same way: the left hand has W A S D, the right hand has the arrow keys. Both sticks are drawn on the screen.

| | Drone and VTOL Plane in hover | Aeroplane |
| --- | --- | --- |
| W, S | Climb, sink. Released: keeps its height | Throttle up, down. It stays where you leave it |
| A, D | Turn on the spot | Rudder |
| Arrow keys | Fly forward, back, left, right. Released: brakes and stops | Nose down, nose up, bank left, bank right |

To land a drone, hold S until the propellers stop. An aeroplane lands with little throttle and brakes on the ground when the throttle is closed.

| Key | Camera Drone | Survey Plane | VTOL Plane |
| --- | --- | --- | --- |
| 1 | GPS HOLD: holds place and height | ASSISTED: keeps its height and flies clean turns | HOVER: like the drone |
| 2 | STABILIZED: levels itself, but drifts | STABILIZED: only levels the wings | FORWARD FLIGHT: speeds up and flies like an aeroplane |
| 3 | MANUAL: no help, can fly upside down | MANUAL: no help | MANUAL: forward flight without help |

Other keys: C camera, T and G tilt the aircraft camera, Z and X zoom, M map, R restart on the launch pad, Esc pause.

On the remote control, the switches ARM and MODE and the buttons CAMERA and RESTART do this. Hold CAMERA and move the right stick to tilt the camera.

## What is in the app

- **World:** 20 x 20 km with a modern city, an old town, suburbs, villages, an airport, a river, lakes, fields, forests and snowy mountains all around. It is loaded around the aircraft while you fly, so it never ends suddenly. The Modern City and the Civilian Airport are two places in the same world: you can fly from one to the other.
- **Weather:** clear, cloudy, windy, rain, wet and snow, each by day, at sunset and at night. Rain wets the streets and the camera, snow slowly covers the land, strong wind pushes the aircraft, and batteries last shorter in the cold.
- **Camera:** a flight starts with the picture of the aircraft's own camera, as a pilot sees it on a real remote control. The other views are FPV, Follow, Ground and Free.
- **Aircraft:** Camera Drone, Survey Plane and VTOL Plane. Propellers, control surfaces, camera gimbal and lights move. The VTOL Plane takes off vertically and then flies on its wing.
- **Effects:** dust, spray or snow under the propellers, wheel smoke on touchdown, smoke after a crash, camera shake, and motor sound that follows the throttle.
- **Crash:** hitting something too fast or falling into water ends the flight with **FLIGHT FAILED**. RESTART puts the aircraft back on the launch pad.
- **Training:** the exercises are hidden. `SHOW_TRAINING=ON` in the settings file shows them during the flight, and `TRAINING` chooses one. A crash makes the exercise failed.
- **Flight screen:** coordinates, compass, speed, height, throttle, battery, weather, both sticks, and a map with a fine latitude and longitude grid (bold lines with numbers). Press the map to change between the picture of the land and one plain colour; press the strip at its top to change its size.
- **Pause menu:** weather, time of day, wind, graphics, volume and camera settings.

## Controllers

The finished simulator is flown with a real remote control only (`CONTROLLER=RC`). It connects by itself: over Bluetooth on a phone, and on a Windows computer over a COM port (paired Bluetooth module or USB serial adapter).

There is a complete program for three boards. All three work the same way and send only to this simulator:

| Board | Program |
| --- | --- |
| Arduino Uno or Nano | `Firmware/Arduino` |
| PIC18F2550 | `Firmware/PIC18F2550`, with a ready `.hex` file |
| STM32F103C8 ("Blue Pill") | `Firmware/STM32`, with a ready `.hex` file |

[Hardware setup](Documentation/HARDWARE_SETUP.md) shows parts, wiring and programming. The [Bluetooth protocol](Documentation/BLUETOOTH_PROTOCOL.md) is for your own boards. The programs were tested in simulation, not yet on real chips, Bluetooth modules or phones.

## Checks and Android build

- **UAV Simulator > Validate Project** checks scenes, aircraft, screens and Android settings.
- `dotnet run --project Tools/Validation/SourceSyntax.csproj -- Assets` checks the C# syntax without Unity.
- **UAV Simulator > Build Android APK** builds the app. See [Android build](Documentation/ANDROID_BUILD.md).

The project was tested in Unity 5.6.5f1 on a Windows computer. The required 5.6.7f1, an APK and real Android hardware remain untested.

## Development scenes

These scenes are not part of the app: `TouchTest`, `MultirotorPrototype`, `FixedWingPrototype`, `MainMenu` and `PhaseOneTest`.

## Documents

- [How to edit by hand](HOW_TO_EDIT.md)
- [Project status](PROJECT_STATUS.md) and [test results](Documentation/TEST_RESULTS.md)
- [Unity setup](Documentation/UNITY_SETUP.md) and [architecture](Documentation/ARCHITECTURE.md)
- [Asset generation](Documentation/ASSET_GENERATION.md) and [asset licenses](Documentation/ASSET_LICENSES.md)
- [Implementation plan](Documentation/IMPLEMENTATION_PLAN.md)
