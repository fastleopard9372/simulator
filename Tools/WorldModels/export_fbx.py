# Writes the open Blender file to Assets/World/Models/<same name>.fbx for Unity.
# ExportToUnity.bat runs this. Inside Blender: open it in the Scripting tab and press Run.
# The .blend file itself is not changed when the .bat is used.
#
# The models stand side by side only in Blender. In Unity, the origin of a model (orange dot) is its place on the ground.
import os
import bpy
from mathutils import Matrix

SHEETS = {"CityWalls", "CityGround", "CityAirfield", "CityWater", "CityFar", "CityFarRoof", "Foliage"}

blend = bpy.data.filepath
name = os.path.splitext(os.path.basename(blend))[0]
target = os.path.normpath(os.path.join(os.path.dirname(blend), "..", "..", "Assets", "World", "Models", name + ".fbx"))
if not os.path.isdir(os.path.dirname(target)):
    raise SystemExit("ERROR: folder not found: " + os.path.dirname(target))

if bpy.context.mode != "OBJECT":
    bpy.ops.object.mode_set(mode="OBJECT")
models = sorted((o for o in bpy.context.view_layer.objects if o.type == "MESH"), key=lambda o: o.name)
if not models:
    raise SystemExit("ERROR: no models in " + blend)

# Unity needs every model without its own scale or rotation.
for model in models:
    turned = Matrix.LocRotScale(None, model.matrix_basis.to_quaternion(), model.matrix_basis.to_scale())
    if turned != Matrix.Identity(4):
        if model.data.users > 1:
            model.data = model.data.copy()
        model.data.transform(turned)
        if turned.determinant() < 0:
            model.data.flip_normals()
        model.matrix_basis = Matrix.Translation(model.location)

places = {model: model.location.copy() for model in models}
for model in models:
    model.location = (0, 0, 0)
bpy.context.view_layer.update()
bpy.ops.export_scene.fbx(filepath=target, object_types={"MESH"}, colors_type="LINEAR",
    apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", bake_space_transform=True,
    mesh_smooth_type="OFF", bake_anim=False, path_mode="STRIP")
for model, place in places.items():
    model.location = place

print("EXPORTED " + target)
print("  %d models, %d triangles" % (len(models), sum(len(p.vertices) - 2 for m in models for p in m.data.polygons)))
names = {model.name for model in models}
for model in models:
    used = {model.material_slots[p.material_index].material.name if model.material_slots and model.material_slots[p.material_index].material else "nothing" for p in model.data.polygons}
    for wrong in sorted(used - SHEETS):
        print("  WARNING: %s uses the material %s. Unity needs one of: %s" % (model.name, wrong, ", ".join(sorted(SHEETS))))
    if name == "CityBuildings" and not model.name.endswith("_far") and model.name + "_far" not in names:
        print("  WARNING: %s has no simple model %s_far, so it cannot be seen from far away" % (model.name, model.name))
