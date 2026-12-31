# All buildings of the city. Every function draws one building around (0, 0) with its front to the south (-y).
# City.py makes the model files.
# near version: full detail.  m.far(...): the simple boxes that are shown far away.
import bpy, math, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from Shapes import *

def notched(w, d, c, x=0, y=0):
    a, b = w / 2, d / 2; return [V(x - a + c, y - b), V(x + a - c, y - b), V(x + a - c, y - b + c), V(x + a, y - b + c), V(x + a, y + b - c), V(x + a - c, y + b - c), V(x + a - c, y + b), V(x - a + c, y + b), V(x - a + c, y + b - c), V(x - a, y + b - c), V(x - a, y - b + c), V(x - a + c, y - b + c)]
def roof_kit(m, x0, y0, x1, y1, z, units=3, stairs=True, solar=False):
    """Usual equipment of a flat roof, inside the given area."""
    if stairs: m.stairs((x0 + x1) / 2, y1 - 2.2, z)
    for k in range(units): m.unit(x0 + 2 + (x1 - x0 - 4) * ((k + 0.5) / units), y0 + (y1 - y0) * (0.30 if k % 2 else 0.48), z, k % 3 == 1, 1.0 + 0.25 * (k % 2))
    for k in range(2): m.pipe(x0 + 1.2 + k * 2.2, y1 - 1.4, z, z + 1.3, 0.22, "Metal", 7); m.pipe(x1 - 1.6 - k * 1.4, y0 + 1.3, z, z + 0.9, 0.16, "Metal", 6)
    if solar: m.solar(x0 + 1, y0 + 0.8, x1 - 1, (y0 + y1) / 2 - 0.6, z)
def duct(m, x0, y0, x1, y1, z, w=0.7): m.box(min(x0, x1) - w / 2, min(y0, y1) - w / 2, z + 0.3, max(x0, x1) + w / 2, max(y0, y1) + w / 2, z + 0.3 + w, colour="Metal")

# ---- towers ----
def TowerGlass(m):
    base = centred(38.4, 35.2); z = m.street(base, "Lobby"); z = m.walls(base, z, 2, "GlassFins"); m.band(base, z - 0.3, z + 0.3, 0.3); m.parapet(base, z, 1.0, roof="RoofMembrane"); m.far(base, 0, z, "GlassFins"); zr = z
    a = chamfered(26.93, 26.93, 2.263, 0, 1.5); z1 = m.walls(a, zr, 25, "GlassBlue"); m.band(a, z1 - 0.2, z1 + 0.5, 0.35, "Metal"); m.far(a, zr, z1, "GlassBlue"); m.flat(a, z1 + 0.05, "RoofMembrane")
    b = chamfered(20.53, 20.53, 2.263, 0, 1.5); z2 = m.walls(b, z1, 7, "GlassBlue", start=1); m.grid(b, z2, z2 + 3.2, "GlassFins", (12.8, 12.8)); m.far(b, z1, z2 + 3.2, "GlassBlue"); m.parapet(b, z2 + 3.2, 0.5, 0.3, "RoofMembrane", colour="Metal")
    for p in a: m.beam(V(p.x, p.y, zr), V(p.x, p.y, z1), 0.35, "Light")
    for p in b: m.beam(V(p.x, p.y, z1), V(p.x, p.y, z2 + 3.7), 0.3, "Light")
    m.stairs(0, 5, z2 + 3.2, 6, 5, 3.4); m.unit(-5, -1, z2 + 3.2); m.unit(5, -1, z2 + 3.2, True); m.mast(0, 5, z2 + 6.6, 17); m.unit(-15, 3, zr, True, 1.3); m.unit(16, -6, zr, True, 1.3); m.box(-5, -21.5, 3.6, 5, -17.6, 4.0, colour="Light", bottom=True)
    for x in (-4.6, 4.6): m.pipe(x, -21.1, 0, 3.6, 0.16, "Metal", 8, top=False)
def TowerStone(m):
    o = notched(28.8, 28.8, 3.2); z = m.street(o, "Lobby", (0.95, 0.9, 0.82)); m.band(o, z - 0.35, z + 0.25, 0.35, "Sand"); a = m.walls(o, z, 17, "Louvers"); m.band(o, a - 0.2, a + 0.7, 0.4, "Sand"); m.flat(o, a + 0.05, "RoofGravel"); m.far(o, 0, a, "Louvers")
    o2 = notched(22.4, 22.4, 3.2); b = m.walls(o2, a, 7, "Louvers"); m.band(o2, b - 0.2, b + 0.7, 0.4, "Sand"); m.flat(o2, b + 0.05, "RoofGravel"); m.far(o2, a, b, "Louvers"); o3 = centred(16, 16); c = m.walls(o3, b, 3, "Louvers"); m.far(o3, b, c, "Louvers"); m.hip(-8, -8, 8, 8, c, 9, "RoofMetal", 0.4); m.mast(0, 0, c + 8.6, 14, 0.18)
    for x in (-12.6, 12.6):
        for y in (-12.6, 12.6): m.unit(x * 0.86, y * 0.86, a + 0.05, False, 0.8)
def TowerRound(m):
    base = oval(32, 27, 16, 0, 0, 0.8); m.blank(oval(26, 21, 16, 0, 0, 0.8), 0, 5.2, "Metal", 0.5, smooth=True); z = 5.2; m.flat(base, z, "Yard", 0.5, True); o = oval(32, 27, 28, 0, 0, 0.8)
    for k in range(0, 28, 2): m.pipe(o[k].x * 0.93, o[k].y * 0.93, 0, z, 0.42, "Light", 8, top=False)
    m.street(oval(25, 20, 24, 0, 0, 0.8), "Lobby"); a = m.walls(o, z, 29, "GlassFins", smooth=True); m.far(oval(32, 27, 12, 0, 0, 0.8), 0, a, "GlassFins"); m.band(o, a - 0.1, a + 0.4, 0.25, "Light"); i = oval(27, 22, 24, 0, 0, 0.8); m.flat(o, a + 0.05, "RoofMembrane"); b = m.walls(i, a, 2, "GlassFins", smooth=True); m.far(oval(27, 22, 10, 0, 0, 0.8), a, b, "GlassFins"); m.flat(i, b + 0.02, "RoofMembrane")
    for k in range(0, 28, 1): m.beam(V(o[k].x, o[k].y, a), V(o[k].x, o[k].y, b + 2.6), 0.22, "Light")
    m.band(o, b + 2.4, b + 2.7, 0.1, "Light"); m.stairs(0, 3, b); m.unit(-6, -2, b); m.unit(6, -3, b, True); m.mast(3, 4, b + 2.6, 11)
