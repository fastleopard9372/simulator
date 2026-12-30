# How to edit the simulator by hand

Everything here is a normal Unity, Blender or picture file. Nothing needs the internet.

**Before you start:** make a git commit or copy the project folder, so you can always go back.

**Good to know**

- The menus under **UAV Simulator** only create what is missing. They keep files you changed.
- To test, open `Assets/Scenes/SimulatorHub.unity` and press Play.
- After changing a script, look at the Console. There must be no red errors.
- Unity 5.6 uses old C#. Code such as `$"text {value}"`, `a?.b` or `out var x` does not compile here.

## What do you want to change?

| Change | Open this |
| --- | --- |
| Aircraft colour | `Assets/Materials/Aircraft` |
| Aircraft lettering and paint | `Tools/AircraftModels/Paint/*.psd` |
| Aircraft shape | `Tools/AircraftModels/*.blend` |
| Speed, climb, lean, power, weight, battery | `Assets/Resources/Profiles` |
| Dust, wheel smoke and crash smoke | `Assets/Resources/Effects/FlightEffects.prefab` |
| Sounds | `Assets/Resources/Audio` |
| Start position | object **Launch pad** in the scene |
| Time of day and wind at the start | object **Weather and graphics** in the scene |
| Roads, grass, buildings, sky | `Assets/Materials/Environment/Surfaces` and `Assets/ThirdParty/Surfaces` |
| Trees, houses, street lights | `Assets/Prefabs/Environment` |
| Main menu | scene `Assets/Scenes/SimulatorHub.unity` |
| Flight screen and pause menu | `Assets/Resources/UI/FlightHud.prefab` |
| Map and coordinate grid | object **Minimap** in `FlightHud.prefab` |
| Training goals and texts | `Assets/Scripts/Training/TrainingDirector.cs` |
| Keys | `Assets/Scripts/Input/KeyboardInputProvider.cs` |
| Program of the handheld controller (Arduino, PIC, STM32) | `Firmware`, wiring in [Documentation/HARDWARE_SETUP.md](Documentation/HARDWARE_SETUP.md) |
| First-start settings (volume, camera, position) | `Assets/Scripts/UI/SimulatorSettings.cs` |

To change a prefab in Unity 5.6: drag it from the Project window into a scene, change it, press **Apply** at the top of the Inspector, then delete it from the scene.

## Aircraft

| Name in the menu | Prefab | Profile | Blender file |
| --- | --- | --- | --- |
| Camera Drone | `D01_CameraDrone` | `D01` | `Drone.blend` |
| Survey Plane | `A01_SurveyAircraft` | `A01` | `Survey.blend` |
| VTOL Plane | `A04_VtolAircraft` | `A04` | `VTOL.blend` |

### Colour

Each aircraft has four painted materials. Select one and change its colour. For a blue drone, change only `Drone Shell`.

| Material | Parts |
| --- | --- |
| Shell | Light body and wing parts |
| Frame | Dark parts. They are already dark in the picture, so a colour here can only make them darker |
| Accent | Orange or red parts |
| Details | Metal, carbon, rubber, propellers, camera |

All four use the same three pictures, so the next section changes all of them.

### Lettering and paint

1. Open `Tools/AircraftModels/Paint/Drone_Paint.psd` in Photoshop.
2. Every text is a separate layer. Hide or delete it and write your own.
3. For a brand-new, clean aircraft, hide the layer **Dirt and wear**.
4. Keep the layer **Shadows - keep on top** at the top, in Multiply mode. Keep the picture size.
5. Choose **File > Save As**, format PNG, and save over `Assets/Textures/Aircraft/Drone_Paint.png`.

Unity loads the new picture by itself. Two more pictures belong to each aircraft:

| Picture | Contents |
| --- | --- |
| `Drone_Paint_normal.png` | Panel gaps, screws, rivets and carbon weave |
| `Drone_Paint_surface.png` | What shines: red = metal, green = shadow in corners, alpha = smooth |

### Shape

1. Open the `.blend` file in Blender 5.3 or newer.
2. Change the model. Keep the names of objects and material slots. Unity uses them to find propellers, control surfaces, camera and lights.
3. Save, then double-click `Tools/AircraftModels/ExportToUnity.bat`. It lists the moving parts it found.
4. If you only reshaped parts, you are finished. If you moved, added, removed or renamed parts, select the prefab in `Assets/Resources/Aircraft` and choose **UAV Simulator > Rebuild Selected Aircraft Model**.

### How it flies

Select a profile in `Assets/Resources/Profiles`. Changes made while playing are kept, so you can tune during a flight. Mass is read when the flight starts.

**Start with these.** They say how far the aircraft goes with the stick at its end.

