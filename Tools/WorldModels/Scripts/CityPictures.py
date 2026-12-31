# Renders the pictures for buildings and cars: 12 facades, ground floors, blank walls, roof equipment, signs and cars.
# A facade shows 4 windows x 4 floors (12.8 m) and can be repeated in both directions.
#   blender -b --factory-startup -P CityPictures.py -- <folder for the pictures> <font file> [names]
# <name>_color.png   colour with shadows in the corners
# <name>_normal.png  red, green: relief; blue: how bright the window shines at night
# <name>_glass.png   white where the wall is glass
import bpy, math, os, random, sys

BAY = FLOOR = 3.2                       # metres
DENSITY = 75                            # pixels per metre
WIDE = HIGH = 4 * BAY                   # size of the current picture in metres; stains repeat after it
argv = sys.argv[sys.argv.index("--") + 1:]
OUT, FONT, WANTED = argv[0], argv[1], argv[2:]

# ---- materials ----

class Paint:
    """A surface: colour with weather marks, relief, glass or not, light at night."""
    def __init__(self, name, colour, pattern=None, stains=0.10, streaks=0.10, grain=0.05, glass=0.0, glow=0.0, bump=0.0, second=None):
        m = bpy.data.materials.new(name); m.use_nodes = True
        self.m, t = m, m.node_tree
        t.nodes.clear()
        self.t = t
        self.where = self.node("ShaderNodeNewGeometry").outputs["Position"]
        col = self.rgb(colour); height = None
        if pattern == "brick":
            b = self.node("ShaderNodeTexBrick"); b.offset = 0.5
            flat = self.node("ShaderNodeCombineXYZ"); sep = self.node("ShaderNodeSeparateXYZ")
            self.link(self.where, sep.inputs[0]); self.link(sep.outputs[0], flat.inputs[0]); self.link(sep.outputs[2], flat.inputs[1])
            self.link(flat.outputs[0], b.inputs["Vector"])
            for k, v in (("Scale", 1.0), ("Mortar Size", 0.009), ("Mortar Smooth", 0.3), ("Bias", 0.0), ("Brick Width", 0.256), ("Row Height", 0.08)): b.inputs[k].default_value = v
            b.inputs["Color1"].default_value = (*colour, 1); b.inputs["Color2"].default_value = (*(second or [c * 0.6 for c in colour]), 1)
            b.inputs["Mortar"].default_value = (0.42, 0.40, 0.37, 1)
            col = b.outputs["Color"]; height = b.outputs["Fac"]; bump = bump or -0.4
        elif pattern == "slats":                    # narrow boards or folded metal, upright
            w = self.wave("x", 0.16); col = self.mix(col, self.rgb([c * 0.45 for c in colour]), self.power(w, 6)); height = w; bump = bump or -0.5
        elif pattern == "ribs":                     # corrugated metal, lying
            w = self.wave("z", 0.20); col = self.mix(col, self.rgb([c * 0.6 for c in colour]), self.power(w, 3)); height = w; bump = bump or -0.5
        elif pattern == "blind":
            w = self.wave("z", 0.08); col = self.mix(col, self.rgb([c * 0.62 for c in colour]), self.power(w, 4))
        elif pattern == "curtain":
            w = self.wave("x", 0.20); col = self.mix(col, self.rgb([c * 0.55 for c in colour]), self.power(w, 2))
        if stains: col = self.mix(col, self.rgb((0.10, 0.09, 0.07)), self.scale(self.noise(1.1, 1.1, 5), 0.45, 0.75, stains))
        if streaks: col = self.mix(col, self.rgb((0.08, 0.075, 0.07)), self.scale(self.noise(7.0, 0.35, 4, 3.7), 0.5, 0.8, streaks))
        if grain: col = self.mix(col, self.rgb((0.02, 0.02, 0.02)), self.scale(self.noise(24, 24, 2, 9.1), 0.35, 0.8, grain))
        d = self.node("ShaderNodeBsdfDiffuse"); self.link(col, d.inputs["Color"])
        normal = self.node("ShaderNodeNewGeometry").outputs["Normal"]
        if height is not None:
            b = self.node("ShaderNodeBump"); b.inputs["Strength"].default_value = abs(bump); b.invert = bump < 0; b.inputs["Distance"].default_value = 0.02
            self.link(height, b.inputs["Height"]); normal = b.outputs["Normal"]
        sep = self.node("ShaderNodeSeparateXYZ"); self.link(normal, sep.inputs[0])
        both = self.node("ShaderNodeCombineXYZ")
        for i, axis in ((0, 0), (1, 2)):
            half = self.node("ShaderNodeMath"); half.operation = "MULTIPLY_ADD"; half.inputs[1].default_value = half.inputs[2].default_value = 0.5
            self.link(sep.outputs[axis], half.inputs[0]); self.link(half.outputs[0], both.inputs[i])
        both.inputs[2].default_value = glow
        self.out = self.node("ShaderNodeOutputMaterial")
        self.kinds = {"color": d.outputs[0], "normal": self.shine(both.outputs[0]), "glass": self.shine(self.rgb((glass,) * 3))}

    def node(self, kind): return self.t.nodes.new(kind)
    def link(self, a, b): self.t.links.new(a, b)
    def rgb(self, c): n = self.node("ShaderNodeRGB"); n.outputs[0].default_value = (*c, 1); return n.outputs[0]
    def shine(self, colour): e = self.node("ShaderNodeEmission"); self.link(colour, e.inputs[0]); return e.outputs[0]
    def show(self, kind): self.t.links.new(self.kinds[kind], self.out.inputs["Surface"])
    def mix(self, a, b, f):
        n = self.node("ShaderNodeMix"); n.data_type = "RGBA"
        self.link(f, n.inputs[0]); self.link(a, n.inputs[6]); self.link(b, n.inputs[7]); return n.outputs[2]
    def scale(self, v, low, high, most):
        n = self.node("ShaderNodeMapRange"); self.link(v, n.inputs[0])
        for i, x in enumerate((low, high, 0.0, most)): n.inputs[i + 1].default_value = x
        return n.outputs[0]
    def power(self, v, p): n = self.node("ShaderNodeMath"); n.operation = "POWER"; self.link(v, n.inputs[0]); n.inputs[1].default_value = p; return n.outputs[0]
    def math(self, op, a, b=0.0):
        n = self.node("ShaderNodeMath"); n.operation = op
        for i, x in enumerate((a, b)):
            if isinstance(x, (int, float)): n.inputs[i].default_value = x
            else: self.link(x, n.inputs[i])
        return n.outputs[0]
    def axis(self, name): s = self.node("ShaderNodeSeparateXYZ"); self.link(self.where, s.inputs[0]); return s.outputs["xyz".index(name)]
    def wave(self, axis, length): return self.math("ADD", self.math("MULTIPLY", self.math("COSINE", self.math("MULTIPLY", self.axis(axis), 2 * math.pi / length)), 0.5), 0.5)
    def noise(self, fx, fz, detail, seed=0.0):
        """Noise that repeats after one picture: walks around two circles in four dimensions."""
        n = self.node("ShaderNodeTexNoise"); n.noise_dimensions = "4D"; n.inputs["Scale"].default_value = 1.0; n.inputs["Detail"].default_value = detail
        at = self.node("ShaderNodeCombineXYZ"); parts = []
        for axis, f, length in (("x", fx, WIDE), ("z", fz, HIGH)):
            a = self.math("MULTIPLY", self.axis(axis), 2 * math.pi / length); r = f * length / (2 * math.pi)
            parts += [self.math("ADD", self.math("MULTIPLY", self.math(op, a), r), seed) for op in ("COSINE", "SINE")]
        for i in range(3): self.link(parts[i], at.inputs[i])
        self.link(at.outputs[0], n.inputs["Vector"]); self.link(parts[3], n.inputs["W"])
        return n.outputs[0]

# ---- geometry ----

