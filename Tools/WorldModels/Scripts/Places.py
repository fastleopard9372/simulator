# The two flying places and the edge of the city. The aircraft starts at (0, 0) and looks to the north.
from Blocks import *
import Shapes
AIR = json.load(open(os.path.join(Shapes.HERE, "atlas", "airfield.json"))); AIRFIELD = 3
def tile(b, name, x, y, wide, long, z=0.05, turn=0):
    """One picture of the airfield sheet; (x, y) = middle, long side along y when turn is 0."""
    R = AIR[name]; T = lambda u, v: V(x + turned(u, v, turn)[0], y + turned(u, v, turn)[1], z); a, c = wide / 2, long / 2; b.ground.face([T(-a, -c), T(a, -c), T(a, c), T(-a, c)], [(R[0], R[1]), (R[2], R[1]), (R[2], R[3]), (R[0], R[3])], V(0, 0, 1), (1, 1, 1, 1), AIRFIELD)
def pad(b, x, y):
    """Launch pad with eight lamps around it."""
    tile(b, "Pad", x, y, 14, 14, 0.07); [b.put("EdgeLight", x + p * 7.4, y + q * 7.4, 0, z=0) for p in (-1, 0, 1) for q in (-1, 0, 1) if p or q]
def DronePort(b):
    """240 x 240 m; from (-120, -40) to (120, 200)."""
    tile(b, "StripEnd36", 0, -8, 14, 16); tile(b, "StripArrow", 0, 6, 14, 12); [tile(b, "StripMid", 0, 19 + 14 * k, 14, 14) for k in range(10)]; tile(b, "StripArrow", 0, 158, 14, 12, turn=180); tile(b, "StripEnd18", 0, 172, 14, 16, turn=180)
    for y in (2, 24, 46): pad(b, -24, y)
    b.lot(12, -16, 46, 46, "Yard", 0.95); b.lot(7, 4, 12, 16, "Yard", 0.95); b.lot(46, -30, 104, 20, "Yard", 0.92); b.lot(-34, -16, -31, 60, "Paths", 1, (0, 0, 0.5, 1)); b.lot(-34, -19, 12, -16, "Paths", 1, (0, 0, 0.5, 1), True); b.lot(-31, 11.5, -7, 14.5, "Paths", 1, (0, 0, 0.5, 1), True); b.parking(72, -29, 13); b.parking(72, -8, 13); b.lay(0.05)
    b.put("PilotHouse", 56, 28, 270, z=0.05); b.put("Hangar", 58, 66, 270, None, (0.62, 0.62, 0.62), z=0.05); b.lot(30, 50, 50, 82, "Yard", 0.95); b.lay(0.05); b.put("Shelter", 38, 8, 90, z=0.05); b.put("Shelter", -44, 24, 90, None, (0.8, 0.8, 0.8), z=0); b.put("Pavilion", 60, 6, 270, z=0.05); b.put("Van", 34, 32, 200, CARS[0], z=0.05); b.put("Van", 50, 46, 95, (0.9, 0.62, 0.2), z=0.05); b.put("LightPlane", 27, 38, 250, None, (0.42, 0.42, 0.42), z=0.05)
    for k in range(8): [b.put("EdgeLight", x, -14 + 28 * k, 0, z=0) for x in (-7.8, 7.8)]
    [b.put("Table", x, y, z=0.05) for x, y in ((46, 14), (46, 18.5))]; [b.put("Bench", -37, y, 90, z=0) for y in (2, 24, 46)]; [b.put("Lamp", x, y, t, z=0) for x, y, t in ((47, -3, 90), (47, 46, 90), (90, -11, 180), (-46, 60, 270))]
    for q in ((-112, -30, -112, 190), (-112, 190, 112, 190), (112, 190, 112, 24), (-112, -30, 66, -30)): b.fence(*q)
    b.grove(-108, -26, -58, 186, 40, 7.0); b.grove(74, 30, 108, 186, 22, 7.0); b.bushes(-60, -20, -48, 180, 14); b.trees([(52, 96), (56, 112), (50, 130), (60, 150), (54, 172)]); b.hedge(66, 23, 104, 23)
