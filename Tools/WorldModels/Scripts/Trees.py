# Makes the trees: leaf branches from CC0 leaf photos, tree models for close by, and pictures of whole trees for far away.
#   blender -b --factory-startup -P Trees.py -- <folder with the ambientCG materials> <folder for the results> branches|trees
import bpy, math, os, random, sys
import numpy as np
from mathutils import Vector, Matrix
argv = sys.argv[sys.argv.index("--") + 1:]; SOURCE, OUT, STEP = argv[0], argv[1], argv[2]

def scene(wide, high, pixels, samples=48, low=0.45, top=1.35):
    bpy.ops.wm.read_factory_settings(use_empty=True); s = bpy.context.scene; s.render.engine = "CYCLES"; p = bpy.context.preferences.addons["cycles"].preferences
    for kind in ("OPTIX", "CUDA"):
        try: p.compute_device_type = kind; p.get_devices(); break
        except Exception: pass
    for d in p.devices: d.use = d.type != "CPU"
    s.cycles.device = "GPU"; s.cycles.samples = samples; s.cycles.use_denoising = False; s.cycles.transparent_max_bounces = 64; s.render.film_transparent = True; s.view_settings.view_transform = "Standard"
    s.render.image_settings.file_format = "PNG"; s.render.image_settings.color_mode = "RGBA"; s.render.resolution_x, s.render.resolution_y = round(wide * pixels), round(high * pixels)
    w = bpy.data.worlds.new("Sky"); s.world = w; w.use_nodes = True; t = w.node_tree; t.nodes.clear(); out, bg, ramp, sep, co = (t.nodes.new("ShaderNode" + n) for n in ("OutputWorld", "Background", "MapRange", "SeparateXYZ", "TexCoord"))
    t.links.new(co.outputs["Generated"], sep.inputs[0]); t.links.new(sep.outputs[2], ramp.inputs[0])
    for i, v in enumerate((-1.0, 1.0, low, top)): ramp.inputs[i + 1].default_value = v
    t.links.new(ramp.outputs[0], bg.inputs[1]); t.links.new(bg.outputs[0], out.inputs[0]); return s

def look(wide, high, x, z, from_above=False):
    s = bpy.context.scene; c = bpy.data.objects.new("Camera", bpy.data.cameras.new("Camera")); c.data.type = "ORTHO"; c.data.ortho_scale = max(wide, high); s.collection.objects.link(c); s.camera = c
    if from_above: c.location = (x, z, 60)
    else: c.location = (x, -60, z); c.rotation_euler = (math.pi / 2, 0, 0)

def leaf_material(name, flat=False):
    """Photo of leaves, tinted by the colour of the mesh. flat = only the colour, without light."""
    m = bpy.data.materials.new(name); m.use_nodes = True; t = m.node_tree; t.nodes.clear(); N = lambda k: t.nodes.new("ShaderNode" + k); f = os.path.join(SOURCE, name)
    c, a = N("TexImage"), N("TexImage"); c.image = bpy.data.images.load(os.path.join(f, "Color.jpg")); a.image = bpy.data.images.load(os.path.join(f, "Opacity.jpg")); a.image.colorspace_settings.name = "Non-Color"
    tint, mul, dif, tl, mx, tr, cut, end, out = N("VertexColor"), N("MixRGB"), N("BsdfDiffuse"), N("BsdfTranslucent"), N("MixShader"), N("BsdfTransparent"), N("MixShader"), N("Math"), N("OutputMaterial")
    tint.layer_name = "Tint"; mul.blend_type = "MULTIPLY"; mul.inputs[0].default_value = 1; end.operation = "GREATER_THAN"; end.inputs[1].default_value = 0.5; mx.inputs[0].default_value = 0.25
    L = t.links.new; L(c.outputs[0], mul.inputs[1]); L(tint.outputs[0], mul.inputs[2]); L(mul.outputs[0], dif.inputs[0]); L(mul.outputs[0], tl.inputs[0]); L(dif.outputs[0], mx.inputs[1]); L(tl.outputs[0], mx.inputs[2]); L(a.outputs[0], end.inputs[0]); L(end.outputs[0], cut.inputs[0]); L(tr.outputs[0], cut.inputs[1]); L(mx.outputs[0], cut.inputs[2]); L(cut.outputs[0], out.inputs[0]); return m