def TowerSlab(m):
    o = centred(44.8, 16); z = m.street(o, "ShopsLarge"); a = m.walls(o, z, 21, "Ribbon", skip=(1, 3)); m.blank(o, z, a, "Concrete", (1.12, 1.1, 1.06), skip=(0, 2)); m.far(o, 0, a, "Ribbon"); r = m.parapet(o, a, 1.0, roof="RoofGravel"); m.band(o, z - 0.3, z + 0.2, 0.9, "Light")
    c = centred(6.4, 6.4, -14, 10.5); m.blank(c, 0, a + 6, "Concrete", (1.12, 1.1, 1.06)); m.far(c, 0, a + 6, "Concrete", (1.12, 1.1, 1.06)); m.parapet(c, a + 6, 0.5, 0.3, "RoofGravel"); m.mast(-14, 10.5, a + 6, 10, 0.16); m.box(-4, -3, r, 16, 4, r + 3.2, "Louver", "RoofMembrane"); [m.unit(-15 + 4 * k, -4.5, r) for k in range(3)]; m.solar(-20, -1, -6, 6, r)
def TowerFlats(m):
    o = notched(25.6, 22.4, 3.2); z = m.street(o, "Homes", 1.1); a = m.walls(o, z, 24, "LoggiaWhite"); m.far(o, 0, a, "LoggiaWhite"); m.band(o, a - 0.1, a + 0.9, 0.3, "White"); m.flat(o, a + 0.05, "RoofGravel"); i = centred(16, 14.4); b = m.walls(i, a, 2, "GlassFins"); m.far(i, a, b, "GlassFins"); m.band(i, b - 0.2, b + 0.4, 1.4, "White", top=0.4); m.flat(grown(i, 1.0), b + 0.4, "RoofMembrane"); m.stairs(0, 3, b + 0.4); m.unit(-4, -2, b + 0.4); m.unit(4, -2, b + 0.4)
    m.box(-3, -14, 3.0, 3, -11.2, 3.3, colour="White", bottom=True); [m.pipe(x, -13.7, 0, 3, 0.1, "Metal", 6, top=False) for x in (-2.7, 2.7)]
def TowerOffice(m):
    """Three blocks of different height."""
    for w, d, x, y, f, tile, tint in ((22.4, 22.4, -9.6, 3.2, 19, "ConcreteGrid", 1.1), (19.2, 19.2, 11.2, 4.8, 13, "ConcreteGrid", (1.08, 1.02, 0.94)), (28.8, 12.8, 5.6, -9.6, 6, "GlassFins", 1.0)):
        o = centred(w, d, x, y); z = m.street(o, "Lobby"); a = m.walls(o, z, f, tile, tint); m.far(o, 0, a, tile, tint); m.band(o, z - 0.3, z + 0.2, 0.25); r = m.parapet(o, a, 1.0, roof="RoofGravel" if f != 13 else "RoofMembrane"); roof_kit(m, x - w / 2, y - d / 2, x + w / 2, y + d / 2, r, 2 + f % 3)
    m.mast(-9.6, 10, 4 + 19 * 3.2 + 2.7, 9, 0.16)

# ---- offices, hotel, shops ----
def OfficeU(m):
    o = [V(-28.8, -22.4), V(-12.8, -22.4), V(-12.8, -3.2), V(12.8, -3.2), V(12.8, -22.4), V(28.8, -22.4), V(28.8, 16), V(-28.8, 16)]; z = m.street(o, "ShopsLarge"); m.band(o, z - 0.3, z + 0.25, 0.4, "Light"); a = m.walls(o, z, 6, "Granite"); m.band(o, a - 0.2, a + 0.5, 0.45, "Light"); m.flat(o, a + 0.05, "RoofGravel"); m.far(o, 0, a, "Granite")
    i = grown(o, -2.2); b = m.walls(i, a, 1, "GlassFins"); m.band(i, b - 0.1, b + 0.4, 0.8, "Metal", top=0.35); m.flat(grown(i, 0.45), b + 0.4, "RoofMembrane"); m.far(i, a, b, "GlassFins"); roof_kit(m, -26, 0, 26, 14, b + 0.4, 6); m.solar(-26, -19, -16, -4, b + 0.4); m.solar(16, -19, 26, -4, b + 0.4)
def OfficeCube(m):
    o = centred(32, 28.8); m.street(centred(27.2, 24), "Lobby"); m.flat(o, 4.0, "RoofMembrane", 0.8, True); a = m.walls(o, 4.0, 7, "GlassFins"); m.far(o, 0, a, "GlassFins"); m.band(o, 3.9, 4.3, 0.15, "Metal"); r = m.parapet(o, a, 1.1, 0.3, "RoofMembrane", colour="Metal")
    for x in (-14.4, -8, 0, 8, 14.4):
        for y in (-12.8, 12.8): m.pipe(x, y, 0, 4.0, 0.35, "Light", 8, top=False)
    m.box(-6, -5, r, 6, 5, r + 1.1, "Skylight", "Skylight"); roof_kit(m, -15, -13, 15, 13.5, r, 4)
def Hotel(m):
    base = centred(48, 25.6); z = m.street(base, "Lobby"); m.band(base, z - 0.1, z + 0.7, 0.3); m.flat(base, z + 0.05, "RoofMembrane"); m.far(base, 0, z, "GlassFins"); o = centred(48, 16, 0, 3.2); a = m.walls(o, z, 12, "Timber", (1.0, 0.98, 0.95), skip=(1, 3)); m.blank(o, z, a, "Plaster", 1.0, skip=(0, 2)); m.far(o, z, a, "Timber"); r = m.parapet(o, a, 1.0, roof="RoofGravel")
    m.sign("SignHotel", 0, -4.6, a + 1.2, 15, 3.1); [m.beam(V(x, -4.3, a), V(x, -4.3, a + 1.3), 0.2, "Dark") for x in (-6, 0, 6)]; roof_kit(m, -23, -3.5, 23, 10.5, r, 5); m.box(-6, -18.5, 3.6, 6, -12.8, 4.1, colour="Dark", bottom=True); [m.pipe(x, -18, 0, 3.6, 0.2, "Metal", 8, top=False) for x in (-5.5, 5.5)]; m.sign("SignHotel", 0, -18.6, 4.1, 5.5, 1.1)
def Loft(m):
    o = centred(38.4, 22.4); z = m.street(o, "ShopsSmall"); m.band(o, z - 0.2, z + 0.25, 0.25, "Sand"); a = m.walls(o, z, 5, "Loft"); m.band(o, a + 0.3, a + 0.9, 0.5, "Brick", 0.8); m.far(o, 0, a + 0.9, "Loft"); r = m.parapet(o, a, 0.9, roof="RoofGravel", colour="Brick"); m.tank(-12, 5, r); roof_kit(m, -17, -9, 17, 10, r, 4)
