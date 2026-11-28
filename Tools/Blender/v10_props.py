# Đạo cụ kịch bản v10 "Năm Ngày ở Blackwood" — dùng lại helper của props_common.py / blackwood_props.py.
#   blender.exe --background --factory-startup --python Tools/Blender/v10_props.py -- <output_dir> [TênModel...] [--preview]
# Xuất FBX (mét, Y-up) tên BW10_*; converter Unity tự nhập từ Tools/Blender/out (Models/Props).
# Gốc mọi model đặt ở giữa đáy (z = 0) để đặt thẳng lên sàn/bàn, không cần danh sách Settle.
import bpy, bmesh, math, os, sys, random
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
_src = open(os.path.join(HERE, "props_common.py"), encoding="utf-8").read()
_src = _src.split("\nonly = set(")[0]
exec(compile(_src, "props_common_helpers", "exec"))
UV_DENSITY.update({"M_V10_Char": 1.6, "M_V10_Ash": 2.0, "M_V10_Clay": 4.0, "M_V10_Wool": 4.0, "M_V10_Silver": 5.0,
                   "M_V10_Shell": 5.0, "M_V10_Burlap": 5.0, "M_V10_Chalk": 3.0, "M_V10_Brick": 1.2, "M_V10_Tin": 4.0})
GRAIN_ALONG_LENGTH = GRAIN_ALONG_LENGTH + ("M_V10_Char",)


def apply_all(o):
    bpy.context.view_layer.objects.active = o
    for md in list(o.modifiers):
        try:
            bpy.ops.object.modifier_apply(modifier=md.name)
        except Exception:
            pass


def turned(name, profile, loc, rot=(0, 0, 0), scale=(1, 1, 1), seg=24):
    o = lathe(name, profile, seg)
    o.location = loc; o.rotation_euler = rot; o.scale = scale
    bpy.context.view_layer.objects.active = o
    o.select_set(True)
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    o.select_set(False)
    return o


def V():
    m = M()
    m.update({
        "oak": mat("M_BW_Oak", (0.16, 0.09, 0.05), 0.5),
        "brass": mat("M_BW_Brass", (0.55, 0.40, 0.18), 0.32, 1.0),
        "brass_dull": mat("M_BW_BrassDull", (0.30, 0.22, 0.12), 0.55, 0.9),
        "leather": mat("M_BW_Leather", (0.12, 0.05, 0.03), 0.65),
        "rope": mat("M_Rope", (0.32, 0.25, 0.15), 0.9),
        "bone": mat("M_BoneOld", (0.62, 0.55, 0.42), 0.7),
        "char": mat("M_V10_Char", (0.03, 0.025, 0.022), 0.85),
        "ash": mat("M_V10_Ash", (0.30, 0.29, 0.27), 0.95),
        "ember": mat("M_V10_Ember", (0.3, 0.05, 0.0), 0.6, 0.0, (1.0, 0.25, 0.04), 2.5),
        "clay": mat("M_V10_Clay", (0.45, 0.22, 0.12), 0.7),
        "wool": mat("M_V10_Wool", (0.42, 0.33, 0.24), 0.95),
        "silver": mat("M_V10_Silver", (0.72, 0.72, 0.74), 0.25, 1.0),
        "shell": mat("M_V10_Shell", (0.86, 0.74, 0.62), 0.4),
        "shell_in": mat("M_V10_ShellIn", (0.85, 0.55, 0.5), 0.2),
        "burlap": mat("M_V10_Burlap", (0.38, 0.30, 0.18), 0.95),
        "soil": mat("M_V10_Soil", (0.12, 0.08, 0.05), 0.95),
        "chalk": mat("M_V10_Chalk", (0.85, 0.85, 0.82), 0.9),
        "brick": mat("M_V10_Brick", (0.30, 0.27, 0.24), 0.9),
        "tin": mat("M_V10_Tin", (0.28, 0.27, 0.25), 0.5, 0.8),
        "water": mat("M_V10_Water", (0.01, 0.015, 0.018), 0.03),
        "glass_g": mat("M_V10_BottleGlass", (0.12, 0.2, 0.15), 0.05),
        "flower_w": mat("M_V10_FlowerWhite", (0.8, 0.78, 0.7), 0.7),
        "flower_y": mat("M_V10_FlowerYellow", (0.75, 0.55, 0.1), 0.7),
        "flower_p": mat("M_V10_FlowerPurple", (0.35, 0.18, 0.45), 0.7),
        "leaf": mat("M_V10_Leaf", (0.12, 0.2, 0.06), 0.8),
        "clockface": mat("M_V10_ClockFace", (0.78, 0.72, 0.58), 0.6),
        "seal": mat("M_V10_SealGlow", (0.25, 0.02, 0.01), 0.4, 0.0, (1.0, 0.12, 0.03), 5.0),
        "obsidian": mat("M_BW_Obsidian", (0.012, 0.01, 0.015), 0.06, 0.2),
        "vein": mat("M_BW_RelicVein", (0.3, 0.0, 0.0), 0.3, 0.0, (1.0, 0.05, 0.02), 6.0),
        "void": mat("M_V10_Void", (0.0, 0.0, 0.0), 1.0),
        "coat": mat("M_V10_DemonCoat", (0.02, 0.018, 0.02), 0.55),
        "shirt": mat("M_V10_DemonShirt", (0.35, 0.33, 0.3), 0.7),
        "canvas": mat("M_BW_Canvas", (0.13, 0.15, 0.09), 0.92),
    })
    return m


P = []


def put(o, mt, bev=None):
    if bev:
        bevel(o, bev, 2)
    assign(o, mt)
    P.append(o)
    return o


def box(name, loc, half, mt, bev=0.004, rot=(0, 0, 0)):
    return put(add("cube", name, loc, half, rot), mt, bev)


def cyl(name, loc, r, h, mt, rot=(0, 0, 0), v=20, bev=None):
    return put(add("cyl", name, loc, (r, r, h / 2), rot, vertices=v), mt, bev)


def finish(name, ang=35):
    for p in P:
        apply_all(p)
    o = join(P, name)
    # gốc model = gốc thế giới (giữa đáy) — join lấy gốc của mảnh đầu tiên, làm lệch vị trí khi đặt trong Unity
    bpy.context.scene.cursor.location = (0, 0, 0)
    bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
    smooth(o, ang)
    P.clear()
    return o


def jitter(o, amt, seed=1):
    rnd = random.Random(seed)
    for v in o.data.vertices:
        v.co += Vector((rnd.uniform(-amt, amt), rnd.uniform(-amt, amt), rnd.uniform(-amt, amt)))


