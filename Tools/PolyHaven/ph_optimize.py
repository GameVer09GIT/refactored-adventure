# Giảm lưới model Poly Haven quá nặng so với kích thước dùng trong game (vd. mô hình thuyền làm đồ chơi 35 cm).
#   blender.exe --background --factory-startup --python Tools/PolyHaven/ph_optimize.py -- <src.fbx> <dst.fbx> <số tam giác>
import bpy, sys
a = sys.argv[sys.argv.index("--") + 1:]
src, dst, target = a[0], a[1], int(a[2])
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=src)
meshes = [o for o in bpy.context.scene.objects if o.type == "MESH"]
tris = sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in meshes)
ratio = min(1.0, target / max(1, tris))
for o in meshes:
    if ratio < 1.0:
        m = o.modifiers.new("Dec", "DECIMATE"); m.ratio = ratio; m.use_collapse_triangulate = True
        bpy.context.view_layer.objects.active = o
        bpy.ops.object.modifier_apply(modifier="Dec")
after = sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in meshes)
bpy.ops.export_scene.fbx(filepath=dst, use_selection=False, object_types={"MESH", "EMPTY"}, apply_unit_scale=True,
                         mesh_smooth_type="FACE", path_mode="STRIP", embed_textures=False)
print("OPT", src, tris, "->", after)
