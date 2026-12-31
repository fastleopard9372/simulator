# Makes the land: heights, map of zones, land pictures and country roads for a world of 20.48 x 20.48 km.
#   python Land.py heights <work folder>            (about one minute, erosion by rain)
#   python Land.py pictures <work folder> <folder with the ambientCG materials> <result folder>
# x = east, z = north, in metres. (0, 0) = start place of the drone port. One pixel of the zone map = one city block of 80 m.
import os, sys, json
import numpy as np
from scipy import ndimage as nd
from PIL import Image
MIN, SIZE, N, STEP, CELLS = -10200.0, 20480.0, 1025, 20.0, 256
FLAT = -0.09375; WATER = -3.2; LOW, RANGE = -20.0, 2048.0                      # stored heights: LOW + value / 65535 * RANGE
CENTRE = (0.0, 840.0); AIRPORT = (3200.0, -2800.0)
HOUSES, FLATS, TOWN, DOWNTOWN, PARKS = 1500, 1220, 800, 460, 0.10                  # size of the city: metres from its middle to the end of every zone, and the share of parks
VILLAGES = [(-3360, -1040, 330), (2880, 2640, 340), (-2640, 3840, 320), (720, -3600, 330), (4480, 640, 260), (-4240, -3200, 260), (-4640, 2720, 240), (2480, -4640, 230)]
RIVER_W = [(-2600, 240), (-3000, 300), (-3500, 520), (-4000, 760), (-4500, 900)]; RIVER_E = [(2600, 240), (3000, 160), (3500, -60), (4100, -160), (4800, 40), (5500, 140), (6200, -80), (6900, -120), (7600, 100), (8400, 60), (9300, -140), (10400, -100)]
LAKE = (-5250, 1000, 1150, 640)
ROADS = {"Airport road": [(440, -440), (620, -800), (860, -1160), (1000, -1480), (1040, -1800), (1500, -2150), (2150, -2300), (2900, -2700), (3340, -3100), (3760, -2900), (3800, -2500), (3525, -2400)],
         "South road": [(1500, -2150), (1250, -2700), (900, -3200), (760, -3420)], "South valley": [(720, -3780), (1300, -4250), (2000, -4550), (2380, -4620)],
         "West road": [(-1160, 40), (-1500, -60), (-1900, -180), (-2280, -360), (-2600, -520), (-3000, -820), (-3220, -980)], "West valley": [(-3500, -1200), (-3800, -1900), (-4100, -2700), (-4200, -3060)],
         "North road": [(-300, 1960), (-380, 2340), (-560, 2760), (-760, 3160), (-1100, 3450), (-1700, 3700), (-2300, 3800), (-2500, 3830)], "North valley": [(-2780, 3880), (-3500, 3700), (-4150, 3150), (-4520, 2820)],
         "East road": [(1240, 1060), (1600, 1060), (1960, 1100), (2280, 1240), (2600, 1700), (2760, 2200), (2820, 2480)], "Gap road": [(1240, 480), (1600, 470), (1960, 480), (2280, 520), (3000, 620), (3700, 720), (4360, 680)], "Pass road": [(4600, 640), (5400, 560), (6300, 420), (7200, 480), (8300, 420), (9300, 260), (10200, 300)]}
def spline(p, step=10.0):
    p = np.array(p, float); out = []
    for i in range(len(p) - 1):
        a, b, c, d = p[max(i - 1, 0)], p[i], p[i + 1], p[min(i + 2, len(p) - 1)]; n = max(2, int(np.hypot(*(c - b)) / step)); t = np.arange(n)[:, None] / n; out.append(0.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t ** 2 + (3 * b - a - 3 * c + d) * t ** 3))
    return np.vstack(out + [p[-1:]])
