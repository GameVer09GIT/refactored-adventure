# -*- coding: utf-8 -*-
"""Kiểm thử ngược v10: mọi ca của v7–v9 + ca mới cho 5 ngày, nội dung chữ, sản xuất."""
import sys, copy, types
import kb10_data as D, kb10_checks as C
import kb7_mutation, kb8_mutation, kb9_mutation


def _clone():
    return types.SimpleNamespace(**{k: copy.deepcopy(getattr(D, k)) for k in dir(D) if k.isupper()})


def mutated(fn, label):
    m = _clone()
    fn(m)
    fails = [n for n, ok, _ in C.run(m) if not ok]
    return (label, bool(fails), fails[0] if fails else "")


def cases():
    def days7(m): m.DAYS = 7
    def late(m): m.PLAN = m.PLAN + [(5, "phá lời nguyền", {})]
    def timeline(m): m.DAY_TIMELINE[2] = (m.DAY_TIMELINE[2][0], m.DAY_TIMELINE[2][1], 15, m.DAY_TIMELINE[2][3])
    def day_long(m): m.DIFFICULTY[0] = ("Dễ", 30, 23, "−10%", "+2 giờ", "Có")
    def death_night(m): m.RULES["death_skips_rest_of_night"] = True
    def no_day1(m): m.RULES["day1_counts_as_prep"] = False
    def stale(m): m.MOTIF = m.MOTIF + [("Thêm", "Hết ngày thứ bảy.")]
    def lines(m): m.KID_LINES["toby"] = m.KID_LINES["toby"][:3]
    def diary(m): m.PEAKE_DIARY = [e for e in m.PEAKE_DIARY if e[0] != "20/12"]
    def no_warn(m): m.SYSTEM_TEXTS = [s for s in m.SYSTEM_TEXTS if "Cảnh báo" not in s[0]]
    def asset(m): m.ASSETS = [a for a in m.ASSETS if a[0] != "suong"]
    def coop_ok(m): m.SYSTEMS = [s if s[0] != "Co-op" else (s[0], s[1], "Mới") for s in m.SYSTEMS]
    def ach(m): m.ACHIEVEMENTS = [a for a in m.ACHIEVEMENTS if a[0] != "Rosie"]
    def gore(m): m.CONTENT_POLICY["gore_on_children"] = True
    def mic_needed(m): m.ACCESSIBILITY = [a for a in m.ACCESSIBILITY if a[0] != "Micro"]
    return [
        (days7, "[v10] quay lại 7 ngày nhưng lịch vẫn 5 ô"), (late, "[v10] lộ trình cần tới đêm 5 (hết dự phòng)"),
        (timeline, "[v10] nhịp trong đêm không khớp thời lượng đêm"), (day_long, "[v10] ban ngày dài hơn ban đêm"),
        (death_night, "[v10] chế độ Thường chết mất cả đêm"), (no_day1, "[v10] đồ nhặt Ngày 1 không vào giấc mơ"),
        (stale, "[v10] còn chữ nhắc ngày thứ bảy"), (lines, "[v10] Toby thiếu câu thoại"), (diary, "[v10] thiếu trang nhật ký ngày Rosie chết"),
        (no_warn, "[v10] thiếu màn cảnh báo nội dung"), (asset, "[v10] mép sương không có asset"), (coop_ok, "[v10] co-op không ghi cần duyệt package"),
        (ach, "[v10] thiếu thành tựu cho Rosie"), (gore, "[v10] có máu me lên trẻ em"), (mic_needed, "[v10] trợ năng không nói chơi được không cần micro"),
    ]


def run():
    out = []
    for mod in (kb7_mutation, kb8_mutation, kb9_mutation):
        for fn, label in mod.cases():
            out.append(mutated(fn, label))
    return out + [mutated(fn, label) for fn, label in cases()]


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    base = C.run()
    print("Dữ liệu gốc:", sum(ok for _, ok, _ in base), "/", len(base))
    res = run()
    for label, caught, _ in res:
        if not caught:
            print("BỎ LỌT  " + label)
    print("Bắt được", sum(c for _, c, _ in res), "/", len(res))
