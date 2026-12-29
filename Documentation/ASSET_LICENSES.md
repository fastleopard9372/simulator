# Asset licenses

No external assets are used in Phase 1. Unity built-in primitives and the built-in Arial font are used for the generated test scenes.

Phase 4 aircraft meshes and texture atlases are original procedural output of this repository's editor scripts. The prefabs use Unity built-in Standard shaders. No external aircraft model, texture or recording is included.

Phase 5 environment meshes, texture atlases and scene layouts are original procedural output of this repository's editor scripts. Reusable props use Unity built-in primitives and shaders. No external environment asset is included.

## Downloaded visual model library

The following models were downloaded on 2026-12-30. Each source page states CC0 1.0. Original prefabs and scenes remain available. The FBX meshes and their 2048 x 2048 color and normal maps are in `Assets/ThirdParty`. The preview generator creates separate Standard materials and `_Visual.prefab` files without replacing existing prefabs. Runtime copies in `Assets/Resources/VisualUpgrades` are used at Medium and High quality. Aircraft retain the original physics and colliders; the new meshes remain static and do not include moving rotors or LODs.

| Asset | Creator/source | Triangles | Imported FBX SHA-256 |
| --- | --- | ---: | --- |
| CameraDrone | [Mint: Quadcopter Camera Drone](https://mint.gg/free-3d-models/quadcopter-camera-drone) | 19,020 | `C21E15A80D7B42D97C8FD329B91BD1EE7D5E6784D40AC2A8A3425095A4184E01` |
| SurveyDrone | [Mint: Fixed Wing Survey Drone](https://mint.gg/free-3d-models/fixed-wing-survey-drone) | 19,352 | `474BC9A0E8D36A9841D1DB3DC37270E90DFEC66EE66A9D07ED20378E9C4B6328` |
| VtolDrone | [Mint: VTOL Fixed Wing Drone](https://mint.gg/free-3d-models/vtol-fixed-wing-drone) | 18,824 | `E5CD818D88CD95586C119EA43C4A10C590D3E033552339BC7F10142928FB7211` |
| AircraftHangar | [Mint: Aircraft Hangar](https://mint.gg/free-3d-models/aircraft-hangar) | 19,970 | `6B6B7CCBBCD260083F48A4EF6D115A25B594356F1B4EB73495A57F62352E9D1B` |
| CityBuilding | [Mint: Realistic City Building](https://mint.gg/free-3d-models/realistic-city-building) | 19,750 | `B36CB527E3877179664A89790568290BBEED7AB261746A9B36DF094F683E1269` |
| ControlTower | [Mint: Airport Control Tower](https://mint.gg/free-3d-models/airport-control-tower) | 19,166 | `BD15C063DCD7CF43018D19AF898294FE96F740234F46DF5284863AFD69C07BAE` |

The last two were downloaded as GLB and converted to FBX with Blender 5.3. Their source GLBs remain in `SourceAssets/ThirdParty`. A [tevy recon drone](https://tevy.dev/models/quad-rotor-recon-drone) with three LODs was also downloaded under CC0 but remains in `SourceAssets/ThirdParty`: its KTX2 textures did not decode in Blender and it was not imported into Unity. No Sketchfab model was downloaded because direct downloads require a user session; the Sketchfab models found also require individual attribution or license review.
# Phase 6 audio

Phase 6 motor, wind, ambient, impact and UI sound effects are original waveforms generated in memory by `SimulatorAudio.cs`. No external audio files or licenses are used.

