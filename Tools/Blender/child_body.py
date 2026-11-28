# Hồn ma trẻ con (kịch bản v10: Ollie, Annie, Rosie, Toby, Henry) từ model AI (TRELLIS.2) gắn lên khung xương civilian_girl,
# giữ nguyên cả tay (ma đi lại bằng animation của khung xương — khác thân người chơi chỉ còn phần thân).
#   blender.exe --background --factory-startup --python Tools/Blender/child_body.py -- <model.glb> <Tên> [tam_giác]
# Các bước: bỏ tấm nền (nếu có), giảm tam giác, hàn đỉnh; co giãn cho cùng chiều cao khung gốc (Unity thu nhỏ cả con
# về cỡ trẻ em); xoay tay khung xương theo đúng góc tay trong model; trọng số IDW + làm mượt; lấy chính tư thế đó làm bind.
# Xuất: Tools/Blender/out/characters/BW_Child_<Tên>.fbx + T_CH_<Tên>_A.png
import bpy, bmesh, math, os, sys
from mathutils import Vector, Matrix, kdtree

argv = sys.argv[sys.argv.index("--") + 1:]
SRC, NAME = argv[0], argv[1]
TARGET_TRIS = int(argv[2]) if len(argv) > 2 else 45000
ROOT = r"D:/refactored-adventure"
GIRL = os.path.join(ROOT, "Assets", "ThirdParty", "civilian_girl", "Models", "civilian_girl.FBX")
OUT_DIR = os.path.join(ROOT, "Tools", "Blender", "out", "characters")
OUT = os.path.join(OUT_DIR, "BW_Child_" + NAME + ".fbx")
TEX = os.path.join(OUT_DIR, "T_CH_" + NAME + "_A.png")
os.makedirs(OUT_DIR, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=GIRL, automatic_bone_orientation=False, use_anim=False)
arm = bpy.data.objects["Armature"]
BONES = {b.name for b in arm.data.bones}
BODY = ["shirt_t", "pant", "hand_left", "hand_right", "chest", "head_01", "boot_left", "boot_right", "hair"]
pa = lambda n: arm.matrix_world @ arm.pose.bones[n].head
dg = bpy.context.evaluated_depsgraph_get()


def girl_points():
    dg2 = bpy.context.evaluated_depsgraph_get(); pts = []
    for n in BODY:
        o = bpy.data.objects[n]
        gname = {g.index: g.name for g in o.vertex_groups}
        ev = o.evaluated_get(dg2).to_mesh()
        for v, ve in zip(o.data.vertices, ev.vertices):
            w = {gname[g.group]: g.weight for g in v.groups if g.weight > 0.001 and gname[g.group] in BONES}
            if w: pts.append((o.matrix_world @ ve.co, w))
        o.evaluated_get(dg2).to_mesh_clear()
    return pts


rest = girl_points()
g_min = min(p.z for p, _ in rest); g_max = max(p.z for p, _ in rest)
feet = [p for p, _ in rest if p.z < g_min + 0.1]
g_cy = sum(p.y for p in feet) / len(feet)

# ----------------------------------------------------------------------------- model AI
before = set(bpy.data.objects)
bpy.ops.import_scene.gltf(filepath=SRC)
new = [o for o in bpy.data.objects if o not in before and o.type == "MESH"]
bpy.ops.object.select_all(action="DESELECT")
for o in new: o.select_set(True)
bpy.context.view_layer.objects.active = new[0]
if len(new) > 1: bpy.ops.object.join()
ch = bpy.context.active_object
ch.name = "CH_" + NAME
bpy.ops.object.parent_clear(type="CLEAR_KEEP_TRANSFORM")
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
BASE_IMG = None
for m in ch.data.materials:
    if m and m.use_nodes:
        for n in m.node_tree.nodes:
            if n.type == "BSDF_PRINCIPLED":
                for l in n.inputs["Base Color"].links:
                    nd = l.from_node
                    while nd.type != "TEX_IMAGE" and nd.inputs and nd.inputs[0].links: nd = nd.inputs[0].links[0].from_node
                    if nd.type == "TEX_IMAGE": BASE_IMG = nd.image