def plain(name, colour):
    m = bpy.data.materials.new(name); m.use_nodes = True; t = m.node_tree; t.nodes.clear(); d, o = t.nodes.new("ShaderNodeBsdfDiffuse"), t.nodes.new("ShaderNodeOutputMaterial"); d.inputs[0].default_value = (*colour, 1); t.links.new(d.outputs[0], o.inputs[0]); return m

class Pile:
    """Collects faces with picture coordinates, normals and colours."""
    def __init__(self): self.v, self.f, self.uv, self.n, self.c, self.m = [], [], [], [], [], []
    def face(self, points, uvs, normals, colours, material=0):
        i = len(self.v); self.v += [tuple(p) for p in points]; self.f.append(tuple(range(i, i + len(points)))); self.uv += list(uvs); self.n += [tuple(Vector(n).normalized()) for n in normals]; self.c += list(colours); self.m.append(material)
    def tube(self, path, radii, sides, uv, colour, material=0):
        rings = []
        for k, p in enumerate(path):
            d = (path[min(k + 1, len(path) - 1)] - path[max(k - 1, 0)]).normalized(); a = d.cross(Vector((0.3, 1, 0.1))).normalized(); b = d.cross(a); rings.append([(p + (a * math.cos(t) + b * math.sin(t)) * radii[k], a * math.cos(t) + b * math.sin(t)) for t in (2 * math.pi * s / sides for s in range(sides + 1))])
        for k in range(len(path) - 1):
            for s in range(sides):
                q = (rings[k][s + 1], rings[k][s], rings[k + 1][s], rings[k + 1][s + 1]); self.face([x[0] for x in q], [uv((s + 1) / sides, k / (len(path) - 1)), uv(s / sides, k / (len(path) - 1)), uv(s / sides, (k + 1) / (len(path) - 1)), uv((s + 1) / sides, (k + 1) / (len(path) - 1))], [x[1] for x in q], [colour(x[0]) for x in q], material)
    def build(self, name, materials):
        me = bpy.data.meshes.new(name); me.from_pydata(self.v, [], self.f)
        for m in materials: me.materials.append(m)
        me.uv_layers.new(name="UVMap").data.foreach_set("uv", np.array(self.uv, np.float32).ravel()); c = me.color_attributes.new("Tint", "FLOAT_COLOR", "CORNER"); c.data.foreach_set("color", np.array(self.c, np.float32).ravel()); me.polygons.foreach_set("material_index", self.m); me.update()
        me.normals_split_custom_set(self.n); o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o); return o

# ---- branches: 2.4 x 2.4 m, 640 pixels ----
SHEETS = {"LeafSet024": [((c + 0.02) / 3, 1 - (r + 1) / 3, (c + 0.98) / 3, 1 - (r + 0.0) / 3) for r in range(3) for c in range(3)],
          "LeafSet016": [((c + 0.02) / 3, 1 - (r + 1) / 2, (c + 0.98) / 3, 1 - r / 2) for r in range(2) for c in range(3)],
          "LeafSet010": [(c / 2, 1 - (r + 1) / 2, (c + 1) / 2, 1 - r / 2) for r in range(2) for c in range(2)]}