def Garage(m):
    o = centred(44.8, 28.8); i = grown(o, -0.9); D = m.colour("Black"); C = 1.05
    for f in range(5):
        z = f * 3.2
        for k in range(4): a, b = i[k], i[(k + 1) % 4]; m.quad(V(a.x, a.y, z), V(b.x, b.y, z), V(b.x, b.y, z + 3.2), V(a.x, a.y, z + 3.2), D)
        m.blank(o, z + 2.2, z + 4.25, "Concrete", C); m.flat(o, z + 2.2, "Yard", 0.35, True); m.flat(i if f < 4 else o, z + 3.2, "Yard" if f < 4 else "Parking", 0.6 if f < 4 else 1.0)
        for k in range(4):
            a, b = o[(k + 1) % 4], o[k]; n = (b - a).normalized(); n = V(-n.y, n.x) * -0.18; p = [V(q.x, q.y, 0) + n for q in (a, b)]; m.quad(V(p[0].x, p[0].y, z + 3.2), V(p[1].x, p[1].y, z + 3.2), V(p[1].x, p[1].y, z + 4.25), V(p[0].x, p[0].y, z + 4.25), "Concrete", 0.8, u=(0, 1), v=(0, 0.17))
    for k in range(7): x = -22.35 + k * 44 / 6; [m.box(x, y, 0, x + 0.7, y + 0.7, 15.9, colour="Light") for y in (-14.35, 13.65)]
    for k in range(1, 4): [m.box(x, -14.35 + k * 7.0, 0, x + 0.7, -14.35 + k * 7.0 + 0.7, 15.9, colour="Light") for x in (-22.35, 21.65)]
    c = centred(5.6, 6.4, 24.6, 9); m.grid(c, 0, 19.2, "GlassFins", (12.8, 12.8)); m.parapet(c, 19.2, 0.4, 0.2, "RoofMembrane"); m.far(o, 0, 17.0, "Ribbon", 0.8); m.far(c, 0, 19.6, "GlassFins"); m.box(-22.6, -14.75, 0, -15.8, -14.4, 2.6, colour="Black"); m.sign("SignCentre", -8, -14.75, 1.0, 5, 1.05)
def Mall(m):
    o = centred(57.6, 38.4, 0, 2); z = m.street(o, "ShopsLarge"); m.band(o, z - 0.25, z + 0.1, 1.6, "Light"); a = m.blank(o, z, 10.4, "Concrete", 1.35); m.far(o, 0, a, "Concrete", 1.25); r = m.parapet(o, a, 0.9, roof="RoofMembrane"); e = centred(14.4, 6.4, 0, -18.4); m.grid(e, 0, 12.8, "GlassFins", (12.8, 12.8)); m.far(e, 0, 12.8, "GlassFins"); m.parapet(e, 12.8, 0.4, 0.25, "RoofMembrane"); m.sign("SignCentre", 0, -21.75, 9.4, 12.6, 2.6); m.sign("SignCinema", 20, -17.45, 6.0, 11, 2.3); m.sign("SignCentre", -20, -17.45, 6.0, 11, 2.3)
    for x in (-18, 0, 18): m.gable(x - 3, -10, x + 3, 16, r + 0.6, 1.8, "RoofMetal", 0.1, "Metal", along_x=False, distant=False); m.box(x - 3, -10, r, x + 3, 16, r + 0.6, colour="Light")
    [m.unit(x, y, r, False, 1.3) for x in (-24, -10, 9, 25) for y in (-8, 4, 15)]; duct(m, -24, -6, -24, 14, r); duct(m, 25, -6, 25, 14, r)
def Supermarket(m):
    o = centred(38.4, 25.6, 0, 2); m.street(o, "ShopsLarge", skip=(1, 2, 3)); m.blank(o, 0, 6.6, "Metal", 1.05, skip=(0,)); m.blank(o, 4.0, 6.6, "Metal", 1.05, skip=(1, 2, 3)); m.far(o, 0, 6.6, "Metal"); r = m.parapet(o, 6.6, 0.8, roof="RoofMembrane", colour="Red"); m.box(-19.2, -13.0, 3.75, 19.2, -10.8, 4.1, colour="Red", bottom=True); [m.unit(x, 9, r, False, 1.2) for x in (-12, -4, 4)]; m.solar(-17, -8, 17, 5, r); m.sign("SignCentre", 0, -11.0, 7.4, 11, 2.2); m.box(12, 14.8, 0, 19, 17.6, 1.1, colour="Grey")
def School(m):
    o = [V(-25.6, -16), V(-12.8, -16), V(-12.8, 0), V(12.8, 0), V(12.8, -16), V(25.6, -16), V(25.6, 12.8), V(-25.6, 12.8)]; a = m.walls(o, 0, 3, "Brick"); m.far(o, 0, a, "Brick"); m.band(o, a - 0.1, a + 0.7, 0.3, "White"); m.flat(o, a + 0.05, "RoofGravel"); m.box(-5, -5, 0, 5, 0, 3.4, "Skylight", "RoofMembrane"); m.sign("SignSchool", 0, -5.2, 3.5, 8.2, 1.7); roof_kit(m, -24, 1.5, 24, 12, a, 4, solar=True)
    h = rectangle(-25.6, 16, 0, 28.8); m.blank(h, 0, 8.4, "Metal", (1.0, 0.92, 0.80)); m.far(h, 0, 8.4, "Metal", (1.0, 0.92, 0.80)); m.parapet(h, 8.4, 0.5, 0.3, "RoofMembrane"); [m.quad(V(x, 28.85, 5.2), V(x - 3, 28.85, 5.2), V(x - 3, 28.85, 7.4), V(x, 28.85, 7.4), "Skylight") for x in (-2, -7, -12, -17, -22)]; m.box(-14, 12.8, 0, -10, 16, 3, colour="Light")
def Church(m):
    o = rectangle(-6.4, -8, 6.4, 19.2); m.blank(o, 0, 9.6, "Plaster", 1.12); m.far(o, 0, 9.6, "Plaster", 1.12); m.gable(-6.4, -8, 6.4, 19.2, 9.6, 7.4, "RoofTiles", 0.4, "Plaster", wall_tint=1.12, along_x=False)
    for k in range(5):
        y = -4.5 + k * 5.0
        for x, s in ((-6.45, -1), (6.45, 1)): p = [V(x, y + s * -0.8, 2.6), V(x, y + s * 0.8, 2.6), V(x, y + s * 0.8, 7.6), V(x, y + s * -0.8, 7.6)]; m.quad(*p, "Skylight", (0.5, 0.55, 0.7), u=(0, 0.55), v=(0, 1)); m.box(min(x, x + s * 0.9), y + 1.9, 0, max(x, x + s * 0.9), y + 2.6, 7.0, colour="Sand", tint=1.3)
    t = rectangle(-3.4, -14.8, 3.4, -8); m.blank(t, 0, 24, "Plaster", 1.12); m.far(t, 0, 24, "Plaster", 1.12); m.band(t, 14.0, 14.4, 0.25, "Sand", 1.3); m.band(t, 23.6, 24.2, 0.4, "Sand", 1.3); m.hip(-3.4, -14.8, 3.4, -8, 24, 17, "RoofMetal", 0.25, (0.75, 0.95, 0.88)); m.pipe(0, -11.4, 40.6, 43, 0.07, "Yellow", 5)
    for i in range(4): a = i * math.pi / 2; c, s = math.cos(a), math.sin(a); f = lambda u, k: V(u * c + 3.45 * s, -11.4 + u * s - 3.45 * c, k); m.quad(f(-1.0, 17), f(1.0, 17), f(1.0, 21.4), f(-1.0, 21.4), "Louver", 0.6); m.quad(f(-0.9, 9.5), f(0.9, 9.5), f(0.9, 11.3), f(-0.9, 11.3), m.colour("White"))
    m.quad(V(-1.3, -14.85, 0), V(1.3, -14.85, 0), V(1.3, -14.85, 3.6), V(-1.3, -14.85, 3.6), "Planks", 0.7)

