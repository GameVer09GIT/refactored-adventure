# -*- coding: utf-8 -*-
"""Bộ kiểm tra logic của kịch bản v7: chạy trên kb7_data, trả về danh sách (tên, đạt?, chi tiết)."""
import kb7_data as D


def run(data=None):
    data = data or D
    SINH, KHAC, ZONES, SAFE_ZONES, DAY_REACHABLE = data.SINH, data.KHAC, data.ZONES, data.SAFE_ZONES, data.DAY_REACHABLE
    CHILDREN, ITEMS, PLAN, DAYS, RULES = data.CHILDREN, data.ITEMS, data.PLAN, data.DAYS, data.RULES
    R = []

    def check(name, ok, detail=""):
        R.append((name, bool(ok), detail))

    by_key = {c["key"]: c for c in CHILDREN}
    els = [c["el"] for c in CHILDREN]
    zones = [c["zone"] for c in CHILDREN]

    # 1. Mỗi hành đúng một em, đúng thứ tự tương sinh
    check("Năm em mang đủ 5 hành, không trùng", sorted(els) == sorted(SINH), ", ".join(els))
    check("Thứ tự các em (thứ tự chết) đúng vòng tương sinh", els == SINH, " → ".join(els))

    # 2. Mỗi em một khu săn riêng, không phải khu an toàn
    check("Mỗi em một khu săn riêng", len(set(zones)) == 5, ", ".join(zones))
    check("Không em nào săn trong khu an toàn", not (set(zones) & SAFE_ZONES))

    # 3. Ngày chết tăng dần, 5 đêm liền
    days = [int(c["death_date"].split("/")[0]) for c in CHILDREN]
    check("Ngày chết là 5 đêm liền theo thứ tự", days == list(range(days[0], days[0] + 5)), ", ".join(map(str, days)))

    # 4. Mỗi em chết vì cố cứu một em khác (hoặc cả nhóm)
    ok = all(c["saved_for"] in by_key or c["saved_for"] == "all" for c in CHILDREN) and all(c["saved_for"] != c["key"] for c in CHILDREN)
    check("Mỗi em chết vì cố cứu người khác", ok)

    # 5. Khắc chế đúng hành khắc
    bad = [c["short"] for c in CHILDREN if KHAC.get(c["counter"][1]) != c["el"]]
    check("Món khắc chế thuộc đúng hành khắc em đó", not bad, "sai: " + ", ".join(bad) if bad else "Thổ→Thủy, Kim→Mộc, Thủy→Hỏa, Mộc→Thổ, Hỏa→Kim")

    # 6. Manh mối: 4 cái, đúng 2 sao, tất cả nằm trong khu của em
    for c in CHILDREN:
        cl = c["clues"]
        check(f"{c['short']}: 4 manh mối, đúng 2 manh mối ★", len(cl) == 4 and sum(1 for x in cl if x[2]) == 2)
        out = [x[0] for x in cl if x[1] != c["zone"]]
        check(f"{c['short']}: mọi manh mối nằm trong khu của em", not out, "; ".join(out))
        # manh mối ★ không được chỉ hiện ban đêm (để người chơi đọc được khi an toàn)
        night_star = [x[0] for x in cl if x[2] and x[3]]
        check(f"{c['short']}: manh mối ★ đọc được cả ban ngày", not night_star, "; ".join(night_star))

    # 7. Kỷ vật nằm trong khu của em; kỷ vật chỉ lấy ban ngày thì khu đó phải tới được ban ngày
    for c in CHILDREN:
        name, where, z, when, why = c["relic"]
        check(f"{c['short']}: kỷ vật ({name}) nằm trong khu của em", z == c["zone"])
        if when == "day":
            check(f"{c['short']}: kỷ vật chỉ lấy ban ngày và khu đó tới được ban ngày", z in DAY_REACHABLE)

    # 8. Món khắc chế lấy được an toàn (ban ngày, không phải hầm tế đêm cuối)
    for c in CHILDREN:
        z = c["counter"][3]
        check(f"{c['short']}: món khắc chế lấy được ban ngày, trước đêm cuối", z in DAY_REACHABLE and z != "hamte", ZONES.get(z, z))

    # 8b. Chống kẹt: món khắc chế hồi lại mỗi bình minh, đủ dùng cho hành động hóa giải
    check("Món khắc chế hồi lại lúc bình minh (không thể dùng hết vĩnh viễn)", RULES["counter_recharges_at_dawn"] and RULES["counter_uses_per_night"] >= 1)
    check("Lối tắt của Toby không vào thẳng Sảnh Tế", not RULES["toby_shortcut_reaches_ritual_hall"])
    check("Số dấu ấn trên cửa Sảnh Tế bằng số em", RULES["seals_on_ritual_door"] == len(CHILDREN))
    check("Ban ngày hồn ma không săn (lấy đồ ban ngày là an toàn)", not RULES["ghosts_hunt_by_day"])

    # 8c. (vòng 2) Hành động hóa giải phải diễn ra đúng nơi em đang săn
    for c in CHILDREN:
        if c["zone"] == "suong":
            check(f"{c['short']}: hành động hóa giải diễn ra ở nấc 2 (nơi em đếm)", "nấc 2" in c["action"], c["action"])
    # 8d. (vòng 2) Nếu lối tắt tới được xà lim thì mô tả hầm tế không được nói \"chỉ mở đêm cuối\" cho cả khu
    if RULES.get("toby_shortcut_reaches_cell"):
        check("Mô tả hầm tế khớp với lối tắt của Toby (xà lim mở sớm, Sảnh Tế mở đêm cuối)",
              "xà lim" in ZONES["hamte"] and "lối tắt" in ZONES["hamte"] and "Sảnh Tế" in ZONES["hamte"], ZONES["hamte"])
    # 8e. (vòng 2) Đồ xếp loại \"mở đường\" phải thật sự cần cho mạch chính
    needed = {"Đèn bão", "Can dầu", "Xà beng"}
    extra = [it[0] for it in ITEMS if it[1] == "A" and it[0] not in needed]
    check("Mọi đồ \"mở đường\" đều cần cho mạch chính", not extra, ", ".join(extra))

    # 9. Nguyện vọng cuối: vật nằm trong khu của em, gửi tới em kế tiếp trong vòng tương sinh, vòng khép kín
    targets = []
    for i, c in enumerate(CHILDREN):
        nxt = CHILDREN[(i + 1) % 5]
        text = c["wish"][4]
        targets.append(nxt["key"])
        check(f"{c['short']}: vật nguyện vọng nằm trong khu của em", c["wish"][3] == c["zone"])
        check(f"{c['short']}: nguyện vọng hướng tới em kế tiếp ({nxt['short']})", nxt["short"] in text or nxt["short"] in c["wish"][0], text)
    check("Vòng nguyện vọng khép kín (5 em, mỗi em nhận đúng một lần)", sorted(targets) == sorted(by_key))

    # 10. Mỗi em có giấc mơ, cách giúp, đòn ở trận cuối
    for c in CHILDREN:
        check(f"{c['short']}: có giấc mơ ký ức, cách giúp đỡ và vai trò ở trận cuối", c["dream"] and c["help"] and c["final"])

    # 11. Vật phẩm mở đường tồn tại và nằm ở khu tới được ban ngày
    for it in ITEMS:
        if it[1] == "A":
            check(f"Đồ mở đường \"{it[0]}\" nằm ở nơi tới được ban ngày", it[6] in DAY_REACHABLE)
    names = {it[0] for it in ITEMS}
    check("Đèn bão + can dầu có trước khi cần xuống đường hầm", {"Đèn bão", "Can dầu", "Xà beng"} <= names)

    # 12. Lộ trình gợi ý: hợp lệ và xong trước hạn
    stage = {c["key"]: 1 for c in CHILDREN}
    stage_ok = True
    detail = []
    for night, _, gains in PLAN:
        # áp giai đoạn 3 trước, rồi 4 (trong cùng đêm)
        for k, s in sorted(gains.items(), key=lambda kv: kv[1]):
            if s == 4:
                i = [c["key"] for c in CHILDREN].index(k)
                target = CHILDREN[(i + 1) % 5]["key"]
                need_self = stage[k] >= 3 or gains.get(k) == 4 and k in gains
                need_target = stage[target] >= 3 or gains.get(target, 0) >= 3
                if not (need_target):
                    stage_ok = False
                    detail.append(f"đêm {night}: {k} cần {target} ở giai đoạn 3")
            stage[k] = max(stage[k], s)
    all_ready = all(v >= 4 for v in stage.values())
    final_night = PLAN[-1][0]
    check("Lộ trình gợi ý hợp lệ (mỗi nguyện vọng có em nhận đã ở giai đoạn 3)", stage_ok, "; ".join(detail))
    check("Lộ trình gợi ý đưa cả 5 em tới giai đoạn 4", all_ready, str(stage))
    check(f"Phá lời nguyền kịp trong {DAYS} đêm, còn dư ít nhất 1 đêm cho cái chết", final_night <= DAYS - 1, f"xong ở đêm {final_night}")

    return R


if __name__ == "__main__":
    import sys
    sys.stdout.reconfigure(encoding="utf-8")
    res = run()
    fails = [r for r in res if not r[1]]
    for name, ok, d in res:
        print(("ĐẠT  " if ok else "LỖI  ") + name + (f"  [{d}]" if d and not ok else ""))
    print(f"\n{len(res) - len(fails)}/{len(res)} đạt")