def branch(name, sheet, leaf, count, tint, seed, wide=1.0, droop=0.0):
    r = random.Random(seed); s = scene(2.4, 2.4, 266.67); p, wood = Pile(), Pile(); twigs = []
    def twig(a, d, length, thick, level):
        path = [a]; steps = 5
        for _ in range(steps): d = (d + Vector((r.gauss(0, 0.14), r.gauss(0, 0.14), r.gauss(0.03 - droop, 0.12)))).normalized(); path.append(path[-1] + d * length / steps)
        wood.tube(path, [thick * (1 - 0.75 * k / steps) for k in range(steps + 1)], 5, lambda u, v: (u, v), lambda q: (1, 1, 1, 1)); twigs.append((path, level))
        if level < 2:
            for k in range(9 if level == 0 else 5):
                t = r.uniform(0.12 if level == 0 else 0.2, 0.98) * steps; i = min(int(t), steps - 1); q = path[i].lerp(path[i + 1], t - i); side = (-1 if k % 2 else 1) * r.uniform(0.45, 1.15) * wide; e = Matrix.Rotation(side, 3, "Y") @ d; e.y += r.uniform(-0.7, 0.7); twig(q, e.normalized(), length * r.uniform(0.42, 0.62) * (1.0 if level == 0 else 0.8), thick * 0.5, level + 1)
    twig(Vector((0, 0, -1.12)), Vector((0, 0, 1)), 1.65, 0.016, 0); ends = [t for t in twigs if t[1] >= 1]
    for k in range(count):
        path, level = r.choice(ends); i = r.randrange(1, len(path)); q = path[i - 1].lerp(path[i], r.random()); d = Vector((r.gauss(0, 1), r.gauss(0, 0.7), r.gauss(0.1, 1) - droop * 2)).normalized(); q = q + d * leaf * 0.25; n = Vector((r.gauss(0, 0.55), -1, r.gauss(0.45, 0.5))).normalized(); x = d.cross(n).normalized(); L = leaf * r.uniform(0.75, 1.2); u = r.choice(SHEETS[sheet]); w = L * (u[2] - u[0]) / (u[3] - u[1])
        if abs(q.x) > 1.12 or abs(q.z) > 1.12: continue
        b = r.uniform(0.62, 1.22) * (0.72 + 0.28 * min(1, max(0, (0.5 - q.y) / 0.9))); c = (tint[0] * b * r.uniform(0.86, 1.2), tint[1] * b, tint[2] * b * r.uniform(0.8, 1.1), 1); z = d.cross(x).normalized() * -1; bend = n * L * 0.10
        a0, a1, b0, b1 = q - x * w / 2, q + x * w / 2, q - x * w / 2 + d * L, q + x * w / 2 + d * L; p.face([a0, a1, b1 - bend, b0 - bend], [(u[0], u[1]), (u[2], u[1]), (u[2], u[3]), (u[0], u[3])], [n] * 4, [c] * 4)
    p.build("Leaves", [leaf_material(sheet)]); wood.build("Wood", [plain("Wood", (0.085, 0.062, 0.043))]); look(2.4, 2.4, 0, 0); s.render.filepath = os.path.join(OUT, "Branch" + name + ".png"); bpy.ops.render.render(write_still=True); print("DONE", name)
def bough(name, seed):
    """Branch of a spruce, seen from above: needles along the twigs."""
    r = random.Random(seed); s = scene(2.4, 2.4, 266.67); p, wood = Pile(), Pile(); greens = [plain("Needle%d" % i, c) for i, c in enumerate(((0.055, 0.092, 0.050), (0.075, 0.120, 0.058), (0.100, 0.150, 0.070), (0.040, 0.070, 0.042)))]; lines = []
    def twig(a, d, length, thick):
        path = [a]
        for _ in range(6): d = (d + Vector((r.gauss(0, 0.05), r.gauss(0, 0.05), r.gauss(0, 0.05)))).normalized(); path.append(path[-1] + d * length / 6)
        wood.tube(path, [thick * (1 - 0.7 * k / 6) for k in range(7)], 4, lambda u, v: (u, v), lambda q: (1, 1, 1, 1)); lines.append((path, length)); return path, d
    main, _ = twig(Vector((0, 0, -1.15)), Vector((0, 0, 1)), 2.25, 0.018)
    for k in range(26):
        t = 0.03 + 0.95 * k / 26; i = min(int(t * 6), 5); q = main[i].lerp(main[i + 1], t * 6 - i); side = -1 if k % 2 else 1; L = 1.05 * (1 - t) ** 0.8 * r.uniform(0.8, 1.1) + 0.10; path, d = twig(q, Vector((side * 0.86, r.uniform(-0.12, 0.12), 0.52)).normalized(), L, 0.008)
        for j in range(int(L * 7)):
            u = r.uniform(0.15, 0.95) * 6; i = min(int(u), 5); q2 = path[i].lerp(path[i + 1], u - i); side2 = 1 if j % 2 else -1; twig(q2, (Matrix.Rotation(side2 * 0.65, 3, "Y") @ d).normalized(), L * r.uniform(0.22, 0.38), 0.004)
    for path, L in lines:
        for k in range(int(L * 420)):
            t = r.random() * 6; i = min(int(t), 5); q = path[i].lerp(path[i + 1], t - i); d = (path[i + 1] - path[i]).normalized(); o = Vector((r.gauss(0, 1), r.gauss(0, 1), r.gauss(0, 1))); o = (o - d * o.dot(d)).normalized(); e = (d * 0.75 + o).normalized() * r.uniform(0.045, 0.085); w = Vector((0, -1, 0)).cross(e).normalized() * 0.0062; p.face([q + w, q - w, q + e - w * 0.4, q + e + w * 0.4], [(0, 0)] * 4, [(0, -1, 0.3)] * 4, [(1, 1, 1, 1)] * 4, r.randrange(4))
    p.build("Needles", greens); wood.build("Wood", [plain("Wood", (0.07, 0.048, 0.033))]); look(2.4, 2.4, 0, 0); s.render.filepath = os.path.join(OUT, "Branch" + name + ".png"); bpy.ops.render.render(write_still=True); print("DONE", name)