# ---- flats ----
def FlatsSlab(m):
    o = centred(51.2, 12.8); z = m.street(o, "Homes"); a = m.walls(o, z, 8, "PanelFlats", skip=(1, 3)); m.blank(o, z, a, "Concrete", 1.15, skip=(0, 2)); m.far(o, 0, a, "PanelFlats"); r = m.parapet(o, a, 0.7, roof="RoofGravel"); [m.stairs(x, 1.5, r, 4, 4) for x in (-16, 0, 16)]; [m.pipe(x, -3, r, r + 1.2, 0.3, "Metal", 6) for x in (-22, -9, 8, 21)]
    for x in (-19.2, -6.4, 6.4, 19.2): m.box(x - 2, -8.4, 2.9, x + 2, -6.4, 3.15, colour="Light", bottom=True)
def FlatsPoint(m):
    o = centred(19.2, 19.2); z = m.street(o, "Homes"); a = m.walls(o, z, 14, "PanelFlats", (1.04, 0.98, 0.90)); m.far(o, 0, a, "PanelFlats", (1.04, 0.98, 0.90)); r = m.parapet(o, a, 0.8, roof="RoofGravel"); m.box(-4, -3, r, 4, 4, r + 3.2, "Concrete", "RoofMembrane"); m.unit(-7, -5, r); m.mast(2, 2, r + 3.2, 6, 0.1); m.box(-2.4, -11.8, 2.9, 2.4, -9.6, 3.15, colour="Light", bottom=True)
def FlatsModern(m):
    o = centred(38.4, 14.4); z = m.street(o, "Homes", (1.25, 1.22, 1.18)); a = m.walls(o, z, 5, "Timber"); m.far(o, 0, a, "Timber"); m.band(o, a - 0.1, a + 0.4, 0.2, "White"); m.flat(o, a + 0.05, "Lawn"); i = centred(28.8, 9.6, 0, 1.2); b = m.walls(i, a, 1, "GlassFins"); m.far(i, a, b, "GlassFins"); m.band(i, b - 0.1, b + 0.3, 1.2, "White", top=0.35); m.flat(grown(i, 0.85), b + 0.3, "RoofGravel"); m.solar(-13, -3, 13, 5, b + 0.3); m.stairs(0, 4, b + 0.3, 3.4, 2.6, 2.2)
    for k in (-14.4, -4.8, 4.8, 14.4): m.balconies(V(k - 2.4, -7.2), V(k + 2.4, -7.2), z, 5, 1.7, "RailGlass")
def FlatsCourt(m):
    o = [V(-22.4, -19.2), V(-9.6, -19.2), V(-9.6, 6.4), V(22.4, 6.4), V(22.4, 19.2), V(-22.4, 19.2)]; z = m.street(o, "Homes", 1.2); a = m.walls(o, z, 6, "LoggiaWhite"); m.far(o, 0, a, "LoggiaWhite"); m.band(o, a - 0.1, a + 0.7, 0.25, "White"); m.flat(o, a + 0.05, "RoofGravel"); [m.stairs(x, y, a + 0.05) for x, y in ((-16, -8), (-16, 14), (10, 13))]; m.solar(-4, 8, 8, 12, a + 0.05); [m.unit(x, 14.5, a + 0.05) for x in (-4, 17)]

# ---- old town, side by side houses. The left and right walls have no windows ----
def _town(m, w, floors, tile, tint, roof, shop="ShopsSmall", h=4.6, dormers=2, d=12.8):
    o = centred(w, d); z = m.street(o, shop, skip=(1, 3)); m.blank(o, 0, z, "Plaster", tint, skip=(0, 2)); m.band(o, z - 0.15, z + 0.2, 0.25, "Sand", 1.3); a = m.walls(o, z, floors, tile, tint, skip=(1, 3)); m.blank(o, z, a, "Plaster", tint, skip=(0, 2)); m.band(o, a - 0.35, a, 0.4, "White"); m.far(o, 0, a, tile, tint, False)
    if roof == "flat": r = m.parapet(o, a, 1.0, roof="RoofGravel"); m.far_roof([V(p.x, p.y, a + 0.5) for p in o]); m.stairs(0, 2, r, 3.4, 3); [m.unit(x, -2, r, False, 0.8) for x in (-w / 4, w / 4)]
    else:
        m.gable(-w / 2, -d / 2, w / 2, d / 2, a, h, roof, 0.35, "Plaster", wall_tint=tint)
        for k in range(dormers): x = -w / 2 + w * (k + 0.5) / dormers; m.dormer(x, -d / 2 + 1.1, a + 0.75, tile=roof); m.dormer(x, d / 2 - 1.1, a + 0.75, tile=roof, front=1)
        m.chimney(-w / 2 + 1.2, 1.2, a + h - 1.4); m.chimney(w / 2 - 1.4, -1.4, a + h - 1.6)
def TownA(m): _town(m, 19.2, 4, "Stucco", (1.0, 0.98, 0.94), "RoofTiles", dormers=3)
def TownB(m): _town(m, 16.0, 3, "Brick", 1.0, "RoofMetal", h=4.2)
def TownC(m): _town(m, 22.4, 4, "Granite", (1.22, 1.16, 1.0), "flat", "Arcade")
def TownD(m): _town(m, 12.8, 4, "Stucco", (0.95, 1.0, 1.10), "RoofTiles", h=5.0)
def TownE(m): _town(m, 16.0, 5, "Granite", (1.30, 1.22, 1.12), "RoofMetal", h=4.0)
def TownCorner(m):
    """Corner house; streets on the south and on the west side."""
    c = 3.2; o = [V(-7.2 + c, -7.2), V(7.2, -7.2), V(7.2, 7.2), V(-7.2, 7.2), V(-7.2, -7.2 + c)]; z = m.street(o, "ShopsSmall", skip=(1, 2)); m.blank(o, 0, z, "Plaster", skip=(0, 3, 4)); m.band(o, z - 0.15, z + 0.2, 0.25, "Sand", 1.3); a = m.walls(o, z, 5, "Stucco", (1.0, 0.92, 0.86), skip=(1, 2)); m.blank(o, z, a, "Plaster", (1.0, 0.92, 0.86), skip=(0, 3, 4)); m.band(o, a - 0.3, a + 0.3, 0.45, "White"); m.far(o, 0, a, "Stucco", (1.0, 0.92, 0.86)); m.flat(o, a + 0.05, "RoofGravel"); t = oval(6.0, 6.0, 8, -3.6, -3.6); b = m.walls(t, a, 1, "Stucco", (1.0, 0.92, 0.86)); m.far(t, a, b, "Stucco", (1.0, 0.92, 0.86)); m.pipe(-3.6, -3.6, b, b + 1.4, 3.5, "Dark", 8, r1=2.9, top=False); m.pipe(-3.6, -3.6, b + 1.4, b + 3.4, 2.9, "Dark", 8, r1=0.2, top=False); m.pipe(-3.6, -3.6, b + 3.2, b + 5.2, 0.07, "Yellow", 5); m.stairs(3, 4, a + 0.05, 3.4, 3); m.unit(2, -3, a + 0.05, False, 0.8)

