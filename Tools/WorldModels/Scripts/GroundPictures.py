# Paints the 16 ground and roof pictures of the city (each 12 x 12 m, 960 pixels, plus a border of 32 pixels) from CC0 photos.
#   python GroundPictures.py <folder with the ambientCG materials> <folder for the pictures> [names]
import os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont
SOURCE, OUT, WANTED = sys.argv[1], sys.argv[2], sys.argv[3:]
N, B, P = 960, 32, 80                       # pixels of 12 m, border, pixels per metre
_photos = {}

def photo(name, metres, turn=0):
    """A photo repeated over 12 x 12 m. metres is the size of one repeat and must divide 12."""
    key = (name, metres, turn)
    if key not in _photos:
        n = round(metres * P); im = Image.open(os.path.join(SOURCE, name, "Color.jpg")).convert("RGB"); w, h = im.size
        a = np.asarray(im.resize((n, max(1, round(n * h / w))), Image.LANCZOS), np.float32) / 255; a = np.rot90(a, turn); k = -(-N // a.shape[0]), -(-N // a.shape[1])
        _photos[key] = np.tile(a, (k[0], k[1], 1))[:N, :N]
    return _photos[key]

def toned(a, colour, contrast=1.0, grey=0.0):
    """The photo with another average colour. grey removes its own colour differences."""
    m = a.reshape(-1, 3).mean(0); d = a / m
    if grey: d = d * (1 - grey) + d.mean(2, keepdims=True) * grey
    return np.clip(np.array(colour, np.float32) / 255 * (1 + (d - 1) * contrast), 0, 1)

def noise(seed, size, soft=2.0):
    """Clouds from 0 to 1 that repeat after the picture. size = size of the largest clouds in metres."""
    r = np.random.default_rng(seed); f = np.hypot(*np.meshgrid(np.fft.fftfreq(N, 1 / N), np.fft.fftfreq(N, 1 / N))); low = max(1.0, 12 / size)
    g = np.where(f >= low * 0.7, 1 / np.maximum(f, 1) ** soft, 0); a = np.fft.ifft2(np.fft.fft2(r.standard_normal((N, N))) * g).real
    return np.clip(0.5 + a / a.std() * 0.22, 0, 1).astype(np.float32)[..., None]

class Lines:
    """Sharp shapes, drawn 3 times larger and then reduced. Units are metres; y runs along the road."""
    def __init__(self, scale=P): self.k = 3; self.s = scale * self.k; self.im = Image.new("L", (N * self.k, N * self.k), 0); self.d = ImageDraw.Draw(self.im)
    def box(self, x0, y0, x1, y1, v=255): self.d.rectangle([x0 * self.s, y0 * self.s, x1 * self.s - 1, y1 * self.s - 1], fill=v); return self
    def ring(self, x, y, r, w, a=0, b=360): self.d.arc([(x - r) * self.s, (y - r) * self.s, (x + r) * self.s, (y + r) * self.s], a, b, fill=255, width=max(1, round(w * self.s))); return self
    def disc(self, x, y, r, v=255): self.d.ellipse([(x - r) * self.s, (y - r) * self.s, (x + r) * self.s, (y + r) * self.s], fill=v); return self
    def poly(self, points, v=255): self.d.polygon([(x * self.s, y * self.s) for x, y in points], fill=v); return self
    def line(self, points, w): self.d.line([(x * self.s, y * self.s) for x, y in points], fill=255, width=max(1, round(w * self.s)), joint="curve"); return self
    def mask(self): return np.asarray(self.im.resize((N, N), Image.BOX), np.float32)[..., None] / 255

def mix(a, b, m): return a * (1 - m) + b * m
def paint(a, lines, colour, seed=1, wear=0.55):
    """Road paint, partly worn away."""
    n = noise(seed, 1.5, 0.9); return mix(a, np.array(colour, np.float32) / 255 * (0.85 + 0.3 * photo("Asphalt031", 3)), lines.mask() * np.clip(1.35 - wear * 1.6 * n, 0, 1))
def cracks(a, seed, count, dark=0.55, wide=0.018):
    r = np.random.default_rng(seed); l = Lines()
    for _ in range(count):
        x, y, d = r.uniform(0, 12), r.uniform(0, 12), r.uniform(0, 6.28); p = [(x, y)]
        for _ in range(r.integers(8, 26)): d += r.normal(0, 0.45); x += np.cos(d) * 0.18; y += np.sin(d) * 0.18; p.append((x, y))
        for ox in (-12, 0, 12):
            for oy in (-12, 0, 12): l.line([(u + ox, v + oy) for u, v in p], wide)
    return a * (1 - l.mask() * (1 - dark))
def cover(a, x, y, r=0.33):
    a = a * (1 - Lines().disc(x, y, r + 0.05).mask() * 0.35); a = mix(a, toned(photo("Concrete042A", 3), (72, 71, 70)), Lines().disc(x, y, r).mask()); g = Lines()
    for k in range(-3, 4): g.box(x - r * 0.75, y + k * 0.085 - 0.012, x + r * 0.75, y + k * 0.085 + 0.012)
    return a * (1 - g.mask() * 0.45)

def asphalt(seed, tone=(86, 87, 89)):
    a = toned(photo("Asphalt031", 3), tone, 0.75, 0.5); return a * (0.90 + 0.20 * noise(seed, 6)) * (0.95 + 0.10 * noise(seed + 1, 1, 1.2))
def tracks(a, power=0.10):
    """Lanes are polished by tyres and dirty in the middle."""
    x = (np.arange(N) + 0.5) / P - 6; t = np.zeros(N, np.float32)
    for c in (-1.75, 1.75):
        for o in (-0.8, 0.8): t += np.exp(-((x - c - o) / 0.32) ** 2) * power
        t -= np.exp(-((x - c) / 0.25) ** 2) * power * 0.9
    t -= np.clip((np.abs(x) - 5.35) / 0.65, 0, 1) * 0.28; return a * (1 + t[None, :, None])
WHITE, YELLOW = (205, 205, 200), (196, 150, 44)

def road():
    a = asphalt(3); a = mix(a, asphalt(9, (76, 77, 80)), Lines().box(6.5, 2.2, 8.9, 5.1).box(1.1, 7.4, 2.2, 11.0).mask()); a = tracks(cracks(a, 5, 9)); l = Lines()
    for y in (0, 6): l.box(5.94, y + 1.5, 6.06, y + 4.5)
    for s in (2.45, 9.45): l.box(s, 0, s + 0.10, 12)
    for y in (0, 6):
        l.box(0.15, y, 2.45, y + 0.10); l.box(9.55, y, 11.85, y + 0.10)
    return cover(paint(a, l, WHITE), 4.2, 9.0)
def road_end():
    """The junction is at the upper end of the picture (y = 0). Left half: cars that arrive."""
    a = tracks(cracks(asphalt(13), 15, 6), 0.13); l = Lines()
    for k in range(12): l.box(k + 0.25, 0.8, k + 0.75, 4.0)
    l.box(0.3, 5.0, 5.9, 5.4); l.box(5.94, 5.4, 6.06, 12); l.box(3.2, 8.2, 3.35, 11.4).poly([(3.275, 6.9), (2.95, 8.3), (3.6, 8.3)]); l.box(1.15, 8.6, 1.3, 11.4).poly([(0.45, 8.5), (1.25, 8.0), (1.25, 9.0)]).box(1.0, 8.42, 1.3, 8.6)
    return paint(a, l, WHITE, 2, 0.6)
def junction():
    a = asphalt(23, (82, 83, 86)); y, x = np.mgrid[0:N, 0:N] / P - 6; r = np.hypot(np.abs(x) - 6, np.abs(y) - 6)
    a = a * (1 + 0.09 * np.exp(-((r - 4.3) / 0.35) ** 2) + 0.08 * np.exp(-((r - 5.9) / 0.35) ** 2) - 0.10 * np.exp(-(np.hypot(x, y) / 1.6) ** 2))[..., None]
    a = mix(a, asphalt(27, (75, 76, 79)), Lines().box(7.0, 4.4, 10.4, 6.1).mask()); return cover(cover(cracks(a.astype(np.float32), 25, 10), 4.0, 7.2), 8.2, 8.4, 0.28)
def pavements():
    """Three strips of 3 m, each with 0.5 m of rest at both sides: slabs, slabs with tree pits, bricks. The kerb is at the left."""
    out = np.zeros((N, N, 3), np.float32); slab = toned(photo("Concrete034", 6), (158, 155, 148), 0.8) * (0.86 + 0.28 * noise(31, 4)); j = Lines(); r = np.random.default_rng(4); t = Lines()
    for k in range(0, 24):
        j.box(0, k * 0.5 - 0.006, 12, k * 0.5 + 0.006)
        for i in range(0, 25): j.box(i * 0.5 + (0.25 if k % 2 else 0) - 0.006, k * 0.5, i * 0.5 + (0.25 if k % 2 else 0) + 0.006, k * 0.5 + 0.5); t.box(i * 0.5 + (0.25 if k % 2 else 0), k * 0.5, i * 0.5 + 0.5 + (0.25 if k % 2 else 0), k * 0.5 + 0.5, int(r.uniform(60, 200)))
    slab = slab * (0.90 + 0.2 * t.mask()) * (1 - 0.5 * j.mask()); brick = toned(photo("PavingStones146", 1.5), (150, 118, 98), 0.9) * (0.85 + 0.30 * noise(33, 4)); kerb = toned(photo("Concrete048", 3), (176, 174, 168), 0.7) * (0.88 + 0.24 * noise(35, 2))
    soil = toned(photo("Ground048", 2), (74, 60, 48), 0.9); seams = Lines()
    for k in range(13): seams.box(0, k - 0.008, 12, k + 0.008)
    for i, s in enumerate((slab, slab, brick)):
        x0 = i * 4; m = Lines().box(x0, 0, x0 + 4, 12).mask(); a = s
        if i == 1:
            pit, edge = Lines(), Lines()
            for y in (3, 9): edge.box(x0 + 1.0, y - 0.7, x0 + 2.4, y + 0.7); pit.box(x0 + 1.1, y - 0.6, x0 + 2.3, y + 0.6)
            a = mix(mix(a, kerb * 0.92, edge.mask()), soil, pit.mask())
        k = Lines().box(x0, 0, x0 + 0.72, 12).mask(); a = mix(a, kerb * (1 - 0.45 * seams.mask()), k) * (1 - 0.45 * Lines().box(x0 + 0.71, 0, x0 + 0.735, 12).mask()); out = mix(out, a, m)
    return out
def plaza():
    a = toned(photo("PavingStones128", 3), (165, 160, 150), 0.55, 0.3) * (0.90 + 0.20 * noise(41, 5)); band = toned(photo("Concrete048", 3), (112, 110, 106), 0.7); l = Lines()
    for k in (0, 6): l.box(k, 0, k + 0.4, 12); l.box(0, k, 12, k + 0.4)
    e = Lines()
    for k in (0, 6):
        for o in (0, 0.4): e.box(k + o - 0.006, 0, k + o + 0.006, 12); e.box(0, k + o - 0.006, 12, k + o + 0.006)
    return mix(a, band, l.mask()) * (1 - 0.5 * e.mask())
def lawn():
    a = mix(toned(photo("Grass004", 3), (93, 108, 55), 0.75), toned(photo("Grass006", 2.4), (88, 108, 52), 0.75), noise(51, 3)); dry = toned(photo("Grass004", 3), (128, 122, 72), 0.8)
    a = mix(a, dry, np.clip(noise(52, 3) * 2.2 - 1.25, 0, 0.35)); a = mix(a, toned(photo("Ground037", 4), (104, 104, 58), 0.8), np.clip(noise(53, 2) * 2.4 - 1.5, 0, 0.35)); return a * (0.92 + 0.16 * noise(54, 4))
def parking():
    a = cracks(asphalt(61, (96, 96, 97)), 62, 9); l = Lines(); s = Lines()
    for k in range(6): l.box(k * 2.4 - 0.05, 7.0, k * 2.4 + 0.05, 12)
    l.box(0, 11.95, 12, 12).box(0, 0, 12, 0.05)
    for k in range(5): s.disc(k * 2.4 + 1.2, 9.2, 0.30, 150)
    return paint(a * (1 - 0.22 * s.mask() * noise(63, 0.6, 1.2)), l, WHITE, 64, 0.5)
def yard():
    a = toned(photo("Concrete034", 6), (150, 148, 142), 1.0) * (0.86 + 0.28 * noise(71, 5)); l = Lines()
    for k in range(3): l.box(k * 4 - 0.02, 0, k * 4 + 0.02, 12); l.box(0, k * 4 - 0.02, 12, k * 4 + 0.02)
    l.box(11.98, 0, 12, 12).box(0, 11.98, 12, 12); return cracks(a * (1 - 0.55 * l.mask()) * (1 - 0.16 * np.clip(noise(72, 1.5) * 3 - 2.0, 0, 1)), 73, 7)
def roof_gravel():
    a = toned(photo("Gravel041", 2), (146, 142, 134), 0.8) * (0.89 + 0.22 * noise(81, 6)); return a * (1 - 0.14 * np.clip(noise(82, 4) * 3 - 1.9, 0, 1))
def roof_membrane():
    a = toned(photo("Concrete034", 6), (178, 178, 174), 0.45) * (0.88 + 0.24 * noise(91, 5)); l = Lines(); p = Lines().box(8.2, 0, 9.0, 12).box(2.0, 3.0, 3.1, 4.4).box(5.0, 8.6, 6.4, 9.4)
    for k in range(8): l.box(k * 1.5 - 0.015, 0, k * 1.5 + 0.015, 12); l.box(k * 1.5, (k * 5) % 12, k * 1.5 + 1.5, (k * 5) % 12 + 0.03)
    l.box(11.985, 0, 12, 12); a = mix(a, a * 0.80, p.mask()); return a * (1 - 0.30 * l.mask()) * (1 - 0.15 * np.clip(noise(92, 3) * 3 - 1.85, 0, 1))
def roof_tiles(): return toned(photo("RoofingTiles014A", 3), (138, 90, 72), 1.0, 0.25) * (0.88 + 0.24 * noise(101, 4)) * (0.92 + 0.16 * noise(102, 0.6, 1.0))
def roof_metal():
    a = toned(photo("Concrete042A", 6), (96, 101, 107), 0.35, 1) * (0.86 + 0.28 * noise(111, 5)); l, h = Lines(), Lines()
    for k in range(25): l.box(k * 0.5 - 0.02, 0, k * 0.5 + 0.012, 12); h.box(k * 0.5 + 0.012, 0, k * 0.5 + 0.035, 12)
    return a * (1 - 0.35 * l.mask()) * (1 + 0.22 * h.mask())
def courts():
    """Upper half: basketball court. Lower half: tennis court. Each 30 x 15 m, 32 pixels per metre."""
    g = photo("Asphalt031", 3); base = lambda c: toned(g, c, 0.35, 1) * (0.90 + 0.2 * noise(121, 5)); a = base((52, 92, 84)); L = lambda: Lines(32); half = L().box(0, 15, 30, 30).mask()
    a = mix(a, base((58, 96, 130)), L().box(1.5, 0.75, 28.5, 14.25).mask()); a = mix(a, base((158, 82, 58)), L().box(1.5, 5.05, 7.3, 9.95).box(22.7, 5.05, 28.5, 9.95).disc(15, 7.5, 1.8).mask()); a = mix(a, base((70, 104, 70)), half); a = mix(a, base((160, 88, 62)), L().box(3.1, 17.0, 26.9, 28.0).mask()); l = L(); w = 0.08
    for x0, y0, x1, y1 in ((1.5, 0.75, 28.5, 14.25), (1.5, 5.05, 7.3, 9.95), (22.7, 5.05, 28.5, 9.95), (3.1, 17.0, 26.9, 28.0), (3.1, 18.4, 26.9, 26.6), (8.6, 18.4, 21.4, 26.6)): l.box(x0, y0, x1, y0 + w).box(x0, y1 - w, x1, y1).box(x0, y0, x0 + w, y1).box(x1 - w, y0, x1, y1)
    l.box(15 - w / 2, 0.75, 15 + w / 2, 14.25).ring(15, 7.5, 1.8, w).ring(3.1, 7.5, 6.75, w, -90, 90).ring(26.9, 7.5, 6.75, w, 90, 270).box(8.6, 22.46, 21.4, 22.54); net = L().box(14.93, 16.3, 15.07, 28.7).mask(); return mix(paint(a, l, (215, 215, 210), 122, 0.25), np.array((60, 62, 62)) / 255, net * 0.8)
def pitch():
    """Left 30 m: half a football field, 40 m wide, 24 pixels per metre (the middle line is at x = 0). Right 10 m: running track."""
    g = mix(toned(photo("Grass006", 3), (84, 110, 52), 0.5), toned(photo("Grass004", 3), (96, 116, 58), 0.5), Lines(24).box(0, 0, 5, 40).box(10, 0, 15, 40).box(20, 0, 25, 40).mask()); a = g * (0.9 + 0.2 * noise(131, 6)); L = lambda: Lines(24); a = mix(a, toned(photo("Asphalt031", 2), (142, 72, 56), 0.4, 1) * (0.9 + 0.2 * noise(132, 5)), L().box(30, 0, 40, 40).mask()); l = L(); w = 0.14
    l.box(-1, 2, 28, 2 + w).box(-1, 38 - w, 28, 38).box(28 - w, 2, 28, 38).box(-w, 2, w, 38).ring(0, 20, 6, w).box(18, 9, 28, 9 + w).box(18, 31 - w, 28, 31).box(18, 9, 18 + w, 31).box(24, 14, 28, 14 + w).box(24, 26 - w, 28, 26).box(24, 14, 24 + w, 26).disc(21, 20, 0.2)
    for k in range(9): l.box(30 + k * 1.22, 0, 30.07 + k * 1.22, 40)
    return paint(a, l, (215, 215, 210), 133, 0.3)
def beds():
    """Left 6 m: wooden deck. Right 6 m: earth with low plants."""
    d = photo("WoodFloor007", 6); d = toned(d, (134, 104, 76), 0.6, 0.5) * (0.85 + 0.3 * noise(141, 4)); l = Lines()
    for k in range(80): l.box(0, k * 0.15 - 0.006, 6, k * 0.15 + 0.006)
    d = d * (1 - 0.6 * l.mask()); s = toned(photo("Ground048", 2), (82, 64, 50), 1.0) * (0.8 + 0.4 * noise(142, 3)); g = toned(photo("Moss002", 3), (74, 92, 44), 1.2); s = mix(s, g, np.clip(noise(143, 1.2, 1.3) * 5 - 2.3, 0, 1)); return mix(d, s, Lines().box(6, 0, 12, 12).mask())
def paths():
    """Left 6 m: park path. Right 6 m: rubber floor of a playground."""
    p = toned(photo("Ground054", 3), (172, 156, 128), 1.6) * (0.88 + 0.24 * noise(151, 3)); r = toned(photo("Asphalt031", 2), (150, 86, 66), 0.35, 1) * (0.92 + 0.16 * noise(152, 4)); r = mix(r, toned(photo("Asphalt031", 2), (70, 112, 128), 0.35, 1), Lines().disc(9.6, 3.2, 1.6).disc(8.2, 8.6, 1.1).disc(10.6, 9.4, 0.9).mask()); return mix(p, r, Lines().box(6, 0, 12, 12).mask())

TILES = dict(Road=road, RoadEnd=road_end, Junction=junction, Pavements=pavements, Plaza=plaza, Lawn=lawn, Parking=parking, Yard=yard, RoofGravel=roof_gravel, RoofMembrane=roof_membrane, RoofTiles=roof_tiles, RoofMetal=roof_metal, Courts=courts, Pitch=pitch, Beds=beds, Paths=paths)
if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    for name, make in TILES.items():
        if WANTED and name not in WANTED: continue
        a = np.pad(np.clip(make(), 0, 1), ((B, B), (B, B), (0, 0)), "wrap"); Image.fromarray((a * 255 + 0.5).astype(np.uint8)).save(os.path.join(OUT, name + ".png")); print(name, flush=True)