# ===================================================================== Henry — đồng hồ lớn (tầng 2)
def grand_clock(m):
    """Đồng hồ quả lắc cao 2,35 m: chân đế, thân có cửa kính nhìn con lắc, đầu vòm với mặt số La Mã, đỉnh mái vòm cổ."""
    o, b = m["oak"], m["brass"]
    box("Plinth", (0, 0, 0.09), (0.30, 0.22, 0.09), o, 0.01)
    box("Trunk", (0, 0, 0.98), (0.24, 0.18, 0.80), o, 0.008)
    box("TrunkDoor", (0, -0.185, 0.98), (0.17, 0.012, 0.62), o, 0.006)
    box("Window", (0, -0.198, 1.0), (0.11, 0.004, 0.46), m["glass"], 0.002)
    cyl("Rod", (0, -0.12, 1.15), 0.006, 0.6, b)
    cyl("Bob", (0, -0.12, 0.8), 0.08, 0.025, b, rot=(math.pi / 2, 0, 0), v=32)
    box("Waist", (0, 0, 1.82), (0.27, 0.2, 0.04), o, 0.008)
    box("Hood", (0, 0, 2.08), (0.28, 0.21, 0.24), o, 0.01)
    face = cyl("Face", (0, -0.212, 2.08), 0.19, 0.012, m["clockface"], rot=(math.pi / 2, 0, 0), v=48)
    cyl("Bezel", (0, -0.218, 2.08), 0.205, 0.01, b, rot=(math.pi / 2, 0, 0), v=48)
    for k in range(12):  # vạch giờ
        a = 2 * math.pi * k / 12
        box("Tick", (math.sin(a) * 0.155, -0.222, 2.08 + math.cos(a) * 0.155), (0.006, 0.002, 0.022), m["iron"], None, rot=(0, -a, 0))
    box("HandH", (0.03, -0.226, 2.11), (0.006, 0.002, 0.07), m["iron"], None, rot=(0, -0.5, 0))
    box("HandM", (0.0, -0.228, 2.15), (0.004, 0.002, 0.11), m["iron"], None, rot=(0, 0.05, 0))
    arch = put(turned("Arch", [(0, 0), (0.29, 0), (0.27, 0.08), (0.2, 0.15), (0.0, 0.18)], (0, 0, 2.32), scale=(1, 0.75, 1), seg=24), o)
    for x in (-0.24, 0.24):
        put(turned("Finial", [(0, 0), (0.03, 0), (0.035, 0.03), (0.015, 0.06), (0.02, 0.09), (0, 0.12)], (x, 0, 2.32)), b)
    for x in (-0.26, 0.26):
        cyl("Column", (x, -0.18, 2.08), 0.018, 0.46, o)
    finish("BW10_GrandClock")


def gears(m):
    """Bánh răng dính dầu đen trong thân đồng hồ (manh mối 'nơi em chết')."""
    for i, (x, z, r) in enumerate([(0, 0.12, 0.11), (0.13, 0.2, 0.07), (-0.1, 0.26, 0.06)]):
        g = cyl("Gear%d" % i, (x, 0, z), r, 0.015, m["brass_dull"], rot=(math.pi / 2, 0, 0), v=40)
        teeth = int(r * 160)
        for k in range(teeth):
            a = 2 * math.pi * k / teeth
            box("Tooth", (x + math.cos(a) * (r + 0.008), 0, z + math.sin(a) * (r + 0.008)), (0.006, 0.008, 0.006), m["brass_dull"], None, rot=(0, -a, 0))
        cyl("Hub%d" % i, (x, -0.01, z), r * 0.25, 0.02, m["iron"], rot=(math.pi / 2, 0, 0))
    box("Smear", (0.02, -0.012, 0.15), (0.05, 0.002, 0.03), m["blood"], None, rot=(0, 0.4, 0))
    finish("BW10_Gears")


def pocket_watch(m):
    s = m["silver"]
    put(turned("Case", [(0, 0), (0.024, 0), (0.026, 0.004), (0.026, 0.008), (0.024, 0.012), (0, 0.012)], (0, 0, 0), seg=32), s)
    cyl("Glass", (0, 0, 0.0125), 0.021, 0.001, m["clockface"], v=32)
    cyl("Crown", (0, 0.03, 0.006), 0.004, 0.008, s, rot=(math.pi / 2, 0, 0))
    put(add("torus", "Bow", (0, 0.037, 0.006), (1, 1, 1), (0, math.pi / 2, 0), major_radius=0.007, minor_radius=0.0015), s)
    finish("BW10_PocketWatch")


def candle_box(m):
    """Hộp nến gỗ của sơ Agnes: hộp mở nắp, 4 cây nến sáp trắng nằm trong."""
    o = m["wood_dark"]
    box("Bottom", (0, 0, 0.005), (0.12, 0.05, 0.005), o, 0.002)
    for y in (-0.047, 0.047):
        box("SideL", (0, y, 0.03), (0.12, 0.004, 0.025), o, 0.002)
    for x in (-0.117, 0.117):
        box("SideS", (x, 0, 0.03), (0.004, 0.05, 0.025), o, 0.002)
    box("Lid", (0, 0.07, 0.07), (0.12, 0.004, 0.05), o, 0.002, rot=(0.35, 0, 0))
    for k in range(4):
        cyl("Candle", (-0.075 + k * 0.05, 0, 0.025), 0.011, 0.2, m["wax"], rot=(0, math.pi / 2, 0), v=12)
    finish("BW10_CandleBox")


def candle(m):
    """Nến sáp đặt trên đĩa đồng (ngọn lửa do Unity gắn Light)."""
    put(turned("Dish", [(0, 0), (0.05, 0), (0.055, 0.008), (0.05, 0.012), (0.015, 0.014), (0.012, 0.03), (0, 0.03)], (0, 0, 0), seg=24), m["brass"])
    put(turned("Wax", [(0, 0.03), (0.013, 0.03), (0.013, 0.17), (0.011, 0.178), (0, 0.18)], (0, 0, 0), seg=16), m["wax"])
    cyl("Wick", (0, 0, 0.186), 0.0012, 0.012, m["char"], v=6)
    finish("BW10_Candle")


# ===================================================================== Ollie — bể nước, thuyền, va li, túi đất
def water_tank(m):
    """Bể nước đá xây 1,6 × 1,0 m, cao 0,9 m, mặt nước tối bên trong (nắp là model riêng)."""
    s = m["brick"]
    for y in (-0.44, 0.44):
        box("WallL", (0, y, 0.45), (0.8, 0.06, 0.45), s, 0.01)
    for x in (-0.74, 0.74):
        box("WallS", (x, 0, 0.45), (0.06, 0.38, 0.45), s, 0.01)
    box("Floor", (0, 0, 0.04), (0.7, 0.4, 0.04), s)
    box("Water", (0, 0, 0.62), (0.69, 0.38, 0.004), m["water"], None)
    box("RimL", (0, -0.44, 0.91), (0.82, 0.075, 0.02), m["stone"], 0.006)
    box("RimL2", (0, 0.44, 0.91), (0.82, 0.075, 0.02), m["stone"], 0.006)
    box("Spout", (0.82, 0, 0.75), (0.06, 0.03, 0.03), m["rust"], 0.004)
    finish("BW10_WaterTank", 30)


def tank_lid(m):
    """Nắp gỗ nặng có đai sắt, mặt trong có vết cào nhỏ (manh mối đêm)."""
    for k in range(5):
        box("Plank", (-0.4 + k * 0.2, 0, 0.03), (0.095, 0.5, 0.03), m["wood_dark"], 0.005)
    for y in (-0.35, 0.35):
        box("Strap", (0, y, 0.062), (0.5, 0.025, 0.004), m["rust"], 0.002)
    put(add("torus", "Ring", (0, 0, 0.075), (1, 1, 1), (math.pi / 2, 0, 0), major_radius=0.04, minor_radius=0.006), m["iron"])
    for k in range(6):  # vết cào mặt dưới
        box("Scratch", (-0.15 + k * 0.05, 0.05 * math.sin(k), -0.001), (0.002, 0.08, 0.001), m["bone"], None, rot=(0, 0, 0.3 * (k - 3)))
    finish("BW10_TankLid", 30)


def toy_boat(m):
    put(turned("Hull", [(0, 0), (0.03, 0.005), (0.045, 0.03), (0.05, 0.045), (0, 0.045)], (0, 0, 0), scale=(3.2, 1, 1), seg=24), m["oak"])
    cyl("Mast", (0, 0, 0.13), 0.004, 0.18, m["wood_dark"], v=8)
    box("Sail", (0.03, 0, 0.14), (0.04, 0.002, 0.06), m["cloth_beige"], None)
    box("Stripe", (0, -0.047, 0.035), (0.13, 0.002, 0.005), m["cloth_red"], None)
    finish("BW10_ToyBoat")