def leaf_wall(name, sheet, leaf, count, tint, seed):
    """Dense leaves that repeat sideways, for hedges and bushes."""
    r = random.Random(seed); s = scene(2.4, 2.4, 106.67); p = Pile()
    for k in range(count):
        q0 = Vector((r.uniform(-1.2, 1.2), r.uniform(0, 0.35), r.uniform(-1.2, 1.2))); d = Vector((r.gauss(0, 1), r.gauss(0, 0.4), r.gauss(-0.1, 1))).normalized(); n = Vector((r.gauss(0, 0.5), -1, r.gauss(0.5, 0.5))).normalized(); x = d.cross(n).normalized(); u = r.choice(SHEETS[sheet]); L = leaf * r.uniform(0.75, 1.2); w = L * (u[2] - u[0]) / (u[3] - u[1]); b = r.uniform(0.62, 1.2) * (1 - q0.y * 1.6); c = (tint[0] * b * r.uniform(0.86, 1.2), tint[1] * b, tint[2] * b, 1)
        for ox in (-2.4, 0, 2.4):
            for oz in (-2.4, 0, 2.4):
                q = q0 + Vector((ox, 0, oz)); p.face([q - x * w / 2, q + x * w / 2, q + x * w / 2 + d * L, q - x * w / 2 + d * L], [(u[0], u[1]), (u[2], u[1]), (u[2], u[3]), (u[0], u[3])], [n] * 4, [c] * 4)
    p.build("Leaves", [leaf_material(sheet)]); bpy.ops.mesh.primitive_plane_add(size=9, location=(0, 0.6, 0), rotation=(math.pi / 2, 0, 0)); bpy.context.object.data.materials.append(plain("Dark", (0.012, 0.018, 0.008))); look(2.4, 2.4, 0, 0); s.render.filepath = os.path.join(OUT, name + ".png"); bpy.ops.render.render(write_still=True); print("DONE", name)
def grass(name, seed, colours, high, count):
    r = random.Random(seed); s = scene(1.2, 0.6, 213.33); p = Pile()
    for k in range(count):
        x = r.gauss(0, 0.20); q = Vector((x, r.uniform(-0.1, 0.1), -0.3)); L = high * r.uniform(0.45, 1.0); a = x * 1.6 + r.gauss(0, 0.28); m = q + Vector((math.sin(a) * L * 0.5, 0, L * 0.6)); e = m + Vector((math.sin(a * 2.2) * L * 0.4, 0, L * 0.36)); w = Vector((0.005, 0, 0)); c = r.randrange(len(colours)); p.face([q - w, q + w, m + w * 0.8, m - w * 0.8], [(0, 0)] * 4, [(0, -1, 1)] * 4, [(1, 1, 1, 1)] * 4, c); p.face([m - w * 0.8, m + w * 0.8, e], [(0, 0)] * 3, [(0, -1, 1)] * 3, [(1, 1, 1, 1)] * 3, c)
    p.build("Blades", [plain("Blade%d" % i, c) for i, c in enumerate(colours)]); look(1.2, 0.6, 0, 0); s.render.filepath = os.path.join(OUT, name + ".png"); bpy.ops.render.render(write_still=True); print("DONE", name)

