# Cars, street lamps and other small things. Cars look to the south (-y) and are white, so every car can get its own colour.
from Shapes import *
SEDAN = [(0.04, 0.34), (0.40, 0.0), (4.05, 0.0), (4.42, 0.30), (4.46, 0.62), (4.15, 0.84), (3.20, 1.00), (2.45, 1.43), (1.20, 1.40), (0.50, 0.98), (0.05, 0.92), (0.0, 0.62)]
HATCH = [(0.05, 0.36), (0.38, 0.0), (3.85, 0.0), (4.15, 0.32), (4.18, 0.72), (3.92, 0.98), (3.10, 1.14), (2.45, 1.62), (0.55, 1.58), (0.08, 1.06), (0.0, 0.70)]
VAN = [(0.02, 0.42), (0.45, 0.0), (5.05, 0.0), (5.46, 0.36), (5.50, 0.80), (5.42, 1.20), (4.80, 1.42), (4.00, 2.28), (0.40, 2.28), (0.08, 2.18), (0.0, 1.10)]
def _car(m, outline, length, height, width, belt, name, lean=0.36):
    half = lambda z: width / 2 - max(0, z - belt) * lean; at = lambda u, s, z: V(s * half(z), length / 2 - u, z)
    for side in (-1, 1):                                          # -1 = right side of the car
        for low in (True, False):
            poly = clipped([V(u, z) for u, z in outline], 1, belt, low)
            for t in triangles(poly):
                R = WALL[name + "Side"]["uv"]; P = [at(p.x, side, p.y) for p in t]; uv = [(R[0] + (R[2] - R[0]) * min(1, max(0, p.x / length)), R[1] + (R[3] - R[1]) * min(1, max(0, p.y / height))) for p in t]
                if side == 1: P, uv = P[::-1], uv[::-1]
                m.face(P, uv, V(side, 0, 0.0 if low else 0.35).normalized(), [m._tint(1, 0.55 + 0.45 * min(1, p.z / 0.5)) for p in P], WALLS)
    top = outline[3:] + outline[:1]
    for (u0, z0), (u1, z1) in zip(top, top[1:]):                  # from the front over the roof to the back
        P = [at(u0, -1, z0), at(u0, 1, z0), at(u1, 1, z1), at(u1, -1, z1)]; n = (P[1] - P[0]).cross(P[3] - P[0]).normalized()
        if abs(z1 - z0) > abs(u1 - u0) * 1.6: front = u0 > length / 2; R = WALL[name + ("Front" if front else "Rear")]["uv"]; f = lambda p: (R[0] + (R[2] - R[0]) * (0.5 + p.x / width * (1 if front else -1)), R[1] + (R[3] - R[1]) * min(1, p.z / height))
        else: R = WALL[name + "Top"]["uv"]; f = lambda p: (R[0] + (R[2] - R[0]) * (length / 2 - p.y) / length, R[1] + (R[3] - R[1]) * (0.5 + p.x / width))
        m.face(P, [f(p) for p in P], n, m._tint(1), WALLS)
    m.solid(-width / 2, -length / 2, 0, width / 2, length / 2, height)
def Sedan(m): _car(m, SEDAN, 4.46, 1.45, 1.80, 0.95, "Sedan")
def Hatch(m): _car(m, HATCH, 4.18, 1.64, 1.84, 1.10, "Hatch", 0.30)
def Van(m): _car(m, VAN, 5.50, 2.30, 2.04, 1.25, "Van", 0.12)
def Bus(m):
    x, y, z = 1.25, 5.5, 3.0; m.quad(V(-x, y, 0.0), V(-x, -y, 0.0), V(-x, -y, z), V(-x, y, z), "BusSide"); m.quad(V(x, -y, 0), V(x, y, 0), V(x, y, z), V(x, -y, z), "BusSide", u=(1, 0)); m.quad(V(-x, -y, 0.0), V(x, -y, 0.0), V(x, -y, z), V(-x, -y, z), "VanFront"); m.quad(V(x, y, 0.0), V(-x, y, 0.0), V(-x, y, z), V(x, y, z), "VanRear"); m.quad(V(-x, -y, z), V(x, -y, z), V(x, y, z), V(-x, y, z), m.colour("Light")); m.box(-0.9, 0.5, z, 0.9, 3.2, z + 0.3, colour="White"); m.solid(-x, -y, 0, x, y, z)