def suitcase(m):
    """Va li da cũ của Ollie: hai nửa có đai, góc đồng, tay cầm, nhãn giấy."""
    box("Body", (0, 0, 0.2), (0.3, 0.1, 0.2), m["leather"], 0.02)
    box("Seam", (0, 0, 0.2), (0.302, 0.102, 0.008), m["brass_dull"], 0.002)
    for x in (-0.15, 0.15):
        box("Strap", (x, 0, 0.2), (0.02, 0.104, 0.204), m["leather"], 0.003)
    put(add("torus", "Handle", (0, 0, 0.42), (1, 0.4, 1), (math.pi / 2, 0, 0), major_radius=0.05, minor_radius=0.01), m["leather"])
    for sx in (-1, 1):
        for sz in (0.01, 0.39):
            box("Corner", (sx * 0.29, 0, sz), (0.016, 0.105, 0.016), m["brass"], 0.004)
    box("Label", (0.1, -0.102, 0.26), (0.05, 0.002, 0.03), m["paper"], None)
    finish("BW10_Suitcase", 30)


def soil_sack(m):
    """Túi vải bố nhỏ buộc dây, đất đen tràn miệng."""
    s = put(add("sphere", "Sack", (0, 0, 0.06), (0.07, 0.065, 0.065), segments=20, ring_count=12), m["burlap"])
    jitter(s, 0.004, 3)
    put(turned("Neck", [(0, 0.11), (0.025, 0.11), (0.03, 0.13), (0.04, 0.15), (0, 0.15)], (0, 0, 0), seg=14), m["burlap"])
    put(add("torus", "Tie", (0, 0, 0.12), (1, 1, 1), major_radius=0.026, minor_radius=0.004), m["rope"])
    d = put(add("sphere", "Dirt", (0, 0, 0.145), (0.035, 0.035, 0.012), segments=12, ring_count=6), m["soil"])
    jitter(d, 0.003, 5)
    finish("BW10_SoilSack")


# ===================================================================== Annie — xích đu, búp bê, chuông, vòng hoa
def rope_strands(name, top, bottom, mt, r=0.011, twist=9.0, seg=40):
    """Dây thừng 3 sợi xoắn từ điểm top xuống bottom (đường cong có độ dày, đổi thành lưới)."""
    objs = []
    L = (Vector(top) - Vector(bottom)).length
    for k in range(3):
        cu = bpy.data.curves.new(name + "_c", "CURVE"); cu.dimensions = "3D"
        sp = cu.splines.new("POLY"); sp.points.add(seg)
        for i in range(seg + 1):
            t = i / seg
            base = Vector(top).lerp(Vector(bottom), t)
            a = t * twist * 2 * math.pi + k * 2 * math.pi / 3
            sp.points[i].co = (base.x + math.cos(a) * r, base.y + math.sin(a) * r, base.z, 1)
        cu.bevel_depth = r * 0.78; cu.bevel_resolution = 1
        o = bpy.data.objects.new(name, cu); bpy.context.collection.objects.link(o)
        bpy.ops.object.select_all(action="DESELECT"); o.select_set(True); bpy.context.view_layer.objects.active = o
        bpy.ops.object.convert(target="MESH")
        objs.append(put(bpy.context.active_object, mt))
    return objs


def swing(m):
    """Xích đu trại trẻ 1924: khung chữ A bằng gỗ đẽo (chân xiên, giằng ngang, thanh chống chéo), xà ngang tròn,
    móc sắt, hai dây thừng 3 sợi xoắn quấn quanh xà, ván ngồi dày mòn cạnh có nút thắt bên dưới."""
    rnd = random.Random(1219)
    w, oak = m["wood_dark"], m["oak"]
    H, spread, half = 2.3, 0.62, 1.05
    lean = math.atan2(spread, H)
    Lleg = math.hypot(spread, H) + 0.08
    for x in (-half, half):
        for sy in (-1, 1):
            o = box("Leg", (x, sy * spread / 2, H / 2), (0.055, 0.055, Lleg / 2), w, 0.012, rot=(sy * lean, 0, rnd.uniform(-0.03, 0.03)))
            jitter(o, 0.006, rnd.randint(0, 999))
        box("Brace", (x, 0, 0.75), (0.04, spread * 0.68, 0.035), w, 0.008)
        box("Cap", (x, 0, H + 0.02), (0.09, 0.09, 0.05), w, 0.01)
        cyl("Peg", (x, 0, H + 0.02), 0.018, 0.22, oak, rot=(0, math.pi / 2, 0), v=8)
    beam = cyl("Beam", (0, 0, H + 0.06), 0.075, 2 * half + 0.34, oak, rot=(0, math.pi / 2, 0), v=16)
    jitter(beam, 0.005, 7)
    for x in (-half + 0.18, half - 0.18):  # thanh chống chéo giữa chân và xà
        for sx in (-1, 1) if False else (1,):
            box("Knee", (x + (0.16 if x < 0 else -0.16), 0, H - 0.18), (0.18, 0.03, 0.03), w, 0.006, rot=(0, 0.75 if x < 0 else -0.75, 0))
    seat_z = 0.6
    for x in (-0.3, 0.3):
        put(add("torus", "EyeBolt", (x, 0, H - 0.015), (1, 1, 1), (math.pi / 2, 0, 0), major_radius=0.03, minor_radius=0.007), m["iron"])
        for k in range(4):
            put(add("torus", "RopeWrap", (x - 0.03 + k * 0.02, 0, H + 0.06), (1, 1, 1), (0, math.pi / 2, 0), major_radius=0.085, minor_radius=0.009), m["rope"])
        rope_strands("Rope", (x, 0, H - 0.04), (x, 0, seat_z + 0.03), m["rope"])
        put(add("sphere", "Knot", (x, 0, seat_z - 0.045), (0.024, 0.024, 0.02), segments=10, ring_count=6), m["rope"])
    seat = box("Seat", (0, 0, seat_z), (0.38, 0.12, 0.028), oak, 0.014)
    jitter(seat, 0.003, 3)
    for x in (-0.3, 0.3):
        cyl("SeatHole", (x, 0, seat_z), 0.016, 0.06, m["rope"], v=8)
    finish("BW10_Swing", 30)


def silver_bell(m):
    """Chuông bạc gọi giờ cơm: thân chuông loe, cán gỗ tiện."""
    put(turned("Bell", [(0, 0.0), (0.05, 0.0), (0.052, 0.006), (0.04, 0.03), (0.03, 0.06), (0.026, 0.08), (0.012, 0.09), (0, 0.092)], (0, 0, 0), seg=32), m["silver"])
    put(turned("Handle", [(0, 0.09), (0.012, 0.09), (0.009, 0.11), (0.014, 0.15), (0.012, 0.18), (0, 0.19)], (0, 0, 0), seg=16), m["oak"])
    put(add("sphere", "Clapper", (0, 0, 0.012), (0.01, 0.01, 0.01), segments=10, ring_count=6), m["iron"])
    finish("BW10_SilverBell")


