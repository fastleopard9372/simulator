# Puts branches, bark, hedge, grass and the pictures of whole trees into one picture of 2048 x 2048 with transparency.
#   python FoliagePicture.py <folder of the trees> <folder with the ambientCG materials> <result.png> [layout.json]
import json, os, sys
import numpy as np
from PIL import Image
T, SOURCE, OUT = sys.argv[1:4]; LAYOUT = sys.argv[4] if len(sys.argv) > 4 else None
S = 2048; sheet = np.zeros((S, S, 4), np.float32)                 # colours multiplied by the opacity
def put(im, x, y, w, h, rim=2):
    a = np.asarray(im.convert("RGBA"), np.float32) / 255; a[..., :3] *= a[..., 3:]; b = [np.asarray(Image.fromarray(a[..., k]).resize((w - 2 * rim, h - 2 * rim), Image.LANCZOS)) for k in range(4)]; sheet[y + rim:y + h - rim, x + rim:x + w - rim] = np.clip(np.stack(b, 2), 0, 1)
pic = lambda n: Image.open(os.path.join(T, n + ".png")); rects = {}
def place(name, im, x, y, w, h): put(im, x, y, w, h); rects[name] = [(x + 2) / S, 1 - (y + h - 2) / S, (x + w - 2) / S, 1 - (y + 2) / S]
for i, n in enumerate(("Linden", "Oak", "Maple", "Spruce")): place("Branch" + n, pic("Branch" + n), i * 512, 0, 512, 512)
b = Image.open(os.path.join(SOURCE, "Bark012", "Color.jpg")).convert("RGB"); w, h = b.size; b = b.crop((0, 0, w // 2, h)).resize((128, 256), Image.LANCZOS); two = Image.new("RGB", (128, 512)); two.paste(b, (0, 0)); two.paste(b, (0, 256)); a = np.asarray(two, np.float32); a = a / a.mean((0, 1)) * np.array((92, 80, 68)); put(Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)), 1920, 1536, 128, 512, 0); rects["Bark"] = [1922 / S, 2 / S, 2046 / S, 510 / S]
place("LeafWall", pic("LeafWall"), 1664, 1792, 256, 256); place("GrassTuft", pic("GrassTuft"), 1664, 1664, 256, 128)
if LAYOUT:
    sizes = json.load(open(os.path.join(T, "sizes.json"))); names = sorted(sizes, key=lambda n: -sizes[n][1]); K = 37.0; x, y, row = 0, 516, 0
    for n in names:
        w, h = max(48, round(sizes[n][0] * K)), max(48, round(sizes[n][1] * K))
        if sizes[n][1] < 3: w, h = w * 3, h * 3
        if x + w > S: x = 0; y += row + 4; row = 0
        place(n + "_side", pic(n + "_side"), x, y, w, h); x += w + 4; row = max(row, h)
    x = 0; y += row + 4; row = 0
    for n in names:
        w = max(40, round(sizes[n][0] * 26))
        if sizes[n][1] < 3: w *= 3
        if x + w > (1660 if y + w > 1532 else S): x = 0; y += row + 4; row = 0
        place(n + "_top", pic(n + "_top"), x, y, w, w); x += w + 4; row = max(row, w)
    assert y + row <= S, (y, row); print("used rows", y + row); json.dump(dict(rects=rects, sizes=sizes), open(LAYOUT, "w"), indent=1)
rgb, alpha = sheet[..., :3], sheet[..., 3:]; fill, weight = rgb.copy(), alpha.copy(); col = np.where(alpha > 0.02, rgb / np.maximum(alpha, 1e-4), 0); known = (alpha > 0.02).astype(np.float32); acc, w = col * known, known.copy(); level = [(acc, w)]
while level[-1][0].shape[0] > 1: c, k = level[-1]; r = lambda q: (q[0::2, 0::2] + q[1::2, 0::2] + q[0::2, 1::2] + q[1::2, 1::2]) / 4; level.append((r(c), r(k)))
out = level[-1][0] / np.maximum(level[-1][1], 1e-6)
for c, k in reversed(level[:-1]): up = out.repeat(2, 0).repeat(2, 1); m = np.minimum(k, 1); out = np.where(k > 1e-6, c / np.maximum(k, 1e-6), up) * m + up * (1 - m)     # transparent areas get the colour of the nearest leaves
Image.fromarray((np.clip(np.concatenate([out, alpha], 2), 0, 1) * 255 + 0.5).astype(np.uint8), "RGBA").save(OUT); print("saved", OUT)