class Wall:
    """Boxes seen from the front. x to the right, z up, y into the building (negative y sticks out)."""
    def __init__(self): self.boxes, self.shapes = {}, []
    def box(self, paint, x0, x1, z0, z1, y=0.0, depth=0.5):
        self.boxes.setdefault(paint, []).append((x0, x1, y, y + depth, z0, z1))
    def hole(self, paint, x0, x1, z0, z1, a, b, c, d, y=0.0, depth=0.5):
        """Wall from x0..x1, z0..z1 with an opening a..b, c..d."""
        for r in ((x0, a, z0, z1), (b, x1, z0, z1), (a, b, z0, c), (a, b, d, z1)):
            if r[1] > r[0] + 1e-4 and r[3] > r[2] + 1e-4: self.box(paint, *r, y, depth)
    def frame(self, paint, a, b, c, d, w, y, depth=0.06): self.hole(paint, a, b, c, d, a + w, b - w, c + w, d - w, y, depth)
    def shape(self, paint, points, y=0.0, depth=0.05):
        """Flat shape with any outline (x, z)."""
        self.shapes.append((paint, points, y, depth))
    def disc(self, paint, x, z, r, y=0.0, depth=0.05, sides=28, squash=1.0):
        self.shape(paint, [(x + r * math.cos(2 * math.pi * k / sides) * squash, z + r * math.sin(2 * math.pi * k / sides)) for k in range(sides)], y, depth)
    def text(self, paint, words, x, z, height, width, y=0.0):
        c = bpy.data.curves.new("text", "FONT"); c.body = words; c.align_x = "CENTER"; c.align_y = "CENTER"; c.size = height * 1.45; c.extrude = 0.01
        if os.path.exists(FONT): c.font = bpy.data.fonts.load(FONT, check_existing=True)
        o = bpy.data.objects.new("text", c); c.materials.append(paint.m); bpy.context.collection.objects.link(o); bpy.context.view_layer.update()
        o.location = (x, y, z); o.rotation_euler = (math.pi / 2, 0, 0); o.scale = (min(1.0, width / max(0.01, o.dimensions.x)), 1, 1)
    def finish(self):
        for paint, points, y, depth in self.shapes:
            n = len(points); v = [(x, y, z) for x, z in points] + [(x, y + depth, z) for x, z in points]
            f = [tuple(range(n)), tuple(range(2 * n - 1, n - 1, -1))] + [(i, i + n, (i + 1) % n + n, (i + 1) % n) for i in range(n)]
            mesh = bpy.data.meshes.new(paint.m.name); mesh.from_pydata(v, [], f); mesh.materials.append(paint.m); mesh.validate(); mesh.update()
            bpy.context.collection.objects.link(bpy.data.objects.new(paint.m.name, mesh))
        for paint, boxes in self.boxes.items():
            v, f = [], []
            for x0, x1, y0, y1, z0, z1 in boxes:
                n = len(v); v += [(x, y, z) for x in (x0, x1) for y in (y0, y1) for z in (z0, z1)]
                f += [tuple(n + i for i in q) for q in ((0, 4, 5, 1), (2, 3, 7, 6), (0, 1, 3, 2), (4, 6, 7, 5), (1, 5, 7, 3), (0, 2, 6, 4))]
            mesh = bpy.data.meshes.new(paint.m.name); mesh.from_pydata(v, [], f); mesh.materials.append(paint.m)
            mesh.validate(); mesh.update()
            bpy.context.collection.objects.link(bpy.data.objects.new(paint.m.name, mesh))

GLASS = [(0.030, 0.038, 0.045), (0.042, 0.050, 0.056), (0.055, 0.060, 0.062), (0.024, 0.030, 0.038)]
class Rooms:
    """What is seen behind the glass: dark rooms, blinds and curtains. The same window looks the same in the repeated part."""
    def __init__(self, blinds=0.5, curtains=0.0, tint=(1, 1, 1)):
        self.blinds, self.curtains = blinds, curtains
        self.dark = [Paint("room%d" % i, [a * b for a, b in zip(c, tint)], stains=0, streaks=0, grain=0, glass=1, glow=g) for i, (c, g) in enumerate(zip(GLASS, (0.75, 0.95, 1.0, 0.85)))]
        self.blind = [Paint("blind%d" % i, c, "blind", 0, 0, 0, glass=0.55, glow=0.8) for i, c in enumerate(((0.50, 0.50, 0.48), (0.36, 0.37, 0.37)))]
        self.curtain = [Paint("curtain%d" % i, c, "curtain", 0, 0, 0, glass=0.5, glow=0.7) for i, c in enumerate(((0.52, 0.50, 0.45), (0.44, 0.38, 0.32), (0.33, 0.37, 0.42)))]
        self.lamp = Paint("lamp", (0.55, 0.52, 0.45), None, 0, 0, 0, glass=0.7, glow=1.0)
    def fill(self, wall, a, b, c, d, y, seed):
        r = random.Random(seed); wall.box(r.choice(self.dark), a, b, c, d, y, 0.02)
        if d - c > 1.0 and r.random() < 0.35: wall.box(self.lamp, a + (b - a) * 0.2, a + (b - a) * 0.5, d - 0.30, d - 0.25, y - 0.004, 0.01)
        if r.random() < self.blinds: wall.box(r.choice(self.blind), a, b, d - (d - c) * r.choice((0.2, 0.35, 0.5, 0.7, 1.0)), d, y - 0.008, 0.01)
        elif r.random() < self.curtains:
            p, w = r.choice(self.curtain), (b - a) * r.uniform(0.16, 0.42)
            wall.box(p, a, a + w, c, d, y - 0.008, 0.01)
            if r.random() < 0.7: wall.box(p, b - w * r.uniform(0.5, 1), b, c, d, y - 0.008, 0.01)

def modules(rows=range(-1, 5)):
    for i in range(-1, 5):
        for j in rows: yield i, j, i * BAY, j * FLOOR, (i % 4) * 31 + (j % 4) * 7

# ---- facades ----

def glass_blue(w):                                  # curtain wall: glass in front of every floor
    alu, dark = Paint("alu", (0.42, 0.44, 0.46), stains=0.04), Paint("spandrel", (0.055, 0.085, 0.115), stains=0.03, streaks=0.04, glass=0.75, glow=0.02)
    rooms = Rooms(0.40)
    for i, j, x, z, s in modules():
        for k in range(2):
            a, b = x + k * 1.6, x + (k + 1) * 1.6
            w.box(dark, a, b, z, z + 0.95, 0.03, 0.1); rooms.fill(w, a, b, z + 0.95, z + 3.2, 0.04, s * 2 + k)
            w.box(alu, a - 0.035, a + 0.035, z, z + 3.2, -0.11, 0.2)
        for h, t in ((0.0, 0.05), (0.95, 0.04)): w.box(alu, x, x + BAY, z + h - t, z + h + t, -0.05, 0.12)

def glass_fins(w):                                  # dark glass with horizontal sun shades
    fin, dark = Paint("fin", (0.60, 0.61, 0.61), stains=0.06, streaks=0), Paint("spandrel", (0.035, 0.038, 0.042), stains=0.02, streaks=0.05, glass=0.6, glow=0.02)
    post = Paint("post", (0.10, 0.10, 0.11), stains=0)
    rooms = Rooms(0.32, tint=(0.85, 0.85, 0.9))
    for i, j, x, z, s in modules():
        for k in range(2):
            a, b = x + k * 1.6, x + (k + 1) * 1.6
            rooms.fill(w, a, b, z + 0.65, z + 3.2, 0.06, s * 3 + k); w.box(dark, a, b, z, z + 0.65, 0.05, 0.1)
            w.box(post, a - 0.03, a + 0.03, z, z + 3.2, 0.0, 0.1)
        w.box(fin, x, x + BAY, z + 2.98, z + 3.10, -0.60, 0.7); w.box(fin, x, x + BAY, z + 0.62, z + 0.68, -0.22, 0.3)

def ribbon(w):                                      # white panels and long rows of windows
    panel, joint, frame = Paint("panel", (0.66, 0.66, 0.63), stains=0.10, streaks=0.22), Paint("joint", (0.20, 0.20, 0.20)), Paint("frame", (0.16, 0.17, 0.18), stains=0)
    rooms = Rooms(0.62)
    for i, j, x, z, s in modules():
        w.box(joint, x, x + BAY, z, z + 1.45, 0.02, 0.4)
        for k in range(2):
            a = x + k * 1.6; w.box(panel, a + 0.008, a + 1.592, z + 0.01, z + 0.715, 0, 0.2); w.box(panel, a + 0.008, a + 1.592, z + 0.735, z + 1.44, 0, 0.2)
            rooms.fill(w, a, a + 1.6, z + 1.45, z + 3.2, 0.20, s * 5 + k); w.box(frame, a - 0.035, a + 0.035, z + 1.45, z + 3.2, 0.12, 0.1)
        w.frame(frame, x - 0.05, x + BAY + 0.05, z + 1.45, z + 3.2, 0.05, 0.12); w.box(panel, x, x + BAY, z + 1.38, z + 1.47, -0.06, 0.2)