def wreath(m):
    """Vòng hoa dại Annie kết: vòng cành lá, điểm hoa trắng/vàng/tím."""
    rnd = random.Random(9)
    put(add("torus", "Ring", (0, 0, 0.015), (1, 1, 1), major_radius=0.1, minor_radius=0.012, major_segments=32, minor_segments=8), m["leaf"])
    for k in range(18):
        a = 2 * math.pi * k / 18 + rnd.uniform(-0.1, 0.1)
        mt = (m["flower_w"], m["flower_y"], m["flower_p"])[k % 3]
        put(add("sphere", "Flower", (math.cos(a) * 0.1, math.sin(a) * 0.1, 0.03), (0.016, 0.016, 0.008), segments=8, ring_count=5), mt)
        put(add("sphere", "Leaf", (math.cos(a + 0.17) * 0.11, math.sin(a + 0.17) * 0.11, 0.022), (0.018, 0.007, 0.004), (0, 0, a), segments=6, ring_count=4), m["leaf"])
    finish("BW10_Wreath")


def rope_coil(m):
    """Sợi dây thừng mục quấn quanh gốc cây (đặt quanh thân cây)."""
    for k in range(3):
        o = put(add("torus", "Coil", (0, 0, 0.35 + k * 0.08), (1, 1, 1), (0.05 * k, 0.04, 0), major_radius=0.36, minor_radius=0.014, major_segments=40, minor_segments=8), m["rope"])
        jitter(o, 0.006, 11 + k)
    finish("BW10_RopeCoil")


# ===================================================================== Rosie — giếng, chai, đèn lồng, ruy băng, tro, chăn
def well(m):
    """Giếng đá giữa sân: thành giếng xếp từng viên đá so le (5 lớp), vành đá phẳng, mái hai mái lợp ván, trục quay có tay quay, dây, xô gỗ treo."""
    rnd = random.Random(62)
    R, n = 0.6, 18
    for c in range(5):
        z = 0.08 + c * 0.155
        off = (c % 2) * math.pi / n
        for k in range(n):
            a = off + 2 * math.pi * k / n
            r = R + rnd.uniform(-0.01, 0.015)
            st = box("Stone", (math.cos(a) * r, math.sin(a) * r, z), (0.105 + rnd.uniform(-0.01, 0.01), 0.075, 0.07 + rnd.uniform(-0.008, 0.006)),
                     m["stone"], 0.018, rot=(rnd.uniform(-0.04, 0.04), rnd.uniform(-0.04, 0.04), a + math.pi / 2 + rnd.uniform(-0.05, 0.05)))
            jitter(st, 0.008, rnd.randint(0, 9999))
    put(turned("Core", [(0.47, 0.0), (0.56, 0.0), (0.56, 0.8), (0.47, 0.8)], (0, 0, 0), seg=28), m["brick"])
    for k in range(12):
        a = 2 * math.pi * k / 12
        st = box("CapStone", (math.cos(a) * 0.6, math.sin(a) * 0.6, 0.86), (0.17, 0.11, 0.04), m["stone"], 0.012, rot=(0, 0, a + math.pi / 2))
        jitter(st, 0.006, k + 100)
    cyl("WaterIn", (0, 0, 0.3), 0.47, 0.01, m["water"], v=24)
    for x in (-0.62, 0.62):
        box("Post", (x, 0, 1.35), (0.055, 0.055, 0.62), m["wood_dark"], 0.008)
        box("Brace", (x * 0.82, 0, 1.78), (0.03, 0.03, 0.16), m["wood_dark"], 0.004, rot=(0, -0.7 if x > 0 else 0.7, 0))
    box("Ridge", (0, 0, 2.03), (0.86, 0.04, 0.04), m["wood_dark"], 0.006)
    for sgn in (-1, 1):
        for row in range(4):
            yy = sgn * (0.07 + row * 0.11)
            zz = 2.0 - row * 0.075
            for k in range(9):
                x = -0.82 + (k + 0.5) * (1.64 / 9) + (row % 2) * 0.03
                sh = box("Shingle", (x, yy, zz), (0.088, 0.075, 0.008), m["wood_dark"], 0.003, rot=(sgn * 0.6 + rnd.uniform(-0.03, 0.03), 0, rnd.uniform(-0.03, 0.03)))
    cyl("Axle", (0, 0, 1.6), 0.06, 1.24, m["oak"], rot=(0, math.pi / 2, 0), v=14)
    box("Crank", (0.7, 0, 1.5), (0.015, 0.015, 0.12), m["iron"], 0.003)
    cyl("CrankGrip", (0.74, 0, 1.4), 0.015, 0.08, m["oak"], rot=(0, math.pi / 2, 0), v=10)
    cyl("Rope", (0, 0, 1.25), 0.008, 0.7, m["rope"], v=6)
    for k in range(6):
        put(add("torus", "RopeWrap", (-0.3 + k * 0.05, 0, 1.6), (1, 1, 1), (0, math.pi / 2, 0), major_radius=0.066, minor_radius=0.008), m["rope"])
    put(turned("Bucket", [(0, 0.78), (0.1, 0.78), (0.12, 0.98), (0.11, 0.98), (0.09, 0.8), (0, 0.8)], (0, 0, 0), seg=18), m["oak"])
    for z in (0.82, 0.94):
        put(add("torus", "Hoop", (0, 0, z), (1, 1, 1), major_radius=0.1 + (z - 0.78) * 0.1, minor_radius=0.004), m["rust"])
    finish("BW10_Well", 30)


def bottle(m):
    put(turned("Glass", [(0, 0), (0.035, 0), (0.037, 0.01), (0.037, 0.14), (0.03, 0.17), (0.013, 0.2), (0.012, 0.24), (0.014, 0.245), (0, 0.245)], (0, 0, 0), seg=24), m["glass_g"])
    cyl("Cork", (0, 0, 0.255), 0.011, 0.025, m["wood_dark"], v=12)
    finish("BW10_Bottle")


def broken_lantern(m):
    """Đèn lồng sắt tây vỡ của Rosie: khung bốn trụ, kính nứt một mặt, quai cong, muội đen."""
    t = m["tin"]
    put(turned("Base", [(0, 0), (0.07, 0), (0.07, 0.03), (0.055, 0.04), (0, 0.04)], (0, 0, 0), seg=16), t)
    for sx in (-1, 1):
        for sy in (-1, 1):
            cyl("Rod", (sx * 0.045, sy * 0.045, 0.12), 0.004, 0.16, t, v=6)
    box("GlassA", (0, -0.046, 0.12), (0.04, 0.002, 0.07), m["glass"], None)
    box("GlassB", (-0.046, 0, 0.12), (0.002, 0.04, 0.07), m["glass"], None)
    box("Shard", (0.04, 0.03, 0.08), (0.02, 0.002, 0.03), m["glass"], None, rot=(0.3, 0.2, 0.5))
    put(turned("Top", [(0, 0.2), (0.065, 0.2), (0.04, 0.24), (0.015, 0.26), (0, 0.27)], (0, 0, 0), seg=16), t)
    put(add("torus", "Handle", (0, 0, 0.29), (1, 1, 1), (math.pi / 2, 0, 0), major_radius=0.04, minor_radius=0.004), t)
    cyl("Wick", (0, 0, 0.07), 0.01, 0.05, m["char"], v=8)
    finish("BW10_BrokenLantern")


def ribbon(m):
    """Dải ruy băng đỏ cháy sém, cuộn lỏng."""
    rnd = random.Random(4)
    for k in range(9):
        a = k * 0.8
        box("Seg", (math.cos(a) * 0.03 * (1 + k * 0.06), math.sin(a) * 0.03, 0.003 + k * 0.0005), (0.018, 0.008, 0.0012),
            m["cloth_red"] if k < 7 else m["char"], None, rot=(0, 0, a + math.pi / 2))
    finish("BW10_Ribbon")


