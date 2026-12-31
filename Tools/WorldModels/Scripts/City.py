# Makes all model files for Unity.   blender -b --factory-startup -P City.py -- <result folder> [CityBuildings CityProps CityGrounds]
import bpy, json, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import Shapes, Buildings, Props, Blocks, Places, Thin
OUT = sys.argv[sys.argv.index("--") + 1]; os.makedirs(OUT, exist_ok=True)
def export(name):
    x = 0
    for o in bpy.data.objects: o.location = (0, 0, 0)
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, name + ".fbx"), object_types={"MESH"}, colors_type="LINEAR", mesh_smooth_type="OFF", bake_anim=False, axis_forward="-Z", axis_up="Y", apply_scale_options="FBX_SCALE_ALL", bake_space_transform=True)
    for o in bpy.data.objects:                                    # side by side in the Blender file, so they are easy to edit
        if not o.name.endswith("_far"): w = max(6, max(abs(v.co.x) for v in o.data.vertices) * 2 + 6); o.location.x = x + w / 2; x += w; f = bpy.data.objects.get(o.name + "_far"); f and setattr(f, "location", (o.location.x, 80, 0))
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, name + ".blend"), compress=True); print("SAVED", name, len(bpy.data.objects), "objects")
def fresh():
    bpy.ops.wm.read_factory_settings(use_empty=True); M = lambda n: bpy.data.materials.new(n); return [M("CityWalls"), M("CityGround"), M("CityWater"), M("CityAirfield")], [M("CityFar"), M("CityFarRoof")]
WANTED = sys.argv[sys.argv.index("--") + 2:]; boxes = {}
def export_if(name): export(name) if not WANTED or name in WANTED else None
for file, module in (("CityBuildings", Buildings), ("CityProps", Props)):
    near, far = fresh()
    for n in module.NAMES: m = Shapes.Model(n); getattr(module, n)(m); m.build(near, far); boxes[n] = m.boxes
    export_if(file)
near, far = fresh(); plan = []
for n in Blocks.NAMES + Places.PLACES:
    b = Blocks.Block(n); (getattr(Blocks, n, None) or getattr(Places, n))(b); b.ground.build(near, far); plan.append(dict(name=n, items=Thin.thin(b.items)))
export_if("CityGrounds"); json.dump(dict(blocks=plan, models=[dict(name=k, boxes=[dict(x0=q[0], y0=q[1], z0=q[2], x1=q[3], y1=q[4], z1=q[5]) for q in v]) for k, v in boxes.items()]), open(os.path.join(OUT, "CityPlan.json"), "w"), separators=(",", ":")); print("PLAN", sum(len(p["items"]) for p in plan), "things")