def concrete_grid(w):                               # deep concrete frames
    con, frame = Paint("concrete", (0.44, 0.42, 0.385), stains=0.22, streaks=0.34, grain=0.10), Paint("bronze", (0.075, 0.06, 0.05), stains=0)
    rooms = Rooms(0.45)
    for i, j, x, z, s in modules():
        w.hole(con, x, x + BAY, z, z + 3.2, x + 0.34, x + 2.86, z + 0.72, z + 2.98, 0, 0.6)
        w.box(con, x + 0.34, x + 2.86, z + 0.62, z + 0.74, 0.06, 0.4)
        rooms.fill(w, x + 0.34, x + 2.86, z + 0.72, z + 2.98, 0.46, s); w.frame(frame, x + 0.34, x + 2.86, z + 0.72, z + 2.98, 0.07, 0.40)
        w.box(frame, x + 1.57, x + 1.63, z + 0.72, z + 2.98, 0.40, 0.06); w.box(frame, x + 0.34, x + 2.86, z + 2.40, z + 2.45, 0.40, 0.06)
        w.box(con, x - 0.17, x + 0.17, z, z + 3.2, -0.14, 0.3)

def louvers(w):                                     # travertine piers, tall glass, upright metal blades
    stone, metal, frame = Paint("travertine", (0.56, 0.50, 0.40), stains=0.16, streaks=0.18, grain=0.08), Paint("blade", (0.50, 0.49, 0.46), stains=0.04), Paint("frame", (0.13, 0.13, 0.13), stains=0)
    joint = Paint("joint", (0.26, 0.23, 0.19), stains=0)
    rooms = Rooms(0.30)
    for i, j, x, z, s in modules():
        w.box(joint, x, x + 0.9, z, z + 3.2, 0.012, 0.5)
        for k in range(4): w.box(stone, x + 0.006, x + 0.894, z + k * 0.8 + 0.006, z + k * 0.8 + 0.794, 0, 0.3)
        w.box(frame, x + 0.9, x + BAY, z, z + 0.38, 0.22, 0.1); rooms.fill(w, x + 0.9, x + BAY, z + 0.38, z + 3.2, 0.28, s)
        for k in range(5): w.box(metal, x + 1.10 + k * 0.46, x + 1.16 + k * 0.46, z, z + 3.2, -0.12, 0.24)
        w.box(frame, x + 0.9, x + BAY, z + 0.36, z + 0.42, 0.18, 0.1)

def granite(w):                                     # polished stone with single windows
    stone, joint, frame = Paint("granite", (0.36, 0.30, 0.27), stains=0.08, streaks=0.14, grain=0.30), Paint("joint", (0.12, 0.10, 0.09), stains=0), Paint("frame", (0.50, 0.50, 0.49), stains=0)
    rooms = Rooms(0.55)
    for i, j, x, z, s in modules():
        w.hole(joint, x, x + BAY, z, z + 3.2, x + 0.8, x + 2.4, z + 0.8, z + 2.8, 0.01, 0.4)
        for a, b, c, d in ((0, 0.8, 0, 0.8), (0.8, 1.6, 0, 0.8), (1.6, 2.4, 0, 0.8), (2.4, 3.2, 0, 0.8), (0, 0.8, 0.8, 1.8), (0, 0.8, 1.8, 2.8), (2.4, 3.2, 0.8, 1.8), (2.4, 3.2, 1.8, 2.8), (0, 1.2, 2.8, 3.2), (1.2, 2.0, 2.8, 3.2), (2.0, 3.2, 2.8, 3.2)):
            w.box(stone, x + a + 0.006, x + b - 0.006, z + c + 0.006, z + d - 0.006, 0, 0.3)
        rooms.fill(w, x + 0.8, x + 2.4, z + 0.8, z + 2.8, 0.26, s); w.frame(frame, x + 0.8, x + 2.4, z + 0.8, z + 2.8, 0.05, 0.20); w.box(frame, x + 1.58, x + 1.62, z + 0.8, z + 2.8, 0.20, 0.05)
        w.box(stone, x + 0.72, x + 2.48, z + 0.70, z + 0.80, -0.08, 0.3)

def loggia_white(w):                                # white flats with recessed balconies
    white, slab, rail, frame = Paint("plaster", (0.72, 0.71, 0.67), stains=0.08, streaks=0.20), Paint("slab", (0.52, 0.51, 0.48), streaks=0.2), Paint("rail", (0.30, 0.38, 0.40), stains=0.02, streaks=0.03, glass=0.5), Paint("frame", (0.28, 0.29, 0.30), stains=0)
    back, metal = Paint("back", (0.50, 0.48, 0.44), stains=0.05), Paint("metal", (0.55, 0.56, 0.56), stains=0)
    rooms = Rooms(0.25, 0.8)
    for i, j, x, z, s in modules():
        if i % 2 == 0:                              # balcony
            w.hole(white, x, x + BAY, z, z + 3.2, x + 0.14, x + BAY, z + 0.18, z + 2.92, 0, 0.9)
            w.box(back, x, x + BAY, z, z + 3.2, 1.0, 0.1); w.box(slab, x + 0.1, x + BAY, z, z + 0.18, -0.10, 1.2)
            rooms.fill(w, x + 0.5, x + 2.9, z + 0.2, z + 2.6, 0.96, s); w.frame(frame, x + 0.5, x + 2.9, z + 0.2, z + 2.6, 0.06, 0.92); w.box(frame, x + 1.67, x + 1.73, z + 0.2, z + 2.6, 0.92, 0.06)
            w.box(rail, x + 0.14, x + BAY, z + 0.20, z + 1.18, -0.04, 0.03); w.box(metal, x + 0.14, x + BAY, z + 1.17, z + 1.23, -0.07, 0.08)
        else:
            w.hole(white, x, x + BAY, z, z + 3.2, x + 0.75, x + 2.35, z + 0.95, z + 2.65, 0, 0.5)
            rooms.fill(w, x + 0.75, x + 2.35, z + 0.95, z + 2.65, 0.17, s); w.frame(frame, x + 0.75, x + 2.35, z + 0.95, z + 2.65, 0.06, 0.12); w.box(frame, x + 1.52, x + 1.58, z + 0.95, z + 2.65, 0.12, 0.05)
            w.box(metal, x + 0.70, x + 2.40, z + 0.90, z + 0.95, -0.05, 0.2)

def window(w, x, z, a, b, c, d, wall, frame, sill, rooms, s, deep=0.16, cross=True):
    w.hole(wall, x, x + BAY, z, z + 3.2, x + a, x + b, z + c, z + d, 0, 0.5)
    rooms.fill(w, x + a, x + b, z + c, z + d, deep + 0.04, s); w.frame(frame, x + a, x + b, z + c, z + d, 0.065, deep)
    m = x + (a + b) / 2
    w.box(frame, m - 0.04, m + 0.04, z + c, z + d, deep, 0.05)
    if cross: w.box(frame, x + a, x + b, z + d - 0.50, z + d - 0.44, deep, 0.05)
    if sill: w.box(sill, x + a - 0.08, x + b + 0.08, z + c - 0.10, z + c, -0.07, 0.3)

def conditioner(w, body, dark, x, z):
    w.box(body, x, x + 0.85, z, z + 0.58, -0.34, 0.3); w.box(dark, x + 0.10, x + 0.52, z + 0.08, z + 0.50, -0.35, 0.02)

def brick(w):
    wall, frame, sill = Paint("brick", (0.36, 0.155, 0.095), "brick", 0.14, 0.12, 0, second=(0.24, 0.10, 0.07)), Paint("frame", (0.70, 0.70, 0.67), stains=0.03), Paint("sill", (0.54, 0.52, 0.47), streaks=0.25)
    body, dark = Paint("unit", (0.60, 0.60, 0.57)), Paint("fan", (0.10, 0.10, 0.10))
    rooms = Rooms(0.35, 0.8)
    for i, j, x, z, s in modules():
        window(w, x, z, 0.90, 2.30, 0.95, 2.70, wall, frame, sill, rooms, s); w.box(sill, x + 0.78, x + 2.42, z + 2.70, z + 2.92, -0.015, 0.2)
        if s % 5 == 2: conditioner(w, body, dark, x + 1.2, z + 0.14)
        w.box(sill, x, x + BAY, z - 0.05, z + 0.03, -0.02, 0.2)

