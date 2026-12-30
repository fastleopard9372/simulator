# Writes the open Blender file to Assets/Models/Aircraft/<same name>.fbx for Unity.
# ExportToUnity.bat runs this. Inside Blender: open it in the Scripting tab and press Run.
# The .blend file itself is not changed when the .bat is used.
import os
import bpy

blend = bpy.data.filepath
name = os.path.splitext(os.path.basename(blend))[0]
target = os.path.normpath(os.path.join(os.path.dirname(blend), "..", "..", "Assets", "Models", "Aircraft", name + ".fbx"))
if not os.path.isdir(os.path.dirname(target)):
    raise SystemExit("ERROR: folder not found: " + os.path.dirname(target))

if bpy.context.mode != "OBJECT":
    bpy.ops.object.mode_set(mode="OBJECT")
parts = [o for o in bpy.context.view_layer.objects if o.type == "MESH" and o.visible_get()]
if not parts:
    raise SystemExit("ERROR: no visible mesh objects in " + blend)

# Unity needs every part without its own scale or rotation.
bpy.ops.object.select_all(action="DESELECT")
for part in parts:
    part.select_set(True)
bpy.context.view_layer.objects.active = parts[0]
bpy.ops.object.make_single_user(type="SELECTED_OBJECTS", object=False, obdata=True)
bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)

bpy.ops.export_scene.fbx(filepath=target, use_selection=True, object_types={"MESH"},
    apply_scale_options="FBX_SCALE_UNITS", axis_forward="-Z", axis_up="Y", bake_space_transform=True,
    mesh_smooth_type="FACE", use_mesh_modifiers=True, add_leaf_bones=False, bake_anim=False, path_mode="STRIP")

# Unity finds moving parts by these words, so report what it will find.
moving = ("Propeller", "Aileron Left", "Aileron Right", "Elevator", "Rudder", "Camera", "Light", "Strobe")
names = sorted(part.name for part in parts)
triangles = sum(len(p.vertices) - 2 for part in parts for p in part.data.polygons)
print("EXPORTED " + target)
print("  %d parts, %d triangles" % (len(parts), triangles))
print("  moving: " + ", ".join(n for n in names if any(word in n for word in moving)))
print("  fixed:  " + ", ".join(n for n in names if not any(word in n for word in moving)))
if "Body" not in names:
    print("  WARNING: there is no part named Body. Unity uses it to place the FPV camera.")
