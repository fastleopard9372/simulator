# Makes the sky pictures from the panoramas of ambientCG.
#   python SkyPictures.py <folder with one folder for each panorama> <result folder>
# The picture shows the whole sky from below: the middle is straight up, the circle at the edge is the horizon, north is at the top.
# Every sky is turned so that its sun stands in the south-east (145 degrees), where the light of the simulator comes from.
import json, os, sys
import numpy as np
from concurrent.futures import ProcessPoolExecutor
from PIL import Image
from scipy import ndimage as nd
SKIES = dict(SkyClear="DaySkyHDRI069B", SkyCloudy="DaySkyHDRI008B", SkyWindy="DaySkyHDRI015B", SkyRain="DaySkyHDRI020B", SkyWet="DaySkyHDRI048B", SkySnow="DaySkyHDRI021B", SkySunset="EveningSkyHDRI037B", SkyNight="NightSkyHDRI003")
SUN, N, RIM = 145.0, 2048, 0.49
def make(job):
    name, source, out = job; a = np.asarray(Image.open(os.path.join(source, "shown.jpg")).convert("RGB"), np.float32); h, w = a.shape[:2]; grey = nd.gaussian_filter(a.mean(2)[: h // 2], (14, 14), mode=("nearest", "wrap")); y, x = np.unravel_index(np.argmax(grey[: int(h * 0.495)]), grey.shape if False else grey[: int(h * 0.495)].shape)
    height = 90 - (y + 0.5) / h * 180; turn = SUN - (x + 0.5) / w * 360; k = (np.arange(N) + 0.5) / N * 2 - 1; X, Z = np.meshgrid(k / (2 * RIM), -k / (2 * RIM)); r2 = X ** 2 + Z ** 2; up = np.degrees(np.arcsin(np.clip((1 - r2) / (1 + r2), -1, 1))); az = np.degrees(np.arctan2(X, Z)); up = np.maximum(up, 0.6)
    px = ((az - turn) / 360 % 1) * w - 0.5; py = (90 - up) / 180 * h - 0.5; pad = np.concatenate([a[:, -8:], a, a[:, :8]], 1); big = np.stack([nd.map_coordinates(pad[..., c], [py, px + 8], order=1, mode="nearest") for c in range(3)], 2); Image.fromarray(np.clip(big + 0.5, 0, 255).astype(np.uint8)).save(os.path.join(out, name + ".jpg"), quality=90, subsampling=0)
    look = lambda e0, e1, az0, az1: a[int((90 - e1) / 180 * h):int((90 - e0) / 180 * h)][:, (np.arange(int((az0 - turn) / 360 * w), int((az1 - turn) / 360 * w)) % w)].mean((0, 1)) / 255
    c = lambda v: [round(float(q), 3) for q in v]
    return name, dict(sunHeight=round(float(height), 1), brightest=round(float(grey[y, x]), 1), top=c(look(60, 89, 0, 360)), middle=c(look(25, 45, 0, 360)), horizon=c(look(1.5, 6, SUN + 90, SUN + 270)), horizonSun=c(look(1.5, 6, SUN - 15, SUN + 15)), horizonAway=c(look(1.5, 6, SUN + 150, SUN + 210)))
if __name__ == "__main__":
    os.makedirs(sys.argv[2], exist_ok=True)
    with ProcessPoolExecutor(8) as ex: res = dict(ex.map(make, [(k, os.path.join(sys.argv[1], v), sys.argv[2]) for k, v in SKIES.items()]))
    for k, v in res.items(): print(k, v)