def ash_pile(m):
    """Bãi tro sau Nhà Hale: đống tro xám, than củi cháy dở, cọc gỗ cháy đen cắm giữa, vài đốm than hồng."""
    rnd = random.Random(21)
    pile = put(add("sphere", "Ash", (0, 0, 0.0), (1.1, 0.95, 0.28), segments=32, ring_count=12), m["ash"])
    jitter(pile, 0.04, 21)
    for k in range(16):
        a = rnd.uniform(0, 2 * math.pi); r = rnd.uniform(0.1, 0.9)
        put(add("cyl", "Log", (math.cos(a) * r, math.sin(a) * r * 0.8, 0.12), (0.035, 0.035, rnd.uniform(0.15, 0.35)),
                (rnd.uniform(1.2, 1.8), 0, a), vertices=8), m["char"])
    stake = put(add("cyl", "Stake", (0.05, 0.0, 0.85), (0.06, 0.06, 0.85), (0.08, 0.05, 0), vertices=10), m["char"])
    jitter(stake, 0.01, 2)
    for k in range(7):
        a = rnd.uniform(0, 2 * math.pi); r = rnd.uniform(0.15, 0.6)
        put(add("sphere", "Ember", (math.cos(a) * r, math.sin(a) * r, 0.2), (0.03, 0.03, 0.015), segments=8, ring_count=5), m["ember"])
    finish("BW10_AshPile", 45)


def blanket(m):
    """Tấm chăn len gấp ba, sọc viền."""
    for k in range(3):
        box("Fold", (0, 0, 0.02 + k * 0.035), (0.32, 0.22, 0.017), m["wool"], 0.012)
    for y in (-0.18, 0.18):
        box("Stripe", (0, y, 0.12), (0.322, 0.012, 0.0015), m["cloth_red"], None)
    finish("BW10_Blanket", 40)


# ===================================================================== Toby — hộp nhạc, viên bi, xẻng, bản đồ phấn, đất sập, bàn tay xương
def music_box(m):
    """Hộp nhạc gỗ của trại: hộp chữ nhật, nắp mở nghiêng, trống gai đồng bên trong, tay quay bên hông."""
    o = m["oak"]
    box("Body", (0, 0, 0.045), (0.09, 0.06, 0.045), o, 0.004)
    box("Inlay", (0, -0.061, 0.045), (0.06, 0.001, 0.02), m["brass_dull"], None)
    box("Lid", (0, 0.07, 0.13), (0.09, 0.006, 0.06), o, 0.003, rot=(0.25, 0, 0))
    cyl("Drum", (0, 0, 0.085), 0.018, 0.12, m["brass"], rot=(0, math.pi / 2, 0), v=20)
    box("Comb", (0, -0.025, 0.083), (0.06, 0.006, 0.002), m["silver"], None)
    box("Crank", (0.1, 0, 0.06), (0.004, 0.004, 0.025), m["brass"], None)
    cyl("Knob", (0.11, 0, 0.035), 0.005, 0.015, m["oak"], rot=(0, math.pi / 2, 0), v=8)
    finish("BW10_MusicBox", 30)


def marble(m):
    put(add("sphere", "Marble", (0, 0, 0.011), (0.011, 0.011, 0.011), segments=16, ring_count=10), m["clay"])
    finish("BW10_Marble")


def toy_shovel(m):
    """Xẻng gỗ đồ chơi, cán gãy."""
    cyl("Shaft", (0, 0, 0.012), 0.009, 0.22, m["oak"], rot=(0, math.pi / 2, 0), v=8)
    box("Blade", (0.15, 0, 0.012), (0.045, 0.04, 0.004), m["wood_dark"], 0.002)
    box("Break", (-0.115, 0, 0.012), (0.006, 0.01, 0.01), m["oak"], None, rot=(0, 0, 0.4))
    finish("BW10_ToyShovel")


def chalk_board(m):
    """Tấm ván với bản đồ đường hầm vẽ phấn: nét đường hầm, mũi tên, hai hình người que."""
    box("Board", (0, 0, 0.012), (0.3, 0.16, 0.012), m["wood_dark"], 0.004)
    lines = [((-0.24, -0.08), (-0.05, -0.08)), ((-0.05, -0.08), (-0.05, 0.06)), ((-0.05, 0.06), (0.2, 0.06)),
             ((0.2, 0.06), (0.2, -0.1)), ((0.15, -0.06), (0.2, -0.1)), ((0.25, -0.06), (0.2, -0.1))]
    for (a, b) in lines:
        cx, cy = (a[0] + b[0]) / 2, (a[1] + b[1]) / 2
        ln = math.hypot(b[0] - a[0], b[1] - a[1])
        box("Chalk", (cx, cy, 0.0245), (ln / 2, 0.004, 0.0005), m["chalk"], None, rot=(0, 0, math.atan2(b[1] - a[1], b[0] - a[0])))
    for x in (-0.2, -0.16):
        box("Stick", (x, 0.06, 0.0245), (0.002, 0.03, 0.0005), m["chalk"], None)
        put(add("torus", "Head", (x, 0.1, 0.0245), (1, 1, 1), major_radius=0.008, minor_radius=0.0015), m["chalk"])
    finish("BW10_ChalkBoard")


def rubble(m):
    """Đoạn hầm sập: đống đất đá, ván gỗ chống gãy chìa ra."""
    rnd = random.Random(31)
    mound = put(add("sphere", "Mound", (0, 0, 0), (1.4, 1.0, 1.1), segments=28, ring_count=14), m["soil"])
    jitter(mound, 0.06, 31)
    for k in range(14):
        a = rnd.uniform(0, 2 * math.pi); r = rnd.uniform(0.3, 1.2)
        st = put(add("sphere", "Rock", (math.cos(a) * r, math.sin(a) * r * 0.7, rnd.uniform(0.05, 0.6)), (rnd.uniform(0.1, 0.25),) * 3,
                     segments=8, ring_count=6), m["stone"])
        jitter(st, 0.03, k)
    for k in range(3):
        box("Beam", (rnd.uniform(-0.6, 0.6), rnd.uniform(-0.3, 0.3), 0.6 + k * 0.15), (0.7, 0.06, 0.06), m["wood_dark"], 0.008,
            rot=(rnd.uniform(-0.3, 0.3), rnd.uniform(-0.6, 0.6), rnd.uniform(0, 3)))
    finish("BW10_Rubble", 45)


def bone_hand(m):
    """Bàn tay xương nhỏ thò ra từ đất (không máu)."""
    b = m["bone"]
    cyl("Radius", (0, 0, 0.06), 0.008, 0.12, b, rot=(0.3, 0, 0), v=8)
    put(add("sphere", "Palm", (0, 0.03, 0.13), (0.022, 0.012, 0.025), segments=10, ring_count=6), b)
    for k in range(5):
        x = -0.016 + k * 0.008
        cyl("Finger", (x, 0.035 + 0.004 * k, 0.17), 0.003, 0.04, b, rot=(0.25 - k * 0.05, 0, 0), v=6)
    finish("BW10_BoneHand")


# ===================================================================== Henry ↔ Ollie — vỏ ốc; Nhà Hale — đèn bão, can dầu
def sea_shell(m):
    """Vỏ ốc biển xoắn (ốc tù và nhỏ)."""
    pts = []
    for k in range(9):
        r = 0.04 * (1 - k / 10.0)
        put(add("torus", "Whorl", (0, 0, 0.012 + k * 0.007), (1, 1, 0.7), major_radius=r * 0.75, minor_radius=r * 0.45), m["shell"])
    put(add("cone", "Spire", (0, 0, 0.08), (0.012, 0.012, 0.03), vertices=12), m["shell"])
    put(add("sphere", "Lip", (0.035, 0, 0.02), (0.02, 0.012, 0.03), segments=10, ring_count=6), m["shell_in"])
    finish("BW10_SeaShell")