tris = sum(len(p.vertices) - 2 for p in ch.data.polygons)
if tris > TARGET_TRIS * 1.2:
    dm = ch.modifiers.new("Dec", "DECIMATE"); dm.ratio = TARGET_TRIS / tris
    bpy.ops.object.modifier_apply(modifier="Dec")
bm = bmesh.new(); bm.from_mesh(ch.data)
h0 = max(v.co.z for v in bm.verts) - min(v.co.z for v in bm.verts)
bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.0015 * h0)
zmin = min(v.co.z for v in bm.verts)
bot = [v for v in bm.verts if v.co.z < zmin + 0.005 * h0]
if bot and max(v.co.x for v in bot) - min(v.co.x for v in bot) > 0.6 * h0:   # tấm nền dưới chân
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.co.z < zmin + 0.0099 * h0], context="VERTS")
bm.to_mesh(ch.data); bm.free()
print("TRIS", tris, "->", sum(len(p.vertices) - 2 for p in ch.data.polygons))

vs = ch.data.vertices
a_min = min(v.co.z for v in vs); a_max = max(v.co.z for v in vs)
k = (g_max - g_min) / (a_max - a_min)
fv = [v.co for v in vs if v.co.z < a_min + 0.05 * (a_max - a_min)]
cx = sum(c.x for c in fv) / len(fv); cy = sum(c.y for c in fv) / len(fv)
for v in vs:
    v.co = Vector(((v.co.x - cx) * k, (v.co.y - cy) * k + g_cy, (v.co.z - a_min) * k + g_min))
ch.data.update()

# ----------------------------------------------------------------------------- tay khung xương theo góc tay trong model
H = g_max - g_min
bpy.context.view_layer.objects.active = arm
bpy.ops.object.mode_set(mode="POSE")


def aim(bone, target_bone, direction):
    pb = arm.pose.bones[bone]; pt = arm.pose.bones[target_bone]
    bpy.context.view_layer.update()
    cur = (pt.head - pb.head).normalized()
    q = cur.rotation_difference(direction.normalized())
    hd = pb.head.copy()
    pb.matrix = Matrix.Translation(hd) @ q.to_matrix().to_4x4() @ Matrix.Translation(-hd) @ pb.matrix
    bpy.context.view_layer.update()


for s, sgn in (("l", 1), ("r", -1)):
    sh = pa("upperarm_" + s)
    band = [v.co for v in vs if g_min + 0.35 * H < v.co.z < sh.z - 0.15 * H]
    hand = max(band, key=lambda c: sgn * c.x)
    tip = [c for c in band if sgn * c.x > sgn * hand.x - 0.04 * H]
    hz = sum(c.z for c in tip) / len(tip); hx = sum(c.x for c in tip) / len(tip)
    d = Vector((hx - sh.x, 0.0, hz - sh.z)).normalized()
    print("ARM", s, "angle below horizontal %.1f" % math.degrees(math.atan2(-d.z, abs(d.x))))
    inv = arm.matrix_world.inverted().to_3x3()
    dl = (inv @ d).normalized()
    aim("upperarm_" + s, "lowerarm_" + s, dl)
    aim("lowerarm_" + s, "hand_" + s, dl)
    aim("hand_" + s, "middle_01_" + s, dl)
bpy.ops.object.mode_set(mode="OBJECT")
bpy.context.view_layer.update()
SRCV = girl_points()

# ----------------------------------------------------------------------------- trọng số
tree = kdtree.KDTree(len(SRCV))
for i, (p, _) in enumerate(SRCV): tree.insert(p, i)
tree.balance()


