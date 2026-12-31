# Asset generation

Phase 1 uses only Unity built-in cube and plane primitives as physics test fixtures. Blender was not found in the checked installation paths. Phase 4 provides Unity-compatible procedural mesh generation; the generated assets still require a Unity editor run.

Phase 3 generates simplified prototype aircraft from Unity built-in cubes and cylinders, plus shared diffuse materials. These are functional flight test visuals; they do not satisfy the final eight-aircraft mesh, UV, texture or LOD requirements scheduled for Phase 4.

## Phase 4 procedural aircraft

The app now shows the Blender models described under "Aircraft models" below. This generator remains because it creates the prefabs with physics, collider and profile that the models are placed in.

`Assets/Editor/AircraftAssetGenerator.cs` is the Unity 5.6 asset pipeline. Open the project in Unity 5.6.7f1, wait for compilation, then choose **UAV Simulator > Generate Aircraft Models**. **Generate Aircraft Prefabs** invokes the same repeatable pipeline; **Generate Textures** creates only the atlases and materials. Run **Validate Aircraft Assets** afterward and inspect each prefab in Scene view and Play Mode.

The generator creates eight original hierarchies under `Assets/Prefabs`: D01 camera drone, D02 FPV racer, D03 inspection drone, D04 training drone, A01 survey aircraft, A02 twin-boom research aircraft, A03 flying wing, and A04 VTOL aircraft. Shared UV mesh assets are stored under `Assets/Models/GeneratedGeometry`. Each aircraft gets a 512 x 512 four-region atlas for albedo, normal, specular and emission under `Assets/Textures`, plus four built-in Standard specular materials and a transparent propeller blur material under `Assets/Materials`. Flight profiles are stored under `Assets/Resources/Profiles`.

Each prefab has separate LOD0, LOD1 and LOD2 visual hierarchies, a root Rigidbody and simplified BoxCollider, moving components with independent pivots, navigation lights and a flight profile. Box, sphere, cylinder and torus mesh subdivision ratios target about 45% triangles at LOD1 and 12–17% at LOD2. The editor validator reports the actual triangle totals and fails if they fall outside the specified limits. The mesh library creates actual vertices, triangle indices, normals and UVs; no FBX file is claimed.

Generation skips existing texture, material, mesh, profile and prefab paths to preserve edits. Existing prefabs are not regenerated in place. Inspect and remove or rename an individual generated asset in Unity only if you intentionally want that asset regenerated. Do not delete manually modified assets without permission.

The A04 prefab uses `VtolSimulation`: it hovers on its lift propellers and flies forward on its wing. Runtime animation uses `AircraftMovingPart` for rotors, surfaces, gimbals, folding arms, landing gear, tilt and lights. These assets remain ungenerated and unverified until the Unity editor command is run.

## The world

City, airport, land and mountains come from normal files that can be changed by hand: Blender files, pictures, Unity prefabs and one map picture. [HOW_TO_EDIT.md](../HOW_TO_EDIT.md#the-world) shows how.

| Part | Source | In Unity |
| --- | --- | --- |
| 72 models: buildings, vehicles, street furniture, airport | `Tools/WorldModels/CityBuildings.blend`, `CityProps.blend` | `Assets/World/Models` |
| Ground of the city blocks | `Tools/WorldModels/CityGrounds.blend` | `Assets/World/Models` |
| Trees | `Tools/WorldModels/Trees.blend` | `Assets/World/Models` |
| 33 city blocks with 2,600 objects | First version: `Tools/WorldModels/CityPlan.json` | `Assets/World/Blocks` |
| Heights of 20 x 20 km, one point every 20 m | First version: `Tools/WorldModels/Heights.raw` | `Assets/World/Map/Land.asset` |
| Which block or landscape stands where | | `Assets/World/Map/WorldMap.png`, `Roads.txt` |
| Walls, ground, leaves, land and sky | `Tools/WorldModels/Scripts` | `Assets/World/Pictures` |

`UAV Simulator > World > Bake Blocks` makes the files in `Assets/World/Baked` from the blocks. Only these are packed into the app. The folder `Assets/World` has 74 MB: 36 MB baked files, 33 MB pictures and 5 MB of everything else.

Every tall building is modelled with its real structure: floors of 3.2 m, a ground floor with entrance or shops, stepped or curved shapes, roof edges and equipment. Cars, lamps and people-sized things have their real size, so the scale is right from the air.

The first scenery of this project (four scenes with simple shapes, later City and Airport with photo textures) has been replaced. Its generator scripts are still in `Assets/Editor`, but the app uses none of their files.

## Menus that build the app

All of them keep existing files. Step-by-step instructions are in [HOW_TO_EDIT.md](../HOW_TO_EDIT.md).

| UAV Simulator menu | Creates when missing |
| --- | --- |
| **Generate UI** | Aircraft models in the flight prefabs, `FlightEffects.prefab`, `FlightHud.prefab`, `SimulatorHub.unity`, `ControllerLab.unity` |
| **Set Up Aircraft Models** | Aircraft materials, and the model inside each prefab in `Assets/Resources/Aircraft` |
| **Rebuild Selected Aircraft Model** | Replaces the model inside the selected prefab after a change in Blender |
| **Generate Environments** | Everything of the next two lines, and the scenes `ModernCity.unity` and `CivilianAirport.unity` |
| **World > Create Missing Files** | `World.asset`, `Weather.asset`, land, materials, block prefabs and landmarks in `Assets/World` |
| **World > Bake Blocks** | The baked files. This one always replaces them |

### Aircraft models

`Drone.blend`, `Survey.blend` and `VTOL.blend` in `Tools/AircraftModels` are the sources. `ExportToUnity.bat` writes the FBX files to `Assets/Models/Aircraft`. `Tools/AircraftModels/Paint` holds the paint as layered Photoshop files.

| Aircraft | Triangles | Wing span or width, m |
| --- | ---: | ---: |
| Camera Drone | 24,678 | 4.0 |
| Survey Plane | 20,698 | 5.5 |
| VTOL Plane | 23,794 | 5.5 |

Each aircraft uses three pictures: colour (2048 x 2048), relief (2048 x 2048) and surface (1024 x 1024; red metal, green corner shadow, alpha smoothness). Paint, bare metal, carbon and rubber are all in these pictures, so each part needs only one of four materials.

### Effects and sounds

`EffectsBuilder` creates the dust and smoke prefab with the pictures in `Assets/Textures/Effects`, and the materials for rain, snow, drops on the camera and the shadow of the aircraft. The eight WAV files in `Assets/Resources/Audio` are mono, 22,050 Hz, and together smaller than 0.7 MB.

### Old downloaded models

Hangar, city building, control tower and the three old aircraft in `Assets/ThirdParty` are no longer used by the app. **Generate Licensed Model Previews** creates the material and preview prefab of each one.