# ---- trees. All of them use one picture of 2048 x 2048 (see FoliagePicture.py): the branches are its upper row, the bark is at the lower right ----
def rect(x, y, w, h, u, v, rim=2): return ((x + rim + (w - 2 * rim) * u) / 2048, 1 - (y + h - rim - (h - 2 * rim) * v) / 2048)
BRANCH = dict(Linden=0, Oak=1, Maple=2, Spruce=3)
def bark(u, v): return rect(1920, 1536, 128, 512, u, v)
def leaves(kind): return lambda u, v: rect(BRANCH[kind] * 512, 0, 512, 512, u, v)
def leaf_tree(name, kind, height, low, radius, cards, size, trunk, seed, belly=0.42, tint=(1, 1, 1)):
    """low = height of the lowest leaves, belly = where the crown is widest (0 = low, 1 = top)."""
    r = random.Random(seed); p = Pile(); mid = low + (height - low) * 0.40; uv = leaves(kind)
    def profile(h): t = (h - low) / (height - low); t = max(0, min(1, t)); k = t / belly * 0.5 if t < belly else 0.5 + (t - belly) / (1 - belly) * 0.5; return radius * math.sin(math.pi * (0.10 + 0.90 * k) if k < 0.5 else math.pi * k) ** 0.62
    def shade(q): d = Vector((q.x / radius, q.y / radius, (q.z - mid) / ((height - low) * 0.55))).length; g = min(1, max(0, (d - 0.15) / 0.85)); a = (0.42 + 0.58 * g) * (0.74 + 0.26 * min(1, max(0, (q.z - low) / (height - low)))); return (a * tint[0], a * tint[1], a * tint[2], min(1, q.z / height * 0.55 + 0.45 * g))
    def round_normal(q): n = Vector((q.x / radius, q.y / radius, (q.z - mid) / ((height - low) * 0.6))); n.z += 0.18; return n.normalized()
    lean = Vector((r.uniform(-0.25, 0.25), r.uniform(-0.25, 0.25), 0)); stem = [Vector((0, 0, -0.2)), Vector((0, 0, 0.25)), Vector((0, 0, low * 0.75)) + lean * 0.3, Vector((0, 0, mid)) + lean * 0.7, Vector((0, 0, height * 0.86)) + lean]
    p.tube(stem, [trunk * 1.5, trunk * 1.08, trunk * 0.85, trunk * 0.55, trunk * 0.12], 7, bark, lambda q: (0.8, 0.8, 0.8, min(1, max(0, q.z) / height * 0.5)))
    for k in range(6):
        a = k * 2.39996 + r.uniform(-0.3, 0.3); z = low * 0.80 + (mid - low * 0.6) * k / 6; s0 = Vector((0, 0, z)); L = radius * r.uniform(0.62, 0.8); d = Vector((math.cos(a), math.sin(a), 0)); p.tube([s0, s0 + d * L * 0.5 + Vector((0, 0, L * 0.45)), s0 + d * L + Vector((0, 0, L * 0.75))], [trunk * 0.42, trunk * 0.26, trunk * 0.07], 4, bark, lambda q: (0.55, 0.55, 0.55, min(1, q.z / height * 0.6)))
    for k in range(cards):
        t = ((k + 0.5) / cards) ** 0.85; h = low + (height - low) * (0.04 + 0.90 * t); a = k * 2.39996 + r.uniform(-0.35, 0.35); R = profile(h); L = size * r.uniform(0.82, 1.18) * (0.75 + 0.25 * R / radius); out = Vector((math.cos(a), math.sin(a), 0)); up = -0.25 + 1.5 * t + r.uniform(-0.2, 0.35); d = (out + Vector((0, 0, up))).normalized()
        tip = out * R * r.uniform(0.86, 1.04) + Vector((0, 0, h)); b = tip - d * L * 0.92; side = d.cross(Vector((0, 0, 1)) if abs(d.z) < 0.95 else Vector((1, 0, 0))).normalized(); side = Matrix.Rotation(r.choice((-1, 1)) * r.uniform(0.15, 1.15), 3, d) @ side; w = side * L * 0.5; f = r.random() < 0.5; q = [b - w, b + w, b + w + d * L, b - w + d * L]; e = [(1, 0), (0, 0), (0, 1), (1, 1)] if f else [(0, 0), (1, 0), (1, 1), (0, 1)]
        p.face(q, [uv(*x) for x in e], [round_normal(x) for x in q], [shade(x) for x in q])
    return name, p, height, radius