def panel_flats(w):                                 # flats made of concrete panels
    wall, joint, frame, sill = Paint("panel", (0.50, 0.475, 0.42), stains=0.22, streaks=0.30, grain=0.08), Paint("joint", (0.17, 0.16, 0.15), stains=0), Paint("frame", (0.66, 0.66, 0.63), stains=0.04), Paint("sill", (0.42, 0.43, 0.43))
    body, dark = Paint("unit", (0.60, 0.60, 0.57)), Paint("fan", (0.10, 0.10, 0.10))
    front = [Paint("front%d" % k, c, stains=0.12, streaks=0.18) for k, c in enumerate(((0.34, 0.42, 0.44), (0.52, 0.36, 0.22), (0.55, 0.52, 0.42), (0.34, 0.42, 0.44)))]
    back = Paint("back", (0.36, 0.34, 0.30))
    rooms = Rooms(0.25, 0.9)
    for i, j, x, z, s in modules():
        if i % 4 == 2:
            w.box(back, x, x + BAY, z, z + 3.2, 0.9, 0.1); w.hole(wall, x, x + BAY, z, z + 3.2, x + 0.12, x + 3.08, z + 0.1, z + 3.0, 0, 0.9)
            rooms.fill(w, x + 0.4, x + 2.8, z + 0.9, z + 2.6, 0.86, s); w.frame(frame, x + 0.4, x + 2.8, z + 0.9, z + 2.6, 0.07, 0.8); w.box(front[j % 4], x + 0.12, x + 3.08, z + 0.1, z + 1.15, -0.06, 0.08)
            if j % 4 == 1: rooms.fill(w, x + 0.12, x + 3.08, z + 1.15, z + 3.0, 0.02, s + 5); w.frame(frame, x + 0.12, x + 3.08, z + 1.15, z + 3.0, 0.06, -0.02); w.box(frame, x + 1.1, x + 1.16, z + 1.15, z + 3.0, -0.02, 0.05); w.box(frame, x + 2.1, x + 2.16, z + 1.15, z + 3.0, -0.02, 0.05)
        else:
            window(w, x, z, 0.75, 2.45, 0.95, 2.45, wall, frame, sill, rooms, s, 0.13, False)
            if s % 7 in (1, 3): conditioner(w, body, dark, x + 2.0, z + 0.2)
        w.box(joint, x - 0.012, x + 0.012, z, z + 3.2, -0.002, 0.1); w.box(joint, x, x + BAY, z - 0.012, z + 0.012, -0.002, 0.1)

def timber(w):                                      # dark flats with wooden panels
    wall, wood, frame, rail = Paint("dark", (0.105, 0.108, 0.112), stains=0.05, streaks=0.08), Paint("wood", (0.40, 0.235, 0.115), "slats", 0.10, 0.22), Paint("frame", (0.05, 0.05, 0.05), stains=0), Paint("rail", (0.30, 0.30, 0.30), stains=0)
    rooms = Rooms(0.2, 0.7)
    for i, j, x, z, s in modules():
        flip = (i + j) % 2 == 0; a = 0.35 if flip else 1.35; b = a + 1.5
        w.hole(wall, x, x + BAY, z, z + 3.2, x + a, x + b, z + 0.25, z + 2.85, 0, 0.5)
        rooms.fill(w, x + a, x + b, z + 0.25, z + 2.85, 0.24, s); w.frame(frame, x + a, x + b, z + 0.25, z + 2.85, 0.06, 0.20); w.box(frame, x + a + 0.72, x + a + 0.78, z + 0.25, z + 2.85, 0.20, 0.05)
        c = x + b + 0.08 if flip else x + a - 1.18; w.box(wood, c, c + 1.1, z + 0.25, z + 2.85, -0.03, 0.2)
        for k in range(16): w.box(rail, x + a + k * 0.1, x + a + 0.018 + k * 0.1, z + 0.32, z + 1.28, -0.05, 0.02)
        w.box(rail, x + a - 0.03, x + b + 0.03, z + 1.26, z + 1.31, -0.07, 0.05); w.box(frame, x, x + BAY, z - 0.03, z + 0.03, 0.0, 0.1)

def stucco(w):                                      # old town house
    wall, trim, frame, shut = Paint("ochre", (0.62, 0.45, 0.24), stains=0.16, streaks=0.22), Paint("trim", (0.68, 0.64, 0.55), stains=0.12, streaks=0.22), Paint("frame", (0.66, 0.66, 0.62), stains=0), Paint("shutter", (0.105, 0.19, 0.15), "blind", 0.08, 0.1)
    rooms = Rooms(0.15, 0.9)
    for i, j, x, z, s in modules():
        window(w, x, z, 1.0, 2.2, 0.75, 2.65, wall, frame, trim, rooms, s, 0.22)
        w.frame(trim, x + 0.84, x + 2.36, z + 0.62, z + 2.80, 0.16, -0.05, 0.2); w.box(trim, x + 0.74, x + 2.46, z + 2.80, z + 2.94, -0.17, 0.3)
        if s % 6: w.box(shut, x + 0.22, x + 0.82, z + 0.75, z + 2.65, -0.06, 0.05); w.box(shut, x + 2.38, x + 2.98, z + 0.75, z + 2.65, -0.06, 0.05)
        w.box(trim, x, x + BAY, z - 0.08, z + 0.10, -0.06, 0.2)

def loft(w):                                        # old factory with steel windows
    wall, steel, sill = Paint("brick", (0.31, 0.17, 0.12), "brick", 0.26, 0.24, 0, second=(0.20, 0.10, 0.075)), Paint("steel", (0.07, 0.085, 0.08), stains=0), Paint("sill", (0.47, 0.44, 0.39), streaks=0.3)
    rooms = Rooms(0.12)
    for i, j, x, z, s in modules():
        w.hole(wall, x, x + BAY, z, z + 3.2, x + 0.45, x + 2.75, z + 0.65, z + 2.85, 0, 0.6)
        rooms.fill(w, x + 0.45, x + 2.75, z + 0.65, z + 2.85, 0.30, s)
        for k in range(6): w.box(steel, x + 0.45 + k * 0.46 - 0.02, x + 0.47 + k * 0.46, z + 0.65, z + 2.85, 0.26, 0.04)
        for k in range(5): w.box(steel, x + 0.45, x + 2.75, z + 0.65 + k * 0.55 - 0.02, z + 0.67 + k * 0.55, 0.26, 0.04)
        w.box(sill, x + 0.38, x + 2.82, z + 0.52, z + 0.65, -0.08, 0.3); w.box(wall, x + 0.38, x + 2.82, z + 2.85, z + 3.08, -0.03, 0.2); w.box(wall, x - 0.22, x + 0.22, z, z + 3.2, -0.12, 0.3)

FACADES = dict(GlassBlue=glass_blue, GlassFins=glass_fins, Ribbon=ribbon, ConcreteGrid=concrete_grid, Louvers=louvers, Granite=granite,
    LoggiaWhite=loggia_white, Brick=brick, PanelFlats=panel_flats, Timber=timber, Stucco=stucco, Loft=loft)

# ---- ground floors, 12.8 x 4 m ----

class Street:
    """What all ground floors share."""
    def __init__(self):
        self.stone, self.frame, self.dark = Paint("stone", (0.40, 0.385, 0.35), stains=0.2, streaks=0.25), Paint("frame", (0.09, 0.09, 0.095), stains=0), Paint("dark", (0.045, 0.045, 0.05), stains=0)
        self.metal, self.white = Paint("metal", (0.52, 0.53, 0.53), stains=0.08), Paint("white", (0.74, 0.73, 0.70), stains=0.05)
        self.warm = Paint("shop", (0.33, 0.25, 0.16), None, 0.25, 0, 0, glass=0.55, glow=1.0); self.cool = Paint("shop2", (0.22, 0.24, 0.25), None, 0.25, 0, 0, glass=0.6, glow=1.0)
        self.goods = [Paint("goods%d" % i, c, stains=0, streaks=0, grain=0, glass=0.4, glow=0.9) for i, c in enumerate(((0.45, 0.12, 0.08), (0.12, 0.22, 0.34), (0.50, 0.42, 0.20), (0.16, 0.28, 0.14), (0.55, 0.52, 0.48)))]
    def window(self, w, a, b, c, d, seed, warm=True):
        r = random.Random(seed); w.box(self.warm if warm else self.cool, a, b, c, d, 0.35, 0.02)
        x = a + 0.12
        while x < b - 0.25:                         # goods and people behind the glass
            n = r.uniform(0.15, 0.55); h = r.uniform(0.3, 1.25); w.box(r.choice(self.goods), x, min(b - 0.08, x + n), c, min(d, c + h), 0.33, 0.015); x += n + r.uniform(0.08, 0.5)
        w.frame(self.frame, a, b, c, d, 0.06, 0.22)
    def door(self, w, a, b, d, warm=True):
        w.box(self.warm if warm else self.cool, a, b, 0, d, 0.35, 0.02); w.frame(self.frame, a, b, -0.05, d, 0.07, 0.20); m = (a + b) / 2
        if b - a > 1.3: w.box(self.frame, m - 0.05, m + 0.05, 0, d, 0.20, 0.05)
        w.box(self.metal, m + 0.10, m + 0.14, 0.9, 1.5, 0.12, 0.03)

