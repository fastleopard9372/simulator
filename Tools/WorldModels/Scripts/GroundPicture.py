# Packs the 16 ground pictures into one picture of 4096 x 4096.   python GroundPicture.py <folder of the single pictures> <result.jpg> <layout.json>
import json, os, sys
from PIL import Image
NAMES = "Road RoadEnd Junction Pavements Plaza Lawn Parking Yard RoofGravel RoofMembrane RoofTiles RoofMetal Courts Pitch Beds Paths".split(); S = 4096; im = Image.new("RGB", (S, S)); rects = {}
for i, n in enumerate(NAMES): x, y = i % 4 * 1024, i // 4 * 1024; im.paste(Image.open(os.path.join(sys.argv[1], n + ".png")).convert("RGB"), (x, y)); rects[n] = [(x + 32) / S, 1 - (y + 992) / S, (x + 992) / S, 1 - (y + 32) / S]
im.save(sys.argv[2], quality=92, subsampling=0); json.dump(rects, open(sys.argv[3], "w"), indent=1); print("ground packed")
