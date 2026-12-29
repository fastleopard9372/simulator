"""Run with Blender: blender -b --python ConvertGlb.py -- input.glb output.fbx."""
import bpy
import os
import re
import sys


def main():
    args = sys.argv[sys.argv.index("--") + 1:]
    source, target = map(os.path.abspath, args[:2])
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)
    if source.lower().endswith(".glb"):
        bpy.ops.import_scene.gltf(filepath=source)
    else:
        bpy.ops.import_scene.fbx(filepath=source)

    texture_dir = os.path.join(os.path.dirname(target), "Textures")
    os.makedirs(texture_dir, exist_ok=True)
    for image in bpy.data.images:
        if image.source != "FILE" or image.size[0] == 0:
            continue
        name = re.sub(r"[^A-Za-z0-9_-]+", "_", image.name).strip("_")
        path = os.path.join(texture_dir, name + ".png")
        if not os.path.exists(path):
            image.filepath_raw = path
            image.file_format = "PNG"
            image.save()
        image.filepath = path

    mesh_objects = [obj for obj in bpy.context.scene.objects if obj.type == "MESH"]
    triangles = sum(len(poly.vertices) - 2 for obj in mesh_objects for poly in obj.data.polygons)
    print("IMPORT_SUMMARY", os.path.basename(source), len(mesh_objects), triangles,
          len(bpy.data.materials), len(bpy.data.images))
    os.makedirs(os.path.dirname(target), exist_ok=True)
    if source != target:
        bpy.ops.export_scene.fbx(filepath=target, use_selection=False, path_mode="COPY",
                                 embed_textures=False, add_leaf_bones=False)


if __name__ == "__main__":
    main()