def Truck(m):
    m.quad(V(-1.2, -6.2, 0), V(1.2, -6.2, 0), V(1.2, -6.2, 3.0), V(-1.2, -6.2, 3.0), "VanFront"); m.box(-1.2, -6.18, 0.9, 1.2, -4.2, 3.0, colour="White"); [m.quad(*p, m.colour("Glass")) for p in ([V(-1.21, -4.7, 1.8), V(-1.21, -5.9, 1.8), V(-1.21, -5.7, 2.7), V(-1.21, -4.7, 2.7)], [V(1.21, -5.9, 1.8), V(1.21, -4.7, 1.8), V(1.21, -4.7, 2.7), V(1.21, -5.7, 2.7)])]; m.box(-1.0, -5.9, 0.35, 1.0, 5.8, 1.0, colour="Black")
    [m.pipe_x(-1.18 if s < 0 else 0.86, y, 0.5, 0.32, 0.5, 8) for y in (-5.2, 2.6, 3.8, 5.0) for s in (-1, 1)]; o = rectangle(-1.25, -3.9, 1.25, 6.2)
    for i in range(4): a, b = o[i], o[(i + 1) % 4]; long = (b - a).length > 5; n = 2 if long else 1; [m.quad(V(*a.lerp(b, k / n).xy, 1.0), V(*a.lerp(b, (k + 1) / n).xy, 1.0), V(*a.lerp(b, (k + 1) / n).xy, 3.6), V(*a.lerp(b, k / n).xy, 3.6), "Container", u=(0, 1 if long else 0.42)) for k in range(n)]
    m.quad(V(-1.25, -3.9, 3.6), V(1.25, -3.9, 3.6), V(1.25, 6.2, 3.6), V(-1.25, 6.2, 3.6), m.colour("Light")); m.solid(-1.25, -6.2, 0, 1.25, 6.2, 3.6)
def Box(m):
    """Shipping container, 6 m long."""
    o = rectangle(-1.22, -3, 1.22, 3)
    for i in range(4): a, b = o[i], o[(i + 1) % 4]; m.quad(V(a.x, a.y, 0), V(b.x, b.y, 0), V(b.x, b.y, 2.5), V(a.x, a.y, 2.5), "Container", 1, (0.75, 0.75, 1, 1), u=(0, 1 if i % 2 else 0.42))
    m.quad(V(-1.22, -3, 2.5), V(1.22, -3, 2.5), V(1.22, 3, 2.5), V(-1.22, 3, 2.5), "Container", 0.95, u=(0, 0.42)); m.solid(-1.22, -3, 0, 1.22, 3, 2.5)
def Lamp(m):
    """Street lamp; the arm reaches to the south."""
    m.pipe(0, 0, 0, 7.6, 0.10, "Grey", 6, r1=0.06, top=False); m.beam(V(0, 0, 7.5), V(0, -1.9, 7.9), 0.09, "Grey"); m.box(-0.16, -2.6, 7.84, 0.16, -1.7, 7.96, colour="Dark"); m.quad(V(-0.13, -1.75, 7.83), V(0.13, -1.75, 7.83), V(0.13, -2.55, 7.83), V(-0.13, -2.55, 7.83), m.colour("Lamp")); m.solid(-0.12, -0.12, 0, 0.12, 0.12, 7.6)
def ParkLamp(m): m.pipe(0, 0, 0, 3.6, 0.06, "Dark", 6, top=False); m.pipe(0, 0, 3.6, 4.0, 0.20, "Lamp", 8, r1=0.24, top=False); m.pipe(0, 0, 4.0, 4.12, 0.30, "Dark", 8, r1=0.1)
def Signal(m):
    """Traffic light with an arm over the road (to the south)."""
    m.pipe(0, 0, 0, 5.6, 0.10, "Dark", 6, top=False); m.beam(V(0, 0, 5.5), V(0, -4.6, 5.8), 0.11, "Dark")
    for x, y, z in ((0.0, -4.4, 4.75), (0.0, -0.2, 2.5)):
        m.box(x - 0.18, y - 0.16, z, x + 0.18, y + 0.16, z + 1.05, colour="Black"); [m.quad(V(x + 0.19, y - 0.11, z + 0.08 + k * 0.32), V(x + 0.19, y + 0.11, z + 0.08 + k * 0.32), V(x + 0.19, y + 0.11, z + 0.30 + k * 0.32), V(x + 0.19, y - 0.11, z + 0.30 + k * 0.32), m.colour(c), t) for k, (c, t) in enumerate((("Green", 0.5), ("Yellow", 0.4), ("Red", 1.3)))]