def shops_small(w):
    s = Street(); signs = (("BAKERY", (0.30, 0.13, 0.05)), ("BOOKS", (0.05, 0.13, 0.19)), ("PHARMACY", (0.03, 0.21, 0.09)), ("FLOWERS", (0.24, 0.05, 0.11)))
    lit = Paint("letters", (0.78, 0.76, 0.70), stains=0, glow=1.0)
    for i in range(-1, 5):
        x, (name, c) = i * BAY, signs[i % 4]
        board = Paint(name.lower(), c, stains=0.04, glow=0.25)
        w.box(s.stone, x - 0.18, x + 0.18, 0, 4, -0.04, 0.5); w.box(s.stone, x, x + BAY, 3.78, 4.0, -0.08, 0.5); w.box(s.dark, x, x + BAY, 0, 4, 0.40, 0.1)
        w.box(board, x + 0.18, x + 3.02, 3.02, 3.78, 0.02, 0.4); w.text(lit, name, x + 1.6, 3.40, 0.40, 2.4, 0.0)
        s.window(w, x + 0.18, x + 2.02, 0.42, 3.02, i % 4 * 3 + 1, i % 2 == 0); w.box(s.stone, x + 0.18, x + 2.02, 0, 0.42, 0.10, 0.3); s.door(w, x + 2.02, x + 3.02, 3.02, i % 2 == 0)
        if i % 4 in (0, 3):
            a, b = Paint("stripe", (0.70, 0.68, 0.62), stains=0.08), Paint("stripe2", [k * 1.7 for k in c], stains=0.08)
            for k in range(8): w.box(a if k % 2 else b, x + 0.12 + k * 0.37, x + 0.49 + k * 0.37, 2.62, 3.05, -0.9, 1.0)

def shops_large(w):
    s = Street(); lit = Paint("letters", (0.78, 0.77, 0.74), stains=0, glow=1.0)
    for i in range(-1, 3):
        x, market = i * 6.4, i % 2 == 0
        board = Paint("board%d" % i, (0.05, 0.20, 0.07) if market else (0.26, 0.05, 0.035), stains=0.04, glow=0.35)
        w.box(s.white, x, x + 6.4, 3.72, 4.0, -0.05, 0.5); w.box(board, x + 0.1, x + 6.3, 2.95, 3.72, -0.10, 0.5); w.text(lit, "MARKET" if market else "RESTAURANT", x + 3.2, 3.33, 0.46, 4.6, -0.12)
        w.box(s.dark, x, x + 6.4, 0, 3, 0.42, 0.1)
        for k in range(4):
            a = x + 0.2 + k * 1.5
            if k == 1: s.door(w, a, a + 1.5, 2.95, True)
            else: s.window(w, a, a + 1.5, 0.12, 2.95, i % 2 * 7 + k, True)
        w.box(s.white, x - 0.2, x + 0.2, 0, 2.95, 0.05, 0.4); w.box(s.stone, x, x + 6.4, 0, 0.12, 0.08, 0.3)

def lobby(w):
    s = Street(); stone = Paint("column", (0.34, 0.33, 0.315), stains=0.06, streaks=0.05, grain=0.2); rooms = Rooms(0)
    glow = Paint("hall", (0.16, 0.135, 0.10), stains=0.2, streaks=0, glass=0.8, glow=0.9)
    for i in range(-1, 5):
        x = i * BAY; w.box(stone, x - 0.28, x + 0.28, 0, 4, -0.25, 0.6); w.box(s.metal, x, x + BAY, 3.62, 4, -0.10, 0.5)
        for k in range(2):
            a = x + 0.28 + k * 1.32; w.box(glow if i % 4 in (1, 2) else rooms.dark[(i + k) % 4], a, a + 1.32, 0, 3.62, 0.34, 0.02); w.frame(s.metal, a, a + 1.32, 0, 3.62, 0.035, 0.25)
        if i % 4 == 1: s.door(w, x + 0.6, x + 2.6, 2.5); w.box(s.metal, x + 0.4, x + 2.8, 2.5, 2.62, -0.8, 1.0)
        w.box(s.metal, x, x + BAY, 2.60, 2.66, 0.2, 0.1)

def homes(w):
    s = Street(); base = Paint("base", (0.35, 0.335, 0.30), stains=0.2, streaks=0.3); wood = Paint("door", (0.22, 0.115, 0.055), "slats"); lamp = Paint("lamp", (0.75, 0.70, 0.55), stains=0, glow=1.0)
    rooms = Rooms(0.4, 0.8); body, dark = Paint("unit", (0.60, 0.60, 0.57)), Paint("fan", (0.10, 0.10, 0.10))
    for i in range(-1, 5):
        x = i * BAY
        if i % 4 == 1:
            w.hole(base, x, x + BAY, 0, 4, x + 0.7, x + 2.5, 0, 2.7, 0, 0.5); w.box(wood, x + 0.7, x + 1.7, 0, 2.4, 0.25, 0.1); rooms.fill(w, x + 1.7, x + 2.5, 0, 2.7, 0.26, 3); w.box(rooms.dark[0], x + 0.7, x + 1.7, 2.4, 2.7, 0.26, 0.02)
            w.frame(s.frame, x + 0.7, x + 2.5, -0.1, 2.7, 0.06, 0.18); w.box(s.metal, x + 0.4, x + 2.8, 2.82, 2.94, -0.9, 1.0); w.box(lamp, x + 1.45, x + 1.75, 2.74, 2.80, -0.3, 0.2)
        else:
            w.hole(base, x, x + BAY, 0, 4, x + 0.8, x + 2.4, 1.3, 3.1, 0, 0.5); rooms.fill(w, x + 0.8, x + 2.4, 1.3, 3.1, 0.2, i % 4 * 5); w.frame(s.white, x + 0.8, x + 2.4, 1.3, 3.1, 0.07, 0.14); w.box(s.white, x + 1.56, x + 1.64, 1.3, 3.1, 0.14, 0.05)
            w.box(s.stone, x + 0.7, x + 2.5, 1.18, 1.3, -0.07, 0.3)
            if i % 4 == 3: conditioner(w, body, dark, x + 1.1, 0.35)
        w.box(s.stone, x, x + BAY, 3.74, 4.0, -0.08, 0.3); w.box(s.stone, x, x + BAY, 0, 0.28, -0.05, 0.3)

def service(w):
    s = Street(); wall = Paint("concrete", (0.40, 0.39, 0.36), stains=0.25, streaks=0.35); door = Paint("roller", (0.42, 0.44, 0.45), "ribs", 0.15, 0.25); yellow = Paint("yellow", (0.62, 0.42, 0.04), stains=0.15); fan = Paint("louver", (0.24, 0.25, 0.25), "ribs")
    for i in range(-1, 3):
        x = i * 6.4
        w.hole(wall, x, x + 6.4, 0, 4, x + 0.5, x + 4.1, 0, 3.1, 0, 0.5); w.box(door, x + 0.5, x + 4.1, 0, 3.1, 0.25, 0.05)
        for a in (x + 0.38, x + 4.1): w.box(yellow, a, a + 0.12, 0, 1.1, -0.12, 0.2)
        w.box(s.metal, x + 4.6, x + 5.6, 0, 2.2, -0.02, 0.1); w.box(s.frame, x + 5.36, x + 5.46, 1.0, 1.06, -0.06, 0.05); w.box(fan, x + 4.5, x + 6.0, 2.6, 3.4, -0.04, 0.1); w.box(wall, x, x + 6.4, 3.82, 4.0, -0.06, 0.3)

def arcade(w):
    s = Street(); pillar = Paint("pillar", (0.50, 0.46, 0.38), stains=0.16, streaks=0.2); lamp = Paint("lamp", (0.75, 0.70, 0.55), stains=0, glow=1.0)
    for i in range(-1, 5):
        x = i * BAY; s.window(w, x, x + BAY, 0.3, 3.4, i % 4 * 11, i % 2 == 1); w.box(s.dark, x, x + BAY, 0, 0.3, 0.3, 0.1); w.box(s.dark, x, x + BAY, 0, 4, 1.6, 0.1)
        w.box(pillar, x - 0.32, x + 0.32, 0, 4, -1.6, 0.6); w.box(pillar, x - 0.40, x + 0.40, 0, 0.35, -1.7, 0.8); w.box(pillar, x, x + BAY, 3.30, 4, -1.6, 0.6); w.box(lamp, x + 1.45, x + 1.75, 3.22, 3.28, -1.2, 0.2)

# ---- blank walls, 6.4 x 6.4 m ----

