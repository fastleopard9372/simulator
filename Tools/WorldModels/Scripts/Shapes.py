# Building kit for the city models: walls, roofs, balconies and roof equipment. All faces use the shared wall and ground pictures.
import bpy, json, math, os, random
import numpy as np
from mathutils import Vector
HERE = os.path.dirname(os.path.abspath(__file__)); WALL = json.load(open(os.path.join(HERE, "atlas", "walls.json"))); GROUND = json.load(open(os.path.join(HERE, "atlas", "ground.json")))
BAY = 3.2; WALLS, SURFACE, FAR, FARROOF = 0, 1, 0, 1
COLOURS = dict(White=0, Light=1, Grey=2, Dark=3, Black=4, Metal=5, Glass=6, Lamp=7, Red=8, Yellow=9, Green=10, Blue=11, Wood=12, Sand=13, Brick=14, Orange=15)
V = lambda x, y, z=0.0: Vector((x, y, z))
def rectangle(x0, y0, x1, y1): return [V(x0, y0), V(x1, y0), V(x1, y1), V(x0, y1)]
def centred(w, d, x=0, y=0): return rectangle(x - w / 2, y - d / 2, x + w / 2, y + d / 2)
def chamfered(w, d, c, x=0, y=0): a, b = w / 2, d / 2; return [V(x - a + c, y - b), V(x + a - c, y - b), V(x + a, y - b + c), V(x + a, y + b - c), V(x + a - c, y + b), V(x - a + c, y + b), V(x - a, y + b - c), V(x - a, y - b + c)]
def oval(w, d, n, x=0, y=0, power=1.0):
    f = lambda t: math.copysign(abs(t) ** power, t); return [V(x + w / 2 * f(math.cos(2 * math.pi * (k + 0.5) / n)), y + d / 2 * f(math.sin(2 * math.pi * (k + 0.5) / n))) for k in range(n)]
def grown(outline, d):
    """The outline moved outwards by d."""
    n, out = len(outline), []
    for i in range(n):
        a, b, c = outline[i - 1], outline[i], outline[(i + 1) % n]; e, f = (b - a).normalized(), (c - b).normalized(); m, k = V(e.y, -e.x), V(f.y, -f.x); s = (m + k); out.append(b + s * (d / max(0.3, 0.5 * s.length_squared)) * 1.0)
    return out
def clipped(poly, axis, limit, keep_below):
    out = []
    for i in range(len(poly)):
        a, b = poly[i - 1], poly[i]; ia, ib = (a[axis] <= limit) == keep_below or a[axis] == limit, (b[axis] <= limit) == keep_below or b[axis] == limit
        if ia != ib: t = (limit - a[axis]) / (b[axis] - a[axis]); out.append(a.lerp(b, t))
        if ib: out.append(b)
    return out
def triangles(poly):
    """Cuts a polygon without holes into convex pieces (ears)."""
    p = [q.copy() for q in poly]; area = lambda a, b, c: (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x)
    if all(area(p[i - 2], p[i - 1], p[i]) >= -1e-6 for i in range(len(p))): return [p]
    out = []
    while len(p) > 3:
        for i in range(len(p)):
            a, b, c = p[i - 1], p[i], p[(i + 1) % len(p)]
            if area(a, b, c) > 1e-6 and not any(area(a, b, q) >= 0 and area(b, c, q) >= 0 and area(c, a, q) >= 0 for q in p if q not in (a, b, c)): out.append([a, b, c]); p.pop(i); break
        else: break
    return out + [p]

