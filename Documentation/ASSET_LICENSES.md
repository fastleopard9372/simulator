# Asset licenses

No external assets are used in Phase 1. Unity built-in primitives and the built-in Arial font are used for the generated test scenes.

Phase 4 aircraft meshes and texture atlases, and Phase 5 environment meshes, texture atlases and scene layouts, are original procedural output of this repository's editor scripts. The app no longer uses the Phase 5 scenery.

## Original work in this project

- The Camera Drone, Survey Plane and VTOL Plane models, their paint, carbon and propeller textures (`Tools/AircraftModels`, `Assets/Models/Aircraft`, `Assets/Textures/Aircraft`). The scratches and dirt in the paint come from the photographs listed under "Surface textures".
- The world: all buildings, vehicles, street furniture, trees, city blocks, the land with its mountains, the city map, and the scripts that made them (`Tools/WorldModels`, `Assets/World`). The facades were modelled and rendered for this project. Ground, leaves, land and sky contain photographs listed under "World pictures".
- Smoke and glow pictures (`Assets/Textures/Effects`).
- All sounds (`Assets/Resources/Audio`). They were calculated, not recorded.
- The three controller programs (`Firmware`).
- Interface icons and frames (`Assets/Textures/UI/GameUi.png`). `City.jpg`, `Airport.jpg` and the aircraft pictures (`Assets/Resources/Aircraft/Pictures`) were taken from this project.

## Font

Rajdhani SemiBold, copyright (c) 2014 Indian Type Foundry, SIL Open Font License 1.1. The license text is in `Assets/Fonts/Rajdhani-OFL.txt` and must stay with the font.

## World pictures

The photographs in `Assets/World/Pictures` and `Assets/Resources/Sky` come from [ambientCG](https://ambientcg.com), downloaded on 2026-12-31. ambientCG publishes them under CC0 1.0, so no credit is required.

| Picture in the project | ambientCG material |
| --- | --- |
| `SkyClear`, `SkyCloudy`, `SkyWindy` | DaySkyHDRI069B, DaySkyHDRI008B, DaySkyHDRI015B |
| `SkyRain`, `SkyWet`, `SkySnow` | DaySkyHDRI020B, DaySkyHDRI048B, DaySkyHDRI021B |
| `SkySunset`, `SkyNight` | EveningSkyHDRI037B, NightSkyHDRI003 |
| `CityGround_color` | Asphalt031, Concrete034, Concrete042A, Concrete048, PavingStones128, PavingStones146, Grass004, Grass006, Moss002, Ground037, Ground048, Ground054, Gravel041, RoofingTiles014A, WoodFloor007 |
| `Airfield_color` | Asphalt031, Concrete034 |
| `LandDetail`, `LandNear_color`, `LandFar_color` | Grass004, Ground106, Rock030 |
| `Foliage` | LeafSet010, LeafSet016, LeafSet024, Bark012 |

`CityWalls_color`, `CityWalls_data` and `FarWalls` contain no photographs.

## Surface textures

The aircraft paint in `Assets/Textures/Aircraft` and `Tools/AircraftModels/Paint` contains scratches, fingerprints and stains from these ambientCG materials: Scratches002, Scratches003, Fingerprints002, SurfaceImperfections015, Smear003 and PaintedMetal004. The lettering uses the font named above.

The textures in `Assets/ThirdParty/Surfaces` belong to the first scenery and are **no longer used by the app**. They were made from the ambientCG materials (CC0 1.0) Road007, Road012A, Asphalt031, Grass004, PavingStones128, Concrete034, Gravel043, RoofingTiles014A, CorrugatedSteel009, Bark014, LeafSet024, Facade001, Facade006, Facade018A/B, Facade019A/B and Facade022A/B. `Grass_macro`, `Runway_macro`, `Clouds` and all `_glow` textures there are original.

## Downloaded visual model library

The following models were downloaded on 2026-12-30. Each source page states CC0 1.0. The FBX meshes and their 2048 x 2048 color and normal maps are in `Assets/ThirdParty`. **The app no longer uses any of them**, nor the copies in `Assets/ThirdParty/VisualUpgrades`.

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