def spruce(name, height, radius, rows, seed):
    r = random.Random(seed); p = Pile(); uv = leaves("Spruce"); p.tube([Vector((0, 0, -0.2)), Vector((0, 0, height * 0.4)), Vector((0, 0, height * 0.97))], [height * 0.018, height * 0.011, 0.015], 6, bark, lambda q: (0.6, 0.6, 0.6, max(0, q.z) / height * 0.4))
    for k in range(rows):
        t = k / rows; z = height * (0.10 + 0.86 * t ** 0.92); R = radius * (1 - t) ** 0.8 * r.uniform(0.9, 1.1) + 0.35; n = max(4, round(7 - 3.0 * t)); turn = k * 0.77
        for i in range(n):
            a = turn + 2 * math.pi * i / n + r.uniform(-0.12, 0.12); o = Vector((math.cos(a), math.sin(a), 0)); d = (o + Vector((0, 0, -0.45 + 0.75 * t + r.uniform(-0.1, 0.1)))).normalized(); L = R * r.uniform(0.95, 1.12); side = Vector((-math.sin(a), math.cos(a), r.uniform(-0.35, 0.35))).normalized(); w = side * L * 0.60; b = Vector((0, 0, z)); q = [b - w, b + w, b + w + d * L, b - w + d * L]; n1 = (o * 0.75 + Vector((0, 0, 0.8))).normalized()
            p.face(q, [uv(*x) for x in ((0, 0.02), (1, 0.02), (1, 1), (0, 1))], [n1] * 4, [(0.38,) * 3 + (0.15 + 0.3 * t,)] * 2 + [(1.0,) * 3 + (0.5 + 0.5 * t,)] * 2)
    for i in range(2):
        a = i * math.pi / 2; w = Vector((math.cos(a), math.sin(a), 0)) * height * 0.055; b = Vector((0, 0, height * 0.86)); q = [b - w, b + w, b + w + Vector((0, 0, height * 0.14)), b - w + Vector((0, 0, height * 0.14))]; p.face(q, [uv(*x) for x in ((0.1, 0), (0.9, 0), (0.9, 1), (0.1, 1))], [(0, 0, 1)] * 4, [(0.9, 0.9, 0.9, 1)] * 4)
    for i in range(3):                                            # upright planes close the gaps between the layers
        o = Vector((math.cos(i * math.pi / 3 + 0.4), math.sin(i * math.pi / 3 + 0.4), 0)); side = Vector((-o.y, o.x, 0)); w = side * radius * 0.98; b = Vector((0, 0, height * 0.07)); up = Vector((0, 0, height * 0.90)); p.face([b - w, b + w, b + w + up, b - w + up], [uv(*x) for x in ((0, 0.03), (1, 0.03), (1, 1), (0, 1))], [-side + o + Vector((0, 0, 0.5)), side + o + Vector((0, 0, 0.5)), side + o + Vector((0, 0, 1)), -side + o + Vector((0, 0, 1))], [(0.55,) * 3 + (0.2,)] * 2 + [(0.85,) * 3 + (0.9,)] * 2)
    return name, p, height, radius
def bush(name, kind, size, cards, seed, tint=(1, 1, 1)):
    r = random.Random(seed); p = Pile(); uv = leaves(kind)
    for k in range(cards):
        a = k * 2.39996; t = (k + 0.5) / cards; o = Vector((math.cos(a), math.sin(a), 0)); d = (o * (1.1 - t) + Vector((0, 0, 0.35 + 0.9 * t))).normalized(); L = size * r.uniform(0.85, 1.15); b = o * size * 0.12; side = Matrix.Rotation(r.uniform(-0.7, 0.7), 3, d) @ d.cross(Vector((0.01, 0, 1))).normalized(); w = side * L * 0.5; q = [b - w, b + w, b + w + d * L, b - w + d * L]
        p.face(q, [uv(*x) for x in ((0, 0.12), (1, 0.12), (1, 1), (0, 1))], [(x + Vector((0, 0, 0.2))).normalized() for x in q], [(0.45 * tint[0], 0.45 * tint[1], 0.45 * tint[2], 0.1)] * 2 + [(tint[0], tint[1], tint[2], 0.6)] * 2)
    return name, p, size * 1.1, size