def Airport(b):
    """440 x 1040 m; from (-120, -120) to (320, 920). The runway is 900 m long."""
    names = ["RunwayEnd36", "RunwayMid", "RunwayAim"] + ["RunwayMid"] * 9 + ["RunwayAim", "RunwayMid", "RunwayEnd18"]
    for k, n in enumerate(names): tile(b, n, 0, -30 + 60 * k, 30, 60, turn=180 if k > 7 else 0)
    n = 29; w = 885 / n; [tile(b, "Taxi", 75, -52.5 + w * (k + 0.5), 15, w) for k in range(n)]
    for y in (-45, 390, 825): tile(b, "Hold", 24 + 7.5, y, 15, 15, turn=90); tile(b, "Taxi", 53.25, y, 15, 28.5, turn=90); tile(b, "Taxi", 19.5, y, 15, 9, turn=90)
    b.lot(82.5, 240, 200, 560, "Yard", 1.0); b.lot(200, 240, 300, 560, "Yard", 0.9); b.lot(262, 330, 300, 440, "Lawn"); b.lay(0.05); [b.parking(236, y, 24) for y in (300, 316)]; [b.parking(236, y, 24) for y in (448, 464)]; b.lay(0.09); [tile(b, "Taxi", 130, 255 + 30 * k, 15, 30, 0.09) for k in range(10)]; tile(b, "Taxi", 102.5, 390, 15, 40, 0.09, 90)
    b.put("Terminal", 214, 385, 270, z=0.05); b.put("ControlTower", 212, 325, 270, z=0.05); [b.put("Hangar", 186, y, 270, z=0.05) for y in (470, 508, 546)]; b.put("Hangar", 186, 262, 270, z=0.05)
    for k, (x, y, t) in enumerate(((160, 330, 270), (160, 346, 270), (160, 362, 262), (160, 420, 270), (160, 436, 275), (108, 500, 180), (108, 520, 184))): b.put("LightPlane", x, y, t, ((1, 1, 1), (0.95, 0.88, 0.75), (0.85, 0.92, 1.0))[k % 3], z=0.05)
    b.put("Truck", 176, 300, 0, (0.92, 0.80, 0.25), z=0.05); b.put("Van", 170, 375, 10, (0.95, 0.65, 0.2), z=0.05); b.put("Van", 150, 455, 90, CARS[0], z=0.05); b.put("Bus", 236, 372, 0, (0.8, 0.85, 0.95), z=0.05); [b.put("Lamp", x, y, 90, z=0.05) for x in (200,) for y in (345, 425)]; [b.put("Lamp", 262, y, 90, z=0) for y in (330, 440)]
    for y in (0, 22): pad(b, -40, y)
    b.lot(-50, -12, -47, 34, "Paths", 1, (0, 0, 0.5, 1)); b.lay(0.05); b.put("Shelter", -58, 12, 90, None, (0.8, 0.8, 0.8), z=0)
    for k in range(16): [b.put("EdgeLight", x, -60 + 60 * k, 0, None, 1.4, z=0) for x in (-16, 16)]
    [b.put("Papi", -30, y, t, z=0) for y, t in ((180, 0), (600, 180))]; [b.put("EdgeLight", x, y, 0, None, 1.8, z=0) for y in (-75, -90, -105) for x in (-6, -3, 0, 3, 6)]
    for q in ((205, 345, 205, 330), (205, 440, 205, 425), (300, 240, 300, 560)): b.fence(*q)
    b.grove(264, 334, 298, 436, 12, 7.0); b.grove(304, 230, 318, 570, 18, 8.0, kinds=("TreePark", "TreePark2", "TreeSpruce")); b.grove(-118, 640, -90, 900, 14, 9.0); b.bushes(262, 332, 300, 438, 16)
def Edge(b):
    """The other half of a street at the edge of the city (south side of a cell without houses)."""
    b.road(0, True, True, True, 0.3, 1); k = b.ground.colour("Light"); b.ground.quad(V(31, -31, -0.5), V(-31, -31, -0.5), V(-31, -31, P), V(31, -31, P), k, 0.7)
def EdgeCorner(b): b.corner(0, False, 1)
PLACES = "DronePort Airport Edge EdgeCorner".split()
