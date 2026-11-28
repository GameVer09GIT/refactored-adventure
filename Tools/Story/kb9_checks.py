# -*- coding: utf-8 -*-
"""Kiểm tra logic v9: toàn bộ v8 + vòng khép kín."""
import kb8_checks
import kb9_data as D


def run(data=None):
    data = data or D
    R = list(kb8_checks.run(data))

    def check(name, ok, detail=""):
        R.append((name, bool(ok), detail))

    CH, RU, META = data.CHILDREN, data.RULES, data.META

    # ---- Đề xuất 5 bị bỏ: lý trí không tạo ma giả / manh mối giả
    check("[Vòng] Lý trí chỉ gây hiệu ứng giác quan (không ma giả, không manh mối giả)",
          not RU["fake_clues"] and not RU["fake_ghosts"] and "giác quan" in RU["sanity_effects"])

    # ---- Các ván nối tiếp
    th, am = META["thuong"], META["acmong"]
    check("[Vòng] Chế độ Thường mang ghi chú sang ván sau; Ác Mộng không mang gì", th["carry"] and not am["carry"])
    carried = " ".join(th["carry"]).lower()
    check("[Vòng] Mỗi thứ mang sang ván sau đều có loại rõ ràng", len(th["carry_kinds"]) == len(th["carry"]) and len(am["carry_kinds"]) == len(am["carry"]))
    leak = [k for k in th["carry_kinds"] + am["carry_kinds"] if k in data.NEVER_CARRIED]
    check("[Vòng] Chỉ mang kiến thức và dấu vết, không mang đồ đạc, kỷ vật, giai đoạn hóa giải", not leak, ", ".join(leak))
    check("[Vòng] Ghi chú chỉ nói khu, không chỉ chỗ cụ thể (vì bí ẩn đổi mỗi ván)", "không chỉ chỗ cụ thể" in carried)
    check("[Vòng] Ghi chú cũ chỉ thay được tối đa 1 trong 2 manh mối ★", 0 <= th["note_counts_as_star"] <= 1 and am["note_counts_as_star"] == 0)
    check("[Vòng] Ác Mộng chỉ mở sau khi đã thắng một lần", "thắng" in am["unlock"])
    check("[Vòng] Ác Mộng giữ đúng ý gốc: thua là thua hoàn toàn", "thua hoàn toàn" in am["lose"])

    # ---- Giấc mơ và vật chứng
    henry = next(c for c in CH if c["key"] == data.ENDING_TOKEN["origin"])
    check("[Vòng] Vật chứng cuối game là một vật có thật trong cốt truyện", data.ENDING_TOKEN["item"] == henry["wish"][1])
    ollie = CH[0]
    check("[Vòng] Vật chứng quay lại tay người chơi một cách hợp lý (Ollie đã nhận nó qua nguyện vọng của Henry)",
          "Ollie" in data.ENDING_TOKEN["how"] and "Ollie" in henry["wish"][4] and ollie["key"] == "ollie")
    check("[Vòng] Giấc mơ bắt đầu ở lần ngủ đầu tiên (khớp màn hướng dẫn ngủ để lưu)", "lần ngủ đầu tiên" in RU["dream_starts"])

    # ---- Julian
    zones_with_tape = {t[1] for t in data.JULIAN_TAPES}
    child_zones = {c["zone"] for c in CH}
    check("[Julian] Mỗi khu của các em có một cuộn băng của Julian", child_zones <= zones_with_tape, ", ".join(sorted(child_zones - zones_with_tape)))
    check("[Julian] Có băng cuối ở hầm tế và băng đầu ở Nhà Hale", {"hamte", "hale"} <= zones_with_tape)
    check("[Julian] Điều kiện giải thoát Julian gồm cả 5 em và đủ băng", "5 em" in data.JULIAN_FREED_WHEN and str(len(data.JULIAN_TAPES)) in data.JULIAN_FREED_WHEN)

    # ---- Ban ngày có lựa chọn
    over = {n: z for n, z in data.PLAN_DAY_ZONES.items() if len(z) > RU["day_zone_limit"]}
    check(f"[Ngày] Lộ trình gợi ý chuẩn bị tối đa {RU['day_zone_limit']} khu mỗi ban ngày", not over, str(over))
    check("[Ngày] Mọi khu được chuẩn bị trong lộ trình là khu đi được ban ngày", all(z <= data.DAY_REACHABLE for z in data.PLAN_DAY_ZONES.values()))
    prepared = set().union(*data.PLAN_DAY_ZONES.values())
    check("[Ngày] Lộ trình có chuẩn bị đủ 5 khu của các em", child_zones <= prepared, ", ".join(sorted(child_zones - prepared)))

    # ---- Co-op bất đối xứng
    readers = {}
    star_exclusive = []
    for c in CH:
        for cl in c["clues"]:
            r = cl[5] if len(cl) > 5 else None
            if r:
                readers[r] = readers.get(r, 0) + 1
            if cl[2] and r:
                star_exclusive.append(c["short"])
    check("[Co-op] Mỗi người có manh mối ban đêm riêng (phải trao đổi với nhau)", readers.get("Evelyn", 0) >= 1 and readers.get("Alex", 0) >= 1, str(readers))
    check("[Co-op] Không manh mối ★ nào bị khóa cho một người (không chặn tiến trình)", not star_exclusive, ", ".join(star_exclusive))
    night_without_reader = [c["short"] for c in CH for cl in c["clues"] if cl[3] and not (len(cl) > 5 and cl[5])]
    check("[Co-op] Mọi manh mối ban đêm đều có người đọc trong co-op", not night_without_reader, ", ".join(night_without_reader))

    # ---- Chủ đề
    check("[Chủ đề] \"Không ai bị bỏ lại\" có mặt ở mở đầu, giữa game, trận cuối, cả hai kết và co-op",
          {"Mở đầu", "Giữa game", "Trận cuối", "Kết Siêu Thoát", "Kết thua", "Co-op"} <= {m[0] for m in data.MOTIF})
    return R


if __name__ == "__main__":
    import sys
    sys.stdout.reconfigure(encoding="utf-8")
    res = run()
    for name, ok, d in res:
        if not ok:
            print("LỖI  " + name + (f"  [{d}]" if d else ""))
    print(f"{sum(ok for _, ok, _ in res)}/{len(res)} đạt")