def idw(co, kk=16):
    acc = {}
    for _, idx, dd in tree.find_n(co, kk):
        f = 1.0 / (dd * dd + 1e-6)
        for g, w in SRCV[idx][1].items(): acc[g] = acc.get(g, 0.0) + w * f
    items = sorted(acc.items(), key=lambda kv: -kv[1])[:4]
    t = sum(w for _, w in items) or 1.0
    return {g: w / t for g, w in items if w / t > 0.01}


W = [idw(v.co) for v in vs]
nbr = [[] for _ in vs]
for e in ch.data.edges:
    a0, a1 = e.vertices; nbr[a0].append(a1); nbr[a1].append(a0)
for _ in range(4):
    NW = []
    for i, w in enumerate(W):
        acc = dict((g, f * 0.5) for g, f in w.items())
        if nbr[i]:
            share = 0.5 / len(nbr[i])
            for j in nbr[i]:
                for g, f in W[j].items(): acc[g] = acc.get(g, 0.0) + f * share
        else: acc = dict(w)
        items = sorted(acc.items(), key=lambda kv: -kv[1])[:4]
        t = sum(f for _, f in items) or 1.0
        NW.append({g: f / t for g, f in items if f / t > 0.01})
    W = NW

# tư thế tay hiện tại thành tư thế nghỉ (bind) của khung xương xuất ra
bpy.context.view_layer.objects.active = arm
bpy.ops.object.mode_set(mode="POSE")
bpy.ops.pose.select_all(action="SELECT")
bpy.ops.pose.armature_apply(selected=False)
bpy.ops.object.mode_set(mode="OBJECT")
groups = {}
for i, w in enumerate(W):
    for g, f in w.items():
        if g not in groups: groups[g] = ch.vertex_groups.new(name=g)
        groups[g].add([i], f, "REPLACE")
ch.parent = arm
ch.matrix_parent_inverse = arm.matrix_world.inverted()
ch.modifiers.new("Armature", "ARMATURE").object = arm
for p in ch.data.polygons: p.use_smooth = True

# texture màu: tràn màu ra nền đen giữa các mảnh UV (tránh đường nứt khi mipmap)
if BASE_IMG:
    import numpy as np
    w_, h_ = BASE_IMG.size
    px = np.empty(w_ * h_ * 4, dtype=np.float32); BASE_IMG.pixels.foreach_get(px); px = px.reshape(h_, w_, 4)
    rgb = px[..., :3].copy(); filled = rgb.max(axis=2) > 6 / 255
    for _ in range(24):
        if filled.all(): break
        acc = np.zeros_like(rgb); cnt = np.zeros(filled.shape, np.float32)
        for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (-1, -1), (1, -1), (-1, 1)):
            f = np.roll(np.roll(filled, dy, 0), dx, 1)
            acc += np.roll(np.roll(rgb, dy, 0), dx, 1) * f[..., None]; cnt += f
        grow = (~filled) & (cnt > 0)
        rgb[grow] = acc[grow] / cnt[grow][:, None]; filled = filled | grow
    px[..., :3] = rgb; px[..., 3] = 1.0
    BASE_IMG.pixels.foreach_set(px.ravel())
    BASE_IMG.filepath_raw = TEX; BASE_IMG.file_format = "PNG"; BASE_IMG.save()
print("TEXTURE", TEX if BASE_IMG else "NONE")

bpy.ops.object.select_all(action="DESELECT")
arm.select_set(True); ch.select_set(True)
bpy.context.view_layer.objects.active = arm
bpy.ops.export_scene.fbx(filepath=OUT, use_selection=True, object_types={"ARMATURE", "MESH"},
                         add_leaf_bones=False, bake_anim=False, mesh_smooth_type="FACE",
                         use_armature_deform_only=False, axis_forward="-Z", axis_up="Y")
print("OBJ", ch.name, len(ch.data.vertices), "verts", len(ch.vertex_groups), "groups")
print("CHILD_OK", OUT)