# ---- houses ----
def HouseA(m):
    o = centred(9.6, 8.0); a = m.walls(o, 0.3, 2, "Stucco", (1.12, 1.10, 1.06)); m.blank(o, -0.3, 0.3, "Concrete"); m.far(o, 0, a, "Stucco", (1.12, 1.10, 1.06), False); m.gable(-4.8, -4, 4.8, 4, a, 3.6, "RoofTiles", 0.6, "Plaster", wall_tint=1.1); m.chimney(2.2, 1.0, a + 2.4, 1.9); g = rectangle(4.8, -2.8, 8.6, 3.2); m.blank(g, 0, 2.9, "Plaster", 1.08); m.parapet(g, 2.9, 0.25, 0.2, "RoofGravel", colour="White"); m.quad(V(5.2, -2.85, 0), V(8.2, -2.85, 0), V(8.2, -2.85, 2.3), V(5.2, -2.85, 2.3), "Louver", (1.5, 1.5, 1.5)); m.far(g, 0, 3.0, "Plaster"); m.box(-1.3, -5.2, 2.7, 1.3, -4, 2.9, colour="White", bottom=True); m.quad(V(-0.55, -4.06, 0.3), V(0.55, -4.06, 0.3), V(0.55, -4.06, 2.5), V(-0.55, -4.06, 2.5), "Planks", 0.8)
def HouseB(m):
    o = [V(-6.4, -4), V(0, -4), V(0, -6.4), V(6.4, -6.4), V(6.4, 4), V(-6.4, 4)]; a = m.walls(o, 0.3, 2, "Brick", 1.05); m.blank(o, -0.3, 0.3, "Concrete"); m.far(o, 0, a, "Brick", 1.05, False); m.gable(-6.4, -4, 6.4, 4, a, 3.4, "RoofMetal", 0.5, "BrickWall"); m.gable(0, -6.4, 6.4, 0, a, 2.9, "RoofMetal", 0.5, "BrickWall", along_x=False); m.chimney(-3.6, 1.2, a + 2.2, 1.9); m.box(-3.6, -5.4, 2.6, -0.4, -4, 2.8, colour="Light", bottom=True); m.quad(V(-2.6, -4.06, 0.3), V(-1.5, -4.06, 0.3), V(-1.5, -4.06, 2.5), V(-2.6, -4.06, 2.5), "Planks", 0.6)
def HouseModern(m):
    a = centred(16, 8, 0, 0); m.grid(a, 0, 3.2, "GlassFins", (12.8, 12.8), skip=(1, 2, 3)); m.blank(a, 0, 3.2, "Plaster", 1.18, skip=(0,)); m.far(a, 0, 3.4, "Plaster", 1.18); m.band(a, 3.1, 3.5, 0.7, "White", top=0.25); m.flat(grown(a, 0.45), 3.5, "RoofGravel"); b = rectangle(-8.0, -5.2, 3.2, 3.2); m.walls(b, 3.5, 1, "Timber", 1.05); m.far(b, 3.5, 6.9, "Timber"); m.band(b, 6.6, 7.0, 0.5, "White", top=0.25); m.flat(b, 3.52, "Yard", 0.8, True); m.flat(grown(b, 0.25), 7.0, "RoofMembrane"); m.solar(-7, -4, 2, 2, 7.0); [m.pipe(x, -4.9, 0, 3.5, 0.12, "Dark", 6, top=False) for x in (-7.6, -2.4, 2.8)]; m.balcony(V(3.6, -4.0), V(8.2, -4.0), 3.52, 0.5, "RailGlass")
def HouseRow(m):
    tints = ((1.1, 1.08, 1.0), (1.05, 0.80, 0.66), (0.95, 1.0, 1.08), (1.12, 0.98, 0.74), (0.88, 0.96, 0.84), (1.15, 1.12, 1.1))
    for k in range(6):
        x = -19.2 + 6.4 * k; o = rectangle(x, -4.6, x + 6.4, 4.6); t = tints[k]; tile = "Brick" if k % 3 == 1 else "Stucco"; a = m.walls(o, 0.2, 2, tile, t if tile == "Stucco" else 1.0, skip=(1, 3) if 0 < k < 5 else ((1,) if k == 0 else (3,))); m.far(o, 0, a, tile, t if tile == "Stucco" else 1.0, False); m.gable(x, -4.6, x + 6.4, 4.6, a + (k % 2) * 0.35, 3.4, "RoofTiles" if k % 2 else "RoofMetal", 0.3, "Plaster", wall_tint=t); m.chimney(x + 0.6, 1.0, a + 2.2, 1.7, 0.6); m.box(x + 0.5, -5.8, 2.6, x + 2.7, -4.6, 2.8, colour="White", bottom=True); m.quad(V(x + 1.0, -4.66, 0.1), V(x + 2.1, -4.66, 0.1), V(x + 2.1, -4.66, 2.4), V(x + 1.0, -4.66, 2.4), "Planks", (0.6, 0.8, 0.9) if k % 2 else 0.8)

# ---- industry and farm ----
def Hall(m):
    o = centred(44.8, 22.4); m.street(o, "Service", (0.95, 1.0, 1.05), skip=(1, 3)); m.blank(o, 0, 8, "Metal", (0.82, 0.92, 1.02), skip=(0, 2)); m.blank(o, 4, 8, "Metal", (0.82, 0.92, 1.02), skip=(1, 3)); m.far(o, 0, 8, "Metal", (0.82, 0.92, 1.02), False); m.gable(-22.4, -11.2, 22.4, 11.2, 8, 2.4, "RoofMetal", 0.4, "Metal", (1.25, 1.25, 1.25), (0.82, 0.92, 1.02))
    for x in (-16, -5.5, 5.5, 16):
        for s in (-1, 1): f = lambda u, y: V(u, y * s, 8 + 2.4 * (1 - y / 11.2) + 0.08); p = [f(x - 0.9, 9.8), f(x + 0.9, 9.8), f(x + 0.9, 2.2), f(x - 0.9, 2.2)]; p = p if s < 0 else [p[1], p[0], p[3], p[2]]; m.quad(*p, "Skylight", u=(0, 1), v=(0, 1))
        m.pipe(x + 5, 0, 10.2, 11.5, 0.5, "Metal", 8)
