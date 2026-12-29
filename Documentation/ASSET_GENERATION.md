# Asset generation

Phase 1 uses only Unity built-in cube and plane primitives as physics test fixtures. Blender was not found in the checked installation paths. Phase 4 provides Unity-compatible procedural mesh generation; the generated assets still require a Unity editor run.

Phase 3 generates simplified prototype aircraft from Unity built-in cubes and cylinders, plus shared diffuse materials. These are functional flight test visuals; they do not satisfy the final eight-aircraft mesh, UV, texture or LOD requirements scheduled for Phase 4.

## Phase 4 procedural aircraft

Blender was not found locally, so `Assets/Editor/AircraftAssetGenerator.cs` is the Unity 5.6 asset pipeline. Open the project in Unity 5.6.7f1, wait for compilation, then choose **UAV Simulator > Generate Aircraft Models**. **Generate Aircraft Prefabs** invokes the same repeatable pipeline; **Generate Textures** creates only the atlases and materials. Run **Validate Aircraft Assets** afterward and inspect each prefab in Scene view and Play Mode.

The generator creates eight original hierarchies under `Assets/Prefabs`: D01 camera drone, D02 FPV racer, D03 inspection drone, D04 training drone, A01 survey aircraft, A02 twin-boom research aircraft, A03 flying wing, and A04 VTOL aircraft. Shared UV mesh assets are stored under `Assets/Models/GeneratedGeometry`. Each aircraft gets a 512 x 512 four-region atlas for albedo, normal, specular and emission under `Assets/Textures`, plus four built-in Standard specular materials and a transparent propeller blur material under `Assets/Materials`. Flight profiles are stored under `Assets/Resources/Profiles`.

Each prefab has separate LOD0, LOD1 and LOD2 visual hierarchies, a root Rigidbody and simplified BoxCollider, moving components with independent pivots, navigation lights and a flight profile. Box, sphere, cylinder and torus mesh subdivision ratios target about 45% triangles at LOD1 and 12–17% at LOD2. The editor validator reports the actual triangle totals and fails if they fall outside the specified limits. The mesh library creates actual vertices, triangle indices, normals and UVs; no FBX file is claimed.

Generation skips existing texture, material, mesh, profile and prefab paths to preserve edits. Existing prefabs are not regenerated in place. Inspect and remove or rename an individual generated asset in Unity only if you intentionally want that asset regenerated. Do not delete manually modified assets without permission.

The current A04 prefab has animated VTOL nacelles and lift propellers, but its flight component uses the existing fixed-wing prototype physics until a dedicated VTOL simulation is implemented. Runtime animation uses `AircraftMovingPart` for rotors, surfaces, gimbals, folding arms, landing gear, tilt and lights. These assets remain ungenerated and unverified until the Unity editor command is run.

## Phase 5 environments

`Assets/Editor/EnvironmentSceneGenerator.cs` creates four scenes if their paths do not already exist. It also creates seven reusable prefabs: Tree, Streetlight, Building, Gate, LandingPad, Hangar and House. Scene variants share those modules and per-theme 512 x 512 albedo/emission atlases. The countryside uses one 64 x 64-cell terrain mesh with UVs and MeshCollider, plus conforming road and river meshes. Building and tree prefabs have three LODs. Generated static scenery is marked static for batching, while six transparent clouds drift with wind.

The city includes high-rise, commercial and residential blocks, roads, sidewalks, a bridge, parks, trees, rooftop pads and streetlights. The airport includes a runway, taxiway, markings, lights, hangars, control tower, parking apron and pads. The countryside includes hills, mountains, river, lake, fields, houses, trees, road and open landing area. The training center includes gates, pads, obstacles, checkpoints, practice runway and buildings. Ground and structural colliders are included. Water and painted road overlays use the underlying ground collider.

Lighting uses one directional sun, ambient light, a procedural skybox when available, linear fog and emissive geometry. Day, sunset and night are runtime presets, so no daytime lightmap is baked into the night scene. Graphics presets vary shadows, anti-aliasing, LOD bias and fog range. The reported 30 FPS, draw-call, triangle and memory goals require profiling on the target Android device; the generator does not claim them.
# Phase 6 runtime UI assets

Run **UAV Simulator > Generate UI** after generating aircraft and environments. The command preserves an existing `SimulatorHub.unity`, copies missing aircraft prefabs into `Assets/Resources/Aircraft`, and adds the hub first in Build Settings. Run **Validate UI** to check the eight runtime prefab copies. Existing copies are never replaced automatically, so regenerate them manually in Unity if a source aircraft prefab changes.

## Licensed model previews

Six downloaded FBX models with 2K textures are staged in `Assets/ThirdParty`. Choose **UAV Simulator > Generate Licensed Model Previews** to create or verify their separate material, visual prefab and Resources runtime copies. Existing preview prefabs and materials are skipped. The normal map texture import is configured by the command. During hub flights, Medium and High graphics use the camera drone, survey aircraft and VTOL visuals on their original physics bodies. Modern City replaces two procedural building renderers; Civilian Airport replaces three hangar renderers and the control tower renderer. The original colliders remain in use. Low graphics restores the original visuals. The downloaded aircraft meshes are single static meshes, so their propellers and control surfaces do not animate; their 19K triangle counts and 2K textures require Android profiling. License and source details are in `Documentation/ASSET_LICENSES.md`.