| Value | Aircraft | Effect |
| --- | --- | --- |
| Max Speed | Drone, VTOL hover | Fastest flight in mode 1, m/s |
| Max Tilt | Drone | Strongest lean, degrees |
| Climb Speed, Sink Speed | All | Fastest climb; drones and VTOL also fastest descent, m/s |
| Turn Rate | Drone, VTOL hover | Turning on the spot, degrees per second |
| Max Bank | Planes | Strongest bank in a turn, degrees |

**Weight, power and air**

| Value | Effect |
| --- | --- |
| Mass | Weight in kg |
| Max Thrust | Motor power in newtons. A drone needs more than Mass x 9.81; about double feels good |
| Lift Thrust | VTOL: power of the four lift propellers. 0 means twice the weight |
| Motor Response | How fast the motors react |
| Pitch, Roll, Yaw Torque | How quickly the aircraft follows the stick |
| Stability Torque | Drone, VTOL hover: how firmly it holds its lean |
| Wind Strength | How strongly the wind pushes it; 0 switches wind off |
| Battery Seconds | Flight time at full throttle |
| Crash Speed | Harder impacts than this (m/s) are a crash |
| Lift Coefficient, Max Lift | Planes: higher means takeoff at a lower speed and tighter turns |
| Stall Speed | Planes: lift gets weaker below this speed (m/s) |
| Drag Coefficient | Air resistance; higher means a lower top speed |
| Wing Angle Effect | Planes: higher means a flatter climb; 0 switches it off |

The menu works out the takeoff speed from these numbers.

### FPV and Belly cameras

Each aircraft prefab has two empty objects, **FPV view** and **Belly view**. Move or turn them.

The FPV camera is fixed to the nose. The Belly camera hangs in a gimbal: its picture stays level, and T and G tilt it. The angle of **Belly view** is its normal position.

### Dust, smoke and sounds

- **Dust and smoke:** drag `FlightEffects.prefab` into a scene and change its three particle systems: *Dust*, *Touchdown* and *Smoke*. *Dust Per Second*, *Dust Height* and *Vibration* are on the prefab itself. Then press **Apply** and delete it from the scene.
- **Sounds:** save a WAV file with the same name over the old one. `Rotors`, `Engine` and `Wind` are repeated without a gap, so their end must fit their beginning.

### Add an aircraft

1. In `Assets/Resources/Aircraft` duplicate a prefab (Ctrl+D) and rename it, for example `D05_MyDrone`.
2. Duplicate its profile too, and drag the copy into the **Profile** field of the new prefab.
3. Open `SimulatorHub.unity`, select **Menu logic** and add an entry under **Aircraft**: title, description and prefab name.

For its own shape and paint, also do this:

1. Copy `Drone.blend` to `MyDrone.blend`. In Blender rename its material slots `Drone Shell`, `Drone Frame`, `Drone Accent` and `Drone Details` to `MyDrone Shell` and so on.
2. In `Assets/Textures/Aircraft` copy the three pictures `Drone_Paint.png`, `Drone_Paint_normal.png` and `Drone_Paint_surface.png` to `MyDrone_Paint.png` and so on.
3. Run `ExportToUnity.bat`.
4. In `Assets/Editor/AircraftModelSetup.cs` add `"MyDrone"` to `ModelNames` and `"D05_MyDrone"` to `PrefabNames`.
5. Select the new prefab and choose **Rebuild Selected Aircraft Model**.

## Places

### Start position

Open the scene and move or turn **Launch pad**. Aircraft start on it, facing its blue arrow, and restart there. The latitude and longitude typed in the menu belong to this point. North is the blue axis (Z) and east is the red axis (X).

### Surfaces

To change a picture, save a new one with the same name in `Assets/ThirdParty/Surfaces`. To change its size on the ground, change **Tiling** in the material.

### Add a location

1. Duplicate a scene, for example `ModernCity`, and change the copy. It needs a **Launch pad** and a **Weather and graphics** object.
2. Open the copy and choose **File > Build Settings > Add Open Scenes**.
3. In `SimulatorHub.unity` select **Menu logic** and add an entry under **Locations**: title, scene name, and whether it has a runway.
4. Under **Menu screen > Location** duplicate the **Civilian Airport** card. In its **On Click** list set the number to the place in the list, counted from 0. Drag its **Selected frame** into the new list entry.

### Training with checkpoints

1. In the scene, place objects named exactly `Training checkpoint`. They are flown from south to north (rising Z), and count within 4 m.
2. In `TrainingDirector.cs`, function `IsAvailable`, change `return false` to `return true` for `Checkpoints` and `FpvPractice`.

## Screens