def Bench(m): m.box(-0.9, -0.25, 0.40, 0.9, 0.25, 0.47, "Planks", bottom=True); m.box(-0.9, 0.24, 0.55, 0.9, 0.30, 0.90, "Planks"); [m.box(x - 0.04, -0.2, 0, x + 0.04, 0.28, 0.42, colour="Dark") for x in (-0.7, 0.7)]
def BusStop(m):
    m.quad(V(2.2, 0.75, 0.2), V(-2.2, 0.75, 0.2), V(-2.2, 0.75, 2.3), V(2.2, 0.75, 2.3), "RailGlass"); m.quad(V(-2.2, 0.74, 0.2), V(2.2, 0.74, 0.2), V(2.2, 0.74, 2.3), V(-2.2, 0.74, 2.3), "RailGlass"); m.box(-2.4, -0.8, 2.35, 2.4, 0.9, 2.5, colour="Dark", bottom=True); [m.pipe(x, y, 0, 2.35, 0.05, "Dark", 5, top=False) for x in (-2.2, 2.2) for y in (-0.6, 0.75)]; m.box(-1.2, 0.2, 0.42, 1.2, 0.6, 0.48, "Planks", bottom=True)
    m.quad(V(2.32, -0.55, 0.3), V(2.32, 0.65, 0.3), V(2.32, 0.65, 2.1), V(2.32, -0.55, 2.1), "Poster"); m.quad(V(2.26, 0.65, 0.3), V(2.26, -0.55, 0.3), V(2.26, -0.55, 2.1), V(2.26, 0.65, 2.1), "Poster"); m.solid(-2.4, -0.8, 0, 2.4, 0.9, 2.5)
def Billboard(m):
    [m.pipe(x, 0.2, 0, 5.2, 0.16, "Grey", 6, top=False) for x in (-2.6, 2.6)]; m.box(-4.6, 0, 4.6, 4.6, 0.35, 7.8, colour="Dark", bottom=True); [m.quad(V(x, -0.03, 4.75), V(x + 2.9, -0.03, 4.75), V(x + 2.9, -0.03, 7.65), V(x, -0.03, 7.65), "Poster", u=(0, 1), v=(0.2, 0.85)) for x in (-4.4, -1.45, 1.5)]; m.solid(-4.6, 0, 4.6, 4.6, 0.35, 7.8)