def wall_concrete(w):
    con, joint = Paint("concrete", (0.43, 0.42, 0.39), stains=0.28, streaks=0.40, grain=0.10), Paint("joint", (0.20, 0.19, 0.18), stains=0)
    w.box(joint, -1, 8, -1, 8, 0.012, 0.1)
    for i in range(-1, 5):
        for j in range(-1, 3):
            x, z = i * 1.6, j * 3.2; w.box(con, x + 0.008, x + 1.592, z + 0.008, z + 3.192, 0, 0.1)
            for a in (0.4, 1.2):
                for b in (0.6, 1.6, 2.6): w.disc(joint, x + a, z + b, 0.03, -0.002, 0.01, 10)
def wall_plaster(w): w.box(Paint("plaster", (0.64, 0.62, 0.56), stains=0.20, streaks=0.36, grain=0.04), -1, 8, -1, 8)
def wall_brick(w): w.box(Paint("brick", (0.36, 0.17, 0.11), "brick", 0.24, 0.30, 0, second=(0.24, 0.11, 0.08)), -1, 8, -1, 8)
def wall_metal(w):
    sheet, joint = Paint("sheet", (0.54, 0.56, 0.57), "slats", 0.10, 0.34), Paint("joint", (0.25, 0.26, 0.27), stains=0)
    w.box(sheet, -1, 8, -1, 8)
    for j in range(0, 3): w.box(joint, -1, 8, j * 3.2 - 0.02, j * 3.2 + 0.02, -0.01, 0.1)

# ---- roof equipment, balcony fronts, signs ----

def rail_glass(w):
    g, m = Paint("glass", (0.27, 0.35, 0.37), stains=0.03, streaks=0.06, glass=0.6), Paint("metal", (0.55, 0.56, 0.56), stains=0)
    w.box(g, -0.1, 4.1, 0.1, 1.05); w.box(m, -0.1, 4.1, 1.03, 1.1, -0.04); w.box(m, -0.1, 4.1, 0.0, 0.12, -0.03)
    for k in range(5): w.box(m, k - 0.02, k + 0.02, 0, 1.1, -0.02)
def rail_white(w):
    p, m = Paint("panel", (0.68, 0.67, 0.62), stains=0.12, streaks=0.30), Paint("metal", (0.40, 0.41, 0.41), stains=0)
    w.box(p, -0.1, 4.1, 0, 1.0); w.box(m, -0.1, 4.1, 1.0, 1.1, -0.04)
def rail_bars(w):
    back, m = Paint("shade", (0.13, 0.125, 0.12), stains=0.1), Paint("metal", (0.30, 0.31, 0.31), stains=0)
    w.box(back, -0.1, 4.1, 0, 1.1, 0.5); w.box(m, -0.1, 4.1, 1.03, 1.1, -0.03, 0.1); w.box(m, -0.1, 4.1, 0.04, 0.10, 0, 0.1); w.box(Paint("slab", (0.45, 0.44, 0.40), streaks=0.3), -0.1, 4.1, 0, 0.05, -0.05)
    for k in range(40): w.box(m, k * 0.1 - 0.012, k * 0.1 + 0.012, 0, 1.1, 0, 0.05)
def unit_side(w):
    p, d = Paint("unit", (0.56, 0.57, 0.55), stains=0.12, streaks=0.36), Paint("grille", (0.17, 0.175, 0.18), "ribs", 0.1, 0.1)
    w.box(d, -0.1, 3.1, -0.1, 1.6, 0.05)
    w.hole(p, -0.1, 3.1, -0.1, 1.6, 0.15, 1.35, 0.35, 1.30, 0, 0.1); w.box(p, 1.55, 2.95, 0.15, 1.40, -0.03, 0.1); w.box(d, 2.05, 2.10, 0.15, 1.40, -0.035, 0.01); w.box(d, 2.75, 2.80, 0.7, 0.9, -0.05, 0.03)
def unit_top(w):
    p, d, m = Paint("unit", (0.50, 0.51, 0.50), stains=0.26, streaks=0), Paint("hole", (0.045, 0.045, 0.05), stains=0), Paint("blade", (0.30, 0.31, 0.32), stains=0)
    w.box(p, -0.1, 3.1, -0.1, 1.6)
    for x in (0.78, 2.22):
        w.disc(m, x, 0.75, 0.62, -0.06, 0.05); w.disc(d, x, 0.75, 0.54, -0.07, 0.02)
        for k in range(6):
            a = k * math.pi / 3; c, n = math.cos(a), math.sin(a); w.shape(m, [(x + c * 0.08 - n * 0.05, 0.75 + n * 0.08 + c * 0.05), (x + c * 0.08 + n * 0.05, 0.75 + n * 0.08 - c * 0.05), (x + c * 0.5 + n * 0.12, 0.75 + n * 0.5 - c * 0.12), (x + c * 0.5 - n * 0.06, 0.75 + n * 0.5 + c * 0.06)], -0.08, 0.005)
        w.disc(m, x, 0.75, 0.11, -0.10, 0.02)
        for r in (0.22, 0.38, 0.54):
            for k in range(24): a = k * math.pi / 12; w.disc(m, x + r * math.cos(a), 0.75 + r * math.sin(a), 0.014, -0.11, 0.004, 6)
def louver(w): w.box(Paint("louver", (0.32, 0.33, 0.33), "ribs", 0.14, 0.2), -0.1, 1.7, -0.1, 1.7); w.frame(Paint("frame", (0.42, 0.43, 0.43)), 0, 1.6, 0, 1.6, 0.08, -0.04)
def roof_door(w):
    wall, door, dark = Paint("wall", (0.46, 0.45, 0.42), stains=0.22, streaks=0.36), Paint("door", (0.30, 0.33, 0.34), stains=0.15, streaks=0.2), Paint("dark", (0.05, 0.05, 0.05), stains=0)
    w.hole(wall, -0.1, 2.5, -0.1, 2.5, 0.75, 1.65, 0, 2.05); w.box(door, 0.75, 1.65, 0, 2.05, 0.10); w.box(dark, 1.50, 1.58, 0.95, 1.03, 0.05, 0.04); w.box(wall, 0.6, 1.8, 2.05, 2.15, -0.25); w.box(Paint("lamp", (0.75, 0.7, 0.6), glow=1.0, stains=0), 1.1, 1.3, 2.2, 2.3, -0.08)
def solar(w):
    cell, line, m = Paint("cell", (0.016, 0.026, 0.060), stains=0.03, streaks=0, glass=0.45), Paint("line", (0.16, 0.19, 0.24), stains=0), Paint("frame", (0.55, 0.56, 0.57), stains=0)
    w.box(cell, -0.1, 3.1, -0.1, 1.6)
    for k in range(19): w.box(line, k / 6 - 0.004, k / 6 + 0.004, -0.1, 1.6, -0.003, 0.01)
    for k in range(10): w.box(line, -0.1, 3.1, k / 6 - 0.004, k / 6 + 0.004, -0.003, 0.01)
    for k in range(4): w.box(m, k - 0.02, k + 0.02, -0.1, 1.6, -0.02)
    for k in (0, 1.5): w.box(m, -0.1, 3.1, k - 0.02, k + 0.02, -0.02)
def skylight(w):
    g, m = Paint("glass", (0.20, 0.27, 0.30), stains=0.12, streaks=0.1, glass=0.8, glow=0.7), Paint("frame", (0.58, 0.59, 0.59), stains=0.05); w.box(g, -0.1, 1.7, -0.1, 1.7)
    for k in range(3): w.box(m, k * 0.8 - 0.03, k * 0.8 + 0.03, -0.1, 1.7, -0.03); w.box(m, -0.1, 1.7, k * 0.8 - 0.03, k * 0.8 + 0.03, -0.03)
def planks(w):
    p, d = Paint("wood", (0.33, 0.215, 0.13), stains=0.2, streaks=0.2, grain=0.2), Paint("gap", (0.05, 0.035, 0.025), stains=0); w.box(d, -0.1, 1.7, -0.1, 1.7, 0.02)
    for k in range(-1, 12): w.box(p, -0.1, 1.7, k * 0.1455 + 0.006, k * 0.1455 + 0.139, 0, 0.02 + 0.002 * (k % 3))
def container(w):
    p, d = Paint("steel", (0.62, 0.62, 0.60), "slats", 0.14, 0.32), Paint("edge", (0.48, 0.48, 0.47), stains=0.1); w.box(p, -0.1, 6.1, -0.1, 2.6, 0.03); w.frame(d, 0, 6, 0, 2.5, 0.12, -0.02)
def sign(words, back, front=(0.80, 0.78, 0.72)):
    def make(w): w.box(Paint("back", back, stains=0.05, streaks=0.08, glow=0.35), -0.1, 4.9, -0.1, 1.1); w.text(Paint("letters", front, stains=0, glow=1.0), words, 2.4, 0.5, 0.56, 4.2, -0.02)
    return make
