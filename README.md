# Civilian UAV Flight Simulator

A flight trainer for drones and small unmanned aeroplanes. You fly it with a real remote control, on an Android phone or a Windows computer. **It works fully offline.**

It is for civilian training in a virtual world only. The remote control sends its signals only to this simulator, never to a real aircraft.

| | |
| --- | --- |
| ![Main menu with the choice of aircraft, location and weather](Documentation/Pictures/MainMenu.jpg) | ![Flight over the river, seen from the camera of the drone](Documentation/Pictures/OnboardCamera.jpg) |
| **Main menu:** choose aircraft, location and weather | **Onboard camera:** the picture a real pilot sees |
| ![The drone in flight, seen from behind](Documentation/Pictures/FollowCamera.jpg) | ![Launch pad and airport in the snow](Documentation/Pictures/Snow.jpg) |
| **Follow camera:** behind the aircraft | **Snow:** one of six kinds of weather |

**Contents:** [Quick start](#quick-start) · [How to fly](#how-to-fly) · [Settings file](#settings-file) · [Remote control](#remote-control) · [All functions](#all-functions) · [Build the Android app](#build-the-android-app) · [Problems](#problems) · [Folders](#folders) · [Documents](#documents)

## Quick start

You need **Unity 5.6.7f1**. For the phone app you also need its Android build support.

1. Open this folder in Unity and wait until all files are imported. The Console must show no red errors.
2. Open `Assets/Scenes/SimulatorHub.unity` and press **Play**.
3. Choose an aircraft, a location and the weather, then press **START FLIGHT**.
4. Hold **W** to take off. Let go, and the drone stays where it is.

The project is set to the keyboard, so you can test it without a remote control. **For the finished product, write `CONTROLLER=RC` in the [settings file](#settings-file).**

## How to fly

A remote control has two sticks. On the keyboard, W A S D are the left stick and the arrow keys are the right stick.

| Stick | Keys | Drone, and VTOL Plane in hover | Aeroplane |
| --- | --- | --- | --- |
| Left, up and down | W, S | Climb, sink. Released: keeps its height | More, less throttle. It stays where you leave it |
| Left, sideways | A, D | Turn on the spot | Rudder |
| Right | Arrow keys | Fly forward, back, left, right. Released: brakes and stops | Nose down, nose up, bank left, bank right |

**Landing:** with a drone, hold S until the propellers stop. With an aeroplane, use little throttle, touch down on the runway and close the throttle to brake.

### Flight modes

| Mode | Camera Drone | Survey Plane | VTOL Plane |
| --- | --- | --- | --- |
| 1 | GPS HOLD: holds place and height | ASSISTED: keeps its height and flies clean turns | HOVER: like the drone |
| 2 | STABILIZED: levels itself, but drifts | STABILIZED: only levels the wings | FORWARD FLIGHT: speeds up and flies like an aeroplane |
| 3 | MANUAL: no help, can fly upside down | MANUAL: no help | MANUAL: forward flight without help |

The mode is not shown on the flight screen. `SHOW_MODE=ON` in the [settings file](#settings-file) shows it, and `FLIGHT_MODE` fixes one mode.

### Other controls

| Action | Remote control | Keyboard | Touch |
| --- | --- | --- | --- |
| Start the motors | ARM switch | not needed | ARM button |
| Flight mode | MODE switch | 1, 2, 3 | press the mode at the bottom (needs `SHOW_MODE=ON`) |
| Next camera | press CAMERA | C | camera button |
| Turn the camera up, down, left, right (Onboard and FPV) | hold CAMERA and move the right stick | T, G, F, H | drag the picture with one finger |
| Camera back to the front | press CAMERA once | V | tap the picture twice |
| Zoom | **Field of view** in the pause menu | Z, X | **Field of view** in the pause menu |
| Show or hide the map | map button on the screen | M | map button |
| Restart on the launch pad | RESTART | R | restart button |
| Pause | pause button on the screen | Esc | pause button |

Press the map to change between the picture of the land and one plain colour. Press the strip at its top to change its size.

## Settings file

`Assets/StreamingAssets/simulator.env` is a text file with one setting in each line. Save it, and the running program changes at once. Every setting is explained in the file.

**`CONTROLLER` chooses the interface.** The screens show only the parts for this controller.

| Value | Use |
| --- | --- |
| `RC` | **Finished product:** real remote control |
| `KEYBOARD` | Only for testing on a computer |
| `TOUCH` | Only for testing on a phone or tablet |

| Other settings | Values |
| --- | --- |
| `RC_DEVICE`, `RC_PORT`, `RC_BAUD` | Name of the Bluetooth module on a phone; COM port and its speed on a computer. Empty name or port: the program searches by itself |
| `AIRCRAFT` | Aircraft in the menu, with commas: `CAMERA DRONE`, `SURVEY PLANE`, `VTOL PLANE`, or `ALL` |
| `TREES`, `BUILDINGS` | How many there are, in percent: `100` = all, `50` = half, `0` = none. Less is faster. Parks take the place of missing buildings |
| `CAMERA_VIEWS` | Views that the camera button goes through, with commas: `ONBOARD`, `FPV`, `FOLLOW`, `GROUND`, `FREE` (only with the keyboard) |
| `CAMERA` | First view of a flight, one of the views above |
| `CAMERA_EFFECTS` | `ON`: the picture of a real camera. `OFF`: clean picture, a little faster |
| `STICK_MODE` | `2` = throttle on the left stick, `1` = on the right stick. Empty = choose it in the settings page |
| `FLIGHT_MODE` | `AUTO` = the pilot changes it, or always `1`, `2` or `3`. The VTOL Plane needs `AUTO` for its fast flight |
| `WEATHER` | `CLEAR`, `CLOUDY`, `WINDY`, `RAIN`, `WET`, `SNOW` |
| `WIND` | 0 (no wind) to 12 metres per second, or `AUTO` for the usual wind of the weather |
| `TIME` | `DAY`, `SUNSET`, `NIGHT` |
| `TRAINING` | `TAKEOFF`, `HOVER` (not for aeroplanes), `LANDING`, `DISTANCE`, `FREE`, see [Exercises](#exercises) |
| `SHOW_MAP`, `SHOW_STICKS`, `SHOW_COMPASS`, `SHOW_MODE`, `SHOW_CAMERA`, `SHOW_TRAINING`, `SHOW_HINTS`, `SHOW_BUTTONS` | `ON` or `OFF`: parts of the flight screen |

- **On a phone** the file is inside the app. To change it without a new build, put a file with the same name into `Android/data/com.uavsimulator.training/files`.
- **`simulator.example.env`** is only a copy to look at. The simulator does not read it.

## Remote control

There is a complete program for three boards. All three work the same way:

| Board | Program |
| --- | --- |
| Arduino Uno or Nano | `Firmware/Arduino` |
| PIC18F2550 | `Firmware/PIC18F2550`, with a ready `.hex` file |
| STM32F103C8 ("Blue Pill") | `Firmware/STM32`, with a ready `.hex` file |

1. Build the remote control and write the program into the board. [Hardware setup](Documentation/HARDWARE_SETUP.md) shows parts and wiring.
2. Write `CONTROLLER=RC` in the settings file.
3. Connect it:
   - **Phone:** pair the HC-05 or HC-06 module once in the Android Bluetooth settings.
   - **Windows computer:** use a paired Bluetooth module or a USB serial adapter. Both appear as a COM port.
4. Start the simulator. The sign **RC** in the main menu gets green bars.
5. Press the sign **RC** and measure the sticks once.
6. Before take-off, switch ARM off and put the throttle stick at rest. Then switch ARM on and fly.

For your own board, see the [Bluetooth protocol](Documentation/BLUETOOTH_PROTOCOL.md).

## All functions

### Main menu

| Function | What it does |
| --- | --- |
| Aircraft | Three picture cards; `AIRCRAFT` in the settings file can show fewer. Shows the aircraft with weight, flight time and kind of take-off. Drag the aircraft to turn it |
| Location | Modern City or Civilian Airport. Both are in the same world, so you can fly from one to the other |
| Launch pad position | Type latitude and longitude. A wrong number is reported |
| Weather | Weather, time of day and wind |
| RC sign | Only with `CONTROLLER=RC`: signal bars. Press it to open Controller Setup |
| Settings (gear) | Graphics, volume, field of view, camera distance, camera shake |
| Memory | The last aircraft, location, position and settings are kept on the device |

### Aircraft and flight

| Function | What it does |
| --- | --- |
| Camera Drone | Four propellers. Hovers by itself. Best for learning |
| Survey Plane | Small aeroplane. Takes off from the runway |
| VTOL Plane | Takes off vertically, then flies on its wing |
| Three flight modes | From much help to no help, see [Flight modes](#flight-modes) |
| Motors | They start and stop as on a real aircraft. Switching ARM off in the air does not stop a drone while it holds its height |
| Wind | Pushes the aircraft, with gusts. Weaker close to the ground |
| Battery | Gets empty, faster with more power and in snow. Warnings at 25 % and 10 %. An aeroplane can still glide with an empty battery |
| Crash | Too fast an impact, or water: **FLIGHT FAILED** with the reason |
| Other stops | Messages for tipped over, empty battery and leaving the area. A warning comes before the edge of the area |
| Restart | Back on the launch pad with a full battery |

### Cameras

| View | What you see |
| --- | --- |
| Onboard | Every flight starts with this view, as on a real drone or unmanned aeroplane; `CAMERA` in the settings file can choose another one. Camera under the aircraft, held level. Turns all the way round, and from 25° up to straight down |
| FPV | "First Person View": from the nose, as if you sit in the aircraft. The picture leans with it. Artificial horizon. Turns 90° to each side |
| Follow | From behind. The distance can be set from 3 to 20 m |
| Ground | From beside the launch pad. Zooms in when the aircraft is far away |
| Free | Only with the keyboard: move it with I, K, J, L, U, O; faster with left Shift |

### Real camera picture

The views Onboard and FPV look like the video of a real camera. `CAMERA_EFFECTS=OFF` in the settings file switches this off.

| Effect | What you see |
| --- | --- |
| Lens | Slightly bent lines, darker corners, thin colour fringes at the edge. Stronger in FPV, which has a wide lens |
| Automatic exposure | Looking at the sky or the sun makes the land darker, looking down makes it brighter |
| Sun | Glare and reflections in the lens |
| Shutter and ISO | Less light: longer shutter time and higher ISO. That gives more motion blur and more noise at night |
| Movement | The picture leans a little in fast turns and wobbles a little from the motors |
| Video link | Far from the launch pad the video gets weak: blocks in Onboard (digital), lines and snow in FPV (analog) |
| Rain and snow | Drops on the lens |
| Gimbal | Onboard stays level. It follows a quick turn a moment later, and the horizon tips a little when the aircraft changes its lean quickly. FPV is fixed: it turns and leans with the aircraft at once |

Low graphics leaves out noise, colour fringes and motion blur.

### Flight screen

| Part | What it shows |
| --- | --- |
| Values | Speed, height, throttle, battery. `SHOW_MODE=ON` adds the flight mode |
| Coordinates | Latitude and longitude of the aircraft |
| Compass | Direction of the aircraft |
| Map | Aircraft, launch pad and its distance, and a grid with latitude and longitude. Four sizes; land picture or one plain colour. It grows by itself with the height until you choose a size |
| Sticks | Position of both sticks |
| Camera values | ISO, shutter time, lens and zoom of the camera, and a small cross in the middle. WEAK VIDEO SIGNAL far from the launch pad |
| Camera scale | Where the camera looks, in degrees: up or down, and `L` or `R` when it is turned to a side |
| RC sign | Signal bars, and ARMED, DISARMED or NO SIGNAL |
| Help line | How to take off |
| Exercise | Hidden. `SHOW_TRAINING=ON` shows it with time and progress |

### Pause menu

Resume, restart and exit to the menu. Weather, time of day and wind change during the flight. The settings of the main menu are here too, and also the frame rate and a list of the controls. With RC you can choose another device.

### World and weather

| Function | What it does |
| --- | --- |
| World | 20 x 20 km: city, old town, suburbs, villages, airport, river, lakes, fields, forests, snowy mountains all around. It is loaded around the aircraft. Both locations use this one world, so it is in the memory only once |
| Six kinds of weather | Clear, cloudy, windy, rain, wet, snow |
| Three times of day | Day, sunset, night with lights |
| Ground | Rain wets the streets, snow slowly covers the land, drops appear on the camera |
| Graphics | Low, Medium, High. In the finished app also 640 x 360, 960 x 540 or 1280 x 720 pixels |

### Effects and sound

- **Moving parts:** propellers, control surfaces, camera and lights. The battery light flashes when the battery is low.
- **Effects:** dust, spray or snow under the propellers, wheel smoke on touchdown, smoke after a crash, vibration and camera shake.
- **Sounds:** propellers, engine, wind, rain, impact, buttons and the battery warning.

### Exercises

`TRAINING` in the settings file chooses one. They are not shown until `SHOW_TRAINING=ON`.

| Value | Task |
| --- | --- |
| `TAKEOFF` | Climb 5 m |
| `HOVER` | Stay between 2 and 8 m, almost still, for 8 seconds |
| `LANDING` | Take off, then land near the launch pad or on the runway |
| `DISTANCE` | Fly 100 m away without a crash |
| `FREE` | No task |

### Remote control functions

| Function | What it does |
| --- | --- |
| Connects by itself | In the menu and during the flight, also again after a lost signal |
| Check before take-off | ARM must be off and the throttle at rest |
| Lost signal | The simulation stops. In the air it goes on after one second of steady signal |
| Controller Setup | List of devices, live bars for all eight channels, and the settings of the sticks: ends and centre, input, reverse, dead zone, sensitivity, smoothing |

### Tools in Unity

They are in the menu **UAV Simulator**. The most useful ones:

| Menu | What it does |
| --- | --- |
| Validate Project | Checks the project before a build |
| Build Android APK | Builds the phone app |
| Rebuild Selected Aircraft Model | Takes over a changed Blender model |
| Take Picture Of Selected Aircraft | Makes the picture for the main menu |
| World > Edit Land | Change hills and mountains with brushes |
| World > Bake Blocks | Takes over changed city blocks and buildings |
| World > Thin Out Trees In Selected Blocks | Fewer trees, for more speed |

[HOW_TO_EDIT.md](HOW_TO_EDIT.md) explains the tools for changing things.

## Build the Android app

The app is made for Android 7 (API 24), ARMv7, landscape.

1. Write `CONTROLLER=RC` in the settings file.
2. Run **UAV Simulator > Validate Project** in Unity. It checks scenes, aircraft, screens and Android settings.
3. Run **UAV Simulator > Build Android APK**. The app is written to `Builds/Android`.

More in [Android build](Documentation/ANDROID_BUILD.md).

### What is tested

| Tested | Not tested yet |
| --- | --- |
| Unity 5.6.5f1 on a Windows computer | Unity 5.6.7f1, the version this project is made for |
| The three controller programs, in simulation | Real boards and Bluetooth modules |
| Touch interface, on a computer | The Android app, a real phone, its touch screen and frame rate |

Details are in the [test results](Documentation/TEST_RESULTS.md).

## Problems

| Problem | What to do |
| --- | --- |
| A changed setting does nothing | Change `simulator.env`, not `simulator.example.env`. A mistake in the file is shown in the main menu |
| **RC** has a red cross | Press the sign to see the reason. Check that the remote control is on and the module is paired |
| The wrong Bluetooth device or port is used | Write its name in `RC_DEVICE` (phone) or its port in `RC_PORT` (computer) |
| The module cannot be used | Use an HC-05 or HC-06. Modules with Bluetooth LE only, such as HM-10, do not work |
| RC is connected, but the flight does not start | Switch ARM off and put the throttle stick at rest |
| A stick works the wrong way round | Use **REVERSE** in Controller Setup |
| The picture is slow | Choose **Low** graphics in the settings or in the pause menu |

## Folders

| Folder | Content |
| --- | --- |
| `Assets/Scenes` | Main menu (`SimulatorHub`), the two locations, Controller Setup (`ControllerLab`). The others are only for development |
| `Assets/Scripts` | Program, one folder for each part: input, Bluetooth, flight physics, camera, world, screens |
| `Assets/StreamingAssets` | Settings file |
| `Assets/World` | City map, blocks, land, weather |
| `Assets/Resources` | Aircraft, flight values, sounds, effects, flight screen |
| `Firmware` | Programs of the remote control |
| `Tools` | Blender files, paint and test programs |
| `Documentation` | All other documents |

## Documents

- **[How to edit by hand](HOW_TO_EDIT.md): start here to change anything**
- **[Camera and flight control](Documentation/CAMERA_AND_FLIGHT_CONTROL.md): how the code works, which numbers to change, with examples**
- [Hardware setup](Documentation/HARDWARE_SETUP.md) and [Bluetooth protocol](Documentation/BLUETOOTH_PROTOCOL.md)
- [Unity setup](Documentation/UNITY_SETUP.md) and [Android build](Documentation/ANDROID_BUILD.md)
- [Architecture](Documentation/ARCHITECTURE.md) and [implementation plan](Documentation/IMPLEMENTATION_PLAN.md)
- [Project status](PROJECT_STATUS.md) and [test results](Documentation/TEST_RESULTS.md)
- [Asset generation](Documentation/ASSET_GENERATION.md) and [asset licenses](Documentation/ASSET_LICENSES.md)