- **Main menu:** open `SimulatorHub.unity`, press **2D** in the Scene view and open **Menu screen**.
- **Flight screen:** drag `FlightHud.prefab` into a scene. Pause menu, Touch controls, Stop message and FPV horizon are switched off. Switch them on to edit them, and off again before **Apply**.
- **Map:** select **Minimap**.
  - *Metres Across* is the zoom.
  - *Grid Spacing* is the smallest distance between two thin lines, in metres. The map rounds it up to a clean coordinate step: 10 gives a line every 11 m, 5 gives one every 5.6 m.
  - *Grid Color* and *Grid Width* set the thin lines, *Main Grid Color* and *Main Grid Width* the bold ones.
- **Icons:** all are in `Assets/Textures/UI/GameUi.png`, drawn in white. Each Image sets its own colour.
- **Font:** `Assets/Fonts/Rajdhani-SemiBold.ttf` has Latin letters. For other alphabets choose another font in the Text objects.

## When something is wrong

First choose **UAV Simulator > Validate Project**. It names missing files in the Console.

| Problem | Check |
| --- | --- |
| Aircraft missing in the menu | The prefab name under **Menu logic** must match the file name |
| "Add the scene ... in File > Build Settings" | The scene is not in the build list, or its name is different |
| Part of an aircraft is pink or plain grey | A material slot in Blender has no material with the same name in `Assets/Materials/Aircraft` |
| A propeller does not turn | Its name in Blender must contain `Propeller`. Then rebuild the aircraft model |
| Aeroplane does not roll on the ground | Its Box Collider needs the material `Aircraft Wheels` |
| Aircraft floats above the ground or sinks in | Its Box Collider must end at the wheels or feet |
| Does not take off | Raise Max Thrust (VTOL: Lift Thrust) or lower Mass in the profile |
| No sound, or "Missing sound" in the Console | The file name in `Assets/Resources/Audio` is different |
| The handheld controller does not work | [Documentation/HARDWARE_SETUP.md](Documentation/HARDWARE_SETUP.md), last section |
| Starts in the middle of the scene | The scene has no object with the `LaunchPad` component |

### Getting an original back

| File | What to do |
| --- | --- |
| `FlightHud.prefab`, `FlightEffects.prefab`, `SimulatorHub.unity` or `ControllerLab.unity` | Delete it, then **UAV Simulator > Generate UI** |
| Model of one aircraft | **Rebuild Selected Aircraft Model** |
| Everything else | Your git commit or folder copy |

## Which script does what

All paths start at `Assets/Scripts`.

| Script | Job |
| --- | --- |
| `UI/SimulatorHub.cs` | Main menu |
| `UI/SimulatorSession.cs` | One flight: start on the pad, pause, restart, exit |
| `UI/FlightHud.cs`, `UI/PauseMenu.cs` | Flight screen and pause menu |
| `UI/Minimap.cs`, `UI/MapCapture.cs` | Map, grid, and the picture under it |
| `Core/GeoReference.cs` | Metres in the scene to latitude and longitude |
| `FlightPhysics/SimulationAircraft.cs` | Shared rules: motors on and off, wind, battery, crash, restart |
| `FlightPhysics/MultirotorSimulation.cs`, `FixedWingSimulation.cs`, `VtolSimulation.cs` | The three kinds of aircraft and their flight modes |
| `FlightPhysics/HoverController.cs` | Flight controller of a drone: holds place and height, leans, turns |
| `FlightPhysics/WingFlight.cs` | Wing, tail and autopilot of an aeroplane |
| `Animation/AircraftMovingPart.cs` | Propellers, control surfaces, gimbal, lights |
| `Animation/AircraftEffects.cs` | Dust, smoke and vibration |
| `Environment/SurroundingReflections.cs` | Ground and buildings mirrored in the aircraft |
| `UI/StickDisplay.cs` | The two sticks at the bottom of the screen |
| `Camera/PrototypeCameraRig.cs` | The five cameras |
| `Input/ControllerSwitch.cs` | Choice of keyboard, touch or RC controller |
| `Environment/EnvironmentWeather.cs` | Time of day, wind, fog, view distance per graphics level |
| `Audio/SimulatorAudio.cs` | Plays the sound files, with pitch and volume following the motors |

## Keys

| Key | Action |
| --- | --- |
| W, S | Left stick up and down: climb and sink. Aeroplanes: more and less throttle |
| A, D or Q, E | Left stick sideways: turn |
| Arrow keys | Right stick: forward, back, left, right |
| 1, 2, 3 | Flight mode, see [README.md](README.md#how-to-fly) |
| C | Next camera |
| Z, X | Zoom |
| T, G | Tilt the Belly camera up and down |
| I, K, J, L, U, O | Move the Free camera |
| M | Show or hide the map |
| R | Restart on the launch pad |
| Esc | Pause |

To steer with W A S D and climb with the arrow keys, choose **Settings > Keyboard > W A S D move**.
