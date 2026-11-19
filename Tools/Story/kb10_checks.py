# -*- coding: utf-8 -*-
"""Kiểm tra logic v10: toàn bộ v9 + 5 ngày + nội dung chữ + dữ liệu sản xuất."""
import re
import kb9_checks
import kb10_data as D


def run(data=None):
    data = data or D
    R = list(kb9_checks.run(data))

    def check(name, ok, detail=""):
        R.append((name, bool(ok), detail))

    CH, RU = data.CHILDREN, data.RULES
    keys = [c["key"] for c in CH]

    # ---- 5 ngày và thời gian
    check("[Thời gian] Trò chơi kéo dài 5 ngày; cuốn lịch có 5 ô do 5 em vẽ",
          data.DAYS == 5 and data.CALENDAR["boxes"] == data.DAYS and sorted(data.CALENDAR["drawn_by"]) == sorted(keys))
    check("[Thời gian] Lộ trình xong trước đêm cuối, còn 1 đêm dự phòng", data.PLAN[-1][0] <= data.DAYS - 1 and data.SPARE_NIGHT == data.DAYS)
    tl = {p[0]: p[2] for p in data.DAY_TIMELINE}
    day_min, night_min = tl["Sáng"] + tl["Hoàng hôn"], tl["Chập tối"] + tl["Nửa đêm"] + tl["Gần sáng"]
    normal = next(d for d in data.DIFFICULTY if d[0] == "Thường")
    check("[Thời gian] Nhịp trong ngày cộng lại đúng thời lượng ngày/đêm của độ khó Thường",
          day_min == normal[1] and night_min == normal[2], f"ngày {day_min}/{normal[1]}, đêm {night_min}/{normal[2]}")
    check("[Thời gian] Đêm dài hơn ngày ở mọi độ khó", all(d[2] > d[1] for d in data.DIFFICULTY))
    check("[Thời gian] Chế độ Thường: chết không mất cả đêm; Ác Mộng: mất phần còn lại của đêm",
          not RU["death_skips_rest_of_night"] and RU["death_costs_game_hours"] > 0 and RU["nightmare_death_skips_night"])
    check("[Thời gian] Đồ nhặt ở ban ngày Ngày 1 vẫn còn trong giấc mơ (lộ trình dựa vào đó)",
          RU["day1_counts_as_prep"] and data.PLAN_DAY_ZONES.get(1))
    stale = [t for t in (data.JULIAN_TAPES + data.MOTIF) if re.search(r"thứ (sáu|bảy)|7 ngày", " ".join(map(str, t)))]
    check("[Thời gian] Không còn chữ nào nhắc ngày thứ 6/7", not stale, str(stale))

    # ---- Nội dung chữ
    check("[Chữ] Lời dẫn mở đầu cho Evelyn, Alex và co-op", {"Evelyn", "Alex", "coop"} <= set(data.INTRO))
    check("[Chữ] Mỗi em có đủ 5 câu theo giai đoạn", all(len(data.KID_LINES[k]) == len(data.KID_STAGE_NAMES) == 5 for k in keys))
    diary = {(e[0].split(" ")[0], e[1]) for e in data.PEAKE_DIARY}
    miss = [c["short"] for c in CH if (c["death_date"].split(" ")[0], c["zone"]) not in diary]
    check("[Chữ] Nhật ký bà Peake có trang đúng ngày chết, đặt đúng khu của từng em", not miss, ", ".join(miss))
    zones_d = [e[1] for e in data.PEAKE_DIARY]
    check("[Chữ] Nhật ký có trang đầu ở Nhà Hale và trang cuối ở hầm tế", zones_d[0] == "hale" and zones_d[-1] == "hamte")
    check("[Chữ] Lời con quỷ có cám dỗ, nhại giọng và lời ở giấc mơ",
          all(any(k in d[0] for d in data.DEMON_LINES) for k in ("cám dỗ", "Nhại giọng", "Giấc mơ")))
    st = " ".join(s[0] for s in data.SYSTEM_TEXTS)
    check("[Chữ] Có chữ cho cảnh báo nội dung, đồng ý micro, đồng ý ghi câu nói", all(k in st for k in ("Cảnh báo", "micro", "ghi câu nói")))

    # ---- Sản xuất
    asset_zones = {a[0] for a in data.ASSETS}
    check("[Sản xuất] Mỗi khu của các em có danh sách asset", {c["zone"] for c in CH} <= asset_zones, str({c["zone"] for c in CH} - asset_zones))
    chars = " ".join(a[1] for a in data.ASSETS if a[0] == "nhan_vat")
    check("[Sản xuất] Asset nhân vật gồm 5 em và con quỷ", "5 em" in chars and "quỷ" in chars)
    check("[Sản xuất] Mọi hệ thống đều ghi rõ dùng lại code nào hoặc là mới", all(s[2] for s in data.SYSTEMS))
    coop = next(s for s in data.SYSTEMS if s[0] == "Co-op")
    check("[Sản xuất] Co-op ghi rõ cần duyệt package mạng", "duyệt" in coop[2])
    meta = next(f for f in data.SAVE_FIELDS if "Ngoài ván" in f[0])
    check("[Sản xuất] Dữ liệu lưu ngoài ván có ghi chú ván trước và trạng thái Ác Mộng", "ghi chú" in meta[1] and "Ác Mộng" in meta[1])
    ach = " ".join(a[0] + " " + a[1] for a in data.ACHIEVEMENTS)
    check("[Sản xuất] Có thành tựu cho từng em và cho các kết", all(c["short"] in ach for c in CH) and "Siêu Thoát" in ach and "Tân Chủ Nhân" in ach)
    check("[Sản xuất] Mốc đầu tiên là bản thử một em, kèm mốc đưa dữ liệu kịch bản vào Unity",
          data.MILESTONES[0][0] == "M0" and "Ollie" in data.MILESTONES[0][1] and any("JSON" in m[2] for m in data.MILESTONES))

    # ---- Phụ lục
    if hasattr(data, "PICKUP_LINES"):
        said = {p[0] for p in data.PICKUP_LINES}
        need = {c["relic"][0] for c in CH} | {c["counter"][0] for c in CH if "Nước giếng" not in c["counter"][0]}
        check("[Chữ] Mỗi kỷ vật và món khắc chế có câu nói khi nhặt cho cả Evelyn và Alex",
              need <= said and all(p[1] and p[2] for p in data.PICKUP_LINES), ", ".join(sorted(need - said)))
        check("[Sản xuất] Kế hoạch kiểm thử có máy yếu, máy mạnh, Steam Deck và co-op",
              all(any(k in t[0] for t in data.TEST_MATRIX) for k in ("yếu", "mạnh", "Steam Deck", "Co-op")))

    # ---- Trợ năng và nội dung nhạy cảm
    acc = " ".join(a[0] + " " + a[1] for a in data.ACCESSIBILITY)
    check("[Trợ năng] Có phụ đề, chỉnh cường độ hù dọa, chơi được không cần micro", "Phụ đề" in acc and "hù dọa" in acc and "không cần micro" in acc)
    cp = data.CONTENT_POLICY
    check("[Nội dung] Không hiển thị bạo lực trực tiếp hay máu me lên trẻ em; có màn cảnh báo",
          not cp["child_violence_on_screen"] and not cp["gore_on_children"] and cp["warning_screen"])
    return R


if __name__ == "__main__":
    import sys
    sys.stdout.reconfigure(encoding="utf-8")
    res = run()
    for name, ok, d in res:
        if not ok:
            print("LỖI  " + name + (f"  [{d}]" if d else ""))
    print(f"{sum(ok for _, ok, _ in res)}/{len(res)} đạt")