def Factory(m):
    o = centred(38.4, 28.8); m.walls(o, 0, 2, "Loft"); m.far(o, 0, 6.4, "Loft"); m.band(o, 6.2, 6.8, 0.25, "Brick", 0.7); m.flat(o, 6.45, "RoofGravel")
    for k in range(4): y = -14.0 + k * 7.0; a, b = -18.8, 18.8; P = [V(a, y, 6.45), V(b, y, 6.45), V(b, y + 1.2, 10.0), V(a, y + 1.2, 10.0)]; m.sloped(P, "Skylight", metres=1.6 * 2.0); Q = [V(b, y + 7.0, 6.45), V(a, y + 7.0, 6.45), V(a, y + 1.2, 10.0), V(b, y + 1.2, 10.0)]; m.sloped(Q, "RoofMetal", 1.1); [m.sloped(T, "BrickWall", metres=6.4) for T in ([V(b, y, 6.45), V(b, y + 7, 6.45), V(b, y + 1.2, 10)], [V(a, y + 7, 6.45), V(a, y, 6.45), V(a, y + 1.2, 10)])]; m.far_roof(P); m.far_roof(Q)
    m.pipe(-24, 8, 0, 36, 1.7, sides=12, side="BrickWall", r1=1.15); m.band(oval(2.5, 2.5, 12, -24, 8), 34.6, 35.6, 0.2, "Light"); m.far(oval(3.0, 3.0, 5, -24, 8), 0, 36, "BrickWall"); m.pipe(24, 6, 0, 9, 2.6, "Light", 14); m.pipe(24, -2, 0, 9, 2.6, "Light", 14); m.far(oval(5, 5, 6, 24, 6), 0, 9, "Plaster"); m.far(oval(5, 5, 6, 24, -2), 0, 9, "Plaster")
def Warehouse(m):
    o = centred(57.6, 32); m.street(o, "Service", 1.1, skip=(1, 2, 3)); m.blank(o, 0, 11, "Metal", 1.12, skip=(0,)); m.blank(o, 4, 11, "Metal", 1.12, skip=(1, 2, 3)); m.far(o, 0, 11, "Metal", 1.12); r = m.parapet(o, 11, 0.7, roof="RoofMembrane", colour="Blue"); m.band(o, 8.9, 9.9, 0.04, "Blue"); m.sign("SignLogistics", 0, -16.4, 6.0, 13, 2.7); m.solar(-27, -13, 27, 4, r); [m.unit(x, 11, r, False, 1.3) for x in (-20, -7, 7, 20)]
    for k in range(9): x = -25.6 + 6.4 * k; m.box(x - 0.9, -17.6, 0, x + 2.7, -16, 1.15, colour="Grey"); m.box(x - 1.0, -17.2, 3.1, x + 2.8, -16, 3.35, colour="Dark", bottom=True)
def Tanks(m):
    for x, y, r, h in ((-13, 6, 7.2, 12), (4, 8, 7.2, 12), (19, 5, 5.0, 10), (18, -9, 4.0, 14)):
        n = 24; o = oval(2 * r, 2 * r, n, x, y); m.blank(o, 0, h, "Metal", 1.3, smooth=True); m.pipe(x, y, h, h + r * 0.16, r * 1.01, "White", n, r1=0.4); m.far(oval(2 * r, 2 * r, 8, x, y), 0, h, "Metal", 1.3)
        for k in range(12): a0, a1 = k * 0.26, (k + 1) * 0.26; z0, z1 = h * k / 12, h * (k + 1) / 12; f = lambda a, z, q: V(x + math.cos(a) * (r + q), y + math.sin(a) * (r + q), z); m.quad(f(a0, z0, 0.9), f(a1, z1, 0.9), f(a1, z1, 0.05), f(a0, z0, 0.05), m.colour("Metal")); m.quad(f(a0, z0, 0.9), f(a1, z1, 0.9), f(a1, z1 + 1.0, 0.9), f(a0, z0 + 1.0, 0.9), "RailBars", u=(0, 0.5))
    for k in range(7): x = -20 + k * 6.5; m.beam(V(x, -3, 0), V(x, -3, 4.6), 0.3, "Light"); m.beam(V(x, -5, 0), V(x, -5, 4.6), 0.3, "Light"); m.beam(V(x, -5.2, 4.4), V(x, -2.8, 4.4), 0.25, "Light")
    for k, c in enumerate(("Metal", "Light", "Orange", "Metal")): m.beam(V(-21, -4.7 + k * 0.5, 4.75), V(20, -4.7 + k * 0.5, 4.75), 0.32, c)
    b = centred(12.8, 6.4, -14, -13); m.walls(b, 0, 1, "Loft"); m.parapet(b, 3.2, 0.5, 0.25, "RoofGravel"); m.far(b, 0, 3.7, "Loft")
def Barn(m):
    o = centred(25.6, 12.8); m.grid(o, 0, 5, "Planks", (1.6, 1.6), (0.95, 0.62, 0.52), whole=False); m.far(o, 0, 5, "BrickWall", (1.0, 0.9, 0.85), False); m.gable(-12.8, -6.4, 12.8, 6.4, 5, 4.6, "RoofTiles", 0.7, "Plaster", (0.9, 0.9, 0.9), 0.9); m.quad(V(-2.4, -6.46, 0), V(2.4, -6.46, 0), V(2.4, -6.46, 4.2), V(-2.4, -6.46, 4.2), "Louver", (1.2, 1.1, 1.0)); [m.quad(V(x, -6.45, 2.2), V(x + 1.4, -6.45, 2.2), V(x + 1.4, -6.45, 3.4), V(x, -6.45, 3.4), "Skylight") for x in (-10.5, -6.5, 5, 9)]
def Silos(m):
    for x in (-3, 3): m.pipe(x, 0, 0, 11, 2.3, sides=14, side="Metal", top=False); m.pipe(x, 0, 11, 12.6, 2.4, "Light", 14, r1=0.3); m.far(oval(4.6, 4.6, 7, x, 0), 0, 11.6, "Metal")
    m.beam(V(0, 2.6, 0), V(0, 2.6, 13.5), 0.35, "Metal"); m.beam(V(-3, 0, 12.7), V(3, 0, 12.7), 0.3, "Metal")
def Greenhouse(m):
    for x in (-8, 0, 8): m.grid(rectangle(x - 4, -14.4, x + 4, 14.4), 0, 3.2, "Skylight", (1.6, 1.6), whole=False); m.sloped([V(x - 4, 14.4, 3.2), V(x - 4, -14.4, 3.2), V(x, -14.4, 5), V(x, 14.4, 5)], "Skylight", metres=1.6); m.sloped([V(x + 4, -14.4, 3.2), V(x + 4, 14.4, 3.2), V(x, 14.4, 5), V(x, -14.4, 5)], "Skylight", metres=1.6); [m.sloped(T, "Skylight", metres=1.6) for T in ([V(x - 4, -14.4, 3.2), V(x + 4, -14.4, 3.2), V(x, -14.4, 5)], [V(x + 4, 14.4, 3.2), V(x - 4, 14.4, 3.2), V(x, 14.4, 5)])]
    m.far(centred(24, 28.8), 0, 3.8, "GlassBlue", 1.3)