def Fence(m): [(m.quad(V(x, -0.02, 0.1), V(x + 4, -0.02, 0.1), V(x + 4, -0.02, 1.8), V(x, -0.02, 1.8), "RailBars", 1.3), m.quad(V(x + 4, 0.02, 0.1), V(x, 0.02, 0.1), V(x, 0.02, 1.8), V(x + 4, 0.02, 1.8), "RailBars", 1.3), m.box(x - 0.05, -0.05, 0, x + 0.05, 0.05, 1.95, colour="Grey")) for x in (-4, 0)]
def Skip(m): m.box(-1.0, -0.6, 0.12, 1.0, 0.6, 1.2, colour="Green", tint=0.8); m.box(-1.05, -0.65, 1.2, 1.05, 0.65, 1.3, colour="Dark")
def Table(m): m.pipe(0, 0, 0, 0.72, 0.05, "Dark", 5, top=False); m.pipe(0, 0, 0.72, 0.76, 0.5, "White", 8); m.pipe(0, 0, 0.76, 2.3, 0.03, "Light", 4, top=False); m.pipe(0, 0, 2.05, 2.6, 1.5, "White", 8, r1=0.05, top=False); [m.box(x - 0.2, y - 0.2, 0.4, x + 0.2, y + 0.2, 0.46, colour="Wood") for x, y in ((-0.85, 0), (0.85, 0), (0, 0.85), (0, -0.85))]
def Kiosk(m): o = centred(3.2, 2.6); m.grid(o, 0, 2.7, "Planks", (1.6, 1.6), (0.7, 0.75, 0.8), whole=False); m.quad(V(-1.2, -1.33, 1.0), V(1.2, -1.33, 1.0), V(1.2, -1.33, 2.2), V(-1.2, -1.33, 2.2), "Skylight", 1.1); m.box(-1.9, -2.0, 2.7, 1.9, 1.6, 2.9, colour="Red", bottom=True); m.solid(-1.6, -1.3, 0, 1.6, 1.3, 2.9)
def Fountain(m): m.pipe(0, 0, 0, 0.55, 4.6, "Light", 20, r1=4.5, top=False); [m.quad(V(4.5 * math.cos(a), 4.5 * math.sin(a), 0.55), V(4.5 * math.cos(b), 4.5 * math.sin(b), 0.55), V(4.0 * math.cos(b), 4.0 * math.sin(b), 0.55), V(4.0 * math.cos(a), 4.0 * math.sin(a), 0.55), m.colour("Light")) for a, b in ((k * math.pi / 10, (k + 1) * math.pi / 10) for k in range(20))]; m.face([V(4.05 * math.cos(k * math.pi / 10), 4.05 * math.sin(k * math.pi / 10), 0.42) for k in range(20)], [(0, 0)] * 20, V(0, 0, 1), (1, 1, 1, 1), 2); m.pipe(0, 0, 0.4, 1.5, 0.35, "Light", 10); m.pipe(0, 0, 1.5, 1.8, 0.5, "Light", 12, r1=1.3)
def Playground(m):
    for x, y in ((0, 0), (2.2, 0), (0, 2.2), (2.2, 2.2)): m.beam(V(x, y, 0), V(x, y, 2.8), 0.12, "Blue")
    m.box(-0.1, -0.1, 1.25, 2.3, 2.3, 1.35, "Planks", bottom=True); m.hip(-0.1, -0.1, 2.3, 2.3, 2.8, 1.1, "RoofTiles", 0.2, distant=False); m.quad(V(0.7, -3.0, 0.3), V(1.5, -3.0, 0.3), V(1.5, 0, 1.35), V(0.7, 0, 1.35), m.colour("Yellow")); m.quad(V(0.7, 0, 1.34), V(1.5, 0, 1.34), V(1.5, -3.0, 0.29), V(0.7, -3.0, 0.29), m.colour("Yellow")); [m.beam(V(x, 6, 0), V(x + 0.5, 6, 2.5), 0.1, "Red") for x in (-2.0, 3.0)]; [m.beam(V(x, 6, 0), V(x - 0.5, 6, 2.5), 0.1, "Red") for x in (-1.0, 4.0)]; m.beam(V(-1.5, 6, 2.5), V(3.5, 6, 2.5), 0.1, "Red"); [(m.beam(V(x - 0.25, 6, 2.5), V(x - 0.25, 6, 0.6), 0.03, "Dark"), m.beam(V(x + 0.25, 6, 2.5), V(x + 0.25, 6, 0.6), 0.03, "Dark"), m.box(x - 0.3, 5.85, 0.55, x + 0.3, 6.15, 0.6, colour="Dark")) for x in (0, 2)]
def Goal(m):
    """Football goal, open to the south."""
    [m.beam(V(x, 0, 0), V(x, 0, 2.44), 0.12, "White") for x in (-3.66, 3.66)]; m.beam(V(-3.66, 0, 2.44), V(3.66, 0, 2.44), 0.12, "White"); [m.beam(V(x, 0, 2.44), V(x, 1.8, 0), 0.05, "Light") for x in (-3.66, 3.66)]; m.beam(V(-3.66, 1.8, 0.05), V(3.66, 1.8, 0.05), 0.05, "Light")
