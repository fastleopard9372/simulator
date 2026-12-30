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
| Speed, power, weight, battery | `Assets/Resources/Profiles` |
| Start position | object **Launch pad** in the scene |
| Time of day and wind at the start | object **Weather and graphics** in the scene |
| Roads, grass, buildings, sky | `Assets/Materials/Environment/Surfaces` and `Assets/ThirdParty/Surfaces` |
| Trees, houses, street lights | `Assets/Prefabs/Environment` |
| Main menu | scene `Assets/Scenes/SimulatorHub.unity` |
| Flight screen and pause menu | `Assets/Resources/UI/FlightHud.prefab` |
| Map and coordinate grid | object **Minimap** in `FlightHud.prefab` |
| Training goals and texts | `Assets/Scripts/Training/TrainingDirector.cs` |
| Keys | `Assets/Scripts/Input/KeyboardInputProvider.cs` |
| First-start settings (volume, camera, position) | `Assets/Scripts/UI/SimulatorSettings.cs` |

To change a prefab in Unity 5.6: drag it from the Project window into a scene, change it, press **Apply** at the top of the Inspector, then delete it from the scene.

## Aircraft

| Name in the menu | Prefab | Profile | Blender file |
| --- | --- | --- | --- |
| Camera Drone | `D01_CameraDrone` | `D01` | `Drone.blend` |
| Survey Plane | `A01_SurveyAircraft` | `A01` | `Survey.blend` |
| VTOL Plane | `A04_VtolAircraft` | `A04` | `VTOL.blend` |

### Colour

Each aircraft has three painted materials: **Shell** (white parts), **Frame** (dark parts) and **Accent** (orange parts). Select one and change its colour. For a blue drone, change only `Drone Shell`.

### Lettering and paint

1. Open `Tools/AircraftModels/Paint/Drone_Paint.psd` in Photoshop.
2. Every text is a separate layer. Hide or delete it and write your own.
3. Keep the layer **Shadows - keep on top** at the top, in Multiply mode. Keep the picture size.
4. Choose **File > Save As**, format PNG, and save over `Assets/Textures/Aircraft/Drone_Paint.png`.

Unity loads the new picture by itself. The fine grooves of the panel lines are in a second picture, `Drone_Paint_normal.png`.

### Shape

1. Open the `.blend` file in Blender 5.3 or newer.
2. Change the model. Keep the names of objects and material slots. Unity uses them to find propellers, control surfaces, camera and lights.
3. Save, then double-click `Tools/AircraftModels/ExportToUnity.bat`. It lists the moving parts it found.
4. If you only reshaped parts, you are finished. If you moved, added, removed or renamed parts, select the prefab in `Assets/Resources/Aircraft` and choose **UAV Simulator > Rebuild Selected Aircraft Model**.

### How it flies

Select a profile in `Assets/Resources/Profiles`. Changes made while playing are kept, so you can tune during a flight. Mass is read when the flight starts.

| Value | Effect |
| --- | --- |
| Mass | Weight in kg |
| Max Thrust | Motor power. A drone needs more than Mass x 9.81; about double feels good |
| Motor Response | How fast the motors react |
| Pitch, Roll, Yaw Torque | How fast it turns |
| Stability Torque | How strongly it levels itself |
| Battery Seconds | Flight time at full throttle |
| Crash Speed | Harder impacts than this (m/s) are a crash |
| Lift Coefficient | Aeroplanes: higher means takeoff at a lower speed |
| Stall Speed | Aeroplanes: lift gets weaker below this speed (m/s) |
| Drag Coefficient | Air resistance; higher means a lower top speed |
| Wing Angle Effect | Aeroplanes: higher means a flatter climb; 0 switches it off |

The menu works out hover throttle and takeoff speed from these numbers.

### FPV and Belly cameras

Each aircraft prefab has two empty objects, **FPV view** and **Belly view**. Move or turn them.

### Add an aircraft

1. In `Assets/Resources/Aircraft` duplicate a prefab (Ctrl+D) and rename it, for example `D05_MyDrone`.
2. Duplicate its profile too, and drag the copy into the **Profile** field of the new prefab.
3. Open `SimulatorHub.unity`, select **Menu logic** and add an entry under **Aircraft**: title, description and prefab name.

For its own shape and paint, also do this:

1. Copy `Drone.blend` to `MyDrone.blend`. In Blender rename its material slots `Drone Shell`, `Drone Frame` and `Drone Accent` to `MyDrone Shell` and so on.
2. Copy `Drone_Paint.png` and `Drone_Paint_normal.png` in `Assets/Textures/Aircraft` to `MyDrone_Paint.png` and `MyDrone_Paint_normal.png`.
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
- **Map:** select **Minimap**. *Metres Across* is the zoom, *Grid Spacing* the distance between lines, and *Grid Color* and *Grid Width* their look.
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
| Does not take off | Raise Max Thrust or lower Mass in the profile |
| Starts in the middle of the scene | The scene has no object with the `LaunchPad` component |

### Getting an original back

| File | What to do |
| --- | --- |
| `FlightHud.prefab`, `SimulatorHub.unity` or `ControllerLab.unity` | Delete it, then **UAV Simulator > Generate UI** |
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
| `FlightPhysics/SimulationAircraft.cs` | Shared rules: battery, crash, restart |
| `FlightPhysics/MultirotorSimulation.cs`, `FixedWingSimulation.cs` | Forces of drones and aeroplanes |
| `Animation/AircraftMovingPart.cs` | Propellers, control surfaces, lights |
| `Camera/PrototypeCameraRig.cs` | The five cameras |
| `Input/ControllerSwitch.cs` | Choice of keyboard, touch or RC controller |
| `Environment/EnvironmentWeather.cs` | Time of day, wind, fog, view distance per graphics level |
| `Audio/SimulatorAudio.cs` | All sounds. They are calculated; there are no sound files |

## Keys

| Key | Action |
| --- | --- |
| Up, Down | Throttle |
| W, S | Pitch |
| A, D | Roll |
| Q, E | Turn |
| 1, 2, 3 | Training, stabilized, manual mode |
| C | Next camera |
| Z, X | Zoom |
| I, K, J, L, U, O | Move the Free camera |
| M | Show or hide the map |
| R | Restart on the launch pad |
| Esc | Pause |