def storm_lantern(m):
    """Đèn bão (dầu hỏa) của Julian: bình dầu, bóng thủy tinh, lồng thép, quai."""
    t = m["tin"]
    put(turned("Tank", [(0, 0), (0.07, 0), (0.075, 0.02), (0.07, 0.05), (0.04, 0.065), (0, 0.065)], (0, 0, 0), seg=24), m["cloth_red"])
    put(turned("Globe", [(0, 0.07), (0.035, 0.07), (0.05, 0.12), (0.045, 0.17), (0.03, 0.2), (0, 0.2)], (0, 0, 0), seg=24), m["glass"])
    for k in range(4):
        a = k * math.pi / 2
        cyl("Guard", (math.cos(a) * 0.055, math.sin(a) * 0.055, 0.135), 0.003, 0.13, t, v=6)
    put(turned("Cap", [(0, 0.2), (0.045, 0.2), (0.03, 0.23), (0.012, 0.25), (0, 0.25)], (0, 0, 0), seg=16), t)
    put(add("torus", "Bail", (0, 0, 0.26), (1, 1, 1), (math.pi / 2, 0, 0), major_radius=0.07, minor_radius=0.004), t)
    cyl("Wick", (0, 0, 0.09), 0.006, 0.02, m["char"], v=8)
    finish("BW10_StormLantern")


def oil_can(m):
    box("Can", (0, 0, 0.13), (0.08, 0.05, 0.13), m["cloth_red"], 0.006)
    cyl("Spout", (0.05, 0, 0.29), 0.012, 0.05, m["tin"], v=10)
    put(add("torus", "Handle", (-0.02, 0, 0.29), (1, 0.4, 1), (math.pi / 2, 0, 0), major_radius=0.04, minor_radius=0.006), m["tin"])
    box("Label", (0, -0.051, 0.13), (0.05, 0.001, 0.05), m["paper"], None)
    finish("BW10_OilCan", 30)


# ===================================================================== Đêm cuối — cửa 5 dấu ấn, dấu ấn, bệ đá 5 góc, con quỷ
def seal_door(m):
    """Cửa đá Sảnh Tế: hai cánh đá khắc, khung vòm, 5 hốc dấu ấn xếp hình ngũ giác (dấu ấn là model riêng)."""
    s = m["stone"]
    for x in (-0.55, 0.55):
        box("Leaf", (x, 0, 1.2), (0.54, 0.09, 1.2), s, 0.01)
    box("Lintel", (0, 0, 2.5), (1.25, 0.14, 0.12), s, 0.01)
    for x in (-1.18, 1.18):
        box("Jamb", (x, 0, 1.25), (0.08, 0.14, 1.25), s, 0.01)
    for k in range(5):
        a = math.pi / 2 + 2 * math.pi * k / 5
        cyl("Socket", (math.cos(a) * 0.45, -0.095, 1.35 + math.sin(a) * 0.45), 0.1, 0.02, m["iron"], rot=(math.pi / 2, 0, 0), v=24)
    for k in range(5):  # nét ngũ giác nối các hốc
        a0 = math.pi / 2 + 2 * math.pi * k / 5; a1 = math.pi / 2 + 2 * math.pi * (k + 2) / 5
        x0, z0 = math.cos(a0) * 0.45, 1.35 + math.sin(a0) * 0.45; x1, z1 = math.cos(a1) * 0.45, 1.35 + math.sin(a1) * 0.45
        ln = math.hypot(x1 - x0, z1 - z0)
        box("Groove", ((x0 + x1) / 2, -0.093, (z0 + z1) / 2), (ln / 2, 0.003, 0.008), m["blood"], None, rot=(0, -math.atan2(z1 - z0, x1 - x0), 0))
    finish("BW10_SealDoor", 30)


def seal(m):
    """Dấu ấn phát sáng đỏ (tắt khi một em sẵn sàng siêu thoát)."""
    cyl("Disc", (0, 0, 0.012), 0.085, 0.024, m["seal"], v=24)
    put(add("torus", "Ring", (0, 0, 0.026), (1, 1, 1), major_radius=0.07, minor_radius=0.006), m["iron"])
    finish("BW10_Seal")


def pedestal(m):
    """Bệ đá 5 góc giữa Sảnh Tế: mặt ngũ giác, mỗi góc một hốc đặt kỷ vật, giữa là chỗ Khối Cổ Vật."""
    s = m["stone"]
    put(add("cyl", "Base", (0, 0, 0.12), (1.0, 1.0, 0.12), vertices=5), s)
    put(add("cyl", "Mid", (0, 0, 0.45), (0.8, 0.8, 0.22), vertices=5), s)
    put(add("cyl", "Top", (0, 0, 0.72), (0.95, 0.95, 0.05), vertices=5), s)
    for k in range(5):
        a = 2 * math.pi * k / 5
        cyl("Niche", (math.cos(a) * 0.72, math.sin(a) * 0.72, 0.775), 0.11, 0.02, m["obsidian"], v=16)
    cyl("Center", (0, 0, 0.8), 0.22, 0.08, m["obsidian"], v=24)
    finish("BW10_Pedestal", 20)


