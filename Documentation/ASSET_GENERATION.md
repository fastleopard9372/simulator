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

## Phase 5 environments

`Assets/Editor/EnvironmentSceneGenerator.cs` creates four scenes if their paths do not already exist. It also creates seven reusable prefabs: Tree, Streetlight, Building, Gate, LandingPad, Hangar and House. Scene variants share those modules and per-theme 512 x 512 albedo/emission atlases. The countryside uses one 64 x 64-cell terrain mesh with UVs and MeshCollider, plus conforming road and river meshes. Building and tree prefabs have three LODs. Generated static scenery is marked static for batching, while six transparent clouds drift with wind.

The city includes high-rise, commercial and residential blocks, roads, sidewalks, a bridge, parks, trees, rooftop pads and streetlights. The airport includes a runway, taxiway, markings, lights, hangars, control tower, parking apron and pads. The countryside includes hills, mountains, river, lake, fields, houses, trees, road and open landing area. The training center includes gates, pads, obstacles, checkpoints, practice runway and buildings. Ground and structural colliders are included. Water and painted road overlays use the underlying ground collider.

Lighting uses one directional sun, ambient light, a procedural skybox when available, linear fog and emissive geometry. Day, sunset and night are runtime presets, so no daytime lightmap is baked into the night scene. Graphics presets vary shadows, anti-aliasing, LOD bias and fog range. The reported 30 FPS, draw-call, triangle and memory goals require profiling on the target Android device; the generator does not claim them.
## Menus that build the app

All of them keep existing files. Step-by-step instructions are in [HOW_TO_EDIT.md](../HOW_TO_EDIT.md).

| UAV Simulator menu | Creates when missing |
| --- | --- |
| **Generate UI** | Aircraft models in the flight prefabs, `FlightEffects.prefab`, `FlightHud.prefab`, `SimulatorHub.unity`, `ControllerLab.unity` |
| **Set Up Aircraft Models** | Aircraft materials, and the model inside each prefab in `Assets/Resources/Aircraft` |
| **Rebuild Selected Aircraft Model** | Replaces the model inside the selected prefab after a change in Blender |
| **Apply Scenery Materials** | Surface materials, matching meshes, sky, landmarks and launch pads in City and Airport |

### Aircraft models

`Drone.blend`, `Survey.blend` and `VTOL.blend` in `Tools/AircraftModels` are the sources. `ExportToUnity.bat` writes the FBX files to `Assets/Models/Aircraft`. `Tools/AircraftModels/Paint` holds the paint as layered Photoshop files.

| Aircraft | Triangles | Wing span or width, m |
| --- | ---: | ---: |
| Camera Drone | 24,678 | 4.0 |
| Survey Plane | 20,698 | 5.5 |
| VTOL Plane | 23,794 | 5.5 |

Each aircraft uses three pictures: colour (2048 x 2048), relief (2048 x 2048) and surface (1024 x 1024; red metal, green corner shadow, alpha smoothness). Paint, bare metal, carbon and rubber are all in these pictures, so each part needs only one of four materials.

### Effects and sounds

`EffectsBuilder` creates the dust and smoke prefab with the pictures in `Assets/Textures/Effects`. The seven WAV files in `Assets/Resources/Audio` are mono, 22,050 Hz, and together smaller than 0.5 MB.

### Scenery surfaces

The textures in `Assets/ThirdParty/Surfaces` are at most 1024 x 1024. City facades use the small `Facade.shader`, which lights random windows at night. The sky with clouds is `Sky.shader`.

### Detailed landmarks

Two city buildings, three hangars and the control tower show downloaded models at Medium and High and simple shapes at Low. Their colliders do not change. **Generate Licensed Model Previews** creates the material and preview prefab of each downloaded model.
