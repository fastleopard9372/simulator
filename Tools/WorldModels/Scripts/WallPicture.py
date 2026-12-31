# Packs the pictures of CityPictures.py into one wall picture (colour + data) and makes the small wall strips for far buildings.
#   python WallPicture.py <folder of the single pictures> <result folder> <layout.json>
# Data picture: red, green = relief; blue = 0 wall, 0.5 glass, up to 1 glass or sign that shines at night.
# Every room of a facade has another value; the shader switches on only the rooms above a value that is different for each floor.
import json, os, sys
import numpy as np
from PIL import Image
SRC, OUT, LAYOUT = sys.argv[1:4]; S = 4096
FACADES = "GlassBlue GlassFins Ribbon ConcreteGrid Louvers Granite LoggiaWhite Brick PanelFlats Timber Stucco Loft".split()
STREET = "ShopsSmall ShopsLarge Lobby Homes Service Arcade".split(); BLANK = "Concrete Plaster BrickWall Metal".split()
KIT = dict(RailGlass=(4, 1.1, 60), RailWhite=(4, 1.1, 60), RailBars=(4, 1.1, 60), UnitSide=(3, 1.5, 60), UnitTop=(3, 1.5, 60), Louver=(1.6, 1.6, 50), RoofDoor=(2.4, 2.4, 60), Solar=(3, 1.5, 60), Skylight=(1.6, 1.6, 50), Planks=(1.6, 1.6, 50), Container=(6, 2.5, 40), SignHotel=(4.8, 1, 50), SignCinema=(4.8, 1, 50), SignSchool=(4.8, 1, 50), SignLogistics=(4.8, 1, 50), SignCentre=(4.8, 1, 50), Poster=(1.2, 1.8, 50),
           SedanSide=(4.46, 1.45, 60), SedanTop=(4.46, 1.8, 60), SedanFront=(1.8, 1.44, 60), SedanRear=(1.8, 1.44, 60), HatchSide=(4.18, 1.64, 60), HatchTop=(4.18, 1.84, 60), HatchFront=(1.84, 1.62, 60), HatchRear=(1.84, 1.62, 60), VanSide=(5.5, 2.3, 50), VanTop=(5.5, 2.04, 50), VanFront=(2.04, 2.28, 50), VanRear=(2.04, 2.28, 50), BusSide=(11, 3, 36), Colours=(3.2, 0.8, 40))
ROOMS = np.random.default_rng(11)
color, data = np.zeros((S, S, 3), np.uint8), np.zeros((S, S, 3), np.uint8); data[...] = (128, 128, 0); rects = {}
def rooms(glow):
    order = ROOMS.permutation(16); part = (glow.shape[0] - 64) // 4; j, i = np.indices(glow.shape); cell = ((j - 32) // part % 4) * 4 + (i - 32) // part % 4
    return glow * (0.10 + 0.90 * order[cell] / 15)
def load(n):
    c, d, g = (np.asarray(Image.open(os.path.join(SRC, n + k)).convert("RGB")) for k in ("_color.png", "_normal.png", "_glass.png")); glow = d[..., 2].astype(np.float32); glass = g[..., 0].astype(np.float32); glow = rooms(glow) if n in FACADES else glow; d = d.copy(); d[..., 2] = np.clip(np.maximum(glass, glow) * 0.5 + glow * 0.5, 0, 255); return c, d
def put(n, x, y, border, metres):
    c, d = load(n); h, w = c.shape[:2]; color[y:y + h, x:x + w] = c; data[y:y + h, x:x + w] = d; rects[n] = dict(uv=[(x + border) / S, 1 - (y + h - border) / S, (x + w - border) / S, 1 - (y + border) / S], size=list(metres))
for i, n in enumerate(FACADES): put(n, i % 4 * 1024, i // 4 * 1024, 32, (12.8, 12.8))
for i, n in enumerate(STREET): put(n, i // 3 * 1024 + 12, 3072 + i % 3 * 341, 20, (12.8, 4.0))
for i, n in enumerate(BLANK): put(n, 2048 + i % 2 * 512, 3072 + i // 2 * 512, 16, (6.4, 6.4))
x, y, row = 3072, 3072, 0
for n in sorted(KIT, key=lambda n: -Image.open(os.path.join(SRC, n + "_color.png")).size[1]):
    w, h = Image.open(os.path.join(SRC, n + "_color.png")).size
    if x + w > S: x = 3072; y += row; row = 0
    assert y + h <= S, n; put(n, x, y, 0 if n == "Colours" else 6, KIT[n][:2]); x += w; row = max(row, h)
print("kit used", y + row - 3072, "of 1024")
os.makedirs(OUT, exist_ok=True); Image.fromarray(color).save(os.path.join(OUT, "CityWalls_color.jpg"), quality=93, subsampling=0); Image.fromarray(data).save(os.path.join(OUT, "CityWalls_data.jpg"), quality=93, subsampling=0)
# far strips: 8 windows x 32 floors in 128 x 512 pixels; opacity = data blue
far = np.zeros((512, 2048, 4), np.uint8); r = np.random.default_rng(5)
for i, n in enumerate(FACADES + BLANK):
    c, d = load(n); b = 32 if n in FACADES else 16; a = np.dstack([c, d[..., 2]])[b:-b, b:-b]; blank = n in BLANK; k = 32 if blank else 64
    a = np.stack([np.asarray(Image.fromarray(a[..., q]).resize((k, k), Image.BOX)) for q in range(4)], 2); a = np.tile(a, (512 // k, 128 // k, 1))
    if not blank:
        for f in range(32): a[f * 16:f * 16 + 16] = np.roll(a[f * 16:f * 16 + 16], 32 * int(r.integers(0, 4)), 1)
    far[:, i * 128:i * 128 + 128] = a; rects.setdefault(n, {})["far"] = i
Image.fromarray(far, "RGBA").save(os.path.join(OUT, "FarWalls.png")); json.dump(rects, open(LAYOUT, "w"), indent=1); print(len(rects), "pictures packed")