def hedge(name, length, height, width):
    """Cut hedge; the picture of dense leaves is repeated every 2.4 m."""
    p = Pile(); n = round(length / 2.4); step = length / n; w = width / 2; R = lambda u, v: rect(1664, 1792, 256, 256, u, v); k = height / 2.4
    for i in range(n):
        a, b = -length / 2 + i * step, -length / 2 + (i + 1) * step
        for s in (-1, 1): q = [Vector((a, s * w, 0)), Vector((b, s * w, 0)), Vector((b, s * w * 0.9, height)), Vector((a, s * w * 0.9, height))]; q = q if s < 0 else [q[1], q[0], q[3], q[2]]; p.face(q, [R(0, 0), R(1, 0), R(1, k), R(0, k)], [(0, s, 0.2)] * 2 + [(0, s, 0.7)] * 2, [(0.5, 0.5, 0.5, 0)] * 2 + [(1, 1, 1, 0.05)] * 2)
        p.face([Vector((a, -w * 0.9, height)), Vector((b, -w * 0.9, height)), Vector((b, w * 0.9, height)), Vector((a, w * 0.9, height))], [R(0, 0), R(1, 0), R(1, width / 2.4), R(0, width / 2.4)], [(0, 0, 1)] * 4, [(1.1, 1.1, 1.05, 0.05)] * 4)
    for s in (-1, 1): q = [Vector((s * length / 2, s * -w, 0)), Vector((s * length / 2, s * w, 0)), Vector((s * length / 2, s * w * 0.9, height)), Vector((s * length / 2, s * -w * 0.9, height))]; p.face(q, [R(0, 0), R(width / 2.4, 0), R(width / 2.4, k), R(0, k)], [(s, 0, 0.3)] * 4, [(0.5, 0.5, 0.5, 0)] * 2 + [(1, 1, 1, 0.05)] * 2)
    return name, p, height, length / 2
def tufts(name, count, area, seed):
    """Loose bunches of grass."""
    r = random.Random(seed); p = Pile(); R = lambda u, v: rect(1664, 1664, 256, 128, u, v)
    for i in range(count):
        x, y = r.uniform(-area, area), r.uniform(-area, area); s = r.uniform(0.7, 1.25); a = r.uniform(0, 3.14); t = r.uniform(0.8, 1.15)
        for k in range(2): d = Vector((math.cos(a + k * 1.57), math.sin(a + k * 1.57), 0)) * 0.55 * s; b = Vector((x, y, -0.03)); up = Vector((0, 0, 0.52 * s)); p.face([b - d, b + d, b + d + up, b - d + up], [R(0, 0), R(1, 0), R(1, 1), R(0, 1)], [(0, 0, 1)] * 4, [(0.7 * t, 0.7 * t, 0.7 * t, 0)] * 2 + [(1.1 * t, 1.1 * t, 1.0 * t, 0.7)] * 2)
    return name, p, 0.6, area

def shown(picture):
    """Material for the pictures: the colours only, light comes later in the game."""
    m = bpy.data.materials.new("Foliage"); m.use_nodes = True; t = m.node_tree; t.nodes.clear(); N = lambda k: t.nodes.new("ShaderNode" + k); c, tint, mul, em, tr, mx, cut, out = N("TexImage"), N("VertexColor"), N("MixRGB"), N("Emission"), N("BsdfTransparent"), N("MixShader"), N("Math"), N("OutputMaterial"); c.image = bpy.data.images.load(picture); tint.layer_name = "Tint"; mul.blend_type = "MULTIPLY"; mul.inputs[0].default_value = 1; cut.operation = "GREATER_THAN"; cut.inputs[1].default_value = 0.4
    g = N("Gamma"); g.inputs[1].default_value = 2.2; L = t.links.new; L(tint.outputs[0], g.inputs[0]); L(c.outputs[0], mul.inputs[1]); L(g.outputs[0], mul.inputs[2]); L(mul.outputs[0], em.inputs[0]); L(c.outputs[1], cut.inputs[0]); L(cut.outputs[0], mx.inputs[0]); L(tr.outputs[0], mx.inputs[1]); L(em.outputs[0], mx.inputs[2]); L(mx.outputs[0], out.inputs[0]); return m