def colours(w):
    """Plain colours for small parts, 8 x 2 fields of 0.4 m."""
    for k, (c, g, n) in enumerate((((0.72, 0.72, 0.70), 0, 0), ((0.50, 0.50, 0.49), 0, 0), ((0.29, 0.29, 0.29), 0, 0), ((0.10, 0.10, 0.10), 0, 0), ((0.022, 0.022, 0.024), 0, 0), ((0.44, 0.46, 0.47), 0.15, 0), ((0.05, 0.065, 0.075), 0.9, 0), ((0.80, 0.78, 0.70), 0, 1.0),
            ((0.50, 0.035, 0.025), 0, 0.9), ((0.60, 0.40, 0.03), 0, 0), ((0.055, 0.16, 0.05), 0, 0), ((0.04, 0.12, 0.30), 0, 0), ((0.30, 0.175, 0.09), 0, 0), ((0.45, 0.40, 0.32), 0, 0), ((0.36, 0.14, 0.085), 0, 0), ((0.60, 0.22, 0.04), 0, 0))):
        x, z = k % 8 * 0.4, k // 8 * 0.4; w.box(Paint("c%d" % k, c, None, 0.05, 0, 0.03, glass=g, glow=n), x - (0.1 if k % 8 == 0 else 0), x + (0.5 if k % 8 == 7 else 0.4), z - (0.1 if k < 8 else 0), z + (0.5 if k > 7 else 0.4))
def bus_poster(w):
    w.box(Paint("back", (0.70, 0.66, 0.55), stains=0, glow=0.8), -0.1, 1.3, -0.1, 1.9); w.disc(Paint("sun", (0.75, 0.30, 0.05), stains=0, glow=0.9), 0.6, 1.15, 0.36, -0.01, 0.01); w.shape(Paint("hill", (0.05, 0.16, 0.13), stains=0, glow=0.6), [(-0.1, -0.1), (1.3, -0.1), (1.3, 0.75), (0.85, 1.0), (0.5, 0.7), (0.2, 0.85), (-0.1, 0.55)], -0.02, 0.01)

# ---- cars. White paint, so every car can get its own colour ----

class Car:
    def __init__(self):
        self.p, self.g, self.k = Paint("paint", (0.80, 0.80, 0.80), None, 0.03, 0.02, 0, glass=0.10), Paint("glass", (0.028, 0.034, 0.040), None, 0, 0, 0, glass=0.8), Paint("black", (0.020, 0.020, 0.022), None, 0, 0, 0)
        self.l, self.r, self.m = Paint("light", (0.78, 0.79, 0.80), None, 0, 0, 0, glow=1.0), Paint("tail", (0.42, 0.015, 0.012), None, 0, 0, 0, glow=0.8), Paint("rim", (0.42, 0.43, 0.44), None, 0, 0, 0)
        self.s, self.o = Paint("line", (0.16, 0.16, 0.17), None, 0, 0, 0), Paint("under", (0.010, 0.010, 0.010), None, 0, 0, 0)
    def wheel(self, w, x, r):
        w.disc(self.k, x, r, r * 1.13, -0.02, 0.02); w.disc(self.k, x, r, r, -0.08, 0.05); w.disc(self.m, x, r, r * 0.64, -0.09, 0.02); w.disc(self.k, x, r, r * 0.52, -0.095, 0.008)
        for k in range(5): a = k * 1.2566 + 0.3; c, n = math.cos(a), math.sin(a); w.shape(self.m, [(x - n * 0.035, r + c * 0.035), (x + n * 0.035, r - c * 0.035), (x + c * r * 0.6 + n * 0.03, r + n * r * 0.6 - c * 0.03), (x + c * r * 0.6 - n * 0.03, r + n * r * 0.6 + c * 0.03)], -0.10, 0.004)
    def side(self, body, windows, wheels, r, lines, length):
        def make(w):
            w.box(self.o, -0.3, length + 0.3, -0.3, 3.5, 0.2, 0.1); w.shape(self.p, body, 0, 0.1)
            for g in windows: w.shape(self.g, g, -0.012, 0.01)
            for x in wheels: self.wheel(w, x, r)
            for x, a, b in lines: w.box(self.s, x - 0.008, x + 0.008, a, b, -0.006, 0.01)
            for x, a, b in lines[1:]: w.box(self.s, x - 0.32, x - 0.16, b - 0.10, b - 0.06, -0.02, 0.02)
            top = max(z for x, z in body if x < 0.6); w.box(self.r, -0.05, 0.16, top - 0.34, top - 0.18, -0.008, 0.02); w.box(self.l, length - 0.30, length + 0.05, 0.56, 0.68, -0.008, 0.02)
        return make

SEDAN = [(0.04, 0.34), (0.0, 0.62), (0.05, 0.92), (0.50, 0.98), (1.20, 1.40), (2.45, 1.43), (3.20, 1.00), (4.15, 0.84), (4.46, 0.62), (4.42, 0.30), (3.9, 0.22), (0.5, 0.22)]
HATCH = [(0.05, 0.36), (0.0, 0.70), (0.08, 1.06), (0.55, 1.58), (2.45, 1.62), (3.10, 1.14), (3.92, 0.98), (4.18, 0.72), (4.15, 0.32), (3.6, 0.24), (0.5, 0.24)]
VAN = [(0.02, 0.42), (0.0, 1.10), (0.08, 2.18), (0.40, 2.28), (4.00, 2.28), (4.80, 1.42), (5.42, 1.20), (5.50, 0.80), (5.46, 0.36), (4.9, 0.28), (0.5, 0.28)]
def _car(kind):
    c = Car()
    if kind == "sedan": return c.side(SEDAN, [[(0.82, 1.00), (1.28, 1.33), (1.74, 1.35), (1.74, 1.00)], [(1.82, 1.00), (1.82, 1.35), (2.42, 1.35), (2.98, 1.00)]], (0.86, 3.62), 0.33, [(1.10, 0.36, 0.96), (1.78, 0.30, 0.98), (2.86, 0.30, 0.98)], 4.46)
    if kind == "hatch": return c.side(HATCH, [[(0.40, 1.16), (0.70, 1.50), (1.50, 1.53), (1.50, 1.16)], [(1.58, 1.16), (1.58, 1.53), (2.40, 1.53), (2.90, 1.16)]], (0.80, 3.38), 0.36, [(1.00, 0.36, 1.12), (1.54, 0.30, 1.14), (2.74, 0.30, 1.14)], 4.18)
    return c.side(VAN, [[(3.30, 1.40), (3.30, 2.02), (3.96, 2.02), (4.55, 1.42)]], (1.00, 4.50), 0.37, [(0.10, 0.4, 2.1), (2.10, 0.34, 2.10), (3.20, 0.34, 2.10), (4.40, 0.34, 1.40)], 5.50)
def car_top(length, width, hood, front, back, trunk):
    """From above, front to the right: where the hood ends, the roof begins and ends, and the boot begins."""
    def make(w):
        c = Car(); r = 0.28; w.box(c.o, -0.3, length + 0.3, -0.3, width + 0.3, 0.2, 0.1)
        out = [(length - r * 1.6, 0), (length - 0.10, r), (length, width / 2), (length - 0.10, width - r), (length - r * 1.6, width), (r, width), (0.05, width - r), (0, width / 2), (0.05, r), (r, 0)]
        w.shape(c.p, out[::-1], 0, 0.1); e, i = 0.16, 0.30
        w.shape(c.g, [(back, i), (front, i), (front, width - i), (back, width - i)], -0.01, 0.01); w.shape(c.p, [(back, i), (front, i), (front, width - i), (back, width - i)], -0.03, 0.02)
        w.shape(c.g, [(front + 0.02, i), (hood, e), (hood, width - e), (front + 0.02, width - i)], -0.01, 0.01)
        if trunk < back: w.shape(c.g, [(trunk, e + 0.06), (back - 0.02, i), (back - 0.02, width - i), (trunk, width - e - 0.06)], -0.01, 0.01)
        w.shape(c.g, [(trunk + 0.35, e - 0.06), (hood - 0.35, e - 0.06), (front, i - 0.03), (back, i - 0.03)], -0.01, 0.01); w.shape(c.g, [(back, width - i + 0.03), (front, width - i + 0.03), (hood - 0.35, width - e + 0.06), (trunk + 0.35, width - e + 0.06)], -0.01, 0.01)
        for z in (0.26, width - 0.26): w.box(c.s, hood + 0.06, length - 0.25, z - 0.006, z + 0.006, -0.004, 0.01); w.box(c.l, length - 0.22, length - 0.04, z - 0.14, z + 0.14, -0.006, 0.01)
    return make
