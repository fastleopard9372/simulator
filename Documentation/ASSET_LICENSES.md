# Asset licenses

No external assets are used in Phase 1. Unity built-in primitives and the built-in Arial font are used for the generated test scenes.

Phase 4 aircraft meshes and texture atlases, and Phase 5 environment meshes, texture atlases and scene layouts, are original procedural output of this repository's editor scripts.

## Original work in this project

- The Camera Drone, Survey Plane and VTOL Plane models, their paint, carbon and propeller textures (`Tools/AircraftModels`, `Assets/Models/Aircraft`, `Assets/Textures/Aircraft`). The scratches and dirt in the paint come from the photographs listed under "Surface textures".
- Smoke and glow pictures (`Assets/Textures/Effects`).
- All sounds (`Assets/Resources/Audio`). They were calculated, not recorded.
- The three controller programs (`Firmware`).
- Interface icons and frames (`Assets/Textures/UI/GameUi.png`). `City.jpg` and `Airport.jpg` are screenshots of this project.
- `Grass_macro`, `Runway_macro`, `Clouds` and all `_glow` textures in `Assets/ThirdParty/Surfaces`.

## Font

Rajdhani SemiBold, copyright (c) 2014 Indian Type Foundry, SIL Open Font License 1.1. The license text is in `Assets/Fonts/Rajdhani-OFL.txt` and must stay with the font.

## Surface textures

The other textures in `Assets/ThirdParty/Surfaces` were made from [ambientCG](https://ambientcg.com) materials, downloaded on 2026-12-31. ambientCG publishes them under CC0 1.0, so no credit is required.

| Texture in the project | ambientCG material |
| --- | --- |
| Road, RoadJunction | Road007, Road012A |
| Asphalt detail, LaunchPad | Asphalt031 |
| Grass detail | Grass004 |
| Sidewalk | PavingStones128 |
| Concrete, Apron | Concrete034 |
| Gravel, RoofTiles | Gravel043, RoofingTiles014A |
| Corrugated, Bark, Foliage | CorrugatedSteel009, Bark014, LeafSet024 |
| FacadeBrick, FacadeStone, FacadeTower | Facade018A/B, Facade019A/B, Facade022A/B |
| FacadeOffice, FacadeGlass | Facade006, Facade001 |

The aircraft paint in `Assets/Textures/Aircraft` and `Tools/AircraftModels/Paint` contains scratches, fingerprints and stains from these ambientCG materials: Scratches002, Scratches003, Fingerprints002, SurfaceImperfections015, Smear003 and PaintedMetal004. The lettering uses the font named above.

## Downloaded visual model library

The following models were downloaded on 2026-12-30. Each source page states CC0 1.0. The FBX meshes and their 2048 x 2048 color and normal maps are in `Assets/ThirdParty`. AircraftHangar, CityBuilding and ControlTower are used in the scenes; their `metallic_smoothness.png` maps were made from the same downloads. **CameraDrone, SurveyDrone, VtolDrone and the copies in `Assets/Resources/VisualUpgrades` are no longer used by the app.**

| Asset | Creator/source | Triangles | Imported FBX SHA-256 |
| --- | --- | ---: | --- |
| CameraDrone | [Mint: Quadcopter Camera Drone](https://mint.gg/free-3d-models/quadcopter-camera-drone) | 19,020 | `C21E15A80D7B42D97C8FD329B91BD1EE7D5E6784D40AC2A8A3425095A4184E01` |
| SurveyDrone | [Mint: Fixed Wing Survey Drone](https://mint.gg/free-3d-models/fixed-wing-survey-drone) | 19,352 | `474BC9A0E8D36A9841D1DB3DC37270E90DFEC66EE66A9D07ED20378E9C4B6328` |
| VtolDrone | [Mint: VTOL Fixed Wing Drone](https://mint.gg/free-3d-models/vtol-fixed-wing-drone) | 18,824 | `E5CD818D88CD95586C119EA43C4A10C590D3E033552339BC7F10142928FB7211` |
| AircraftHangar | [Mint: Aircraft Hangar](https://mint.gg/free-3d-models/aircraft-hangar) | 19,970 | `6B6B7CCBBCD260083F48A4EF6D115A25B594356F1B4EB73495A57F62352E9D1B` |
| CityBuilding | [Mint: Realistic City Building](https://mint.gg/free-3d-models/realistic-city-building) | 19,750 | `B36CB527E3877179664A89790568290BBEED7AB261746A9B36DF094F683E1269` |
| ControlTower | [Mint: Airport Control Tower](https://mint.gg/free-3d-models/airport-control-tower) | 19,166 | `BD15C063DCD7CF43018D19AF898294FE96F740234F46DF5284863AFD69C07BAE` |

The last two were downloaded as GLB and converted to FBX with Blender 5.3. Their source GLBs remain in `SourceAssets/ThirdParty`. An additional recon drone was evaluated but its KTX2 textures did not decode in Blender; its unused source files were removed. No Sketchfab model was downloaded because the available download path required a user session; the Sketchfab models found also required individual attribution or license review.

## Audio

All sound files are original work; see the top of this page. No external audio files or licenses are used.