def make_trees():
    kinds = [leaf_tree("TreeStreet", "Linden", 9.0, 2.7, 3.3, 78, 2.7, 0.15, 11), leaf_tree("TreeStreet2", "Maple", 8.2, 2.5, 3.0, 70, 2.6, 0.14, 12), leaf_tree("TreePark", "Oak", 13.0, 2.6, 5.3, 120, 3.8, 0.27, 13, 0.45), leaf_tree("TreePark2", "Linden", 14.5, 3.0, 4.9, 116, 3.7, 0.25, 14, 0.38),
             leaf_tree("TreeSlim", "Linden", 12.0, 1.4, 1.75, 78, 2.3, 0.16, 15, 0.35), leaf_tree("TreeSmall", "Maple", 5.0, 1.5, 2.0, 48, 1.8, 0.08, 16, 0.45), spruce("TreeSpruce", 15.0, 3.2, 21, 17), spruce("TreeSpruce2", 11.0, 2.7, 16, 18), bush("Bush", "Linden", 1.35, 14, 19), bush("BushLow", "Maple", 0.9, 11, 20)]; extra = [hedge("Hedge", 7.2, 1.25, 0.9), tufts("Tufts", 14, 3.0, 21)]
    picture = os.path.join(OUT, "Foliage0.png"); sizes = {}
    for name, p, height, radius in kinds:                         # pictures of the whole tree, from the side and from above
        wide = 2 * max(math.hypot(q[0], q[1]) for q in p.v) + 0.1; top = max(q[2] for q in p.v) + 0.05; s = scene(wide, top, 80, 64); p.build(name, [shown(picture)]); look(wide, top, 0, top / 2); s.render.filepath = os.path.join(OUT, name + "_side.png"); bpy.ops.render.render(write_still=True)
        s = scene(wide, wide, 60, 64); p.build(name, [shown(picture)]); look(wide, wide, 0, 0, True); s.render.filepath = os.path.join(OUT, name + "_top.png"); bpy.ops.render.render(write_still=True); sizes[name] = (round(wide, 2), round(top, 2), len(p.f)); print("DONE", name, sizes[name])
    bpy.ops.wm.read_factory_settings(use_empty=True); m = bpy.data.materials.new("Foliage"); m.use_nodes = True; x = 0
    for name, p, height, radius in kinds + extra: o = p.build(name, [m]); o.location.x = x; x += radius * 2 + 3
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, "Trees.blend"))
    for o in bpy.data.objects: o.location.x = 0
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, "Trees.fbx"), object_types={"MESH"}, colors_type="LINEAR", mesh_smooth_type="OFF", bake_anim=False, axis_forward="-Z", axis_up="Y", apply_scale_options="FBX_SCALE_ALL", bake_space_transform=True)
    import json; json.dump(sizes, open(os.path.join(OUT, "sizes.json"), "w"), indent=1)

if STEP == "branches":
    branch("Linden", "LeafSet024", 0.150, 1500, (0.80, 0.82, 0.66), 3); branch("Oak", "LeafSet016", 0.165, 1300, (0.56, 0.58, 0.46), 5, 1.1); branch("Maple", "LeafSet010", 0.185, 1100, (0.84, 0.88, 0.78), 8, 1.1, 0.02); bough("Spruce", 4)
    leaf_wall("LeafWall", "LeafSet024", 0.13, 1500, (0.72, 0.74, 0.60), 6); grass("GrassTuft", 7, ((0.12, 0.17, 0.045), (0.17, 0.22, 0.06), (0.24, 0.25, 0.09), (0.09, 0.13, 0.04)), 0.50, 260)
if STEP == "trees": make_trees()
