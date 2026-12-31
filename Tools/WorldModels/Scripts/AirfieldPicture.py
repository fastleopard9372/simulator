# Paints runway, drone strip, taxiway and landing pad into one picture of 4096 x 4096.
#   python AirfieldPicture.py <folder with the ambientCG materials> <font file> <result.jpg> <layout.json>
import json, os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont
SOURCE, FONT, OUT, LAYOUT = sys.argv[1:5]; S = 4096; B = 32
def photo(name, metres, w, h, scale):
    n = max(8, round(metres * scale)); im = Image.open(os.path.join(SOURCE, name, "Color.jpg")).convert("RGB"); iw, ih = im.size; a = np.asarray(im.resize((n, max(1, round(n * ih / iw))), Image.LANCZOS), np.float32) / 255; return np.tile(a, (-(-h // a.shape[0]), -(-w // a.shape[1]), 1))[:h, :w]
def noise(seed, w, h, size, soft=2.0):
    """size = largest clouds in pixels; repeats at the edges"""
    r = np.random.default_rng(seed); fy, fx = np.meshgrid(np.fft.fftfreq(h), np.fft.fftfreq(w), indexing="ij"); f = np.hypot(fx, fy); g = np.where(f >= 0.7 / size, 1 / np.maximum(f * size, 1e-3) ** soft, 0); a = np.fft.ifft2(np.fft.fft2(r.standard_normal((h, w))) * g).real; return np.clip(0.5 + a / a.std() * 0.22, 0, 1).astype(np.float32)[..., None]
class Sheet:
    def __init__(self, wide, long, scale, tone, seed, base="Asphalt031"):
        self.w, self.h, self.s = round(wide * scale), round(long * scale), scale; a = photo(base, 3 if base == "Asphalt031" else 6, self.w, self.h, scale); d = a / a.reshape(-1, 3).mean(0); d = d.mean(2, keepdims=True) * 0.5 + d * 0.5; self.a = np.array(tone, np.float32) / 255 * (1 + (d - 1) * 0.75); self.a = self.a * (0.88 + 0.24 * noise(seed, self.w, self.h, 6 * scale)) * (0.94 + 0.12 * noise(seed + 1, self.w, self.h, scale, 1.2)); self.wide, self.long = wide, long
    def mask(self, draw):
        k = 2; im = Image.new("L", (self.w * k, self.h * k), 0); draw(ImageDraw.Draw(im), self.s * k); return np.asarray(im.resize((self.w, self.h), Image.BOX), np.float32)[..., None] / 255
    def paint(self, draw, colour=(214, 214, 210), wear=0.35, seed=7): n = noise(seed, self.w, self.h, 1.5 * self.s, 0.9); m = self.mask(draw) * np.clip(1.25 - wear * 1.6 * n, 0, 1); self.a = self.a * (1 - m) + np.array(colour, np.float32) / 255 * (0.9 + 0.2 * n) * m; return self
    def dark(self, m): self.a = self.a * (1 - m); return self
    def text(self, words, x, y, high, colour=(214, 214, 210)):
        """Painted letters, stretched along the runway; x, y = middle in metres from the upper left corner."""
        f = ImageFont.truetype(FONT, 400); b = f.getbbox(words); im = Image.new("L", (b[2] - b[0], b[3] - b[1]), 0); ImageDraw.Draw(im).text((-b[0], -b[1]), words, font=f, fill=255); h = round(high * self.s); w = round(h * im.size[0] / im.size[1] * 0.72); im = im.resize((w, h), Image.LANCZOS); m = np.zeros((self.h, self.w, 1), np.float32); x0, y0 = round(x * self.s - w / 2), round(y * self.s - h / 2); m[y0:y0 + h, x0:x0 + w, 0] = np.asarray(im, np.float32) / 255; n = noise(9, self.w, self.h, 1.5 * self.s, 0.9); m = m * np.clip(1.25 - 0.55 * n, 0, 1); self.a = self.a * (1 - m) + np.array(colour, np.float32) / 255 * m; return self
box = lambda d, s, x0, y0, x1, y1: d.rectangle([x0 * s, y0 * s, x1 * s - 1, y1 * s - 1], fill=255)
def seams(sheet, step, along=True):
    def draw(d, s):
        for k in range(1, int(sheet.wide / step)): box(d, s, k * step - 0.02, 0, k * step + 0.02, sheet.long)
    return sheet.dark(sheet.mask(draw) * 0.35)
def runway(seed, rubber):
    r = seams(Sheet(30, 60, 32, (92, 93, 95), seed), 5); x = (np.arange(r.w) + 0.5) / r.s - 15; t = np.zeros_like(x)
    for c in (-2.4, 2.4): t += np.exp(-((x - c) / 1.5) ** 2) * rubber
    t += np.exp(-(x / 4.5) ** 2) * rubber * 0.4; r.dark((t[None, :, None] * (0.55 + 0.9 * noise(seed + 5, r.w, r.h, 9 * r.s))).astype(np.float32)); return r.paint(lambda d, s: (box(d, s, 0.6, 0, 1.5, 60), box(d, s, 28.5, 0, 29.4, 60)))
def middle(): return runway(1, 0.12).paint(lambda d, s: box(d, s, 14.55, 15, 15.45, 45))
def end(number):
    """The runway starts at the lower end of the picture."""
    r = runway(3, 0.10)
    def draw(d, s):
        for k in range(4): x = 2.7 + k * 3.0; box(d, s, x, 28, x + 1.8, 56); box(d, s, 30 - x - 1.8, 28, 30 - x, 56)
        box(d, s, 0.6, 58.2, 29.4, 59.4)
    return r.paint(draw).text(number, 15, 17, 9.0)
def aim(): return runway(5, 0.42).paint(lambda d, s: (box(d, s, 14.55, 0, 15.45, 12), box(d, s, 14.55, 42, 15.45, 60), *[box(d, s, a, 8, a + 3.4, 50) for a in (6.0, 20.6)]))
def strip(long, seed): return seams(Sheet(14, long, 64, (86, 88, 91), seed), 3.5).paint(lambda d, s: (box(d, s, 0.35, 0, 0.6, long), box(d, s, 13.4, 0, 13.65, long)))
def strip_mid(): return strip(14, 11).paint(lambda d, s: box(d, s, 6.9, 3, 7.1, 11))
def strip_arrow(): return strip(12, 12).paint(lambda d, s: (box(d, s, 6.9, 0, 7.1, 5), d.polygon([(x * s, y * s) for x, y in ((7, 6.2), (4.9, 9), (6.2, 9), (6.2, 11.2), (7.8, 11.2), (7.8, 9), (9.1, 9))], fill=255)))
def strip_end(number):
    """The strip starts at the lower end of the picture."""
    def draw(d, s):
        box(d, s, 0.35, 15.2, 13.65, 15.6)
        for k in range(5): x = 1.2 + k * 1.15; box(d, s, x, 8, x + 0.65, 14.5); box(d, s, 14 - x - 0.65, 8, 14 - x, 14.5)
    return strip(16, 13).paint(draw).text(number, 7, 3.4, 4.4)
Y = (206, 158, 40)
def taxi(): r = seams(Sheet(15, 30, 64, (98, 98, 99), 17), 5); return r.paint(lambda d, s: (box(d, s, 7.40, 0, 7.60, 30), *[box(d, s, a, 0, a + 0.15, 30) for a in (0.9, 1.25, 13.6, 13.95)]), Y)
def hold():
    r = seams(Sheet(15, 15, 64, (98, 98, 99), 19), 5)
    def draw(d, s):
        box(d, s, 7.40, 0, 7.60, 15); [box(d, s, a, 0, a + 0.15, 15) for a in (0.9, 1.25, 13.6, 13.95)]; [box(d, s, 1.4, y, 13.6, y + 0.3) for y in (6.0, 6.6)]
        for k in range(7): [box(d, s, 1.6 + k * 1.75, y, 2.5 + k * 1.75, y + 0.3) for y in (7.2, 7.8)]
    return r.paint(draw, Y)
def pad():
    """Landing place for drones, 14 x 14 m."""
    r = Sheet(14, 14, 64, (120, 122, 124), 23, "Concrete034"); c = 7
    ring = lambda q, w, col, wear=0.3: r.paint(lambda d, s: d.ellipse([(c - q) * s, (c - q) * s, (c + q) * s, (c + q) * s], outline=255, width=round(w * s)), col, wear)
    r.paint(lambda d, s: d.ellipse([(c - 5.6) * s, (c - 5.6) * s, (c + 5.6) * s, (c + 5.6) * s], fill=255), (58, 76, 92), 0.25); ring(5.7, 0.35, (222, 222, 218)); ring(3.0, 0.22, (222, 170, 44)); r.paint(lambda d, s: (box(d, s, 0.2, 0.2, 13.8, 0.45), box(d, s, 0.2, 13.55, 13.8, 13.8), box(d, s, 0.2, 0.2, 0.45, 13.8), box(d, s, 13.55, 0.2, 13.8, 13.8)), (222, 170, 44)); return r.paint(lambda d, s: (box(d, s, 5.7, 5.4, 6.25, 8.6), box(d, s, 7.75, 5.4, 8.3, 8.6), box(d, s, 5.7, 6.75, 8.3, 7.25)), (226, 226, 222), 0.2)
sheet = np.zeros((S, S, 3), np.float32); rects = {}
def put(name, r, x, y, wrap=True):
    a = np.clip(r.a, 0, 1); h, w = a.shape[:2]; p = np.pad(a, ((B, B), (B, B), (0, 0)), "wrap" if wrap else "edge"); p[:, :B] = p[:, B:B + 1]; p[:, -B:] = p[:, -B - 1:-B]; hh, ww = min(p.shape[0], S - y), min(p.shape[1], S - x); sheet[y:y + hh, x:x + ww] = p[:hh, :ww]; rects[name] = [(x + B) / S, 1 - (y + B + h) / S, (x + B + w) / S, 1 - (y + B) / S]
put("RunwayMid", middle(), 0, 0); put("RunwayEnd36", end("36"), 1024, 0, False); put("RunwayEnd18", end("18"), 2048, 0, False); put("RunwayAim", aim(), 3072, 0); put("StripEnd36", strip_end("36"), 0, 2048, False); put("StripMid", strip_mid(), 0, 3136); put("StripEnd18", strip_end("18"), 1024, 2048, False); put("StripArrow", strip_arrow(), 1024, 3136, False); put("Taxi", taxi(), 2048, 2048); put("Pad", pad(), 3072, 2048, False); put("Hold", hold(), 3072, 3040)
Image.fromarray((sheet * 255 + 0.5).astype(np.uint8)).save(OUT, quality=91, subsampling=0); json.dump(rects, open(LAYOUT, "w"), indent=1); print("airfield packed")
