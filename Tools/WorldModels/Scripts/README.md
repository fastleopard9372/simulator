# How the world was made

You do not need these scripts for normal work. Models, pictures, land and city blocks can all be changed by hand in Blender, in a picture program and in Unity: see `HOW_TO_EDIT.md`.

The scripts show where everything comes from, and they can make it again. Results of a script replace changes made by hand, so save copies first.

| Script | Makes | Needs |
| --- | --- | --- |
| `City.py` with `Shapes.py`, `Buildings.py`, `Props.py`, `Blocks.py`, `Places.py`, `Thin.py` | Buildings, cars, lamps, ground of the blocks, and `CityPlan.json` | Blender |
| `Trees.py`, then `FoliagePicture.py` | Trees and `Foliage.png` | Blender, Python, photos |
| `CityPictures.py`, then `WallPicture.py` | `CityWalls_color.jpg`, `CityWalls_data.jpg`, `FarWalls.png` | Blender, Python |
| `GroundPictures.py`, then `GroundPicture.py` | `CityGround_color.jpg` | Python, photos |
| `AirfieldPicture.py` | `Airfield_color.jpg` | Python, photos |
| `Land.py` | Heights, `WorldMap.png`, `Roads.txt` and the pictures of the land | Python, photos |
| `SkyPictures.py` | The eight sky pictures | Python, photos |

- The first lines of each script show the command.
- Python needs `numpy`, `scipy` and `Pillow`.
- The photos are free materials (CC0) from ambientCG.com. Their names are in the scripts and in `Documentation/ASSET_LICENSES.md`. Save them as `<folder>/<name>/Color.jpg`, the opacity of leaves as `Opacity.jpg`, and the finished picture of a sky as `shown.jpg`.
- The files in `atlas` say where each picture lies in the large pictures.

## Files in the folder above

| File | Contents |
| --- | --- |
| `*.blend` | The models. `ExportToUnity.bat` sends them to Unity |
| `CityPlan.json` | First version of every block and the boxes that can be hit. Used only when a block or `Models.asset` is missing |
| `Heights.raw` | First version of the land: 1025 x 1025 numbers of 16 bit, from south to north. Height in metres = -20 + number / 65535 x 2048 |
| `foliage.json` | Place of each tree in `Foliage.png` |
