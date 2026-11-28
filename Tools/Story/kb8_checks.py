# -*- coding: utf-8 -*-
"""Kiểm tra logic v8: toàn bộ kiểm tra v7 + chế độ chơi, AI, nền tảng, đóng gói."""
import kb7_checks
import kb8_data as D


def run(data=None):
    data = data or D
    R = list(kb7_checks.run(data))

    def check(name, ok, detail=""):
        R.append((name, bool(ok), detail))

    M, C, AI, PL, T = data.MODES, data.COOP, data.AI_FEATURES, data.PLATFORMS, data.TIERS

    # ---- Chế độ chơi
    check("[Chế độ] Có cả chơi đơn và co-op", {"single", "coop"} <= set(M))
    co = M["coop"]
    check("[Chế độ] Co-op đúng 2 người, mỗi người một nhân vật khác nhau",
          co["players"] == (2, 2) and len(set(co["characters"])) == 2 == len(co["characters"]))
    check("[Chế độ] Nhân vật co-op là đúng hai nhân vật của cốt truyện", sorted(co["characters"]) == sorted(M["single"]["characters"]))
    check("[Chế độ] Co-op dùng chung cuốn lịch 7 ngày", C["shared_calendar"])
    check("[Chế độ] Co-op chỉ mất đêm khi cả hai cùng bị giết", "cả hai" in co["night_lost_when"] and C["dead_player_wakes_in_bed_same_night"])
    check("[Chế độ] Co-op không nhân đôi số lần dùng món khắc chế", C["counter_uses_shared"])
    check("[Chế độ] Không có việc bắt buộc hai người (chơi đơn vẫn giải được)", not C["two_person_tasks_required"])

    # ---- AI
    keys = set(M)
    bad = [f["name"] for f in AI if not set(f["modes"]) <= keys]
    check("[AI] Mọi tính năng AI gắn với chế độ chơi có thật", not bad, ", ".join(bad))
    req_online = [f["name"] for f in AI if f["kind"] == "online" and f["required"]]
    check("[AI] Không tính năng nào bắt buộc phải có mạng lúc chơi", not req_online, ", ".join(req_online))
    single_online = [f["name"] for f in AI if "single" in f["modes"] and f["kind"] == "online"]
    check("[AI] Chơi đơn chạy offline hoàn toàn", data.PACKAGING["offline_single"] and not single_online, ", ".join(single_online))
    no_consent = [f["name"] for f in AI if f["voice"] and not f["consent"]]
    check("[AI] Mọi tính năng dùng giọng người chơi đều hỏi đồng ý", not no_consent, ", ".join(no_consent))
    leak = [f["name"] for f in AI if f["voice"] and f["leaves_device"] and f["modes"] != ["coop"]]
    check("[AI] Giọng người chơi chỉ rời máy khi gửi cho đồng đội trong co-op", not leak, ", ".join(leak))
    mislabeled = [f["name"] for f in AI if f["leaves_device"] and f["kind"] == "local"]
    check("[AI] Tính năng gửi dữ liệu ra khỏi máy không được ghi là \"chạy trên máy\"", not mislabeled, ", ".join(mislabeled))
    no_fb = [f["name"] for f in AI if f["kind"] != "dev" and not f["fallback"]]
    check("[AI] Mọi tính năng lúc chơi đều có phương án khi tắt", not no_fb, ", ".join(no_fb))
    check("[AI] Bản build không chứa khóa API", not data.SHIP_API_KEYS)
    mimic = next(f for f in AI if f["key"] == "mimic")
    check("[AI] Nhại giọng không sao chép giọng người thật; chơi đơn dùng giọng Julian làm sẵn",
          "Không sao chép giọng" in mimic["what"] and "Julian" in M["single"]["mimic_voice"])
    early = [f["name"] for f in AI if f["modes"] == ["coop"] and f["phase"] < data.COOP_PHASE]
    check("[AI] Tính năng chỉ dành cho co-op không làm trước khi có co-op", not early, ", ".join(early))

    # ---- Nền tảng
    sup = [p for p in PL if p["supported"]]
    check("[Nền tảng] Mọi nền tảng hỗ trợ đều có cách điều khiển", all(p["gamepad"] or p["kbm"] for p in sup))
    check("[Nền tảng] Steam Deck có tay cầm", next(p for p in PL if p["key"] == "deck")["gamepad"])
    check("[Nền tảng] Các nền tảng hỗ trợ cùng một hệ mạng (chơi chéo được)", len({p["net"] for p in sup}) == 1, ", ".join(p["net"] for p in sup))
    check("[Nền tảng] Nền tảng đầu tiên là Windows (đã có công cụ build)", min(sup, key=lambda p: p["phase"])["key"] == "win")

    # ---- Đóng gói
    sl = [t["shadow_lights"] for t in T]
    dr = [t["draw"] for t in T]
    check("[Đóng gói] Mức đồ họa tăng dần (bóng đổ, tầm nhìn)", sl == sorted(sl) and dr == sorted(dr))
    names = {t["name"] for t in T}
    check("[Đóng gói] Cấu hình tối thiểu và khuyến nghị trỏ tới mức đồ họa có thật", data.MIN_SPEC["tier"] in names and data.REC_SPEC["tier"] in names)
    check("[Đóng gói] Windows ưu tiên D3D11 (D3D12 từng làm GPU treo)", data.PACKAGING["windows_gfx_order"][0] == "D3D11")
    check("[Đóng gói] Tầng hầm cũ giảm đèn trong ngân sách bóng đổ", data.PACKAGING["old_basement_lights_max"] <= max(sl))
    return R


if __name__ == "__main__":
    import sys
    sys.stdout.reconfigure(encoding="utf-8")
    res = run()
    for name, ok, d in res:
        if not ok:
            print("LỖI  " + name + (f"  [{d}]" if d else ""))
    print(f"{sum(ok for _, ok, _ in res)}/{len(res)} đạt")