def demon(m):
    """Con quỷ Blackwood — dựa trên bóng ma Lord: áo đuôi tôm dài lơ lửng, vạt rủ thành dải rách tan vào bóng tối, tay dài móng
    vuốt; không mũ — đầu là một khoảng tối có hai sừng cong và hai đốm mắt đỏ. Thân hợp thành một lớp vỏ kín (voxel remesh). Cao ~2,3 m."""
    import random
    rnd = random.Random(13)
    C = m["coat"]
    B = []

    def body(o):
        assign(o, C); B.append(o); return o

    body(turned("Coat", [(0, 0.40), (0.36, 0.40), (0.34, 0.55), (0.30, 0.74), (0.26, 0.92), (0.23, 1.04), (0.21, 1.12), (0, 1.12)],
                (0, 0.01, 0), scale=(1, 0.74, 1), seg=40))
    for k in range(26):
        a = 2 * math.pi * k / 26 + rnd.uniform(-0.08, 0.08)
        r = 0.33
        x, y = math.sin(a) * r, math.cos(a) * r * 0.74 + 0.01
        ln = rnd.uniform(0.2, 0.42)
        body(add("sphere", "Wisp", (x, y, 0.43 - ln * 0.55), (rnd.uniform(0.07, 0.11), 0.022, ln / 2),
                 (rnd.uniform(-0.15, 0.15), rnd.uniform(-0.2, 0.2), -a), segments=14, ring_count=10))
    for sd in (-1, 1):
        body(add("sphere", "Shoulder", (sd * 0.26, 0, 1.47), (0.12, 0.1, 0.09), segments=20, ring_count=12))
        body(turned("Arm", [(0, 0), (0.05, 0), (0.058, 0.06), (0.055, 0.18), (0.058, 0.34), (0.066, 0.5), (0.072, 0.64),
                            (0.078, 0.72), (0, 0.75)], (sd * 0.35, -0.02, 0.76), (0.1, -sd * 0.14, 0), seg=20))
        body(add("cube", "Lapel", (sd * 0.075, -0.125, 1.36), (0.055, 0.012, 0.15), (0.12, 0, -sd * 0.28)))
        body(add("sphere", "Tail", (sd * 0.1, 0.17, 0.62), (0.09, 0.03, 0.34), (0.15, 0, sd * 0.06), segments=14, ring_count=10))
    body(turned("Torso", [(0, 0.98), (0.215, 0.98), (0.22, 1.1), (0.228, 1.25), (0.25, 1.4), (0.23, 1.5), (0.13, 1.57), (0, 1.575)],
                (0, 0, 0), scale=(1, 0.64, 1), seg=32))
    for o in B: apply_all(o)
    coat = join(B, "DemonBody")
    bpy.ops.object.select_all(action="DESELECT"); coat.select_set(True); bpy.context.view_layer.objects.active = coat
    try:
        coat.data.remesh_voxel_size = 0.007
        bpy.ops.object.voxel_remesh()
        coat = bpy.context.active_object
        sm = coat.modifiers.new("Soften", "SMOOTH"); sm.factor = 0.75; sm.iterations = 12
        tex = bpy.data.textures.new("DemonFolds", "CLOUDS"); tex.noise_scale = 0.08; tex.noise_depth = 2
        disp = coat.modifiers.new("Folds", "DISPLACE"); disp.texture = tex; disp.strength = 0.014; disp.mid_level = 0.5
        dec = coat.modifiers.new("Reduce", "DECIMATE"); dec.ratio = 0.3
        apply_all(coat)
        coat.data.materials.clear(); coat.data.materials.append(C)
        for poly in coat.data.polygons: poly.material_index = 0
    except Exception as e:
        print("REMESH FAILED", e)
    P.append(coat)
    # Sơ mi, nơ, cổ áo (chi tiết sáng trên nền áo đen)
    box("Shirt", (0, -0.142, 1.33), (0.042, 0.006, 0.13), m["shirt"], 0.004)
    put(add("sphere", "Cravat", (0, -0.138, 1.48), (0.055, 0.024, 0.05), segments=14, ring_count=10), m["obsidian"])
    # Bàn tay xương xám với móng dài
    for sd in (-1, 1):
        hx = sd * 0.37
        put(add("sphere", "Hand", (hx, -0.04, 0.72), (0.045, 0.032, 0.07), segments=14, ring_count=10), m["void"])
        for f in range(4):
            fx = hx + sd * (f - 1.5) * 0.012
            put(add("cone", "Claw", (fx, -0.05 - f * 0.006, 0.6), (0.009, 0.009, 0.075), (math.pi, 0, 0), vertices=8), m["horn"])
    # Đầu: khoảng tối (không mặt), hai sừng cong, hai đốm mắt đỏ mờ
    put(add("cyl", "Neck", (0, 0, 1.6), (0.055, 0.055, 0.06), vertices=16), m["void"])
    head = put(add("sphere", "Void", (0, 0, 1.75), (0.11, 0.12, 0.15), segments=28, ring_count=16), m["void"])
    jitter(head, 0.008, 6)
    for sd in (-1, 1):
        put(add("sphere", "EyeGlint", (sd * 0.035, -0.112, 1.77), (0.012, 0.006, 0.008), segments=8, ring_count=6), m["seal"])
        pts = []
        for k in range(14):
            t = k / 13.0
            # sừng mọc từ thái dương, vòng lên rồi cong ra sau
            x = sd * (0.075 + 0.16 * t + 0.03 * math.sin(t * math.pi))
            y = 0.02 + 0.13 * t * t
            z = 1.84 + 0.22 * math.sin(t * math.pi * 0.62)
            r = 0.04 * (1 - 0.85 * t) + 0.004
            put(add("sphere", "Horn", (x, y, z), (r, r, r * 1.25), segments=12, ring_count=8), m["horn"])
    finish("BW10_Demon", 45)
    # cao hơn người thường một chút
    o = bpy.context.scene.objects["BW10_Demon"]
    o.scale = (1.12, 1.12, 1.12)
    bpy.context.view_layer.objects.active = o; o.select_set(True)
    bpy.ops.object.transform_apply(scale=True)


# ===================================================================== Ngoài trời / Nhà Hale — kho dụng cụ, túi ngủ, thùng chai
def corrugated(name, loc, half_x, half_y, waves, amp, mt, rot=(0, 0, 0)):
    """Tấm tôn gợn sóng (lưới sin dọc theo X), dày 4 mm."""
    me = bpy.data.meshes.new(name)
    bm = bmesh.new()
    nx = waves * 8
    rows = []
    for j in range(2):
        y = -half_y if j == 0 else half_y
        row = []
        for i in range(nx + 1):
            x = -half_x + 2 * half_x * i / nx
            z = amp * math.sin(2 * math.pi * waves * i / nx)
            row.append(bm.verts.new((x, y, z)))
        rows.append(row)
    for i in range(nx):
        bm.faces.new((rows[0][i], rows[0][i + 1], rows[1][i + 1], rows[1][i]))
    bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(o)
    o.location = loc; o.rotation_euler = rot
    sol = o.modifiers.new("Sol", "SOLIDIFY"); sol.thickness = 0.004
    return put(o, mt)


def plank_wall(name, a, b, z0, z1, mt, rnd, bw=0.17, gap=0.008, t=0.012, skip=()):
    """Vách ván dọc từ điểm a tới b (mặt đất): mỗi tấm hơi lệch chiều cao/độ nghiêng, khe hở nhỏ."""
    ax, ay = a; bx, by = b
    L = math.hypot(bx - ax, by - ay); ang = math.atan2(by - ay, bx - ax)
    n = max(1, int(L / bw))
    w = L / n
    for k in range(n):
        if k in skip:
            continue
        s0 = (k + 0.5) * w
        cx, cy = ax + math.cos(ang) * s0, ay + math.sin(ang) * s0
        top = z1 + rnd.uniform(-0.035, 0.02)
        bot = z0 + rnd.uniform(0.0, 0.03)
        o = box(name, (cx, cy, (top + bot) / 2), ((w - gap) / 2, t, (top - bot) / 2), mt, 0.003, rot=(0, rnd.uniform(-0.012, 0.012), ang))
        jitter(o, 0.002, rnd.randint(0, 9999))


