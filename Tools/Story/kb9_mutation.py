# -*- coding: utf-8 -*-
"""Kiểm thử ngược v9: mọi ca của v7, v8 + ca mới cho vòng khép kín."""
import sys, copy, types
import kb9_data as D, kb9_checks as C
import kb7_mutation, kb8_mutation


def _clone():
    return types.SimpleNamespace(**{k: copy.deepcopy(getattr(D, k)) for k in dir(D) if k.isupper()})


def mutated(fn, label):
    m = _clone()
    fn(m)
    fails = [n for n, ok, _ in C.run(m) if not ok]
    return (label, bool(fails), fails[0] if fails else "")


def cases():
    def fake(m): m.RULES["fake_clues"] = True
    def carry_items(m): m.META["thuong"]["carry"].append("đồ đạc đang mang"); m.META["thuong"]["carry_kinds"].append("do_vat")
    def exact_spot(m): m.META["thuong"]["carry"][1] = "chỗ cụ thể của kỷ vật"
    def nm_carry(m): m.META["acmong"]["carry"] = ["tên thật các em"]; m.META["acmong"]["carry_kinds"] = ["kien_thuc"]
    def two_stars(m): m.META["thuong"]["note_counts_as_star"] = 2
    def nm_open(m): m.META["acmong"]["unlock"] = "có sẵn"
    def token(m): m.ENDING_TOKEN["item"] = "Chiếc còi"
    def tape_missing(m): m.JULIAN_TAPES = [t for t in m.JULIAN_TAPES if t[1] != "suong"]
    def day3(m): m.PLAN_DAY_ZONES[2] = {"tret", "ngoai", "suong"}
    def star_locked(m):
        c = m.CHILDREN[0]; cl = c["clues"][0]; c["clues"][0] = cl[:5] + ("Alex",)
    def one_reader(m):
        for c in m.CHILDREN:
            c["clues"] = [cl[:5] + (("Evelyn" if cl[3] else None),) for cl in c["clues"]]
    def motif(m): m.MOTIF = m.MOTIF[:3]
    return [
        (fake, "[v9] lý trí tạo manh mối giả (đề xuất 5 đã bỏ)"), (carry_items, "[v9] mang đồ đạc sang ván sau"),
        (exact_spot, "[v9] ghi chú chỉ đúng chỗ giấu kỷ vật"), (nm_carry, "[v9] Ác Mộng vẫn mang ghi chú"),
        (two_stars, "[v9] ghi chú cũ thay cả 2 manh mối ★"), (nm_open, "[v9] Ác Mộng mở ngay từ đầu"),
        (token, "[v9] vật chứng cuối game không có trong cốt truyện"), (tape_missing, "[v9] mép sương thiếu băng của Julian"),
        (day3, "[v9] một ban ngày chuẩn bị 3 khu"), (star_locked, "[v9] manh mối ★ chỉ một người đọc được trong co-op"),
        (one_reader, "[v9] co-op chỉ một người có manh mối riêng"), (motif, "[v9] chủ đề thiếu ở kết và co-op"),
    ]


def run():
    out = []
    for mod in (kb7_mutation, kb8_mutation):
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