def smooth(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def fbm(n, cells, octaves, seed, gain=0.5, ridged=False):
    r = np.random.default_rng(seed); out = np.zeros((n, n), np.float32); amp, total, w = 1.0, 0.0, 1.0
    for o in range(octaves):
        c = cells * 2 ** o
        if c > n: break
        g = r.random((c + 4, c + 4), dtype=np.float32); k = np.linspace(1, c + 1, n, endpoint=False, dtype=np.float32); y, x = np.meshgrid(k, k, indexing="ij"); v = nd.map_coordinates(g, [y, x], order=3 if c < 200 else 1, prefilter=False) if c < n // 2 else nd.zoom(g, n / (c + 4), order=1)[:n, :n]
        if ridged: v = 1 - np.abs(2 * np.clip(v, 0, 1) - 1); v = v * v * w; w = np.clip(v * 1.6, 0, 1)
        out += v * amp; total += amp; amp *= gain
    return out / total
def shifted(a, y, x):
    """The picture moved by one row or column; the edge is repeated."""
    b = np.empty_like(a)
    if y > 0: b[1:], b[0] = a[:-1], a[0]
    elif y < 0: b[:-1], b[-1] = a[1:], a[-1]
    elif x > 0: b[:, 1:], b[:, 0] = a[:, :-1], a[:, 0]
    else: b[:, :-1], b[:, -1] = a[:, 1:], a[:, -1]
    return b
def erode(h, cell, steps, rain=0.012, seed=1):
    """Rain carries rock from the slopes into the valleys (pipe model)."""
    h = h.astype(np.float32).copy(); w = np.zeros_like(h); s = np.zeros_like(h); f = np.zeros((4,) + h.shape, np.float32); dt, g = 0.6, 9.81; r = np.random.default_rng(seed); sh = shifted
    for i in range(steps):
        w += dt * rain * (0.6 + 0.8 * r.random()); H = h + w
        for k, (y, x) in enumerate(((0, 1), (0, -1), (1, 0), (-1, 0))): f[k] = np.maximum(0, f[k] * 0.985 + dt * g * (H - sh(H, y, x)) / cell * 4)
        f[0][:, 0] = f[1][:, -1] = 0; f[2][0] = f[3][-1] = 0; k = np.minimum(1, w * cell / (f.sum(0) * dt + 1e-6)); f *= k; inflow = sh(f[0], 0, -1) + sh(f[1], 0, 1) + sh(f[2], -1, 0) + sh(f[3], 1, 0); w2 = np.maximum(0, w + dt * (inflow - f.sum(0)) / cell)
        vx = (sh(f[0], 0, -1) * -1 + f[1] - f[0] + sh(f[1], 0, 1)) * 0.5; vy = (sh(f[2], -1, 0) * -1 + f[3] - f[2] + sh(f[3], 1, 0)) * 0.5; speed = np.hypot(vx, vy) / np.maximum(0.05, (w + w2) * 0.5) / cell; gy, gx = np.gradient(h, cell); slope = np.hypot(gx, gy); cap = 1.1 * np.maximum(0.04, slope / np.sqrt(1 + slope ** 2)) * np.minimum(speed, 6); d = cap - s; move = np.where(d > 0, 0.45 * d, 0.30 * d) * dt; move = np.clip(move, -0.8, 0.8); h -= move; s += move
        out = f.sum(0) * dt / cell / np.maximum(w, 1e-3); q = s * np.minimum(1, out); share = f / np.maximum(f.sum(0), 1e-6); s = s - q + sh(q * share[0], 0, -1) + sh(q * share[1], 0, 1) + sh(q * share[2], -1, 0) + sh(q * share[3], 1, 0); w = w2 * (1 - 0.035)
        if i % 12 == 0:                                            # steep rock falls down
            for y, x in ((0, 1), (0, -1), (1, 0), (-1, 0)): e = h - sh(h, y, x); m = np.maximum(0, e - cell * 1.15) * 0.20; h -= m; h += sh(m, -y, -x)
    return h + s
AX = MIN + np.arange(N) * STEP
def distance_to(points, X, Z, limit=400.0):
    """Distance of every grid point to a line of points."""
    from scipy.spatial import cKDTree
    d, i = cKDTree(points).query(np.stack([X.ravel(), Z.ravel()], 1), distance_upper_bound=limit); return np.where(np.isfinite(d), d, limit).reshape(X.shape), i.reshape(X.shape)
def heights(work):
    X, Z = np.meshgrid(AX, AX); r = np.hypot(X, Z - 300); a = np.arctan2(Z - 300, X); wob = 520 * np.sin(3 * a + 0.8) + 330 * np.sin(5 * a + 2.1) + 200 * np.sin(9 * a); start = 5150 + wob * 0.55
    start = np.maximum(start, 5750 * np.exp(-((a + 0.72) / 0.42) ** 2)); warp = 620 * (fbm(N, 5, 4, 3) - 0.5); M = smooth(start, start + 3300, r + warp)
    ridge = fbm(N, 7, 7, 11, 0.52, True); big = fbm(N, 4, 3, 5); m = (ridge ** 1.1 * 1450 + big * 430) * M ** 1.2; hills = np.maximum(-4, fbm(N, 15, 6, 21) - 0.40) * 330 * smooth(2700, 5000, r) + (fbm(N, 44, 4, 22) - 0.42) * 42 * smooth(2500, 3500, r); low = 70 * smooth(3400, 6200, r) ** 1.5; H = np.maximum(m, 0) + hills + low
    small = nd.zoom(H, 513 / N, order=1); small = erode(small, 40, 420, seed=4); H = H * 0.10 + 0.90 * nd.zoom(small, N / 513, order=3)[:N, :N]; H += (fbm(N, 60, 4, 31, 0.5, True) - 0.35) * 60 * smooth(120, 700, H); H = erode(H, 20, 90, 0.010, 9); H = nd.gaussian_filter(H, 0.55)
    peak = 230 * np.exp(-((X + 2080) ** 2 + (Z - 2480) ** 2) / (2 * 330.0 ** 2)); H = np.maximum(H, 0) + peak * (0.75 + 0.5 * fbm(N, 24, 4, 33))       # hill of the television tower
    river = np.vstack([spline(RIVER_W), spline(RIVER_E)]); d, _ = distance_to(river, X, Z, 3200.0); valley = smooth(140, 2300, d + 500 * (fbm(N, 20, 4, 43) - 0.5)) ** 1.35; H = H * (1 - (1 - valley) * 0.97 * smooth(2300, 4300, X)); lake = np.hypot((X - LAKE[0]) / LAKE[2], (Z - LAKE[1]) / LAKE[3]) + 0.22 * (fbm(N, 26, 4, 41) - 0.5) * 2; H = H * smooth(1.0, 2.1, lake)
    city = np.hypot(X - CENTRE[0], (Z - CENTRE[1]) * 0.95); H = H * np.where(np.hypot(X + 2080, Z - 2480) < 900, smooth(2250, 2700, city), smooth(2650, 3500, city)); ap = np.hypot(np.maximum(0, np.abs(X - AIRPORT[0] - 100) - 260), np.maximum(0, np.abs(Z - AIRPORT[1] - 400) - 640)); H = H * smooth(60, 900, ap); H = np.maximum(H, 0) + FLAT
    levels = []
    for x, z, rad in VILLAGES:                                     # level ground for the villages
        dv = np.hypot(X - x, Z - z); lev = float(np.average(H, weights=np.exp(-(dv / rad) ** 2))); lev = round((lev - FLAT) / 0.25) * 0.25 + FLAT; levels.append(lev); k = smooth(rad + 60, rad + 420, dv); H = lev * (1 - k) + H * k
    for name, p in ROADS.items():                                  # soft ground along the roads
        q = spline(p); g = nd.map_coordinates(H, [(q[:, 1] - MIN) / STEP, (q[:, 0] - MIN) / STEP], order=1); e0, e1 = g[0], g[-1]; w = nd.gaussian_filter1d(np.pad(g, 60, "edge"), 26)[60:-60]; t = np.minimum(np.arange(len(g)), np.arange(len(g))[::-1]) / 30.0; w = np.where(t < 1, g * (1 - t) + w * t, w); dr, i = distance_to(q, X, Z, 170.0); k = smooth(26, 165, dr); H = w[np.minimum(i, len(w) - 1)] * (1 - k) + H * k
    bank = lambda e: np.where(e < 26, -7.5, np.where(e < 46, -7.5 + 7.5 * smooth(26, 46, e), 0)); H = np.where(d < 46, np.minimum(H, bank(d) + FLAT), H); H = np.where((d >= 46) & (d < 140), H * smooth(46, 140, d) + FLAT * (1 - smooth(46, 140, d)), H); deep = smooth(1.03, 0.86, lake); H = H * (1 - deep) + (-9.0) * deep
    H = np.where((np.abs(Z - 240) < 25) & (np.abs(X) <= 2645), -7.5, H)
    d = np.hypot(np.maximum(0, np.maximum(AIRPORT[0] - 121 - X, X - AIRPORT[0] - 321)), np.maximum(0, np.maximum(AIRPORT[1] - 121 - Z, Z - AIRPORT[1] - 921))); k = smooth(30, 160, d); H = FLAT * (1 - k) + H * k   # level ground for the airport
    q = np.round((np.clip(H, LOW, LOW + RANGE) - LOW) / RANGE * 65535).astype("<u2"); q.tofile(os.path.join(work, "Heights.raw")); json.dump(dict(levels=levels), open(os.path.join(work, "land.json"), "w")); H = q / 65535.0 * RANGE + LOW
    border = np.concatenate([H[60], H[-60], H[:, 60], H[:, -60]]); print("heights %.1f to %.1f; near the border: lowest %.0f, middle %.0f, highest %.0f" % (H.min(), H.max(), border.min(), np.median(border), border.max())); print("village levels", [round(v, 1) for v in levels]); return H
ZONES = dict(Downtown=(230, 60, 60), City=(240, 150, 60), Flats=(240, 220, 80), Houses=(250, 170, 200), Works=(150, 110, 170), Park=(90, 230, 90), River=(60, 120, 230), Water=(30, 60, 160), Place=(255, 255, 255), Forest=(20, 100, 40), Field=(200, 190, 120), Meadow=(150, 190, 110), Farm=(180, 90, 40), Rock=(128, 128, 128))
IDS = {k: i for i, k in enumerate(ZONES)}
def zones(H, work):
    H = H.copy(); H[(np.abs(AX - 240) < 25)[:, None] & (np.abs(AX) <= 2605)[None, :]] = FLAT                         # the city stands on level ground at both sides of the river
    r = np.random.default_rng(8); c = MIN + 40 + 80 * np.arange(CELLS); X, Z = np.meshgrid(c, c); h = H[:-1, :-1].reshape(256, 4, 256, 4); lo = np.minimum.reduce([nd.minimum_filter(H, 5)[2::4, 2::4][:256, :256]]); mid = H[2::4, 2::4][:256, :256]; gy, gx = np.gradient(nd.gaussian_filter(H, 1.2), STEP); slope = np.hypot(gx, gy)[2::4, 2::4][:256, :256]; big, mixed = fbm(CELLS, 12, 4, 51), fbm(CELLS, 40, 3, 52); M = np.full((CELLS, CELLS), IDS["Meadow"])
    basin = np.hypot(X, Z - 300); M[(slope < 0.10) & (big > 0.42)] = IDS["Field"]; M[(big < 0.40) | (slope > 0.22) | ((mid > 150) & (mixed < 0.62))] = IDS["Forest"]; M[(slope > 0.62) | (mid > 820 + 240 * mixed)] = IDS["Rock"]; M[lo < -2.5] = IDS["Water"]
    farm = (M == IDS["Field"]) & (r.random(M.shape) < 0.022) & (slope < 0.035); M[farm] = IDS["Farm"]
    d = np.hypot((X - CENTRE[0]) * 0.94, (Z - CENTRE[1]) * 1.04) + 620 * (fbm(CELLS, 16, 3, 53) - 0.5) * 2 * smooth(300, 1500, np.hypot(X, Z - CENTRE[1])); level = np.abs(nd.maximum_filter(np.abs(H - FLAT), 9)[2::4, 2::4][:256, :256]) < 0.05; e = Z < 240
    M[(d < HOUSES) & level] = IDS["Houses"]; M[(d < FLATS) & level] = IDS["Flats"]; M[(d < TOWN) & level] = IDS["City"]; M[(d < DOWNTOWN) & level & (Z > 260)] = IDS["Downtown"]
    M[(d < HOUSES) & level & (X > 0.45 * HOUSES) & (Z < 200) & (Z > -1000)] = IDS["Works"]; inside = (d < HOUSES) & level; M[inside & (r.random(M.shape) < PARKS)] = IDS["Park"]; M[inside & (np.abs(X + 640) < 90) & (np.abs(Z - 760) < 170)] = IDS["Park"]; M[inside & (np.abs(X - 720) < 130) & (np.abs(Z - 1500) < 90)] = IDS["Park"]
    M[inside & (np.abs(X) < 125) & (Z > 270) & (Z < 1230)] = IDS["Park"]                 # green axis in front of the drone port: free air for take-off
    for (x, z, rad), lev in zip(VILLAGES, json.load(open(os.path.join(work, "land.json")))["levels"]): dv = np.hypot(X - x, Z - z) + 90 * (mixed - 0.5) * 2; flat = nd.maximum_filter(np.abs(H - lev), 5)[2::4, 2::4][:256, :256] < 0.05; M[(dv < 0.85 * rad - 40) & flat] = IDS["Houses"]; M[(dv < 70) & flat] = IDS["City"]
    canal = (np.abs(Z - 240) < 5) & (np.abs(X) < 2600); town = M <= IDS["Park"]; beside = nd.binary_dilation(town, np.ones((3, 3))); M[canal] = np.where(beside, IDS["River"], IDS["Water"])[canal];      # with walls and streets in the city, a natural river outside
    M[(X > -90) & (X < 90) & (Z > -10) & (Z < 170)] = IDS["Place"]; ap = (X > AIRPORT[0] - 121) & (X < AIRPORT[0] + 321) & (Z > AIRPORT[1] - 121) & (Z < AIRPORT[1] + 921); M[(X > AIRPORT[0] - 520) & (X < AIRPORT[0] + 480) & (Z > AIRPORT[1] - 760) & (Z < AIRPORT[1] + 1560) & (M != IDS["Water"])] = IDS["Meadow"]; M[ap] = IDS["Place"]; M[(np.abs(X + 2080) < 41) & (np.abs(Z - 2480) < 41)] = IDS["Meadow"]
    for p in ROADS.values():                                       # no trees and farms on the roads
        for x, z in spline(p, 20): i, j = int((x - MIN) // 80), int((z - MIN) // 80); M[j, i] = IDS["Meadow"] if 0 <= i < 256 and 0 <= j < 256 and M[j, i] in (IDS["Forest"], IDS["Farm"], IDS["Field"], IDS["Rock"]) else M[min(j, 255), min(i, 255)]
    print("cells:", {k: int((M == i).sum()) for k, i in IDS.items()}); return M
def pictures(work, source, out):
    H = np.fromfile(os.path.join(work, "Heights.raw"), "<u2").reshape(N, N) / 65535.0 * RANGE + LOW; H = H.astype(np.float32); M = zones(H, work); os.makedirs(out, exist_ok=True); table = np.array([ZONES[k] for k in ZONES], np.uint8); Image.fromarray(table[M][::-1]).save(os.path.join(out, "WorldMap.png"))
    with open(os.path.join(out, "Roads.txt"), "w", newline="\n") as f:
        f.write("# Country roads. One road per block: a name, then one point per line (x = east, z = north, in metres from the drone port).\n# The road goes through all points in a soft curve.\n")
        for k, p in ROADS.items(): f.write("\n" + k + "\n" + "".join("%g %g\n" % q for q in p))
    gy, gx = np.gradient(nd.gaussian_filter(H, 0.7), STEP); slope = np.hypot(gx, gy); hollow = np.clip((H - nd.gaussian_filter(H, 3)) * 0.018, -0.22, 0.20) + np.clip((H - nd.gaussian_filter(H, 12)) * 0.0035, -0.16, 0.14)
    def paint(n, x0, size, seed):
        px = size / n; k = ((np.arange(n) + 0.5) * px + x0 - MIN) / STEP; K = [a.astype(np.float32) for a in np.meshgrid(k, k, indexing="ij")]; at = lambda a: nd.map_coordinates(a, K, order=1, output=np.float32, mode="nearest"); h, sl, ho = at(H), at(slope), at(hollow); X = K[1] * STEP + MIN; Z = K[0] * STEP + MIN; del K
        def cloud(metres, s): c = max(2, int(round(size / metres))); return fbm(n, min(c, n // 4), 4, seed + s)
        a, b, c = cloud(900, 1), cloud(160, 2), cloud(38, 3); r = np.random.default_rng(seed + 9); fine = nd.gaussian_filter(r.standard_normal((n, n), np.float32), 0.8); fine /= fine.std(); wx, wz = (cloud(110, 4) - 0.5) * 110, (cloud(110, 5) - 0.5) * 110; i = np.clip(((X + wx - MIN) / 80).astype(np.int32), 0, 255); j = np.clip(((Z + wz - MIN) / 80).astype(np.int32), 0, 255); Q = M[j, i]
        mix = lambda p, q, t: np.array(p, np.float32) * (1 - t[..., None]) + np.array(q, np.float32) * t[..., None]; T = lambda lo, hi, v: np.clip((v - lo) / (hi - lo), 0, 1)
        grass = mix((88, 104, 54), (112, 118, 64), T(0.35, 0.65, a)); grass = mix(grass, (130, 126, 78), T(0.52, 0.72, b) * 0.6); grass *= (1 + 0.05 * fine + 0.22 * (c - 0.5))[..., None]; col = grass
        F = Q == IDS["Field"]                                       # parcels with different crops
        rr = np.random.default_rng(77); pts = np.stack([rr.uniform(MIN, MIN + SIZE, 420), rr.uniform(MIN, MIN + SIZE, 420)], 1); from scipy.spatial import cKDTree; q = 2 if n > 2048 else 1; reg = cKDTree(pts).query(np.stack([X[::q, ::q].ravel(), Z[::q, ::q].ravel()], 1), workers=8)[1].reshape(n // q, n // q); reg = reg.repeat(q, 0).repeat(q, 1) if q > 1 else reg; ang = rr.uniform(-0.6, 0.6, 420).astype(np.float32)[reg]; wide, long = rr.uniform(90, 190, 420).astype(np.float32)[reg], rr.uniform(240, 430, 420).astype(np.float32)[reg]
        u, v = X * np.cos(ang) + Z * np.sin(ang), Z * np.cos(ang) - X * np.sin(ang); fu, fv = u / wide, v / long; iu, iv = np.floor(fu).astype(np.int64), np.floor(fv).astype(np.int64); hsh = ((iu * 73856093) ^ (iv * 19349663) ^ (reg * 83492791)) & 0xFFFF; crop = np.array([(170, 156, 96), (186, 168, 104), (98, 118, 56), (120, 132, 66), (120, 98, 74), (132, 110, 82), (106, 122, 62), (178, 164, 88), (86, 106, 52), (150, 142, 86)], np.float32)[hsh % 10]; rows = 1 + 0.045 * np.sin(u * 2 * np.pi / 11.0) - 0.10 * (np.abs((u % 24) - 12) > 11.2); crop = crop * (rows * (1 + 0.035 * fine + 0.18 * (c - 0.5) + 0.12 * (b - 0.5)))[..., None]
        edge = np.minimum(np.abs(fu - np.round(fu)) * wide, np.abs(fv - np.round(fv)) * long); track = (edge < 2.4)[..., None]; hedge = ((hsh % 5 == 0) & (np.abs(fu - np.round(fu)) * wide < 6))[..., None]; crop = np.where(track, np.float32((136, 124, 92)), crop); crop = np.where(hedge, np.float32((58, 74, 40)) * (1 + 0.15 * fine[..., None]), crop); soft = nd.gaussian_filter(F.astype(np.float32), 2.0)[..., None]; col = col * (1 - soft) + crop * soft; del crop, u, v, fu, fv, iu, iv, hsh, edge, track, hedge, rows, ang, wide, long
        woods = Q == IDS["Forest"]; high = T(250, 700, h); wood = mix(mix((52, 70, 27), (72, 86, 33), T(0.3, 0.7, b)), (39, 55, 29), high); wood *= (1 + 0.20 * fine + 0.5 * (c - 0.5))[..., None]; soft = nd.gaussian_filter(woods.astype(np.float32), 1.6)[..., None]; col = col * (1 - soft) + wood * soft; del wood
        for name, colour in (("Houses", (104, 112, 74)), ("Flats", (112, 114, 92)), ("City", (118, 116, 108)), ("Downtown", (120, 119, 114)), ("Works", (122, 118, 108)), ("Park", (92, 110, 56))): soft = nd.gaussian_filter((M[np.clip(((Z - MIN) / 80).astype(np.int32), 0, 255), np.clip(((X - MIN) / 80).astype(np.int32), 0, 255)] == IDS[name]).astype(np.float32), 3)[..., None] * 0.75; col = col * (1 - soft) + np.array(colour, np.float32) * (1 + 0.06 * fine[..., None]) * soft
        alp = T(640, 860, h + 260 * (b - 0.5)); col = col * (1 - alp[..., None]) + mix((112, 110, 74), (128, 120, 92), b) * (1 + 0.05 * fine + 0.3 * (c - 0.5))[..., None] * alp[..., None]
        rk = np.clip(T(0.50, 0.78, sl + 0.34 * (c - 0.5) + 0.2 * (b - 0.5)) + T(1000, 1300, h + 300 * (b - 0.5)) * 0.75, 0, 1); strata = 0.5 + 0.5 * np.sin((h + 30 * b) * 0.23 + 6 * a); rock = mix((104, 98, 91), (138, 131, 122), np.clip(0.55 * strata + 0.45 * T(0.3, 0.7, c), 0, 1)) * (1 + 0.09 * fine)[..., None]; col = col * (1 - rk[..., None]) + rock * rk[..., None]; del rock
        sn = T(1080, 1260, h + 260 * (b - 0.5) - 180 * np.clip(sl - 0.7, 0, 2)) * T(1.35, 0.85, sl); col = col * (1 - sn[..., None]) + np.array((232, 237, 244), np.float32) * (1 + 0.02 * fine)[..., None] * sn[..., None]
        shore = T(1.6, -0.6, h) * T(FLAT - 0.02, FLAT - 0.6, h); col = col * (1 - shore[..., None]) + np.array((140, 130, 104), np.float32) * shore[..., None]; bed = T(-2.6, -5.5, h); col = col * (1 - bed[..., None]) + np.array((62, 78, 66), np.float32) * bed[..., None]
        col *= (1 + ho)[..., None]; from PIL import ImageDraw
        for width, colour, alpha in ((13, (134, 126, 98), 0.55), (7.2, (92, 92, 92), 0.95)):
            m = Image.new("L", (n, n), 0); d = ImageDraw.Draw(m)
            for p in ROADS.values(): d.line([((x - x0) / px, (z - x0) / px) for x, z in spline(p)], fill=255, width=max(1, int(round(width / px))), joint="curve")
            m = nd.gaussian_filter(np.asarray(m, np.float32) / 255, 0.5)[..., None] * alpha * min(1, width / px); col = col * (1 - m) + np.array(colour, np.float32) * m
        return Image.fromarray(np.clip(col[::-1], 0, 255).astype(np.uint8))
    which = sys.argv[5:] or ["far", "near", "rest"]
    if "far" in which: paint(2048, MIN, SIZE, 100).save(os.path.join(out, "LandFar_color.jpg"), quality=92, subsampling=0)
    if "near" in which: paint(4096, MIN + 5120, SIZE / 2, 200).save(os.path.join(out, "LandNear_color.jpg"), quality=90, subsampling=0)
    if "rest" in which:
        n = 2048; big = nd.zoom(H, n / (N - 1), order=3)[:n, :n]; steep = nd.zoom(slope, n / (N - 1), order=1)[:n, :n]; rough = np.clip((steep - 0.28) / 0.5, 0, 1); big = big + rough * ((fbm(n, 260, 3, 61, 0.55, True) - 0.35) * 26 + (fbm(n, 90, 3, 62, 0.5, True) - 0.35) * 30); gy, gx = np.gradient(big, SIZE / n); k = 1 / np.sqrt(1 + gx ** 2 + gy ** 2); nm = np.stack([-gx * k, -gy * k, k], 2); Image.fromarray(np.clip((nm[::-1] * 0.5 + 0.5) * 255 + 0.5, 0, 255).astype(np.uint8)).save(os.path.join(out, "LandFar_normal.jpg"), quality=94, subsampling=0)
        def grey(name, contrast): a = np.asarray(Image.open(os.path.join(source, name, "Color.jpg")).convert("L").resize((1024, 1024), Image.LANCZOS), np.float32); a = a - nd.gaussian_filter(a, 90, mode="wrap"); return np.clip(0.5 + a / a.std() * contrast, 0, 1)
        r = np.random.default_rng(3); f = np.hypot(*np.meshgrid(np.fft.fftfreq(1024, 1 / 1024), np.fft.fftfreq(1024, 1 / 1024))); w = np.fft.ifft2(np.fft.fft2(r.standard_normal((1024, 1024))) * np.where((f >= 2), 1 / np.maximum(f, 1) ** 1.7, 0)).real; w = np.clip(0.5 + w / w.std() * 0.2, 0, 1); Image.fromarray((np.stack([grey("Grass004", 0.17), grey("Ground106", 0.16), grey("Rock030", 0.18), w], 2) * 255 + 0.5).astype(np.uint8), "RGBA").save(os.path.join(out, "LandDetail.png"))
    print("pictures", which)
if __name__ == "__main__":
    if sys.argv[1] == "heights": os.makedirs(sys.argv[2], exist_ok=True); heights(sys.argv[2])
    if sys.argv[1] == "pictures": pictures(sys.argv[2], sys.argv[3], sys.argv[4])
