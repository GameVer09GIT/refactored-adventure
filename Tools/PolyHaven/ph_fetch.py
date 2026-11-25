# Tải model Poly Haven (CC0) cho Blackwood Manor: FBX + texture JPG (màu, normal GL, ARM) theo độ phân giải chọn.
#   python -I Tools/PolyHaven/ph_fetch.py <id>[:1k|2k] ...
# Lưu vào Assets/ThirdParty/PolyHaven/<id>/ (không sửa tay; vật liệu URP do BlackwoodPolyHaven tạo trong Assets/BlackwoodManor).
import json, os, sys, urllib.request

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
DST = os.path.join(ROOT, "Assets", "ThirdParty", "PolyHaven")
UA = {"User-Agent": "BlackwoodManor-asset-fetch/1.0"}


def get(url):
    with urllib.request.urlopen(urllib.request.Request(url, headers=UA), timeout=120) as r:
        return r.read()


def fetch(aid, res):
    files = json.loads(get("https://api.polyhaven.com/files/" + aid))
    out = os.path.join(DST, aid)
    os.makedirs(os.path.join(out, "textures"), exist_ok=True)
    fbx = files["fbx"][res]["fbx"]
    data = get(fbx["url"])
    open(os.path.join(out, aid + ".fbx"), "wb").write(data)
    total = len(data)
    # Texture JPG lấy từ bản glTF (FBX của Poly Haven dùng EXR nặng)
    inc = files["gltf"][res]["gltf"].get("include", {})
    for rel, meta in inc.items():
        if not rel.lower().endswith((".jpg", ".png")):
            continue
        name = os.path.basename(rel)
        if any(k in name for k in ("_diff_", "_nor_gl_", "_arm_", "_alpha_")):
            b = get(meta["url"])
            open(os.path.join(out, "textures", name), "wb").write(b)
            total += len(b)
    info = json.loads(get("https://api.polyhaven.com/info/" + aid))
    open(os.path.join(out, "LICENSE.txt"), "w", encoding="utf-8").write(
        "%s — Poly Haven (https://polyhaven.com/a/%s)\nLicense: CC0 1.0 Universal\nAuthors: %s\n" % (info.get("name", aid), aid, ", ".join(info.get("authors", {}).keys())))
    print("OK %-32s %s %6.1f MB" % (aid, res, total / 1e6))


for arg in sys.argv[1:]:
    aid, _, res = arg.partition(":")
    try:
        fetch(aid, res or "2k")
    except Exception as e:
        print("FAIL", aid, e)