class Model:
    def __init__(self, name): self.name, self.near, self.distant, self.r, self.boxes = name, ([], [], [], [], [], []), ([], [], [], [], [], []), random.Random(name), []
    def face(self, points, uvs, normal, colours, material, distant=False):
        v, f, uv, n, c, m = self.distant if distant else self.near; i = len(v); v += [tuple(p) for p in points]; f.append(tuple(range(i, i + len(points)))); uv += list(uvs); k = len(points)
        n += [tuple(normal)] * k if isinstance(normal, Vector) else [tuple(q) for q in normal]; c += [tuple(colours)] * k if not isinstance(colours[0], (tuple, list)) else [tuple(q) for q in colours]; m.append(material)
    @staticmethod
    def _tint(t, k=1.0): t = (t, t, t) if not isinstance(t, (tuple, list)) else t; return (t[0] * k, t[1] * k, t[2] * k, 1.0)
    def quad(self, a, b, c, d, rect, tint=1.0, shade=(1, 1, 1, 1), material=WALLS, u=(0, 1), v=(0, 1), normal=None):
        """a b c d go around the face, seen from outside, starting at the lower left. rect = place in the picture."""
        R = WALL[rect]["uv"] if isinstance(rect, str) and rect in WALL else GROUND[rect] if isinstance(rect, str) else rect; P = lambda x, y: (R[0] + (R[2] - R[0]) * x, R[1] + (R[3] - R[1]) * y); n = normal or (b - a).cross(d - a).normalized(); self.face((a, b, c, d), (P(u[0], v[0]), P(u[1], v[0]), P(u[1], v[1]), P(u[0], v[1])), n, [self._tint(tint, k) for k in shade], material)
    def colour(self, name):
        k = COLOURS[name]; R = WALL["Colours"]["uv"]; w, h = (R[2] - R[0]) / 8, (R[3] - R[1]) / 2; x, y = R[0] + w * (k % 8 + 0.5), R[1] + h * (k // 8 + 0.5); return [x - w * 0.12, y - h * 0.12, x + w * 0.12, y + h * 0.12]
    # ---- walls ----
    def grid(self, outline, z0, z1, rect, metres, tint=1.0, start=0, skip=(), smooth=False, shade=True, whole=True, fade=6.0):
        """Covers the outline with a picture of metres x metres that is repeated. Walls always end at whole windows."""
        cols, rows = 4, max(1, round(metres[1] / BAY)) if whole else 1; R = WALL[rect]["uv"]; N = len(outline); normals = []
        for i in range(N): e = (outline[(i + 1) % N] - outline[i]).normalized(); normals.append(V(e.y, -e.x))
        for i in range(N):
            if i in skip: continue
            p, q = outline[i], outline[(i + 1) % N]; L = (q - p).length
            if L < 0.05: continue
            if whole: n, step = max(1, round(L / BAY)), metres[0] / BAY; f, high = max(1, round((z1 - z0) / BAY)), metres[1] / BAY
            else: n, step = L, metres[0]; f, high = z1 - z0, metres[1]
            s = (start + i * 2) % 4 if whole else 0; cuts = lambda a, l, k: [(max(a, j * k), min(a + l, (j + 1) * k), j) for j in range(int(math.floor(a / k)), int(math.ceil((a + l) / k - 1e-6)))]
            nn = [normals[i]] * 4 if not smooth else [(normals[i - 1] + normals[i]).normalized(), (normals[i] + normals[(i + 1) % N]).normalized(), (normals[i] + normals[(i + 1) % N]).normalized(), (normals[i - 1] + normals[i]).normalized()]
            for u0, u1, ju in cuts(s, n, step):
                for v0, v1, jv in cuts(0, f, high):
                    a, b = p.lerp(q, (u0 - s) / n), p.lerp(q, (u1 - s) / n); h0, h1 = z0 + (z1 - z0) * v0 / f, z0 + (z1 - z0) * v1 / f; U = lambda u: R[0] + (R[2] - R[0]) * (u - ju * step) / step; T = lambda v: R[1] + (R[3] - R[1]) * (v - jv * high) / high; k0, k1 = (0.70 + 0.30 * min(1, h0 / fade), 0.70 + 0.30 * min(1, h1 / fade)) if shade else (1, 1)
                    self.face((V(a.x, a.y, h0), V(b.x, b.y, h0), V(b.x, b.y, h1), V(a.x, a.y, h1)), ((U(u0), T(v0)), (U(u1), T(v0)), (U(u1), T(v1)), (U(u0), T(v1))), nn, [self._tint(tint, k0)] * 2 + [self._tint(tint, k1)] * 2, WALLS)
    def walls(self, outline, z0, floors, tile, tint=1.0, start=0, skip=(), smooth=False): z1 = z0 + floors * BAY; self.grid(outline, z0, z1, tile, (12.8, 12.8), tint, start, skip, smooth); return z1
    def street(self, outline, tile, tint=1.0, z=0.0, start=0, skip=()): self.grid(outline, z, z + 4.0, tile, (12.8, 4.0), tint, start, skip, fade=3.0); return z + 4.0
    def blank(self, outline, z0, z1, tile="Concrete", tint=1.0, skip=(), smooth=False): self.grid(outline, z0, z1, tile, (6.4, 6.4), tint, 0, skip, smooth, whole=False); return z1
    def flat(self, outline, z, tile, tint=1.0, down=False, metres=12.0, area=None, origin=None, turn=False):
        """Horizontal face; the picture is repeated every 12 m. area = part of the picture (0 to 1)."""
        R = GROUND[tile] if tile in GROUND else WALL[tile]["uv"]; A = area or (0, 0, 1, 1); w, h = metres * (A[2] - A[0]), metres * (A[3] - A[1]); m = SURFACE if tile in GROUND else WALLS
        if turn: outline = [V(-p.y, p.x) for p in outline]; origin = (-origin[1], origin[0]) if origin else None      # picture turned by 90 degrees
        x0, y0 = origin or (min(p.x for p in outline), min(p.y for p in outline)); first = lambda k, o, s: int(math.floor((min(p[k] for p in outline) - o) / s + 1e-6)); last = lambda k, o, s: int(math.ceil((max(p[k] for p in outline) - o) / s - 1e-6))
        for i in range(first(0, x0, w), last(0, x0, w)):
            for j in range(first(1, y0, h), last(1, y0, h)):
                for part in triangles(outline):
                    q = part
                    for axis, limit, below in ((0, x0 + (i + 1) * w, True), (0, x0 + i * w, False), (1, y0 + (j + 1) * h, True), (1, y0 + j * h, False)): q = clipped(q, axis, limit, below) if q else q
                    if len(q) < 3: continue
                    uv = [(R[0] + (R[2] - R[0]) * (A[0] + (p.x - x0 - i * w) / metres), R[1] + (R[3] - R[1]) * (A[1] + (p.y - y0 - j * h) / metres)) for p in q]; P = [V(p.y, -p.x, z) if turn else V(p.x, p.y, z) for p in q]
                    if down: P, uv = P[::-1], uv[::-1]
                    self.face(P, uv, V(0, 0, -1 if down else 1), self._tint(tint), m)
    def band(self, outline, z0, z1, out=0.2, colour="Light", tint=1.0, bottom=True, top=True):
        """A ledge around the building. top = width of its upper side, when a roof lies on the rest."""
        g = grown(outline, out); h = outline if top is True or not top else grown(outline, out - top); R = self.colour(colour); n = len(g)
        for i in range(n):
            a, b, c, d = g[i], g[(i + 1) % n], outline[(i + 1) % n], outline[i]; up = lambda p, z: V(p.x, p.y, z); self.quad(up(a, z0), up(b, z0), up(b, z1), up(a, z1), R, tint)
            if top: self.quad(up(a, z1), up(b, z1), up(h[(i + 1) % n], z1), up(h[i], z1), R, tint)
            if bottom: self.quad(up(d, z0), up(c, z0), up(b, z0), up(a, z0), R, tint, (0.6,) * 4)
    def parapet(self, outline, z, height=0.9, wide=0.35, roof="RoofGravel", tint=1.0, colour="Light", roof_tint=1.0):
        """Edge of a flat roof, with the roof itself. z = height of the last floor."""
        inner = grown(outline, -wide); n = len(outline); R = self.colour(colour); up = lambda p, q: V(p.x, p.y, q)
        for i in range(n):
            a, b, c, d = outline[i], outline[(i + 1) % n], inner[(i + 1) % n], inner[i]; self.quad(up(a, z), up(b, z), up(b, z + height), up(a, z + height), R, tint); self.quad(up(a, z + height), up(b, z + height), up(c, z + height), up(d, z + height), R, tint); self.quad(up(c, z + 0.05), up(d, z + 0.05), up(d, z + height), up(c, z + height), R, tint, (0.62, 0.62, 0.85, 0.85))
        self.flat(inner, z + 0.05, roof, roof_tint); return z + 0.05
    # ---- boxes and equipment ----
    def box(self, x0, y0, z0, x1, y1, z1, side="Colours", top=None, colour="Grey", tint=1.0, bottom=False, shade=0.8):
        """side = picture on the four sides, or 'Colours' for a plain colour."""
        r = self.colour(colour) if side == "Colours" else side; t = self.colour(colour) if top is None and side == "Colours" else top or side; o = rectangle(x0, y0, x1, y1)
        for i in range(4): a, b = o[i], o[(i + 1) % 4]; self.quad(V(a.x, a.y, z0), V(b.x, b.y, z0), V(b.x, b.y, z1), V(a.x, a.y, z1), r, tint, (shade, shade, 1, 1))
        if t in GROUND if isinstance(t, str) else False: self.flat(o, z1, t, tint)
        else: self.quad(V(x0, y0, z1), V(x1, y0, z1), V(x1, y1, z1), V(x0, y1, z1), t, tint)
        if bottom: self.quad(V(x0, y1, z0), V(x1, y1, z0), V(x1, y0, z0), V(x0, y0, z0), self.colour(colour) if side == "Colours" else r, tint, (0.55,) * 4)
    def pipe(self, x, y, z0, z1, r, colour="Metal", sides=8, tint=1.0, side=None, top=True, r1=None):
        r1 = r if r1 is None else r1; R = side or self.colour(colour); c = [(math.cos(2 * math.pi * k / sides), math.sin(2 * math.pi * k / sides)) for k in range(sides)]
        for k in range(sides):
            a, b = c[k], c[(k + 1) % sides]; self.quad(V(x + a[0] * r, y + a[1] * r, z0), V(x + b[0] * r, y + b[1] * r, z0), V(x + b[0] * r1, y + b[1] * r1, z1), V(x + a[0] * r1, y + a[1] * r1, z1), R, tint, (0.85, 0.85, 1, 1), u=(k / sides, (k + 1) / sides) if side else (0, 1)); f = self.near; q = [V(*a), V(*b), V(*b), V(*a)]; f[3][-4:] = [tuple(v) for v in q]
        if top: t = self.colour(colour); m = ((t[0] + t[2]) / 2, (t[1] + t[3]) / 2); self.face([V(x + a[0] * r1, y + a[1] * r1, z1) for a in c], [m] * sides, V(0, 0, 1), self._tint(tint), WALLS)
    def beam(self, a, b, w, colour="Metal", tint=1.0):
        """Square bar between two points."""
        d = (b - a).normalized(); s = d.cross(V(0, 0, 1) if abs(d.z) < 0.9 else V(1, 0, 0)).normalized() * w / 2; t = s.cross(d).normalized() * w / 2; R = self.colour(colour); c = [s + t, s - t, -s - t, -s + t]
        for k in range(4): p, q = c[k], c[(k + 1) % 4]; self.quad(a + p, a + q, b + q, b + p, R, tint)
    def unit(self, x, y, z, turn=False, scale=1.0):
        """Air conditioning unit on the roof."""
        w, d = (3.0 * scale, 1.5 * scale) if not turn else (1.5 * scale, 3.0 * scale); h = 1.35 * scale; a, b, c, e = x - w / 2, y - d / 2, x + w / 2, y + d / 2; o = rectangle(a, b, c, e)
        for i in range(4): p, q = o[i], o[(i + 1) % 4]; long = (q - p).length > 2.0 * scale; self.quad(V(p.x, p.y, z), V(q.x, q.y, z), V(q.x, q.y, z + h), V(p.x, p.y, z + h), "UnitSide", 1.0, (0.7, 0.7, 1, 1), u=(0, 1) if long else (0.5, 1))
        P = [V(a, b, z + h), V(c, b, z + h), V(c, e, z + h), V(a, e, z + h)]; P = P if not turn else P[1:] + P[:1]; self.quad(*P, "UnitTop")
    def stairs(self, x, y, z, w=4.2, d=3.2, h=2.7, tile="Concrete", tint=1.0): self.blank(centred(w, d, x, y), z, z + h, tile, tint); self.quad(V(x - 1.2, y - d / 2 - 0.02, z), V(x + 1.2, y - d / 2 - 0.02, z), V(x + 1.2, y - d / 2 - 0.02, z + 2.4), V(x - 1.2, y - d / 2 - 0.02, z + 2.4), "RoofDoor", tint); self.flat(centred(w + 0.3, d + 0.3, x, y), z + h, "RoofMembrane"); self.band(centred(w, d, x, y), z + h - 0.18, z + h, 0.15, "Light", top=False)
    def mast(self, x, y, z, h, w=0.22): self.pipe(x, y, z, z + h * 0.55, w, "Light", 6, top=False); self.pipe(x, y, z + h * 0.55, z + h, w * 0.5, "Red", 5, r1=w * 0.15); self.pipe(x, y, z + h * 0.30, z + h * 0.34, w * 2.4, "Light", 8)
    def tank(self, x, y, z, r=1.6, h=2.6):
        for a in range(4): self.pipe(x + math.cos(a * 1.571 + 0.785) * r * 0.8, y + math.sin(a * 1.571 + 0.785) * r * 0.8, z, z + 1.8, 0.09, "Dark", 4, top=False)
        self.pipe(x, y, z + 1.8, z + 1.8 + h, r, "Wood", 12, side="Planks", top=False); self.pipe(x, y, z + 1.8 + h, z + 2.7 + h, r * 1.08, "Dark", 12, r1=0.05, top=False)
    def solar(self, x0, y0, x1, y1, z, tilt=0.45):
        """Rows of solar panels, facing south."""
        y = y0
        while y + 1.4 <= y1:
            x = x0
            while x + 3 <= x1 + 0.01: self.quad(V(x, y, z + 0.25), V(x + 3, y, z + 0.25), V(x + 3, y + 1.35, z + 0.25 + tilt), V(x, y + 1.35, z + 0.25 + tilt), "Solar"); self.quad(V(x + 3, y + 1.35, z), V(x, y + 1.35, z), V(x, y + 1.35, z + 0.25 + tilt), V(x + 3, y + 1.35, z + 0.25 + tilt), self.colour("Grey"), 1, (0.5,) * 4); x += 3.05
            y += 2.3
    def skylight(self, x0, y0, x1, y1, z, h=0.6): self.box(x0, y0, z, x1, y1, z + h * 0.5, colour="Light"); m = (y0 + y1) / 2; n = max(1, round((x1 - x0) / 1.6)); w = (x1 - x0) / n
    def balcony(self, p, q, z, deep=1.5, rail="RailGlass", tint=1.0, slab="Light"):
        """Balcony on the wall from p to q (seen from outside, left to right)."""
        e = (q - p).normalized(); n = V(e.y, -e.x) * deep; a, b, c, d = p, q, q + n, p + n; up = lambda k, h: V(k.x, k.y, z + h); R = self.colour(slab); L = (q - p).length
        self.quad(up(d, 0), up(c, 0), up(b, 0), up(a, 0), R, tint, (0.8, 0.8, 0.6, 0.6)); self.quad(up(a, -0.2), up(b, -0.2), up(c, -0.2), up(d, -0.2), R, tint, (0.5, 0.5, 0.65, 0.65)); self.quad(up(d, -0.2), up(c, -0.2), up(c, 0), up(d, 0), R, tint)
        for s, t, l in ((d, c, L), (c, b, deep), (a, d, deep)): self.quad(up(s, 0), up(t, 0), up(t, 1.05), up(s, 1.05), rail, tint, u=(0, min(1, l / 4.0)))
    def balconies(self, p, q, z0, floors, deep=1.5, rail="RailGlass", tint=1.0, every=1):
        for f in range(0, floors, every): self.balcony(p, q, z0 + f * BAY + 0.05, deep, rail, tint)
    def sign(self, name, x, y, z, w=9.0, h=1.9, turn=0.0):
        """turn = 0 looks to the south (-y)."""
        c, s = math.cos(turn), math.sin(turn); f = lambda u, d, k: V(x + u * c - d * s, y + u * s + d * c, k); a, b = -w / 2, w / 2; self.quad(f(a, 0, z), f(b, 0, z), f(b, 0, z + h), f(a, 0, z + h), name); R = self.colour("Dark"); self.quad(f(b, 0.25, z), f(a, 0.25, z), f(a, 0.25, z + h), f(b, 0.25, z + h), R); self.quad(f(a, 0, z + h), f(b, 0, z + h), f(b, 0.25, z + h), f(a, 0.25, z + h), R); self.quad(f(b, 0, z), f(b, 0.25, z), f(b, 0.25, z + h), f(b, 0, z + h), R); self.quad(f(a, 0.25, z), f(a, 0, z), f(a, 0, z + h), f(a, 0.25, z + h), R)
    # ---- pitched roofs ----
    def sloped(self, points, tile, tint=1.0, metres=12.0, shade=1.0):
        """Flat face in any position. The first edge is the eaves; the picture is repeated every 12 m from there."""
        o = points[0]; U = (points[1] - o).normalized(); N = (points[1] - o).cross(points[-1] - o).normalized(); W = N.cross(U); R = GROUND[tile] if tile in GROUND else WALL[tile]["uv"]; m = SURFACE if tile in GROUND else WALLS; P = [V((p - o).dot(U), (p - o).dot(W)) for p in points]; x0 = min(p.x for p in P)
        for i in range(int(math.ceil((max(p.x for p in P) - x0) / metres - 1e-6))):
            for j in range(int(math.ceil(max(p.y for p in P) / metres - 1e-6))):
                q = P
                for axis, limit, below in ((0, x0 + (i + 1) * metres, True), (0, x0 + i * metres, False), (1, (j + 1) * metres, True), (1, j * metres, False)): q = clipped(q, axis, limit, below) if q else q
                if len(q) > 2: self.face([o + U * p.x + W * p.y for p in q], [(R[0] + (R[2] - R[0]) * ((p.x - x0) / metres - i), R[1] + (R[3] - R[1]) * (p.y / metres - j)) for p in q], N, self._tint(tint, shade), m)
    def far_roof(self, points): self.face(points, [(0, 0)] * len(points), (points[1] - points[0]).cross(points[-1] - points[0]).normalized(), (1, 1, 1, 1), FARROOF, True)
    def gable(self, x0, y0, x1, y1, z, h, tile="RoofTiles", over=0.5, wall="Plaster", tint=1.0, wall_tint=1.0, along_x=True, distant=True):
        """Roof with two sides; the ridge runs along x (or y)."""
        X, Y = (x1 - x0, y1 - y0) if along_x else (y1 - y0, x1 - x0); T = (lambda x, y, k: V(x0 + x, y0 + y, k)) if along_x else (lambda x, y, k: V(x1 - y, y0 + x, k)); m = Y / 2; low = z - over * h / m; top = z + h; a, b = -over, X + over; W = self.colour("White"); e = V(0, 0, 0.22)
        for y, l, r in ((-over, a, b), (Y + over, b, a)):         # both sides, seen from outside
            P = [T(l, y, low), T(r, y, low), T(r, m, top), T(l, m, top)]; self.sloped(P, tile, tint); self.quad(P[0] - e, P[1] - e, P[1], P[0], W); yi = 0 if y < 0 else Y; self.quad(T(l, yi, low - 0.22), T(r, yi, low - 0.22), P[1] - e, P[0] - e, W, 1, (0.5,) * 4); self.quad(P[3] - e, P[0] - e, P[0], P[3], W); self.quad(P[1] - e, P[2] - e, P[2], P[1], W)
            if distant: self.far_roof(P)
        if distant: self.solid(x0, y0, z, x1, y1, z + h * 0.55)
        for P in ([T(0, Y, z), T(0, 0, z), T(0, m, top)], [T(X, 0, z), T(X, Y, z), T(X, m, top)]):
            self.sloped(P, wall, wall_tint, 6.4); f = self.far_uv(wall)
            if distant: self.face(P, [f(0, 0), f(2, 0), f(1, 2)], (P[1] - P[0]).cross(P[2] - P[0]).normalized(), self._tint(wall_tint), FAR, True)
    def hip(self, x0, y0, x1, y1, z, h, tile="RoofTiles", over=0.5, tint=1.0, distant=True, flat_top=0.0):
        """Roof with four sides. flat_top = 0 ends in a ridge or a point; larger values leave a flat top of that part."""
        k = over / (min(x1 - x0, y1 - y0) / 2); low = z - h * k; o = rectangle(x0 - over, y0 - over, x1 + over, y1 + over); d = (min(x1 - x0, y1 - y0) / 2 + over) * (1 - flat_top); hh = low + (z + h - low) * (1 - flat_top) if flat_top else z + h; i = [V(p.x + (d if p.x < (x0 + x1) / 2 else -d), p.y + (d if p.y < (y0 + y1) / 2 else -d)) for p in o]; W = self.colour("White"); e = V(0, 0, 0.22)
        for s in range(4):
            a, b, c, g = o[s], o[(s + 1) % 4], i[(s + 1) % 4], i[s]; P = [V(a.x, a.y, low), V(b.x, b.y, low), V(c.x, c.y, hh), V(g.x, g.y, hh)]
            if (P[2] - P[3]).length < 0.02: P = P[:3]
            self.sloped(P, tile, tint); self.quad(P[0] - e, P[1] - e, P[1], P[0], W); q0, q1 = grown(o, -over)[s], grown(o, -over)[(s + 1) % 4]; self.quad(V(q0.x, q0.y, low - 0.22), V(q1.x, q1.y, low - 0.22), P[1] - e, P[0] - e, W, 1, (0.5,) * 4)
            if distant: self.far_roof(P)
        if flat_top: self.flat(i, hh, "RoofMembrane"); distant and self.far_roof([V(p.x, p.y, hh) for p in i])
        return hh
    def chimney(self, x, y, z, h=1.6, w=0.7): self.blank(centred(w, w, x, y), z, z + h, "BrickWall"); self.box(x - w / 2 - 0.08, y - w / 2 - 0.08, z + h, x + w / 2 + 0.08, y + w / 2 + 0.08, z + h + 0.12, colour="Grey")
    def dormer(self, x, y, z, w=1.8, d=2.2, h=1.7, tile="RoofMetal", front=-1):
        """Small roof window; front = -1 looks to -y."""
        y0, y1 = (y, y + d) if front < 0 else (y - d, y); self.blank(rectangle(x - w / 2, y0, x + w / 2, y1), z, z + h, "Plaster"); q = [V(x - w / 2 + 0.2, y0 - 0.03, z + 0.35), V(x + w / 2 - 0.2, y0 - 0.03, z + 0.35), V(x + w / 2 - 0.2, y0 - 0.03, z + h - 0.25), V(x - w / 2 + 0.2, y0 - 0.03, z + h - 0.25)] if front < 0 else [V(x + w / 2 - 0.2, y1 + 0.03, z + 0.35), V(x - w / 2 + 0.2, y1 + 0.03, z + 0.35), V(x - w / 2 + 0.2, y1 + 0.03, z + h - 0.25), V(x + w / 2 - 0.2, y1 + 0.03, z + h - 0.25)]; self.quad(*q, "Skylight"); self.box(x - w / 2 - 0.15, y0 - 0.15, z + h, x + w / 2 + 0.15, y1, z + h + 0.12, colour="Dark")
    def solid(self, x0, y0, z0, x1, y1, z1):
        """Box that the aircraft can hit."""
        self.boxes.append([round(v, 2) for v in (x0, y0, z0, x1, y1, z1)])
    # ---- simple version for far away ----
    def far_uv(self, tile): i = WALL[tile]["far"]; return lambda bays, floors: ((i * 128 + 0.5 + 127 * bays / 8) / 2048, (0.5 + 511 * floors / 32) / 2048)
    def far(self, outline, z0, z1, tile, tint=1.0, roof=True, start=0):
        f = self.far_uv(tile); n = len(outline); H = (z1 - z0) / BAY; self.solid(min(p.x for p in outline), min(p.y for p in outline), z0, max(p.x for p in outline), max(p.y for p in outline), z1)
        for i in range(n):
            p, q = outline[i], outline[(i + 1) % n]; L = (q - p).length; bays = max(1, round(L / BAY)); d = (q - p).normalized(); s = (start + 2 * i) % 8; at = 0
            while at < bays - 1e-3:
                k = min(8 - s, bays - at); a, b = p.lerp(q, at / bays), p.lerp(q, (at + k) / bays); h = 0
                while h < H - 1e-3:
                    g = min(32, H - h); zz0, zz1 = z0 + h * BAY, z0 + (h + g) * BAY; self.face((V(a.x, a.y, zz0), V(b.x, b.y, zz0), V(b.x, b.y, zz1), V(a.x, a.y, zz1)), (f(s, 0), f(s + k, 0), f(s + k, g), f(s, g)), V(d.y, -d.x), [self._tint(tint, 0.72 if zz0 < 1 else 1)] * 2 + [self._tint(tint)] * 2, FAR, True); h += g
                at += k; s = 0
        if roof: self.face([V(p.x, p.y, z1) for p in outline] if len(triangles(outline)) == 1 else [], [(0, 0)] * len(outline), V(0, 0, 1), (1, 1, 1, 1), FARROOF, True) if len(triangles(outline)) == 1 else [self.face([V(p.x, p.y, z1) for p in t], [(0, 0)] * len(t), V(0, 0, 1), (1, 1, 1, 1), FARROOF, True) for t in triangles(outline)]
    # ---- result ----
    def build(self, materials, far_materials):
        out = []
        for data, suffix, mats in ((self.near, "", materials), (self.distant, "_far", far_materials)):
            v, f, uv, n, c, m = data
            if not f: continue
            me = bpy.data.meshes.new(self.name + suffix); me.from_pydata(v, [], f)
            for x in mats: me.materials.append(x)
            me.uv_layers.new(name="UVMap").data.foreach_set("uv", np.array(uv, np.float32).ravel()); a = me.color_attributes.new("Tint", "FLOAT_COLOR", "CORNER"); a.data.foreach_set("color", np.array(c, np.float32).ravel()); me.polygons.foreach_set("material_index", m); me.update(); me.normals_split_custom_set(n)
            o = bpy.data.objects.new(self.name + suffix, me); bpy.context.collection.objects.link(o); out.append(o)
        return out