# ---- building site, towers of the city ----
def SiteFrame(m):
    for f in range(9):
        z = f * 3.4; w, d = 25.6, 19.2
        if f: m.box(-w / 2, -d / 2, z - 0.28, w / 2, d / 2, z, "Concrete", "Yard", tint=1.05, bottom=True, shade=0.9)
        if f < 8:
            for i in range(5): [m.box(-w / 2 + 0.4 + i * 6.05, y, z, -w / 2 + 1.0 + i * 6.05, y + 0.6, z + 3.12, colour="Light") for y in (-d / 2 + 0.4, -0.3, d / 2 - 1.0)]
        if f and f > 5: o = centred(w, d); [m.quad(V(o[k].x, o[k].y, z), V(o[(k + 1) % 4].x, o[(k + 1) % 4].y, z), V(o[(k + 1) % 4].x, o[(k + 1) % 4].y, z + 1.1), V(o[k].x, o[k].y, z + 1.1), "RailBars", (2.4, 1.2, 0.3)) for k in range(4)]
    m.blank(centred(6.4, 5.6, 3, 2), 0, 33, "Concrete", 1.05); m.flat(centred(6.4, 5.6, 3, 2), 33, "Yard"); m.walls(centred(25.5, 19.1), 0.05, 3, "ConcreteGrid", 1.1, skip=(1,)); m.far(centred(25.6, 19.2), 0, 30, "ConcreteGrid", 0.9)
def Crane(m):
    c, w, H = "Yellow", 0.9, 46.0; P = [V(-w, -w), V(w, -w), V(w, w), V(-w, w)]
    for p in P: m.beam(V(p.x, p.y, 0), V(p.x, p.y, H), 0.2, c)
    for k in range(23):
        for i in range(4): a, b = P[i], P[(i + 1) % 4]; m.beam(V(a.x, a.y, k * 2), V(b.x, b.y, k * 2 + 2), 0.1, c)
    m.box(-2.4, -2.4, 0, 2.4, 2.4, 0.8, "Concrete"); m.box(0.9, -0.8, H - 0.4, 2.5, 0.8, H + 1.9, "Skylight", colour="White"); z = H + 1.2; top = V(0, 0, H + 8.5); [m.beam(V(p.x, p.y, H), top, 0.18, c) for p in P]
    for y in (-0.7, 0.7): m.beam(V(-14, y, z), V(42, y, z), 0.18, c)
    m.beam(V(0, 0, z + 1.4), V(42, 0, z + 1.2), 0.16, c); [m.beam(V(2.0 * k, -0.7 if k % 2 else 0.7, z), V(2.0 * k + 1.0, 0, z + 1.35), 0.09, c) for k in range(1, 21)]; [m.beam(V(2.0 * k + 1.0, 0, z + 1.35), V(2.0 * k + 2, 0.7 if k % 2 else -0.7, z), 0.09, c) for k in range(1, 20)]; m.beam(top, V(28, 0, z + 1.4), 0.09, "Dark"); m.beam(top, V(-13, 0, z), 0.09, "Dark"); m.box(-14, -1.2, z - 2.6, -10.5, 1.2, z - 0.1, "Concrete"); m.beam(V(24, 0, z), V(24, 0, 20), 0.07, "Dark"); m.box(23.3, -0.35, 19, 24.7, 0.35, 20, colour="Orange"); m.beam(V(0, 0, H + 8.5), V(0, 0, H + 9.4), 0.3, "Red")
    m.far(centred(1.6, 1.6), 0, H + 6, "BrickWall", (1.7, 1.6, 0.4)); m.far(rectangle(-14, -0.5, 42, 0.5), z, z + 1.0, "BrickWall", (1.7, 1.6, 0.4))
def TvTower(m):
    b = oval(34, 34, 24); m.blank(oval(28, 28, 24), 0, 5, "Metal", 1.1, smooth=True); m.street(oval(26, 26, 24), "Lobby"); m.flat(b, 5.0, "RoofMembrane", 0.8, True); m.band(b, 5.0, 5.8, 0.0, "White"); m.flat(b, 5.8, "RoofMembrane"); m.far(oval(30, 30, 8), 0, 5.8, "GlassFins"); hs = [(0, 5.4), (20, 4.0), (60, 3.0), (118, 2.3)]
    for (z0, r0), (z1, r1) in zip(hs, hs[1:]):
        n = int((z1 - z0) / 10)
        for k in range(n): t0, t1 = k / n, (k + 1) / n; m.pipe(0, 0, z0 + (z1 - z0) * t0, z0 + (z1 - z0) * t1, r0 + (r1 - r0) * t0, sides=16, side="Plaster", r1=r0 + (r1 - r0) * t1, top=False, tint=1.12)
    m.far(oval(8, 8, 6), 0, 60, "Plaster", 1.1); m.far(oval(5, 5, 6), 60, 118, "Plaster", 1.1)
    def ring(r0, z0, r1, z1, side, tint=1.0, n=24):
        for k in range(n): a, c = 2 * math.pi * k / n, 2 * math.pi * (k + 1) / n; f = lambda t, r, z: V(math.cos(t) * r, math.sin(t) * r, z); m.quad(f(a, r0, z0), f(c, r0, z0), f(c, r1, z1), f(a, r1, z1), side, tint)
    ring(2.4, 108, 9.5, 114, m.colour("White")); o = oval(19, 19, 24); m.walls(o, 114, 2, "GlassBlue", smooth=True); m.far(oval(19, 19, 8), 113, 121, "GlassBlue"); ring(9.5, 120.4, 10.6, 121, m.colour("White")); ring(10.6, 121, 10.6, 122.2, "RailGlass"); m.flat(oval(21.2, 21.2, 24), 121, "RoofMembrane"); m.walls(oval(12, 12, 16), 121, 2, "GlassFins", smooth=True); m.far(oval(12, 12, 6), 121, 127.4, "GlassFins"); ring(6, 127.4, 1.6, 131, m.colour("White")); z = 131
    for k in range(6): m.pipe(0, 0, z, z + 7, 1.2 - k * 0.17, "Red" if k % 2 == 0 else "White", 8, r1=1.2 - (k + 1) * 0.17, top=False); z += 7
    m.far(centred(1.6, 1.6), 129, z, "BrickWall", (2.2, 1.2, 1.2)); [m.pipe(0, 0, 95 + k * 4, 95.3 + k * 4, 3.6, "White", 12) for k in range(3)]

