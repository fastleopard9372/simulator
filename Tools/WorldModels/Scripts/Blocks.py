# City blocks of 80 x 80 m, from the middle of one road to the middle of the next. Every block = ground + a list of things that stand on it.
# Coordinates: x east, y north, (0, 0) is the middle. turn = degrees to the left; a building with turn 0 looks to the south.
import random
from Shapes import *
P = 0.14                                                          # height of the pavement above the road
CARS = [(0.92, 0.92, 0.92), (0.80, 0.81, 0.83), (0.42, 0.43, 0.45), (0.10, 0.10, 0.11), (0.09, 0.16, 0.34), (0.48, 0.07, 0.06), (0.30, 0.33, 0.30), (0.62, 0.58, 0.50), (0.88, 0.88, 0.86), (0.20, 0.30, 0.42), (0.16, 0.17, 0.18)]
BOXES = [(0.62, 0.22, 0.14), (0.16, 0.32, 0.52), (0.18, 0.42, 0.26), (0.78, 0.50, 0.12), (0.70, 0.71, 0.70), (0.35, 0.36, 0.38)]
def turned(x, y, turn): a = math.radians(turn); c, s = round(math.cos(a), 6), round(math.sin(a), 6); return x * c - y * s, x * s + y * c

class Block:
    def __init__(self, name): self.name, self.ground, self.items, self.lots, self.r, self.boxes = name, Model(name + "Ground"), [], [], random.Random(name), []; self.paths = 0
    def put(self, kind, x, y, turn=0, tint=None, scale=(1, 1, 1), z=P): self.items.append(dict(kind=kind, x=round(x, 3), y=round(y, 3), z=round(z, 3), turn=round(turn % 360, 2), tint=list(tint or (1, 1, 1)), scale=list(scale) if isinstance(scale, tuple) else [scale] * 3))
    def lot(self, x0, y0, x1, y1, tile, tint=1.0, area=None, turn=False, metres=12.0): self.lots.append((x0, y0, x1, y1, tile, tint, area, turn, metres))
    def lay(self, z=P):
        """Later areas replace earlier ones, so no two areas are on top of each other."""
        for i, (x0, y0, x1, y1, tile, tint, area, turn, metres) in enumerate(self.lots):
            parts = [(x0, y0, x1, y1)]
            for a0, b0, a1, b1, *_ in self.lots[i + 1:]:
                new = []
                for q0, r0, q1, r1 in parts:
                    if a0 >= q1 or a1 <= q0 or b0 >= r1 or b1 <= r0: new.append((q0, r0, q1, r1)); continue
                    if r0 < b0: new.append((q0, r0, q1, b0))
                    if b1 < r1: new.append((q0, b1, q1, r1))
                    s, t = max(r0, b0), min(r1, b1)
                    if q0 < a0: new.append((q0, s, a0, t))
                    if a1 < q1: new.append((a1, s, q1, t))
                parts = new
            for q in parts:
                if tile == "Water": self.ground.face([V(q[0], q[1], z - 0.05), V(q[2], q[1], z - 0.05), V(q[2], q[3], z - 0.05), V(q[0], q[3], z - 0.05)], [(0, 0)] * 4, V(0, 0, 1), (1, 1, 1, 1), 2)
                else: self.ground.flat(rectangle(*q), z, tile, tint, metres=metres, area=area, origin=(x0, y0) if not turn else (x0, y1), turn=turn)
        self.lots = []
    # ---- streets ----
    def road(self, turn=0, west=True, east=True, trees=True, cars=0.62, strip=0):
        """Half of the street on one side (turn 0 = south side). west / east = there is a crossing at that end."""
        g = self.ground; T = lambda x, y, z=0.0: V(*turned(x, y, turn), z); a, b = -31.0 if west else -40.0, 31.0 if east else 40.0; m0, m1 = (-19.0 if west else a), (19.0 if east else b); R = lambda t: GROUND[t]
        def strip_quad(x0, x1, y0, y1, z, tile, u0, u1, v0, v1, tint=1.0): r = R(tile); g.quad(T(x0, y0, z), T(x1, y0, z), T(x1, y1, z), T(x0, y1, z), r, tint, material=SURFACE); g.near[2][-4:] = [(r[0] + (r[2] - r[0]) * u, r[1] + (r[3] - r[1]) * v) for u, v in ((u0, v0), (u0, v1), (u1, v1), (u1, v0))]
        if west: strip_quad(-31, -19, -40, -34, 0, "RoadEnd", 0.5, 0.0, 1, 0)
        if east: strip_quad(19, 31, -40, -34, 0, "RoadEnd", 0.5, 1.0, 0, 1)
        n = round((m1 - m0) / 12.6); w = (m1 - m0) / n; [strip_quad(m0 + k * w, m0 + (k + 1) * w, -40, -34, 0, "Road", 0.5, 0.0, 0, 1) for k in range(n)]
        s0, s1 = (strip * 4 + 0.5) / 12, (strip * 4 + 3.5) / 12; n2 = round((b - a) / 12.4); w2 = (b - a) / n2; [strip_quad(a + k * w2, a + (k + 1) * w2, -34, -31, P, "Pavements", s0, s1, 0, 1) for k in range(n2)]
        k = g.colour("Light"); g.quad(T(a, -34, 0), T(b, -34, 0), T(b, -34, P), T(a, -34, P), k, 0.92)
        for c in range(n):                                        # parked cars, on the right side of the road
            for h in (0.25, 0.75):
                if self.r.random() < cars: x = m0 + (c + h) * w + self.r.uniform(-0.3, 0.3); q = turned(x, -35.3, turn); self.put(self.r.choice(("Sedan", "Hatch", "Sedan", "Hatch", "Van")), q[0], q[1], turn - 90 + self.r.uniform(-1.2, 1.2), self.r.choice(CARS), z=0)
        if trees:
            for k in range(n2):
                for h in (0.25, 0.75) if strip == 1 else (0.5,):
                    x = a + (k + h) * w2
                    if abs(x) < 27.5 and self.r.random() < 0.85: q = turned(x, -32.8, turn); self.put("TreeStreet" if (k + turn // 90) % 3 else "TreeStreet2", q[0], q[1], self.r.uniform(0, 360), None, self.r.uniform(0.75, 1.05))
        for x in (-22.0, 9.0) if west or east else (-26.0, 14.0): q = turned(x, -33.6, turn); self.put("Lamp", q[0], q[1], turn)
    def corner(self, turn=0, signal=True, strip=0):
        """Crossing at the south-west corner."""
        g = self.ground; T = lambda x, y, z=0.0: V(*turned(x, y, turn), z); r = GROUND["Junction"]; f = lambda u, v: (r[0] + (r[2] - r[0]) * u, r[1] + (r[3] - r[1]) * v); g.face([T(-40, -40), T(-31, -40), T(-31, -31), T(-40, -31)], [f(0.5, 0.5), f(1, 0.5), f(1, 1), f(0.5, 1)], V(0, 0, 1), (1, 1, 1, 1), SURFACE)
        p = GROUND["Pavements"]; s0, s1 = (strip * 4 + 0.5) / 12, (strip * 4 + 3.5) / 12; h = lambda u, v: (p[0] + (p[2] - p[0]) * u, p[1] + (p[3] - p[1]) * v); k = g.colour("Light"); n = 5; A = [T(-31 - 3 * math.sin(math.pi / 2 * i / n), -31 - 3 * math.cos(math.pi / 2 * i / n), P) for i in range(n + 1)]; c = T(-31, -31, P)
        for i in range(n): g.face([A[i + 1], A[i], c], [h(s0, (i + 1) * 0.08), h(s0, i * 0.08), h(s1, (i + 0.5) * 0.08)], V(0, 0, 1), (1, 1, 1, 1), SURFACE); g.quad(A[i + 1] - V(0, 0, P), A[i] - V(0, 0, P), A[i], A[i + 1], k, 0.92)
        if signal: q = turned(-30.0, -33.5, turn); self.put("Signal", q[0], q[1], turn)
    def streets(self, trees=True, cars=0.62, strip=0, signal=True):
        for t in (0, 90, 180, 270): self.road(t, True, True, trees, cars, strip); self.corner(t, signal, strip)
    # ---- helpers ----
    def trees(self, places, kinds=("TreePark", "TreePark2", "TreeStreet", "TreeStreet2"), size=(0.8, 1.1)):
        for x, y in places: self.put(self.r.choice(kinds), x, y, self.r.uniform(0, 360), None, self.r.uniform(*size))
    def grove(self, x0, y0, x1, y1, count, gap=5.5, kinds=("TreePark", "TreePark2", "TreeStreet", "TreeStreet2", "TreeSmall"), avoid=()):
        done = []
        for _ in range(count * 30):
            if len(done) >= count: break
            x, y = self.r.uniform(x0, x1), self.r.uniform(y0, y1)
            if all((x - a) ** 2 + (y - b) ** 2 > gap * gap for a, b in done) and not any(q[0] < x < q[2] and q[1] < y < q[3] for q in avoid): done.append((x, y))
        self.trees(done, kinds)
    def bushes(self, x0, y0, x1, y1, count):
        for _ in range(count): self.put(self.r.choice(("Bush", "BushLow")), self.r.uniform(x0, x1), self.r.uniform(y0, y1), self.r.uniform(0, 360), None, self.r.uniform(0.7, 1.2))
    def hedge(self, x0, y0, x1, y1, tint=None):
        L = math.hypot(x1 - x0, y1 - y0); n = max(1, round(L / 7.2)); t = math.degrees(math.atan2(y1 - y0, x1 - x0))
        for k in range(n): h = (k + 0.5) / n; self.put("Hedge", x0 + (x1 - x0) * h, y0 + (y1 - y0) * h, t, tint, (L / n / 7.2, 1, self.r.uniform(0.9, 1.05)))
    def fence(self, x0, y0, x1, y1):
        L = math.hypot(x1 - x0, y1 - y0); n = max(1, round(L / 8)); t = math.degrees(math.atan2(y1 - y0, x1 - x0))
        for k in range(n): h = (k + 0.5) / n; self.put("Fence", x0 + (x1 - x0) * h, y0 + (y1 - y0) * h, t, None, (L / n / 8, 1, 1))
    def parking(self, x0, y0, bays, up=True, turn=0, cars=0.65):
        """Row of parking places, 2.4 m each and 8 m deep with the lane; (x0, y0) = left front corner. turn 0 or 90."""
        n = bays * 2.4
        if turn == 0:
            self.lot(x0, y0, x0 + n, y0 + 8, "Parking", 1.0, (0, 0, 1, 8 / 12) if up else (0, 0, 1, 8 / 12)); y = y0 + 2.6; spots = [(x0 + 2.4 * (k + 0.5), y, 0) for k in range(bays)]
        else: self.lot(x0, y0, x0 + 8, y0 + n, "Parking", 1.0, (0, 0, 1, 8 / 12), True); spots = [(x0 + 2.6, y0 + 2.4 * (k + 0.5), 90) for k in range(bays)]
        for x, y, t in spots:
            if self.r.random() < cars: self.put(self.r.choice(("Sedan", "Hatch", "Sedan", "Hatch", "Van")), x + self.r.uniform(-0.1, 0.1), y + self.r.uniform(-0.15, 0.15), t + (180 if self.r.random() < 0.6 else 0) + self.r.uniform(-1.5, 1.5), self.r.choice(CARS))
    def path(self, points, width=2.6, z=None, tile="Paths", area=(0.02, 0, 0.48, 1)):
        """Curved path through a park. Every path lies a little higher than the one before, so crossings do not flicker."""
        z = P + 0.04 + 0.012 * self.paths if z is None else z; self.paths += 1; R = GROUND[tile]; pts = []
        for i in range(len(points) - 1):                          # soft curve through the points
            p0, p1, p2, p3 = [V(*points[max(0, min(len(points) - 1, j))]) for j in (i - 1, i, i + 1, i + 2)]
            for k in range(6): t = k / 6; pts.append(0.5 * ((2 * p1) + (p2 - p0) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t + (3 * p1 - p0 - 3 * p2 + p3) * t ** 3))
        pts.append(V(*points[-1])); dist = 0.0; w = width / 2; side = []
        for i, p in enumerate(pts): d = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized(); side.append(V(-d.y, d.x) * w)
        for i in range(len(pts) - 1):
            L = (pts[i + 1] - pts[i]).length; v0 = (dist % 9) / 12; v1 = v0 + L / 12; dist += L; a, b = pts[i], pts[i + 1]; q = [a - side[i], b - side[i + 1], b + side[i + 1], a + side[i]]; mid = width / 12; U0, U1 = area[0], min(area[2], area[0] + mid); self.ground.face([V(p.x, p.y, z) for p in q], [(R[0] + (R[2] - R[0]) * u, R[1] + (R[3] - R[1]) * v) for u, v in ((U1, v0), (U1, v1), (U0, v1), (U0, v0))], V(0, 0, 1), (1, 1, 1, 1), SURFACE)
    def pond(self, x, y, w, d, z=P + 0.05, n=26):
        p = []
        for k in range(n): a = 2 * math.pi * k / n; f = 1 + 0.12 * math.sin(2 * a + 1) + 0.08 * math.sin(3 * a); p.append(V(x + w / 2 * math.cos(a) * f, y + d / 2 * math.sin(a) * f, z))
        self.ground.face(p, [(0, 0)] * n, V(0, 0, 1), (1, 1, 1, 1), 2); R = GROUND["Paths"]
        for k in range(n):                                        # shore
            a, b = p[k], p[(k + 1) % n]; o = lambda q: V(x + (q.x - x) * 1.07, y + (q.y - y) * 1.07, z); self.ground.face([a, o(a), o(b), b], [(R[0] + (R[2] - R[0]) * u, R[1] + (R[3] - R[1]) * v) for u, v in ((0.05, 0.1), (0.12, 0.1), (0.12, 0.2), (0.05, 0.2))], V(0, 0, 1), self.ground._tint((0.8, 0.8, 0.75)), SURFACE)

# ---- city centre ----
def Tower1(b):
    b.streets(strip=1); b.lot(-31, -31, 31, 31, "Plaza"); b.put("TowerGlass", -8, 4); b.put("Pavilion", 21, -22.5); b.put("Fountain", 21.5, 6); b.lot(14.5, 16, 29, 29, "Lawn"); b.lot(14.5, -15, 29, -5, "Beds", 1, (0.5, 0, 1, 1)); b.lay(); b.trees([(18, 20), (25, 26), (26, 19)]); b.bushes(15, -14.5, 28.5, -5.5, 14); b.trees([(18, -10), (25, -9)], ("TreeSmall",)); [b.put("Bench", 21.5 + 7 * math.sin(a), 6 - 7 * math.cos(a), math.degrees(a)) for a in (0, 1.57, 3.14, 4.71)]; [b.put("ParkLamp", x, y) for x, y in ((14, 0), (29, 0), (14, 13), (29, 13))]; [b.put("Table", 14 + 3.6 * k, -17) for k in range(5)]
def Tower2(b):
    b.streets(strip=0); b.lot(-31, -31, 31, 31, "Plaza", (0.92, 0.92, 0.95)); b.put("TowerStone", -15.5, 14.5); b.put("OfficeCube", 14.4, -15.5); b.lot(-30, -30, -4, -2, "Lawn"); b.lot(4, 3, 29.5, 29.5, "Lawn"); b.lay(); b.path([(-31, -16), (-20, -14), (-12, -20), (-2.5, -17)]); b.path([(1, 16), (12, 14), (20, 20), (31, 18)]); b.grove(-28, -28, -6, -4, 7, avoid=((-31, -22, -2, -12),)); b.grove(6, 5, 28, 28, 7, avoid=((0, 12, 31, 22),)); [b.put("Bench", x, y, t) for x, y, t in ((-20, -11.5, 0), (-10, -23, 180), (10, 11, 180), (22, 23, 0))]
def Tower3(b):
    b.streets(strip=1); b.lot(-31, -31, 31, 31, "Plaza", (1.04, 1.0, 0.95)); b.put("TowerRound", -13, 10.5); b.put("TowerSlab", 7.6, -21.5); b.lot(9, -3, 30, 30, "Lawn"); b.parking(9, -3.5, 8); b.lay(); b.grove(10, 8, 29, 29, 6); b.trees([(-27, -10), (-20, -10), (-13, -10)], ("TreeSlim",)); [b.put("ParkLamp", x, -7) for x in (-24, -8)]
def Tower4(b):
    b.streets(strip=0); b.lot(-31, -31, 31, 31, "Plaza", (0.95, 0.97, 1.0)); b.put("TowerOffice", -8.5, 14); b.put("TowerFlats", 16.5, -16.5); b.lot(-30, -30, 1, -5, "Lawn"); b.lot(17, 0, 30, 29, "Beds", 1, (0.5, 0, 1, 1)); b.lay(); b.path([(-31, -26), (-18, -24), (-14, -14), (2, -12)]); b.grove(-28, -28, -2, -7, 8, avoid=((-24, -27, -8, -10),)); b.grove(18, 2, 29, 28, 5, kinds=("TreeSmall", "TreeSlim")); b.bushes(18, 1, 29, 28, 12)
def OfficeCourt(b):
    b.streets(strip=1); b.lot(-31, -31, 31, 31, "Plaza"); b.put("OfficeU", 0, 5); b.lot(-11, -16, 11, 0.5, "Lawn"); b.lay(); b.trees([(-8, -12), (8, -12), (-8, -3), (8, -3)], ("TreeStreet",)); b.put("Fountain", 0, -7.5, 0, None, 0.8); b.bushes(-10, -15, 10, 0, 8); b.trees([(x, 26.5) for x in (-24, -12, 0, 12, 24)], ("TreeSlim",)); [b.put("Bench", x, -19, 180) for x in (-6, 0, 6)]
def Site(b):
    b.streets(trees=False, cars=0.4); b.lot(-31, -31, 31, 31, "Yard", (0.86, 0.80, 0.70)); b.put("SiteFrame", 9, 7); b.put("Crane", -15, 8, 25); b.lot(-28, -28, -6, -14, "RoofGravel", (0.9, 0.82, 0.7)); b.lay(); [b.fence(*q) for q in ((-30.5, -30.5, 8, -30.5), (16, -30.5, 30.5, -30.5), (30.5, -30.5, 30.5, 30.5), (30.5, 30.5, -30.5, 30.5), (-30.5, 30.5, -30.5, -30.5))]
    for k, (x, y, t) in enumerate(((-25, -25, 90), (-25, -22, 90), (-18, -25, 90), (-24, 24, 0), (-21, 24, 0), (20, -26, 90))): b.put("Box", x, y, t, BOXES[k % 6])
    b.put("Box", -24, 24, 0, BOXES[4], z=P + 2.5); b.put("Truck", 12, -20, 80, (0.9, 0.62, 0.2)); b.put("Van", -8, -20, 200, (0.95, 0.95, 0.95)); b.put("Skip", 0, -14, 20); b.put("Skip", 3, -15, 80)
def Shopping(b):
    b.streets(strip=0, trees=False); b.lot(-31, -31, 31, 31, "Yard", 0.95); b.put("Mall", 0, 7.4); b.parking(-28.8, -30.5, 11); b.parking(2.4, -30.5, 11); b.lay(); b.trees([(0, -28), (0, -23)], ("TreeSmall",)); [b.put("Lamp", x, -22.5) for x in (-16, 16)]; b.put("BusStop", 24, -20, 0)
# ---- old town ----
def _perimeter(b, west, east, north, south):
    b.put("TownCorner", -23.8, -23.8); b.put("TownCorner", 23.8, -23.8, 90, (1.0, 1.02, 0.96)); b.put("TownCorner", 23.8, 23.8, 180, (0.94, 1.0, 1.06)); b.put("TownCorner", -23.8, 23.8, 270, (1.06, 0.98, 0.92))
    for t, row in ((0, south), (90, east), (180, north), (270, west)):
        width = sum(w for _, w, _ in row); s = 33.2 / width; x = -16.6
        for kind, w, tint in row: q = turned(x + w * s / 2, -24.6, t); x += w * s; b.put(kind, q[0], q[1], t, tint, (s, 1, 1)) if kind else None
W1, W2, W3, W4 = (1, 1, 1), (1.04, 0.97, 0.92), (0.95, 1.0, 1.05), (1.05, 1.03, 0.94)
def OldTown1(b):
    b.streets(strip=2); b.lot(-31, -31, 31, 31, "Plaza", (0.88, 0.84, 0.80)); b.lot(-15, -14, 15, 15, "Lawn"); b.parking(-14.4, -16, 6); _perimeter(b, [("TownA", 19.2, W1), ("TownD", 12.8, W2)], [("TownE", 16, W3), ("TownB", 16, W1)], [("TownC", 22.4, W4), (None, 10, W1)], [("TownB", 16, W1), ("TownE", 16, W4)]); b.lay(); b.grove(-12, -5, 13, 13, 7); b.put("Playground", 6, -7, 0); [b.put("Skip", x, 16) for x in (-6, -3)]; b.hedge(-14, -6.5, 1, -6.5)
def OldTown2(b):
    b.streets(strip=2); b.lot(-31, -31, 31, 31, "Plaza", (0.90, 0.86, 0.80)); b.lot(-14, -14, 14, 14, "Beds", 1, (0.5, 0, 1, 1)); b.lot(-3, -16, 3, 16, "Paths", 1, (0, 0, 0.5, 1)); b.lot(-16, -3, 16, 3, "Paths", 1, (0, 0, 0.5, 1), True); _perimeter(b, [("TownE", 16, W2), ("TownD", 12.8, W3)], [("TownC", 22.4, W1), (None, 9, W1)], [("TownA", 19.2, W3), ("TownD", 12.8, W4)], [("TownC", 22.4, W2), ("TownD", 12.8, W1)]); b.lay(); b.trees([(-9, -9), (9, -9), (9, 9), (-9, 9)], ("TreePark", "TreePark2"), (0.7, 0.85)); b.bushes(-13, -13, 13, 13, 12); b.put("Fountain", 0, 0, 0, None, 0.55); [b.put("Bench", x, y, t) for x, y, t in ((-5, 4, 0), (5, -4, 180))]
def ChurchSquare(b):
    b.streets(strip=2, cars=0.4); b.lot(-31, -31, 31, 31, "Plaza", (0.95, 0.90, 0.84)); b.put("Church", -8, -2); b.lot(-29, -8, -17, 29, "Lawn"); b.lot(6, -30, 30, -12, "Paths", 1, (0, 0, 0.5, 1))
    for t, x, y, k, c in ((90, 24.6, 20, "TownA", W1), (90, 24.6, 3.6, "TownD", W4), (180, 8, 24.6, "TownE", W2)): b.put(k, x, y, t, c)
    b.lay(); b.trees([(-23, 0), (-23, 10), (-23, 20), (-14, 25)]); b.trees([(9, -27), (18, -27), (27, -27), (9, -15), (18, -15), (27, -15)], ("TreeStreet",)); [b.put("Table", 11 + 3.4 * k, 5, 0) for k in range(2)]; [b.put("Bench", x, -21, t) for x, t in ((13, 90), (23, 270))]; b.put("Kiosk", 18, -21); [b.put("ParkLamp", x, y) for x, y in ((6, -21), (30, -21), (-16, -20), (0, -22))]
def LoftBlock(b):
    b.streets(strip=0); b.lot(-31, -31, 31, 31, "Yard", 0.92); b.put("Loft", -10.6, -19.2); b.put("Garage", -4.5, 15.5); b.lot(11, -30, 30, -3, "Lawn"); b.lay(); b.grove(12, -29, 29, -5, 7); b.put("Billboard", 26, 28, 180); [b.put(b.r.choice(("Sedan", "Hatch")), -4.5 + x, 15.5 + y, t + b.r.choice((0, 180)), b.r.choice(CARS), z=P + 16.02) for x, y, t in [(-21 + 2.4 * k, -11.6, 0) for k in range(17) if b.r.random() < 0.5] + [(-21 + 2.4 * k, 3.2, 0) for k in range(16) if b.r.random() < 0.45]]; [b.put("Skip", x, -4, 0) for x in (-26, -23)]; b.put("Van", -8, -3.6, 90, CARS[0])
def HotelBlock(b):
    b.streets(strip=1); b.lot(-31, -31, 31, 31, "Plaza", (1.02, 0.98, 0.92)); b.put("Hotel", -5, -11); b.put("FlatsModern", -9, 21); b.lot(13, 4, 30, 29, "Lawn"); b.lot(16, 9, 27, 18, "Beds", 1, (0, 0, 0.5, 1)); b.lot(18, 10.5, 25, 16.5, "Water"); b.lot(-29, 5.5, 11, 12, "Lawn"); b.lay(); b.trees([(15.5, 24), (22, 26), (28, 22), (28, 6)], ("TreePark2", "TreeStreet")); b.trees([(x, 9) for x in (-25, -15, -5, 5)], ("TreeSmall",)); [b.put("Table", 17, y) for y in (12, 16)]; b.trees([(22.5, -26), (28, -26), (28, -16), (28, -6)], ("TreeSlim",)); b.put("Bus", 24, -20, 180, (0.85, 0.80, 0.60))
def SchoolBlock(b):
    b.streets(strip=0); b.lot(-31, -31, 31, 31, "Lawn"); b.put("School", -4, 0.5); b.lot(-16.8, -15.5, 8.8, 0.5, "Plaza"); b.lot(-30, 13, 30, 17, "Yard"); b.lot(-19, -30.8, 11, -15.8, "Courts", 1, (0, 0.5, 1, 1), metres=30.0); b.lot(0, 18, 23, 30, "Paths", 1, (0.5, 0, 1, 1)); b.lay(); b.put("Playground", 10, 20); b.grove(23, -29, 30, 12, 5, kinds=("TreePark", "TreeStreet")); b.grove(-30, -30, -20, -17, 3); b.fence(-20, -31, 12, -31); [b.put("Bench", x, -14, 180) for x in (-13, 5)]; b.trees([(-12, -10), (4, -10)], ("TreeSmall",))
def Park1(b):
    b.streets(strip=1, cars=0.45); b.lot(-31, -31, 31, 31, "Lawn"); b.lay(); b.pond(8, 6, 25, 17); b.path([(-31, -24), (-20, -18), (-14, -4), (-10, 14), (4, 22), (20, 20), (31, 27)]); b.path([(-14, -4), (0, -12), (16, -10), (26, 0), (26, 12), (20, 20)]); b.path([(0, -12), (2, -22), (12, -31)]); b.grove(-29, -29, 29, 29, 30, 6.0, avoid=((-7, -5, 23, 17), (-24, -22, -12, -8), (-17, -8, -8, 18), (-8, 16, 24, 25), (-6, -16, 20, -8), (22, -6, 30, 16))); b.bushes(-28, -28, 28, 28, 14); [b.put("Bench", x, y, t) for x, y, t in ((-2, -9, 0), (14, -7.5, 0), (-7, 10, 270), (8, 18, 180), (-18, -11, 70))]; [b.put("ParkLamp", x, y) for x, y in ((-17, -14), (-10, 5), (0, 20), (24, 5), (8, -13), (-26, -22), (6, -26))]
def Park2(b):
    b.streets(strip=0, cars=0.5); b.lot(-31, -31, 31, 31, "Lawn"); b.lot(-31, -30, 31, 8, "Lawn", (0.95, 1.0, 0.95)); b.lay(); g = b.ground; R = GROUND["Pitch"]; f = lambda u, v: (R[0] + (R[2] - R[0]) * u, R[1] + (R[3] - R[1]) * v); z = P + 0.05; C = GROUND["Courts"]; h = lambda u, v: (C[0] + (C[2] - C[0]) * u, C[1] + (C[3] - C[1]) * v)
    for s in (1, -1): q = [V(0, -30.6, z), V(30 * s, -30.6, z), V(30 * s, 8.4, z), V(0, 8.4, z)]; t = [f(0, 0), f(0.75, 0), f(0.75, 1), f(0, 1)]; g.face(q if s > 0 else q[::-1], t if s > 0 else t[::-1], V(0, 0, 1), (1, 1, 1, 1), SURFACE)
    for x in (-30.5, 0.5): g.face([V(x, 14, z), V(x + 30, 14, z), V(x + 30, 29, z), V(x, 29, z)], [h(0, 0), h(1, 0), h(1, 0.5), h(0, 0.5)] if x < 0 else [h(0, 0.5), h(1, 0.5), h(1, 1), h(0, 1)], V(0, 0, 1), (1, 1, 1, 1), SURFACE)
    b.put("Goal", 28.0, -11.1, 270); b.put("Goal", -28.0, -11.1, 90); b.trees([(x, 11.2) for x in (-27, -18, -9, 9, 18, 27)], ("TreeSlim", "TreeStreet")); [b.put("Lamp", x, 11.2, t) for x, t in ((-13, 0), (13, 0))]; b.fence(-31, 30.2, 31, 30.2); b.fence(-31, 13, 31, 13); [b.put("Bench", x, 10, 0) for x in (-4, 0, 4)]
def Market(b):
    b.streets(strip=0, trees=True); b.lot(-31, -31, 31, 31, "Yard", 0.9); b.put("Supermarket", -9, 14); [b.parking(-28.8, y, 16) for y in (-30, -22, -14)]; b.lot(12.5, 2, 30, 30, "Lawn"); b.lay(); b.grove(14, 4, 29, 29, 6); b.put("BusStop", 20, -29, 180); b.put("Bus", 20, -24, 270, (0.75, 0.80, 0.88)); [b.put("Lamp", x, -13.9) for x in (-20, 0)]; b.put("Billboard", 24, -12, 0); b.trees([(28, -28), (28, -20), (28, -5)], ("TreeSmall",))
# ---- flats ----
def Flats1(b):
    b.streets(strip=0); b.lot(-31, -31, 31, 31, "Lawn"); b.put("FlatsSlab", -3, 22.5); b.put("FlatsSlab", 3, -20.5); b.lot(-31, 11.5, 31, 14.8, "Paths", 1, (0, 0, 0.5, 1), True); b.lot(-6, -6, 12, 8, "Paths", 1, (0.5, 0, 1, 1)); b.parking(-30.4, -10, 9, turn=90); b.lay(); b.put("Playground", 2, -4); b.grove(14, -10, 30, 10, 6); b.grove(-20, -11, -8, 9, 4); b.trees([(x, 27) for x in (24.5, 28.5)]); [b.put("Skip", x, 9.6) for x in (-24, -21.5)]; [b.put("Bench", x, 9.5, 0) for x in (-3, 9)]; b.bushes(-28, -30, 28, -28, 12)
def Flats2(b):
    b.streets(strip=0); b.lot(-31, -31, 31, 31, "Lawn"); b.put("FlatsPoint", -18, 16); b.put("FlatsPoint", 17, 18, 0, (1.05, 0.95, 0.88)); b.put("FlatsPoint", -2, -17, 0, (0.94, 1.0, 1.05)); b.parking(13, -30, 7); b.parking(13, -14, 7); b.lay(); b.path([(-18, 4), (-10, -2), (-2, -4), (6, 0), (17, 6)]); b.path([(-2, -4), (-1, -7)]); b.grove(-29, -29, -14, 2, 7); b.grove(-6, 4, 6, 29, 4); b.trees([(28, 2), (22, -4), (12, -4)]); b.bushes(-28, 4, 28, 6, 10); b.put("Playground", -12, -3.5, 0, None, 0.9)
def Flats3(b):
    b.streets(strip=1); b.lot(-31, -31, 31, 31, "Lawn"); b.put("FlatsCourt", -5, 10); b.put("FlatsModern", 9, -22); b.lot(-11, -11, 20, 13, "Beds", 1, (0.5, 0, 1, 1)); b.lot(-3, -9, 12, 7, "Lawn"); b.parking(-30, -30, 8); b.lay(); b.path([(-13, -9), (0, -11), (14, -9), (24, 0), (28, 14)]); b.trees([(0, -4), (8, 2), (17, -5), (17, 8), (26, 24), (26, -8), (-6, 4)]); b.bushes(-10, -10, 19, 12, 16); b.trees([(-29, -5), (-29, 5), (-29, 15), (-29, 25)], ("TreeSlim",))
# ---- houses with gardens ----
def _garden(b, x0, y0, x1, y1, house, hx, hy, turn, tint, drive):
    b.put(house, hx, hy, turn, tint); b.lot(*drive, "Yard", 0.92, metres=12.0); s = -1 if turn == 0 else 1; b.hedge(x1, y0 + 0.6, x1, y1 - 0.6)
    if b.r.random() < 0.7: b.put(b.r.choice(("Sedan", "Hatch", "Van")), (drive[0] + drive[2]) / 2, (drive[1] + drive[3]) / 2 + s * 1.5, turn + b.r.uniform(-3, 3), b.r.choice(CARS))
    back = (y1 - 8, y1 - 2) if s < 0 else (y0 + 2, y0 + 8); b.trees([(b.r.uniform(x0 + 2.5, x1 - 2.5), b.r.uniform(*back)) for _ in range(b.r.choice((1, 2)))], ("TreeSmall", "TreeStreet", "TreeStreet2", "TreeSpruce2"), (0.55, 0.9)); b.bushes(x0 + 1.5, y0 + 1.5, x1 - 1.5, y1 - 1.5, 3)
def Houses1(b):
    b.streets(strip=2, cars=0.35, signal=False); b.lot(-31, -31, 31, 31, "Lawn"); r = b.r
    for k in range(4):
        x0 = -31 + 15.5 * k; x1 = x0 + 15.5; c = (x0 + x1) / 2; t = [(1, 1, 1), (1.05, 0.93, 0.85), (0.94, 1.0, 1.06), (1.04, 1.03, 0.95)]
        for y0, y1, turn, hy in ((-31, 0, 0, -20), (0, 31, 180, 20)): kind = ("HouseA", "HouseB")[(k + turn // 180) % 2]; s = 1 if turn == 0 else -1; hx = c - (1.9 if kind == "HouseA" else 0) * s; dx = hx + 6.7 * s if kind == "HouseA" else c - 5.6 * s; _garden(b, x0, y0, x1, y1, kind, hx, hy, turn, t[(k * 3 + turn // 90) % 4], (dx - 1.7, -31 if turn == 0 else 23, dx + 1.7, -23 if turn == 0 else 31))
    b.lay(); b.hedge(-31, 0, 31, 0); b.hedge(-30.8, -30, -30.8, 30)
def Houses2(b):
    b.streets(strip=2, cars=0.6, signal=False); b.lot(-31, -31, 31, 31, "Lawn"); b.put("HouseRow", -10.5, -22.5); b.put("HouseRow", 10.5, 22.5, 180, (0.97, 1.0, 1.02)); b.put("HouseB", 21.5, -21, 0, W2); b.put("HouseA", -20, 20.5, 180, W3); b.lot(-31, -1.3, 31, 1.3, "Paths", 1, (0, 0, 0.5, 1), True); b.lay()
    for k in range(5): b.hedge(-23.4 + 6.4 * k, -16.5, -23.4 + 6.4 * k, -2.5); b.hedge(-2.2 + 6.4 * k, 2.5, -2.2 + 6.4 * k, 16.5)
    b.trees([(b.r.uniform(-28, 28), s * b.r.uniform(5, 14)) for s in (-1, 1) for _ in range(7)], ("TreeSmall", "TreeStreet2", "TreeSmall"), (0.6, 0.95)); b.bushes(-29, -14, 29, -3, 9); b.bushes(-29, 3, 29, 14, 9); b.hedge(-30.7, -30, -30.7, 30); b.hedge(30.7, -30, 30.7, 30)
def Houses3(b):
    b.streets(strip=0, cars=0.25, signal=False); b.lot(-31, -31, 31, 31, "Lawn", (1.02, 1.04, 0.98))
    for x, y, t in ((-17, -20, 0), (15, -20, 0), (-15, 20, 180), (17, 20, 180)):
        s = 1 if t == 0 else -1; b.put("HouseModern", x, y, t, W1); w = lambda a, q, c, d: (min(x + a * s, x + c * s), min(y + q * s, y + d * s), max(x + a * s, x + c * s), max(y + q * s, y + d * s)); b.lot(*w(-8, 5.5, 4, 14), "Beds", 1, (0, 0, 0.5, 1)); b.lot(*w(-6.5, 8, 2.5, 12.2), "Water"); b.lot(*w(5, -11, 9, -4.2), "Yard", 0.85); b.put(b.r.choice(("Sedan", "Hatch")), x + 7 * s, y - 7.5 * s, t, b.r.choice(CARS[:6])); b.put("Table", x + 3 * s, y + 7 * s)
    b.lay(); b.hedge(-31, 0, 31, 0); b.hedge(0, -31, 0, 31); b.hedge(-30.7, -30, -30.7, 30); b.hedge(30.7, -30, 30.7, 30); b.trees([(-29, -5), (-4, -6), (4, -5), (28, -6), (-28, 6), (-4, 5), (4, 6), (28, 5), (-29, -28), (28, -28), (29, 28), (-29, 28), (-3, -27), (3, 27)], ("TreePark2", "TreeStreet", "TreeSmall", "TreeSpruce2"), (0.6, 0.9)); b.bushes(-29, -29, 29, 29, 16)
# ---- industry ----
def Works1(b):
    b.streets(trees=False, cars=0.4, signal=False); b.lot(-31, -31, 31, 31, "Yard", 0.9); b.put("Hall", -6, 17); b.lot(20, -30, 30, 30, "Lawn", 0.92); b.lay(); b.grove(21, -29, 29, 29, 7)
    for i in range(5):
        for j in range(3): [b.put("Box", -26 + i * 2.9, -26 + j * 6.6, b.r.choice((0, 180)), b.r.choice(BOXES), z=P + 2.5 * h) for h in range(b.r.choice((1, 2, 2, 3)))]
    b.put("Truck", -4, -20, 0, (0.85, 0.85, 0.86)); b.put("Truck", 1, -21, 0, (0.30, 0.42, 0.60)); b.put("Van", 14, -4, 90, CARS[0]); b.put("Sedan", 14, -26, 0, CARS[3]); b.put("Hatch", 11, -26, 0, CARS[5]); [b.fence(*q) for q in ((-30.6, -30.6, -10, -30.6), (0, -30.6, 30.6, -30.6), (-30.6, -30.6, -30.6, 30.6))]; [b.put("Lamp", x, -8) for x in (-20, 8)]
def Works2(b):
    b.streets(trees=False, cars=0.5, signal=False); b.lot(-31, -31, 31, 31, "Yard", (0.84, 0.82, 0.80)); b.put("Factory", 1, 13); b.lot(-30, -30, -8, -8, "Lawn", (0.95, 0.92, 0.85)); b.parking(2, -30, 11); b.lay(); b.grove(-29, -29, -9, -9, 5); [b.put("Box", x, y, t, BOXES[k]) for k, (x, y, t) in enumerate(((5, -9, 90), (12, -9, 90), (19, -9, 90), (26, -14, 0)))]; b.put("Truck", -3, -14, 90, (0.55, 0.20, 0.14)); b.put("Skip", -26, -5); b.put("Skip", -23, -5)
def Works3(b):
    b.streets(trees=False, cars=0.3, signal=False); b.lot(-31, -31, 31, 31, "Yard", 0.95); b.put("Warehouse", 0, 14); b.lay()
    for k in range(9):
        if b.r.random() < 0.6: b.put("Truck", -24.7 + 6.4 * k, -9.8, 0, b.r.choice(((0.9, 0.9, 0.9), (0.25, 0.38, 0.60), (0.75, 0.30, 0.12), (0.62, 0.64, 0.66))))
    [b.put("Lamp", x, -27) for x in (-20, 0, 20)]; b.fence(-31, -30.6, -8, -30.6); b.fence(8, -30.6, 31, -30.6); [b.put(b.r.choice(("Sedan", "Hatch")), 14 + 2.6 * k, -27, 0, b.r.choice(CARS)) for k in range(6)]
def Works4(b):
    b.streets(trees=False, cars=0.2, signal=False); b.lot(-31, -31, 31, 31, "RoofGravel", 0.95); b.put("Tanks", 0, 4); b.lot(-8, -31, 0, -19, "Yard"); b.lay(); [b.fence(*q) for q in ((-30.6, -30.6, -9, -30.6), (1, -30.6, 30.6, -30.6), (30.6, -30.6, 30.6, 30.6), (30.6, 30.6, -30.6, 30.6), (-30.6, 30.6, -30.6, -30.6))]; b.put("Truck", -4, -24, 0, (0.8, 0.8, 0.82)); [b.put("Lamp", x, y) for x, y in ((-26, -26), (26, 24), (-26, 24))]
# ---- river. The water is 3.2 m lower than the streets ----
WATER = -3.2
def _river(b, bridge):
    g = b.ground; z0 = WATER - 3.0; x1 = 31.0 if bridge else 40.0
    for t in (0, 180):
        w, e = (True, bridge) if False else (False, bridge) if t == 0 else (bridge, False); b.road(t, w, e, True, 0.55, 1)
        T = lambda x, y, z: V(*turned(x, y, t), z); a, c = (-40, x1) if t == 0 else (-x1, 40); n = 6
        for k in range(n): u0, u1 = a + (c - a) * k / n, a + (c - a) * (k + 1) / n; q = [T(u1, -27.5, z0), T(u0, -27.5, z0), T(u0, -28, P), T(u1, -28, P)]; g.sloped(q, "Concrete", 0.9, 6.4); r = GROUND["Paths"]; g.quad(T(u0, -31, P), T(u1, -31, P), T(u1, -28, P), T(u0, -28, P), "Pavements", 1.0, material=SURFACE, u=(0.05, 0.05)); g.near[2][-4:] = [(GROUND["Pavements"][0] + (GROUND["Pavements"][2] - GROUND["Pavements"][0]) * u, GROUND["Pavements"][1] + (GROUND["Pavements"][3] - GROUND["Pavements"][1]) * v) for u, v in ((0.71, 0), (0.71, 1), (0.95, 1), (0.95, 0))]; g.quad(T(u1, -28.1, P), T(u0, -28.1, P), T(u0, -28.1, P + 1.1), T(u1, -28.1, P + 1.1), "RailBars"); g.quad(T(u0, -28.12, P), T(u1, -28.12, P), T(u1, -28.12, P + 1.1), T(u0, -28.12, P + 1.1), "RailBars")
        if bridge: u0, u1 = (31.0, 40.0) if t == 0 else (-40.0, -31.0); g.sloped([T(u1, -27.5, z0), T(u0, -27.5, z0), T(u0, -28, P), T(u1, -28, P)], "Concrete", 0.9, 6.4)      # wall below the bridge
    g.face([V(-40, -27.6, WATER), V(40, -27.6, WATER), V(40, 27.6, WATER), V(-40, 27.6, WATER)], [(0, 0)] * 4, V(0, 0, 1), (1, 1, 1, 1), 2)
    q = lambda pts: g.face(pts, [(0, 0)] * len(pts), (pts[1] - pts[0]).cross(pts[-1] - pts[0]).normalized(), (1, 1, 1, 1), FARROOF, True)      # simple shape for the distance
    for s in (1, -1):
        a, c = (-40, 40) if s > 0 else (40, -40)
        q([V(a, -40 * s, 0.1), V(c, -40 * s, 0.1), V(c, -28 * s, 0.1), V(a, -28 * s, 0.1)]); q([V(a, -28 * s, 0.1), V(c, -28 * s, 0.1), V(c, -27.5 * s, WATER), V(a, -27.5 * s, WATER)])
    q([V(-40, -27.5, WATER), V(40, -27.5, WATER), V(40, 27.5, WATER), V(-40, 27.5, WATER)]); bridge and q([V(31, -28, 0.1), V(40, -28, 0.1), V(40, 28, 0.1), V(31, 28, 0.1)])
    if bridge:                                                    # half of the bridge at the east side
        b.road(90, True, True, False, 0.0, 0); b.corner(90, True, 1); b.corner(180, True, 1); c = g.colour("Light"); D = g.colour("Grey")
        for y0, y1 in ((-28, -9.3), (-9.3, 9.3), (9.3, 28)): g.quad(V(31, y0, -1.5), V(40, y0, -1.5), V(40, y1, -1.5), V(31, y1, -1.5), D, 1, (0.5,) * 4, normal=V(0, 0, -1)); g.near[1][-1] = tuple(reversed(g.near[1][-1])); g.quad(V(31, y1, -1.5), V(31, y0, -1.5), V(31, y0, P), V(31, y1, P), c); [g.quad(V(31.1 + e, y1 if e == 0 else y0, P), V(31.1 + e, y0 if e == 0 else y1, P), V(31.1 + e, y0 if e == 0 else y1, P + 1.15), V(31.1 + e, y1 if e == 0 else y0, P + 1.15), "RailBars", u=(0, 1)) for e in (0, 0.02)]
        for y in (-9.3, 9.3): g.box(32, y - 1.0, z0, 40, y + 1.0, -1.5, "Concrete")
def River(b): _river(b, False); b.trees([(x, y) for x in (-30, -12, 8, 28) for y in (-29.4, 29.4)], ("TreeSlim",), (0.55, 0.7)); [b.put("Bench", x, y, t) for x, y, t in ((-20, -29.5, 180), (18, -29.5, 180), (-4, 29.5, 0))]
def RiverBridge(b): _river(b, True); b.trees([(x, y) for x in (-30, -10, 10) for y in (-29.4, 29.4)], ("TreeSlim",), (0.55, 0.7))
# ---- country. These stand on open land, without streets ----
def Farm(b):
    b.lot(-24, -20, 22, 22, "Yard", (0.86, 0.80, 0.70)); b.lot(-3, -40, 3, -20, "Paths", (0.9, 0.85, 0.75), (0, 0, 0.5, 1)); b.lay(0.10); b.put("Barn", -6, 14, 0, z=0.1); b.put("Silos", 14, 14, 0, z=0.1); b.put("HouseB", 15, -10, 270, W1, z=0.1); b.put("Hall", -14, -8, 90, (0.92, 1.0, 0.86), (0.5, 0.7, 0.6), z=0.1); b.trees([(28, -20), (30, 0), (28, 18), (4, 28), (-20, 28), (-30, 10), (-30, -14), (10, -28)], ("TreePark", "TreePark2"), (0.8, 1.1)); b.put("Truck", 4, -2, 30, (0.25, 0.45, 0.22), z=0.1); b.put("Hatch", 7, -10, 0, CARS[6], z=0.1); b.bushes(20, -18, 26, -2, 6)
NAMES = "Tower1 Tower2 Tower3 Tower4 OfficeCourt Site Shopping OldTown1 OldTown2 ChurchSquare LoftBlock HotelBlock SchoolBlock Park1 Park2 Market Flats1 Flats2 Flats3 Houses1 Houses2 Houses3 Works1 Works2 Works3 Works4 River RiverBridge Farm".split()