def car_end(width, height, belt, front):
    def make(w):
        c = Car(); w.box(c.o, -0.3, width + 0.3, -0.3, height + 0.3, 0.2, 0.1); i = 0.16
        w.shape(c.p, [(0.02, 0.24), (width - 0.02, 0.24), (width, belt), (width - i, height), (i, height), (0, belt)], 0, 0.1); w.shape(c.g, [(0.10, belt + 0.04), (width - 0.10, belt + 0.04), (width - i - 0.08, height - 0.10), (i + 0.08, height - 0.10)], -0.01, 0.01)
        for a in (0.08, width - 0.46): w.box(c.l if front else c.r, a, a + 0.38, belt - 0.30, belt - 0.16, -0.02, 0.02)
        w.box(c.k, width * 0.28, width * 0.72, belt - 0.34, belt - 0.14, -0.015, 0.02) if front else None
        w.box(c.l, width * 0.36, width * 0.64, belt - 0.46, belt - 0.35, -0.02, 0.02); w.box(c.k, 0.02, width - 0.02, 0.2, 0.34, -0.01, 0.02)
        for a in (0.06, width - 0.30): w.box(c.k, a, a + 0.24, -0.05, 0.3, -0.005, 0.02)
    return make
def bus_side(w):
    c = Car(); w.box(c.o, -0.3, 11.3, -0.3, 3.3, 0.2, 0.1); w.shape(c.p, [(0, 0.35), (11, 0.35), (11, 2.9), (10.85, 3.0), (0.15, 3.0), (0, 2.9)], 0, 0.1); w.box(c.g, 0.25, 10.8, 1.25, 2.5, -0.01, 0.01)
    for x in (1.6, 3.0, 4.4, 5.8, 7.2, 8.6): w.box(c.p, x, x + 0.07, 1.25, 2.5, -0.015, 0.01)
    for x in (4.45, 8.9): w.box(c.g, x, x + 1.25, 0.5, 2.5, -0.012, 0.01); w.box(c.s, x + 0.6, x + 0.65, 0.5, 2.5, -0.02, 0.01)
    for x in (2.3, 8.0): c.wheel(w, x, 0.48)

# name: (picture maker, width, height, border in pixels, pixels per metre)
STREET = dict(ShopsSmall=shops_small, ShopsLarge=shops_large, Lobby=lobby, Homes=homes, Service=service, Arcade=arcade)
WALLS = dict(Concrete=wall_concrete, Plaster=wall_plaster, BrickWall=wall_brick, Metal=wall_metal)
PICTURES = {}
for k, f in FACADES.items(): PICTURES[k] = (f, 12.8, 12.8, 32, 75)
for k, f in STREET.items(): PICTURES[k] = (f, 12.8, 4.0, 20, 75)
for k, f in WALLS.items(): PICTURES[k] = (f, 6.4, 6.4, 16, 75)
PICTURES.update(
    RailGlass=(rail_glass, 4.0, 1.1, 6, 60), RailWhite=(rail_white, 4.0, 1.1, 6, 60), RailBars=(rail_bars, 4.0, 1.1, 6, 60), UnitSide=(unit_side, 3.0, 1.5, 6, 60), UnitTop=(unit_top, 3.0, 1.5, 6, 60),
    Louver=(louver, 1.6, 1.6, 6, 50), RoofDoor=(roof_door, 2.4, 2.4, 6, 60), Solar=(solar, 3.0, 1.5, 6, 60), Skylight=(skylight, 1.6, 1.6, 6, 50), Planks=(planks, 1.6, 1.6, 6, 50), Container=(container, 6.0, 2.5, 6, 40),
    SignHotel=(sign("HOTEL", (0.05, 0.07, 0.13)), 4.8, 1.0, 6, 50), SignCinema=(sign("CINEMA", (0.22, 0.02, 0.03)), 4.8, 1.0, 6, 50), SignSchool=(sign("SCHOOL", (0.60, 0.58, 0.52), (0.04, 0.09, 0.16)), 4.8, 1.0, 6, 50), SignLogistics=(sign("LOGISTICS", (0.03, 0.10, 0.22)), 4.8, 1.0, 6, 50), SignCentre=(sign("CITY CENTRE", (0.60, 0.58, 0.52), (0.30, 0.04, 0.03)), 4.8, 1.0, 6, 50),
    Poster=(bus_poster, 1.2, 1.8, 6, 50), Colours=(colours, 3.2, 0.8, 0, 40),
    SedanSide=(None, 4.46, 1.45, 6, 60), SedanTop=(car_top(4.46, 1.80, 3.20, 2.42, 1.22, 0.62), 4.46, 1.80, 6, 60), SedanFront=(car_end(1.80, 1.44, 0.92, True), 1.80, 1.44, 6, 60), SedanRear=(car_end(1.80, 1.44, 0.96, False), 1.80, 1.44, 6, 60),
    HatchSide=(None, 4.18, 1.64, 6, 60), HatchTop=(car_top(4.18, 1.84, 3.10, 2.42, 0.52, 0.20), 4.18, 1.84, 6, 60), HatchFront=(car_end(1.84, 1.62, 1.08, True), 1.84, 1.62, 6, 60), HatchRear=(car_end(1.84, 1.62, 1.10, False), 1.84, 1.62, 6, 60),
    VanSide=(None, 5.50, 2.30, 6, 50), VanTop=(car_top(5.50, 2.04, 4.80, 4.02, 0.20, 0.20), 5.50, 2.04, 6, 50), VanFront=(car_end(2.04, 2.28, 1.38, True), 2.04, 2.28, 6, 50), VanRear=(car_end(2.04, 2.28, 1.46, False), 2.04, 2.28, 6, 50),
    BusSide=(bus_side, 11.0, 3.0, 6, 36))
for k, kind in (("SedanSide", "sedan"), ("HatchSide", "hatch"), ("VanSide", "van")): PICTURES[k] = (lambda w, kind=kind: _car(kind)(w), *PICTURES[k][1:])

# ---- picture ----

def setup():
    s = bpy.context.scene; s.render.engine = "CYCLES"
    prefs = bpy.context.preferences.addons["cycles"].preferences
    for kind in ("OPTIX", "CUDA"):
        try: prefs.compute_device_type = kind; prefs.get_devices(); break
        except Exception: pass
    for d in prefs.devices: d.use = d.type != "CPU"
    s.cycles.device = "GPU"; s.render.film_transparent = False
    s.render.image_settings.file_format = "PNG"; s.render.image_settings.color_mode = "RGB"
    world = bpy.data.worlds.new("Sky"); s.world = world; world.use_nodes = True; t = world.node_tree; t.nodes.clear()
    out, bg, ramp, sep, co = (t.nodes.new("ShaderNode" + n) for n in ("OutputWorld", "Background", "MapRange", "SeparateXYZ", "TexCoord"))
    t.links.new(co.outputs["Generated"], sep.inputs[0]); t.links.new(sep.outputs[2], ramp.inputs[0])
    for i, v in enumerate((-1.0, 1.0, 0.62, 1.42)): ramp.inputs[i + 1].default_value = v        # more light from above than from the ground
    t.links.new(ramp.outputs[0], bg.inputs[1]); t.links.new(bg.outputs[0], out.inputs[0])

def camera(wide, high, border, density):
    s = bpy.context.scene; s.render.resolution_x, s.render.resolution_y = round(wide * density) + 2 * border, round(high * density) + 2 * border
    cam = bpy.data.objects.new("Camera", bpy.data.cameras.new("Camera")); cam.data.type = "ORTHO"; cam.data.ortho_scale = max(s.render.resolution_x, s.render.resolution_y) / density
    cam.location = (wide / 2, -30, high / 2); cam.rotation_euler = (math.pi / 2, 0, 0); s.collection.objects.link(cam); s.camera = cam

def render(name, kind, samples):
    s = bpy.context.scene; s.cycles.samples = samples; s.cycles.use_denoising = kind == "color"
    s.view_settings.view_transform = "Standard" if kind == "color" else "Raw"
    for m in PAINTS: m.show(kind)
    s.render.filepath = os.path.join(OUT, name + "_" + kind + ".png"); bpy.ops.render.render(write_still=True)

PAINTS = []
_init = Paint.__init__
def remember(self, *a, **k): _init(self, *a, **k); PAINTS.append(self)
Paint.__init__ = remember

if __name__ == "__main__":
    for name, (make, wide, high, border, density) in PICTURES.items():
        if WANTED and name not in WANTED: continue
        bpy.ops.wm.read_factory_settings(use_empty=True); PAINTS.clear(); WIDE, HIGH = wide, high; setup(); camera(wide, high, border, density)
        wall = Wall(); make(wall); wall.finish()
        render(name, "color", 96); render(name, "normal", 24); render(name, "glass", 24); print("DONE", name)