# ---- small places ----
def PilotHouse(m):
    o = centred(16, 8); m.grid(o, 0, 3.6, "Lobby", (12.8, 4.0), skip=(1, 2, 3), whole=False); m.grid(o, 0, 3.6, "Planks", (1.6, 1.6), skip=(0,), whole=False); m.band(o, 3.5, 4.0, 1.6, "White", top=0.3); m.flat(grown(o, 1.3), 4.0, "RoofGravel"); m.far(o, 0, 4.0, "GlassFins"); m.solar(-7, -3, 5, 3, 4.0); m.mast(7, 3, 4.0, 7, 0.09); [m.pipe(x, -5.3, 0, 3.5, 0.09, "Metal", 6, top=False) for x in (-9, -3, 3, 9)]; m.pipe(5.2, 3, 4, 5.0, 0.5, "White", 10, r1=0.5)
def Shelter(m):
    [m.beam(V(x, y, 0), V(x, y, 3.2), 0.18, "Metal") for x in (-5.6, 0, 5.6) for y in (-2.4, 2.4)]; m.box(-6.4, -3.2, 3.2, 6.4, 3.2, 3.45, colour="White", bottom=True); m.solar(-5.8, -2.6, 5.8, 2.4, 3.45); m.far(centred(12.8, 6.4), 3.1, 3.5, "Plaster")
def Pavilion(m):
    o = centred(12.8, 6.4); m.grid(o, 0, 3.4, "Lobby", (12.8, 4.0), whole=False); m.band(o, 3.3, 3.8, 1.0, "Dark", top=0.25); m.flat(grown(o, 0.75), 3.8, "Lawn"); m.far(o, 0, 3.8, "GlassFins"); m.unit(3, 0.5, 3.8, False, 0.7)
def Hangar(m):
    """Aircraft hangar with an open door to the south."""
    o = centred(32, 25.6); m.blank(o, 0, 8, "Metal", 1.15, skip=(0,)); n = 8; w = 16.0
    f = lambda k, y: V(-w * math.cos(math.pi * k / n), y, 8 + 5.4 * math.sin(math.pi * k / n))
    for k in range(n): a, b = k, k + 1; m.quad(f(a, 12.8), f(a, -12.8), f(b, -12.8), f(b, 12.8), "Metal", 1.05, u=(0, 1), v=(0, 0.9)); m.far_roof([f(a, 12.8), f(a, -12.8), f(b, -12.8), f(b, 12.8)])
    P = [f(k, -12.8) for k in range(n + 1)]; [m.quad(V(P[k].x, -12.8, 8), V(P[k + 1].x, -12.8, 8), P[k + 1], P[k], "Metal", 1.05, u=(0, 0.6), v=(0, 0.6)) for k in range(n)]; [m.quad(V(-P[k].x, 12.8, 8), V(-P[k + 1].x, 12.8, 8), V(-P[k + 1].x, 12.8, P[k + 1].z), V(-P[k].x, 12.8, P[k].z), "Metal", 1.05, u=(0, 0.6), v=(0, 0.6)) for k in range(n)]
    D = m.colour("Black"); m.quad(V(-12, -10.5, 0), V(12, -10.5, 0), V(12, -10.5, 7), V(-12, -10.5, 7), D); m.quad(V(-12, -12.8, 7), V(12, -12.8, 7), V(12, -10.5, 7), V(-12, -10.5, 7), D); m.quad(V(-12, -12.8, 0), V(-12, -10.5, 0), V(-12, -10.5, 7), V(-12, -12.8, 7), D); m.quad(V(12, -10.5, 0), V(12, -12.8, 0), V(12, -12.8, 7), V(12, -10.5, 7), D)
    m.quad(V(-16, -12.8, 0), V(-12, -12.8, 0), V(-12, -12.8, 8), V(-16, -12.8, 8), "Metal", 1.15, u=(0, 0.6)); m.quad(V(12, -12.8, 0), V(16, -12.8, 0), V(16, -12.8, 8), V(12, -12.8, 8), "Metal", 1.15, u=(0, 0.6)); m.quad(V(-12, -12.8, 7), V(12, -12.8, 7), V(12, -12.8, 8), V(-12, -12.8, 8), m.colour("Blue")); m.quad(V(-15.8, -13.1, 0), V(-5.5, -13.1, 0), V(-5.5, -13.1, 7.2), V(-15.8, -13.1, 7.2), "Container", 1.1); m.quad(V(5.5, -13.1, 0), V(15.8, -13.1, 0), V(15.8, -13.1, 7.2), V(5.5, -13.1, 7.2), "Container", 1.1); m.far(o, 0, 8, "Metal", 1.15, False)
def Terminal(m):
    o = centred(51.2, 16); z = m.street(o, "Lobby"); a = m.walls(o, z, 1, "GlassFins"); m.far(o, 0, a, "GlassFins"); m.band(o, a - 0.2, a + 0.6, 2.0, "White", top=0.4); m.flat(grown(o, 1.6), a + 0.6, "RoofMembrane"); roof_kit(m, -24, -6, 24, 7, a + 0.6, 5, solar=False)
def ControlTower(m):
    b = centred(16, 12.8, 6, 3); m.walls(b, 0, 2, "Ribbon"); m.parapet(b, 6.4, 0.8, roof="RoofGravel"); m.far(b, 0, 7, "Ribbon"); s = chamfered(6.4, 6.4, 1.6); m.blank(s, 0, 24, "Concrete", 1.25); m.far(centred(6.4, 6.4), 0, 24, "Concrete", 1.25); c = oval(12, 12, 8); d = oval(9.4, 9.4, 8); n = 8; W = m.colour("White"); up = lambda p, z: V(p.x, p.y, z)
    m.band(d, 23.6, 24.4, 0.5, "White", top=0.3); m.flat(grown(d, 0.2), 24.4, "RoofMembrane"); [m.quad(up(d[k], 24.4), up(d[(k + 1) % n], 24.4), up(c[(k + 1) % n], 28.2), up(c[k], 28.2), "GlassBlue", 1.1, u=(0, 0.33), v=(0, 0.25)) for k in range(n)]; m.band(c, 28.2, 28.9, 0.5, "White", top=0.3); m.flat(grown(c, 0.2), 28.9, "RoofMembrane"); m.far(c, 24, 28.9, "GlassBlue"); m.mast(1, 1, 28.9, 8, 0.12); m.pipe(-2, 1, 28.9, 30.6, 0.9, "White", 12, r1=0.7)

NAMES = "TowerGlass TowerStone TowerRound TowerSlab TowerFlats TowerOffice OfficeU OfficeCube Hotel Loft Garage Mall Supermarket School Church FlatsSlab FlatsPoint FlatsModern FlatsCourt TownA TownB TownC TownD TownE TownCorner HouseA HouseB HouseModern HouseRow Hall Factory Warehouse Tanks Barn Silos Greenhouse SiteFrame Crane TvTower PilotHouse Shelter Pavilion Hangar Terminal ControlTower".split()