def tool_shed(m):
    """Kho dụng cụ gỗ 3,2 × 2,4 m, cao 2,7 m: vách ván dọc từng tấm (có khe, lệch nhẹ), khung cột góc, nẹp ngang trong,
    mái tôn gợn sóng gỉ dốc một phía, cửa ván chữ Z mở hé, sàn ván, kệ ba tầng có giá đỡ, móc treo dụng cụ."""
    rnd = random.Random(1923)
    w, wd, oak = m["wood_dark"], m["wood_dark"], m["oak"]
    W, D, H = 1.6, 1.2, 2.4
    # cột góc + cột cửa
    for x, y in ((-W, -D), (W, -D), (-W, D), (W, D), (-0.68, -D), (0.68, -D)):
        box("Post", (x, y, (H + 0.2) / 2), (0.045, 0.045, (H + 0.2) / 2), oak, 0.006)
    # vách: trái, phải, sau (sau cao hơn vì mái dốc về trước)
    plank_wall("SideL", (-W - 0.05, -D), (-W - 0.05, D), 0.05, H, w, rnd)
    plank_wall("SideR", (W + 0.05, -D), (W + 0.05, D), 0.05, H, w, rnd)
    plank_wall("Back", (-W, D + 0.05), (W, D + 0.05), 0.05, H + 0.35, w, rnd)
    # mặt trước: hai mảng hai bên cửa 1,36 m + ván ngang trên cửa
    plank_wall("FrontL", (-W, -D - 0.05), (-0.68, -D - 0.05), 0.05, H - 0.1, w, rnd)
    plank_wall("FrontR", (0.68, -D - 0.05), (W, -D - 0.05), 0.05, H - 0.1, w, rnd)
    for k in range(3):
        box("Header", (0, -D - 0.05, H - 0.32 + k * 0.13), (0.68, 0.012, 0.06), w, 0.003, rot=(rnd.uniform(-0.01, 0.01), 0, rnd.uniform(-0.006, 0.006)))
    box("DoorTrimTop", (0, -D - 0.075, H - 0.42), (0.74, 0.02, 0.045), oak, 0.004)
    for x in (-0.71, 0.71):
        box("DoorTrimSide", (x, -D - 0.075, (H - 0.42) / 2), (0.035, 0.02, (H - 0.42) / 2), oak, 0.004)
    # nẹp ngang bên trong
    for z in (0.35, 1.25, 2.1):
        box("RailL", (-W + 0.02, 0, z), (0.02, D, 0.04), oak, 0.003)
        box("RailR", (W - 0.02, 0, z), (0.02, D, 0.04), oak, 0.003)
        box("RailB", (0, D - 0.02, z), (W, 0.02, 0.04), oak, 0.003)
    # sàn ván
    nb = 14
    for k in range(nb):
        x = -W + (k + 0.5) * (2 * W / nb)
        box("Floorboard", (x, 0, 0.025), (W / nb - 0.006, D, 0.025), oak, 0.003, rot=(0, 0, rnd.uniform(-0.004, 0.004)))
    # mái tôn gợn sóng, dốc về phía trước, nhô ra mỗi bên, ba tấm chồng mép
    slope = 0.14
    for k in range(3):
        x = -W - 0.2 + (k + 0.5) * ((2 * W + 0.4) / 3)
        corrugated("Roof", (x, -0.02, H + 0.2 + k * 0.004), (2 * W + 0.4) / 6 + 0.05, D + 0.42, 7, 0.018, m["tin"], rot=(slope, 0, 0))
    for y in (-D, 0, D):  # xà gồ đỡ mái
        box("Purlin", (0, y, H + 0.13 + y * math.tan(slope)), (W + 0.1, 0.04, 0.05), oak, 0.004)
    # cửa ván chữ Z mở hé ra ngoài, bản lề ở cột phải
    hinge = (0.66, -D - 0.06); a = math.radians(245)  # mở ra ngoài (−Y)
    dvec = (math.cos(a), math.sin(a))
    for k in range(7):
        sd = 0.09 + k * 0.18
        cx, cy = hinge[0] + dvec[0] * sd, hinge[1] + dvec[1] * sd
        box("DoorBoard", (cx, cy, (H - 0.5) / 2 + 0.06), (0.084, 0.014, (H - 0.5) / 2), w, 0.003, rot=(0, 0, a))
    for z in (0.35, H - 0.75):
        cx, cy = hinge[0] + dvec[0] * 0.63, hinge[1] + dvec[1] * 0.63
        box("DoorRail", (cx - math.sin(a) * 0.02, cy + math.cos(a) * 0.02, z), (0.6, 0.012, 0.05), oak, 0.003, rot=(0, 0, a))
    diag = math.atan2(H - 1.1, 1.2)
    cx, cy = hinge[0] + dvec[0] * 0.63, hinge[1] + dvec[1] * 0.63
    o = box("DoorBrace", (cx - math.sin(a) * 0.02, cy + math.cos(a) * 0.02, (H - 0.4) / 2), (0.75, 0.012, 0.045), oak, 0.003)
    o.rotation_euler = (0, -diag, a)
    for z in (0.35, H - 0.75):
        box("Hinge", (hinge[0], hinge[1] - 0.01, z), (0.12, 0.006, 0.02), m["iron"], 0.002)
    # kệ ba tầng sát vách sau + giá đỡ
    for z in (0.5, 1.1, 1.7):
        box("Shelf", (0, D - 0.25, z), (W - 0.12, 0.2, 0.018), oak, 0.003)
        for x in (-W + 0.35, 0, W - 0.35):
            box("Bracket", (x, D - 0.1, z - 0.07), (0.015, 0.08, 0.05), m["iron"], 0.002)
    for x in (-W + 0.1, W - 0.1):
        box("ShelfPost", (x, D - 0.25, 0.95), (0.03, 0.2, 0.95), oak, 0.003)
    # móc treo + cưa tay trên vách phải
    for z in (1.55, 1.8):
        cyl("Hook", (W - 0.06, -0.4 + (z - 1.55) * 2, z), 0.008, 0.08, m["iron"], rot=(0, math.pi / 2, 0), v=8)
    box("SawBlade", (W - 0.07, -0.1, 1.45), (0.004, 0.28, 0.06), m["iron"], 0.001, rot=(0.15, 0, 0))
    box("SawGrip", (W - 0.07, 0.2, 1.5), (0.012, 0.06, 0.05), oak, 0.004)
    finish("BW10_ToolShed", 30)


def sleeping_bag(m):
    """Túi ngủ của Julian trải trên sàn, gối cuộn, khóa kéo."""
    put(add("cube", "Bag", (0, 0, 0.06), (0.4, 1.0, 0.06)), m["canvas"], 0.05)
    put(add("cyl", "Pillow", (0, 0.85, 0.12), (0.08, 0.08, 0.32), (0, math.pi / 2, 0), vertices=16), m["wool"])
    box("Zip", (0.38, 0, 0.1), (0.01, 0.95, 0.008), m["iron"], None)
    finish("BW10_SleepingBag", 50)


def bottle_crate(m):
    """Thùng gỗ đựng chai cạnh giếng."""
    o = m["wood_dark"]
    for y in (-0.2, 0.2):
        box("Side", (0, y, 0.14), (0.3, 0.012, 0.14), o, 0.003)
    for x in (-0.29, 0.29):
        box("End", (x, 0, 0.14), (0.012, 0.2, 0.14), o, 0.003)
    box("Bottom", (0, 0, 0.01), (0.3, 0.2, 0.01), o, 0.002)
    finish("BW10_BottleCrate", 30)


BUILDERS = [
    ("BW10_ToolShed", tool_shed), ("BW10_SleepingBag", sleeping_bag), ("BW10_BottleCrate", bottle_crate),
    ("BW10_GrandClock", grand_clock), ("BW10_Gears", gears), ("BW10_PocketWatch", pocket_watch),
    ("BW10_CandleBox", candle_box), ("BW10_Candle", candle),
    ("BW10_WaterTank", water_tank), ("BW10_TankLid", tank_lid), ("BW10_ToyBoat", toy_boat),
    ("BW10_Suitcase", suitcase), ("BW10_SoilSack", soil_sack),
    ("BW10_Swing", swing), ("BW10_SilverBell", silver_bell), ("BW10_Wreath", wreath), ("BW10_RopeCoil", rope_coil),
    ("BW10_Well", well), ("BW10_Bottle", bottle), ("BW10_BrokenLantern", broken_lantern), ("BW10_Ribbon", ribbon),
    ("BW10_AshPile", ash_pile), ("BW10_Blanket", blanket),
    ("BW10_MusicBox", music_box), ("BW10_Marble", marble), ("BW10_ToyShovel", toy_shovel), ("BW10_ChalkBoard", chalk_board),
    ("BW10_Rubble", rubble), ("BW10_BoneHand", bone_hand),
    ("BW10_SeaShell", sea_shell), ("BW10_StormLantern", storm_lantern), ("BW10_OilCan", oil_can),
    ("BW10_SealDoor", seal_door), ("BW10_Seal", seal), ("BW10_Pedestal", pedestal), ("BW10_Demon", demon),
]

only = set(a for a in argv[1:] if not a.startswith("--"))
if "--preview" in argv:
    sel = [n for n, _ in BUILDERS if not only or n in only]
    render_preview(sel, os.path.join(OUT, "preview_v10.png"))
else:
    for name, fn in BUILDERS:
        if only and name not in only:
            continue
        reset()
        P.clear()
        fn(V())
        export(name)
print("V10 DONE")
