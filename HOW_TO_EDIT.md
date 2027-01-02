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
| Pictures of the aircraft in the main menu | `Assets/Resources/Aircraft/Pictures` |
| Speed, climb, lean, power, weight, battery | `Assets/Resources/Profiles` |
| **Numbers in the code of camera and flight, with examples** | [Documentation/CAMERA_AND_FLIGHT_CONTROL.md](Documentation/CAMERA_AND_FLIGHT_CONTROL.md) |
| Dust, wheel smoke and crash smoke | `Assets/Resources/Effects/FlightEffects.prefab` |
| Sounds | `Assets/Resources/Audio` |
| **Controller and its interface, camera, weather, wind and time at the start** | `Assets/StreamingAssets/simulator.env` |
| Start position | object **Launch pad** in the scene |
| City map: where houses, parks, water and forest are | `Assets/World/Map/WorldMap.png` |
| One city block: buildings, trees, cars | `Assets/World/Blocks` |
| How many buildings and trees there are | [Fewer or more buildings and trees](#fewer-or-more-buildings-and-trees) |
| Shape of a building, car or tree | `Tools/WorldModels/*.blend` |
| Hills and mountains | menu **UAV Simulator > World > Edit Land** |
| Pictures of walls, ground, trees, land and sky | `Assets/World/Pictures` |
| Rain, snow, light, haze and usual wind | `Assets/World/Weather.asset` |
| Tower, wind turbines, wind socks | `Assets/World/Landmarks.prefab` |
| How far away trees and houses are drawn | numbers at the top of `Assets/Scripts/World/WorldStreamer.cs`, for Low, Medium and High graphics |
| Main menu | scene `Assets/Scenes/SimulatorHub.unity` |
| Flight screen and pause menu | `Assets/Resources/UI/FlightHud.prefab` |
| Map and coordinate grid | object **Minimap** in `FlightHud.prefab` |
| Training goals and texts | `Assets/Scripts/Training/TrainingDirector.cs` |
| Keys | `Assets/Scripts/Input/KeyboardInputProvider.cs` |
| Program of the handheld controller (Arduino, PIC, STM32) | `Firmware`, wiring in [Documentation/HARDWARE_SETUP.md](Documentation/HARDWARE_SETUP.md) |
| Pictures in the README | `Documentation/Pictures`: replace a file and keep its name |
| First-start settings (volume, graphics, position) | `Assets/Scripts/UI/SimulatorSettings.cs` |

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

### Cameras on the aircraft

Each aircraft prefab has two empty objects, **FPV view** and **Belly view**. Move or turn them.

The camera of the view **Onboard** hangs in a gimbal at **Belly view**: its picture stays level. The FPV camera sits in the nose and leans with the aircraft. The angle of each object is the usual direction of its camera. The Survey Plane has its **Belly view** just in front of the nose wheel, so the wheel is not in the picture.

The pilot can turn both cameras. How far is written at the top of `Assets/Scripts/Camera/PrototypeCameraRig.cs` (*TiltUp*, *TiltDown*, *FpvTurn*; the inertia of the gimbal is there too: *SoftTurn*, *TurnDelay*, *MostDelay*, *TipOver*), how fast in `Assets/Scripts/Input/ControllerInputManager.cs` (*LookSpeed*), and for a finger in `Assets/Scripts/Input/LookArea.cs` (*DegreesPerScreen*).

### Picture of the real camera

The materials `OnboardPicture` and `FpvPicture` in `Assets/Resources/Effects` hold the look of the two cameras. Select one and move its sliders; restart the flight to see the change.

| Slider | Meaning |
| --- | --- |
| Bent lines, Dark corners, Colour fringes, Glare | The lens |
| Contrast, Strength of the colours, Noise | The sensor |
| How much the brightness adapts, How much brighter the night gets | Automatic exposure |
| Motion blur, Leaning picture, Wobble | Movement |
| Good picture up to (metres) | Where the video link begins to get weak. Low flight makes it shorter |
| 0 = digital blocks, 1 = lines and snow | Kind of the video link |

The camera values on the screen are the prefab `Assets/Resources/UI/CameraSigns.prefab`.

### Dust, smoke and sounds

- **Dust and smoke:** drag `FlightEffects.prefab` into a scene and change its three particle systems: *Dust*, *Touchdown* and *Smoke*. *Dust Per Second*, *Dust Height* and *Vibration* are on the prefab itself. Then press **Apply** and delete it from the scene.
- **Sounds:** save a WAV file with the same name over the old one. `Rotors`, `Engine`, `Wind` and `Rain` are repeated without a gap, so their end must fit their beginning.

### Picture in the main menu

The cards of the main menu show the pictures in `Assets/Resources/Aircraft/Pictures`. Each picture has the same name as its prefab.

- **After a new colour or shape:** select the prefab or its picture and choose **UAV Simulator > Take Picture Of Selected Aircraft**. The new picture replaces the old one.
- **Your own photo:** save it over the PNG file. The card shows the middle of the photo.
- Without a picture the card shows only the name.

### Add an aircraft

1. In `Assets/Resources/Aircraft` duplicate a prefab (Ctrl+D) and rename it, for example `D05_MyDrone`.
2. Duplicate its profile too, and drag the copy into the **Profile** field of the new prefab.
3. Open `SimulatorHub.unity`, select **Menu logic** and add an entry under **Aircraft**: title, description and prefab name. The menu makes its card by itself.
4. Select the new prefab and choose **UAV Simulator > Take Picture Of Selected Aircraft**.

For its own shape and paint, also do this:

1. Copy `Drone.blend` to `MyDrone.blend`. In Blender rename its material slots `Drone Shell`, `Drone Frame`, `Drone Accent` and `Drone Details` to `MyDrone Shell` and so on.
2. In `Assets/Textures/Aircraft` copy the three pictures `Drone_Paint.png`, `Drone_Paint_normal.png` and `Drone_Paint_surface.png` to `MyDrone_Paint.png` and so on.
3. Run `ExportToUnity.bat`.
4. In `Assets/Editor/AircraftModelSetup.cs` add `"MyDrone"` to `ModelNames` and `"D05_MyDrone"` to `PrefabNames`.
5. Select the new prefab and choose **Rebuild Selected Aircraft Model**, then take its picture again.

## Settings file

`Assets/StreamingAssets/simulator.env` opens in every text editor. Every setting is explained in the file, and [README.md](README.md#settings-file) has a list. While the program runs, a saved change works at once.

In a list with commas the beginning of a name is enough, so `AIRCRAFT=VTOL` works too. The names of the aircraft are the titles in the list **Aircraft** of **Menu logic** in `SimulatorHub.unity`; a new aircraft can be used at once. A wrong name is shown in the main menu.

`CONTROLLER=RC` is the finished product. `KEYBOARD` and `TOUCH` are only for testing. The screens hide everything that belongs to another controller. Which parts these are is written in three scripts: `UI/SimulatorHub.cs` (function `ShowController`), `UI/FlightHud.cs` (`ShowInterface`) and `UI/PauseMenu.cs` (`Refresh`).

## The world

City and airport are two places in one large world of 20 x 20 km. The program builds the world around the aircraft while it flies, so a scene looks empty in the editor. **UAV Simulator > World > Show Or Hide World In Scene** shows the world without pressing Play; nothing of it is saved. x is east and z is north. The start of the strip in the city is (0, 0), the airport is at (3200, -2800).

### City map

`Assets/World/Map/WorldMap.png` has 256 x 256 pixels. One pixel is a field of 80 x 80 m, north is at the top. Open it in a picture program, paint with a hard brush of 1 pixel without smoothing, and save it as PNG.

| Colour (red, green, blue) | Zone |
| --- | --- |
| 230, 60, 60 | Downtown: towers, offices, hotel |
| 240, 150, 60 | City: old town, church, school, market |
| 240, 220, 80 | Blocks of flats |
| 250, 170, 200 | Houses with gardens |
| 150, 110, 170 | Factories |
| 90, 230, 90 | Park |
| 60, 120, 230 | River in the city, only from west to east |
| 180, 90, 40 | Farm |
| 30, 60, 160 | Lake or river outside |
| 20, 100, 40 | Forest |
| 200, 190, 120 / 150, 190, 110 / 128, 128, 128 | Field / meadow / rock |
| 255, 255, 255 | Reserved for the two flying places |

- Which blocks belong to a zone, and how often, is in the list **Zones** of `Assets/World/World.asset`.
- The land under the city must be flat. Do not put blocks on hills.
- Country roads are in `Roads.txt` next to the map. The picture of the land from far away is `Assets/World/Pictures/LandFar_color.jpg`; paint large changes there too.

### City blocks

1. Drag a prefab from `Assets/World/Blocks` into an empty scene. North is the blue axis (Z).
2. Move, turn, copy or delete buildings, trees and cars. **Tint** on an object changes its colour.
3. Press **Apply** at the top of the Inspector and delete the block from the scene.
4. Choose **UAV Simulator > World > Bake Blocks**. It takes less than a minute. The program uses only the baked files in `Assets/World/Baked`.

**New block:** duplicate a prefab, change it, and set **Picture Field** of the top object to a free number: 35, 40, 41, 42 or 43. Each number can be used only once. Bake, then drag the new file from `Assets/World/Baked` into the list of a zone in `World.asset`.

### Fewer or more buildings and trees

**The easy way:** write `TREES=50` or `BUILDINGS=50` in `simulator.env`. 100 is everything, 50 is half, 0 is none. A running program builds the world again at once. Parks take the place of the missing buildings; the two launch places keep theirs. From high above, a faint picture of missing trees can stay on the ground, because it is part of the ground picture.

The full number (100) can be changed in three places:

- **Forests and fields:** in **Zones** of `Assets/World/World.asset`, *Trees* is the number of trees on a field of 80 x 80 m. The forest has 18. No baking is needed.
- **Buildings:** paint more park, field or forest in the city map, or write `Park1` and `Park2` more often in the *Blocks* of a zone.
- **Trees in the city:** select one or more prefabs in `Assets/World/Blocks` and choose **UAV Simulator > World > Thin Out Trees In Selected Blocks**. It takes out 30 of 100 trees and bushes, those that stand closest together. This cannot be undone, so save a copy first. Then choose **Bake Blocks**. For more trees, copy them by hand in the prefab.

### Buildings, cars and trees

1. Open a file in `Tools/WorldModels` with Blender 5.3 or newer. The models stand side by side and show their pictures.
2. Change a model. The orange dot is its place on the ground. Keep the material names, because Unity needs them.
3. A building has a second, simple model with the same name and `_far`. It is shown from far away. Change it too.
4. Save, then double-click `Tools/WorldModels/ExportToUnity.bat`.
5. In Unity choose **UAV Simulator > World > Bake Blocks**.

`Assets/World/Models/Models.asset` holds the boxes that the aircraft can hit, and the lamps of each model. If a building gets larger, change its boxes. A model that is not in the list is solid as a whole.

### Hills and mountains

1. Choose **UAV Simulator > World > Edit Land**. A new scene opens with the land.
2. Use the brushes of the Unity terrain. Every change goes at once into `Assets/World/Map/Land.asset`; the scene does not have to be saved.
3. Keep the city and the airport flat.

The colours of the land stay the same, because they are a picture: `LandFar_color.jpg`, and `LandNear_color.jpg` for the middle 10 x 10 km.

### Weather

`Assets/World/Weather.asset` has one entry for each weather, for sunset and for night: sky picture, light, haze, clouds, rain, wetness, snow and usual wind. Every value has an explanation when the mouse stands on its name. To test, press Play and change the weather in the pause menu.

The sky pictures are in `Assets/Resources/Sky`. Only the one in use is in the memory, so the entry holds its name without `.jpg`. They show the whole sky from below: the middle is straight up, the edge is the horizon, north is at the top. The light comes from the south-east, so the sun in the picture must stand there.

Falling rain, snow and the drops on the camera are the materials `Rain`, `Snow` and `LensDrops` in `Assets/Resources/Effects`.

### Pictures

Most pictures in `Assets/World/Pictures` hold many things side by side. Paint over a part and save with the same name. Keep the size of the picture and the place of every part, because the models use exactly this place.

| Picture | Contents |
| --- | --- |
| `CityWalls_color.jpg` | Walls, windows, shops, roofs, cars |
| `CityWalls_data.jpg` | The same places. Red and green = relief, blue = glass; bright blue also shines at night |
| `CityGround_color.jpg` | Streets, pavements, squares, lawns |
| `Airfield_color.jpg` | Runways and landing pads |
| `Foliage.png` | Leaves, and pictures of whole trees for the distance. Transparent around them |
| `LandFar_color.jpg`, `LandNear_color.jpg` | The land from above, north at the top |
| `LandDetail.png` | Fine structure of grass, earth, rock and clouds in the four colour channels |
| `FarWalls.png` | Walls of buildings in the distance |

The five largest pictures are used with 2048 x 2048 points, to save memory. For more detail select a picture, set *Max Size* to 4096 and press **Apply**; this needs 16 MB more for each.

After a change of walls, streets or trees choose **Bake Blocks**, so the distant city and the map show it too.

### Start position

Open the scene and move or turn **Launch pad**. Aircraft start on it, facing its orange line, and restart there. It may stand up to 40 m above the ground: the aircraft is put on the surface below it. The latitude and longitude typed in the menu belong to this point. North is the blue axis (Z) and east is the red axis (X).

- Aeroplanes start at **Runway start**.
- The painted H belongs to the ground of the block `DronePort` or `Airport`. It does not move with the object.
- In the menu picture the aircraft stands at **City menu place** or **Airport menu place** in `SimulatorHub.unity`. Turn this object to choose what is seen behind the aircraft.

### Add a location

1. Duplicate `ModernCity.unity` and open the copy. Select **World** and change **Origin**: metres east and north of the start of the strip in the city. Choose flat, open land. **Show Or Hide World In Scene** shows it.
2. Put **Launch pad** a few metres above the ground there. If the place has no runway, delete **Runway start**.
3. Choose **File > Build Settings > Add Open Scenes**.
4. In `SimulatorHub.unity` duplicate **City menu place** and move it to the same point of the world.
5. Select **Menu logic** and add an entry under **Locations**: title, scene name and the new menu place.
6. Under **Menu screen > Location** duplicate the **Civilian Airport** card. In its **On Click** list set the number to the place in the list, counted from 0. Drag its **Selected frame** into the new list entry.

### Training with checkpoints

1. In the scene, place objects named exactly `Training checkpoint`. They are flown from south to north (rising Z), and count within 4 m.
2. Write `TRAINING=CHECKPOINTS` and `SHOW_TRAINING=ON` in `simulator.env`. In a scene without these objects the exercise is a takeoff.

## Screens

- **Main menu:** open `SimulatorHub.unity`, press **2D** in the Scene view and open **Menu screen**.
  - *Aircraft display* is the free space for the aircraft. *Camera Distance* makes the aircraft larger or smaller, *Turn Speed* turns it faster or slower.
  - *Remote control* is the small sign with the signal bars. *Settings file message* appears only when a line in `simulator.env` is wrong.
- **Flight screen:** drag `FlightHud.prefab` into a scene. Pause menu, Stop message, Remote control, Touch controls, Camera tilt and FPV horizon are switched off. Switch them on to edit them, and off again before **Apply**.
- **Map:** select **Minimap**.
  - Pressing the map changes between the picture of the land and one plain colour. *Plain Color* is this colour. The choice is remembered.
  - Pressing the strip at the top of the map changes the size. *Sizes* is the list of sizes, in metres from one side to the other.
  - *Grid Lines* is the smallest number of thin lines across the map. A larger number makes the grid finer.
  - *Grid Color* and *Grid Width* set the thin lines, *Main Grid Color* and *Main Grid Width* the bold ones.
- **Icons:** all are in `Assets/Textures/UI/GameUi.png`, drawn in white. Each Image sets its own colour.
- **Font:** `Assets/Fonts/Rajdhani-SemiBold.ttf` has Latin letters. For other alphabets choose another font in the Text objects.

## When something is wrong

First choose **UAV Simulator > Validate Project**. It names missing files in the Console.

| Problem | Check |
| --- | --- |
| Aircraft missing in the menu | The prefab name under **Menu logic** must match the file name |
| The card of an aircraft shows an old picture or none | [Picture in the main menu](#picture-in-the-main-menu) |
| "Add the scene ... in File > Build Settings" | The scene is not in the build list, or its name is different |
| Part of an aircraft is pink or plain grey | A material slot in Blender has no material with the same name in `Assets/Materials/Aircraft` |
| A propeller does not turn | Its name in Blender must contain `Propeller`. Then rebuild the aircraft model |
| Aeroplane does not roll on the ground | Its Box Collider needs the material `Aircraft Wheels` |
| Aircraft floats above the ground or sinks in | Its Box Collider must end at the wheels or feet |
| Does not take off | Raise Max Thrust (VTOL: Lift Thrust) or lower Mass in the profile |
| No sound, or "Missing sound" in the Console | The file name in `Assets/Resources/Audio` is different |
| The screens belong to another controller | `CONTROLLER` in `Assets/StreamingAssets/simulator.env` |
| The remote control does not work | [Documentation/HARDWARE_SETUP.md](Documentation/HARDWARE_SETUP.md), last section |
| Starts in the middle of the scene | The scene has no object with the `LaunchPad` component |
| Starts below the land | **Launch pad** or **Runway start** is lower than the land. Raise it |
| A flight scene looks empty in the editor | This is normal. **UAV Simulator > World > Show Or Hide World In Scene** |
| A changed block or building looks as before | **UAV Simulator > World > Bake Blocks** |
| The aircraft flies through a building | Its boxes in `Assets/World/Models/Models.asset`. Bake afterwards |

### Getting an original back

| File | What to do |
| --- | --- |
| `FlightHud.prefab`, `CameraSigns.prefab`, `FlightEffects.prefab`, `OnboardPicture.mat`, `FpvPicture.mat`, `SimulatorHub.unity` or `ControllerLab.unity` | Delete it, then **UAV Simulator > Generate UI** |
| Model of one aircraft | **Rebuild Selected Aircraft Model** |
| `ModernCity.unity` or `CivilianAirport.unity` | Delete it, then **UAV Simulator > Generate Environments** |
| A city block in `Assets/World/Blocks` | Delete it, then **World > Create Missing Files** and **World > Bake Blocks** |
| `Land.asset`, `Landmarks.prefab` or `Models.asset` in `Assets/World` | Delete it, then **World > Create Missing Files** |
| Everything else | Your git commit or folder copy |

## Which script does what

All paths start at `Assets/Scripts`.

| Script | Job |
| --- | --- |
| `Core/SimulatorConfig.cs` | Reads the settings file `simulator.env` |
| `UI/SimulatorHub.cs`, `UI/AircraftCard.cs` | Main menu and its aircraft cards |
| `UI/AircraftDisplay.cs` | The aircraft in the main menu: size, turning, dragging |
| `UI/SimulatorSession.cs` | One flight: start on the pad, pause, restart, exit |
| `UI/FlightHud.cs`, `UI/PauseMenu.cs` | Flight screen and pause menu |
| `UI/Minimap.cs`, `World/WorldPicture.cs` | Map, grid, and the picture under it |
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
| `Camera/CameraPicture.cs`, `UI/CameraSigns.cs` | Picture of a real camera, and its values on the screen. The shader is `Assets/Shaders/CameraPicture.shader` |
| `Input/LookArea.cs` | Free part of the touch screen: a finger turns the camera |
| `Input/ControllerSwitch.cs` | Keyboard, touch or remote control, as the settings file says |
| `Input/RcLink.cs` | Searches the remote control and keeps the connection |
| `Bluetooth/BluetoothSppClient.cs`, `Bluetooth/SerialPortClient.cs` | Receive on a phone (Bluetooth) and on a computer (COM port) |
| `Environment/EnvironmentWeather.cs`, `Environment/StartConditions.cs` | Weather, time of day and wind, and their first values |
| `Environment/WeatherEffects.cs` | Falling rain and snow, drops on the camera |
| `World/WorldStreamer.cs` | Shows the world around the aircraft; distances for each graphics level |
| `World/WorldMap.cs` | Which block stands where. `BUILDINGS` turns blocks into parks here |
| `World/WorldCity.cs`, `WorldLand.cs`, `WorldWoods.cs`, `WorldRoads.cs` | City, land, trees and country roads |
| `World/WorldSolids.cs` | What the aircraft can hit |
| `Audio/SimulatorAudio.cs` | Plays the sound files, with pitch and volume following the motors |

## Keys

They work with `CONTROLLER=KEYBOARD`.

| Key | Action |
| --- | --- |
| W, S | Left stick up and down: climb and sink. Aeroplanes: more and less throttle |
| A, D or Q, E | Left stick sideways: turn |
| Arrow keys | Right stick: forward, back, left, right |
| 1, 2, 3 | Flight mode, see [README.md](README.md#how-to-fly) |
| C | Next camera |
| Z, X | Zoom |
| T, G, F, H | Turn the camera of the aircraft up, down, left, right (Onboard and FPV) |
| V | Camera back to the front |
| I, K, J, L, U, O | Move the Free camera |
| M | Show or hide the map |
| R | Restart on the launch pad |
| Esc | Pause |