def Pylon(m):
    """Power line tower, 34 m."""
    c = "Metal"; levels = ((0, 3.2), (9, 2.1), (18, 1.2), (26, 0.8), (34, 0.25))
    for (z0, w0), (z1, w1) in zip(levels, levels[1:]):
        P, Q = [V(a * w0, b * w0, z0) for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))], [V(a * w1, b * w1, z1) for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
        for i in range(4): m.beam(P[i], Q[i], 0.16, c); m.beam(P[i], Q[(i + 1) % 4], 0.08, c); m.beam(P[(i + 1) % 4], Q[i], 0.08, c)
    for z, w in ((20, 6.4), (25, 5.0), (30, 3.8)): m.beam(V(-w, 0, z), V(w, 0, z), 0.2, c); m.beam(V(-w, 0, z), V(0, 0, z + 1.9), 0.1, c); m.beam(V(w, 0, z), V(0, 0, z + 1.9), 0.1, c); [m.pipe(x, 0, z - 1.5, z, 0.09, "Brick", 5, top=False) for x in (-w, w)]
    m.solid(-1.6, -1.6, 0, 1.6, 1.6, 34); m.solid(-6.4, -0.3, 18.5, 6.4, 0.3, 21)
def Turbine(m): m.pipe(0, 0, 0, 62, 2.1, "White", 14, r1=1.15, top=False); m.box(-1.5, -2.6, 61.4, 1.5, 5.4, 64.6, colour="White", bottom=True); m.solid(-2, -2, 0, 2, 2, 62)
def Rotor(m):
    """Wheel of the wind turbine; it turns around the y axis."""
    m.pipe_y(0, 0, 0, 1.3, 1.6)
    for k in range(3):
        a = k * 2 * math.pi / 3; d, s = V(math.sin(a), 0, math.cos(a)), V(math.cos(a), 0, -math.sin(a)); R = m.colour("White"); cuts = ((1.0, 0.8, 0.8), (6, 1.9, 0.6), (18, 1.4, 0.35), (31, 0.35, 0.1))
        for (r0, w0, t0), (r1, w1, t1) in zip(cuts, cuts[1:]):
            for q in (-1, 1): f = lambda r, w, t, e: d * r + s * (e * w - w * 0.35) + V(0, q * t * 0.5, 0); P = [f(r0, w0, t0, 0), f(r0, w0, t0, 1), f(r1, w1, t1, 1), f(r1, w1, t1, 0)]; m.quad(*(P if q < 0 else P[::-1]), R, normal=V(0, q, 0))
def Sock(m): m.pipe(0, 0, 0, 6.2, 0.09, "White", 8, top=False); [m.pipe(0, 0, z, z + 0.7, 0.095, "Red", 8, top=False) for z in (0.7, 2.1, 3.5, 4.9)]; m.pipe(0, 0, 6.2, 6.35, 0.06, "Dark", 6)
def Pier(m): m.box(-6.5, -1.0, -8.0, 6.5, 1.0, -0.9, "Concrete"); m.box(-6.8, -1.2, -1.3, 6.8, 1.2, -0.7, "Concrete")
def pipe_x(self, x, y, z, w, r, sides=12):
    """Wheel: short cylinder along x."""
    c = [(math.cos(2 * math.pi * k / sides) * r, math.sin(2 * math.pi * k / sides) * r) for k in range(sides)]; R = self.colour("Black"); t = self.colour("Metal"); mid = lambda q: ((q[0] + q[2]) / 2, (q[1] + q[3]) / 2)
    for k in range(sides): a, b = c[k], c[(k + 1) % sides]; self.quad(V(x, y + a[0], z + a[1]), V(x, y + b[0], z + b[1]), V(x + w, y + b[0], z + b[1]), V(x + w, y + a[0], z + a[1]), R)
    for s, X in ((-1, x), (1, x + w)): P = [V(X, y + a[0], z + a[1]) for a in c]; self.face(P if s > 0 else P[::-1], [mid(R)] * sides, V(s, 0, 0), (1, 1, 1, 1), WALLS); P = [V(X + s * 0.01, y + a[0] * 0.5, z + a[1] * 0.5) for a in c]; self.face(P if s > 0 else P[::-1], [mid(t)] * sides, V(s, 0, 0), (1, 1, 1, 1), WALLS)
def pipe_y(self, x, y, z, r, w, sides=10):
    c = [(math.cos(2 * math.pi * k / sides) * r, math.sin(2 * math.pi * k / sides) * r) for k in range(sides)]; R = self.colour("White")
    for k in range(sides): a, b = c[k], c[(k + 1) % sides]; self.quad(V(x + b[0], y - w, z + b[1]), V(x + a[0], y - w, z + a[1]), V(x + a[0], y + w, z + a[1]), V(x + b[0], y + w, z + b[1]), R); self.face([V(x + a[0], y - w, z + a[1]), V(x + b[0], y - w, z + b[1]), V(x, y - w - r * 0.8, z)], [(R[0], R[1])] * 3, V((a[0] + b[0]) / 2 / r, -0.8, (a[1] + b[1]) / 2 / r).normalized(), (1, 1, 1, 1), WALLS)
Model.pipe_x, Model.pipe_y = pipe_x, pipe_y
NAMES = "Sedan Hatch Van Bus Truck Box Lamp ParkLamp Signal Bench BusStop Billboard Fence Skip Table Kiosk Fountain Playground Goal Pylon Turbine Rotor Sock Pier".split()
def LightPlane(m):
    """Parked light aircraft, nose to the south."""
    cuts = [(-3.6, 0.10, 0.10, 1.15), (-3.2, 0.42, 0.42, 1.15), (-2.0, 0.52, 0.55, 1.20), (-1.3, 0.56, 0.80, 1.40), (0.4, 0.56, 0.80, 1.42), (1.6, 0.42, 0.55, 1.35), (4.3, 0.10, 0.14, 1.45)]; W, B2 = m.colour("White"), m.colour("Glass")
    for (y0, w0, h0, z0), (y1, w1, h1, z1) in zip(cuts, cuts[1:]):
        P = lambda y, w, h, z: [V(-w, y, z - h * 0.7), V(w, y, z - h * 0.7), V(w, y, z), V(w * 0.7, y, z + h), V(-w * 0.7, y, z + h), V(-w, y, z)]; a, b = P(y0, w0, h0, z0), P(y1, w1, h1, z1)
        for k in range(6): q = (k + 1) % 6; glass = k in (2, 4) and -2.0 <= y0 < 0.4 or k == 3 and y0 == -2.0; m.quad(b[k], b[q], a[q], a[k], B2 if glass else W, 1.0, (0.7,) * 4 if k == 0 else (1,) * 4)
    m.box(-5.4, -1.3, 2.18, 5.4, 0.2, 2.30, colour="White", bottom=True); m.box(-1.7, 3.6, 1.45, 1.7, 4.4, 1.52, colour="White", bottom=True); m.box(-0.05, 3.3, 1.5, 0.05, 4.5, 2.9, colour="Red"); [m.beam(V(x, -0.6, 1.1), V(x * 5.0, -0.6, 2.2), 0.07, "White") for x in (-0.55, 0.55)]; [m.pipe_x(x - 0.08, y, 0.22, 0.16, 0.22, 8) for x, y in ((-1.1, 0.2), (1.1, 0.2), (0, -2.8))]; [m.beam(V(0, 0.1, 0.8), V(x, 0.2, 0.25), 0.07, "Metal") for x in (-1.05, 1.05)]; m.beam(V(0, -2.8, 0.8), V(0, -2.8, 0.25), 0.07, "Metal"); m.box(-0.95, -3.72, 1.10, 0.95, -3.66, 1.22, colour="Dark"); m.solid(-5.4, -3.6, 0, 5.4, 4.5, 2.4)
def Papi(m): [m.box(k * 1.6 - 0.45, -0.3, 0.1, k * 1.6 + 0.45, 0.3, 0.45, colour="Orange") for k in range(4)]; [m.quad(V(k * 1.6 - 0.35, -0.31, 0.18), V(k * 1.6 + 0.35, -0.31, 0.18), V(k * 1.6 + 0.35, -0.31, 0.38), V(k * 1.6 - 0.35, -0.31, 0.38), m.colour("Lamp" if k < 2 else "Red")) for k in range(4)]
def EdgeLight(m): m.pipe(0, 0, 0, 0.18, 0.05, "Dark", 5, top=False); m.pipe(0, 0, 0.18, 0.34, 0.09, "Lamp", 6, r1=0.05)
NAMES += ["LightPlane", "Papi", "EdgeLight"]
