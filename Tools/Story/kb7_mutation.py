# -*- coding: utf-8 -*-
"""Kiểm thử ngược: cố tình làm sai dữ liệu, bộ kiểm tra phải bắt được từng lỗi."""
import sys, copy, types
sys.stdout.reconfigure(encoding="utf-8")
import kb7_data as D, kb7_checks as C


def mutated(fn, label):
    m = types.SimpleNamespace(**{k: copy.deepcopy(getattr(D, k)) for k in dir(D) if k.isupper()})
    fn(m)
    fails = [n for n, ok, _ in C.run(m) if not ok]
    return (label, bool(fails), fails[0] if fails else "")


def cases():
    def set_counter_el(m): c = m.CHILDREN[0]; c["counter"] = (c["counter"][0], "Kim") + c["counter"][2:]
    def move_clue(m): c = m.CHILDREN[1]; c["clues"][0] = (c["clues"][0][0], "ngoai") + c["clues"][0][2:]
    def star3(m): c = m.CHILDREN[2]; c["clues"][1] = c["clues"][1][:2] + (True,) + c["clues"][1][3:]
    def nightstar(m): c = m.CHILDREN[3]; c["clues"][0] = c["clues"][0][:3] + (True,) + c["clues"][0][4:]
    def relic_zone(m): c = m.CHILDREN[4]; c["relic"] = c["relic"][:2] + ("tret",) + c["relic"][3:]
    def swap_order(m): m.CHILDREN[0], m.CHILDREN[1] = m.CHILDREN[1], m.CHILDREN[0]
    def wish_wrong(m): c = m.CHILDREN[2]; c["wish"] = ("muốn gặp Henry",) + c["wish"][1:4] + ("đưa cho Henry",)
    def counter_hamte(m): c = m.CHILDREN[3]; c["counter"] = c["counter"][:3] + ("hamte",) + c["counter"][4:]
    def no_recharge(m): m.RULES["counter_recharges_at_dawn"] = False
    def shortcut(m): m.RULES["toby_shortcut_reaches_ritual_hall"] = True
    def late(m): m.PLAN = [p for p in m.PLAN if p[0] != 6] + [(7, "phá lời nguyền", {})]
    def bad_plan(m): m.PLAN[2] = (3, "x", {"rosie": 3, "toby": 4})
    def dup_zone(m): m.CHILDREN[4]["zone"] = "tret"
    def day_hunt(m): m.RULES["ghosts_hunt_by_day"] = True
    def annie_edge(m): m.CHILDREN[1]["action"] = "ban đêm đứng ở mép sương khi em đang đếm, rung chuông"
    def hamte_label(m): m.ZONES["hamte"] = "Hầm tế dưới bếp (chỉ mở đêm cuối)"
    def optional_as_a(m): m.ITEMS = [(it[0], "A") + it[2:] if it[0] == "Mã két 1924" else it for it in m.ITEMS]
    return [
        (set_counter_el, "Ollie dùng món khắc chế sai hành"),
        (move_clue, "manh mối của Annie nằm ngoài khu của em"),
        (star3, "Rosie có 3 manh mối ★"),
        (nightstar, "manh mối ★ của Toby chỉ hiện ban đêm"),
        (relic_zone, "kỷ vật của Henry nằm ở tầng trệt"),
        (swap_order, "đảo thứ tự chết Ollie/Annie"),
        (wish_wrong, "nguyện vọng của Rosie gửi nhầm người"),
        (counter_hamte, "hộp nhạc chỉ có ở hầm tế"),
        (no_recharge, "món khắc chế không hồi lại (có thể kẹt)"),
        (shortcut, "lối tắt của Toby vào thẳng Sảnh Tế"),
        (late, "lộ trình xong ở đêm 7 (hết đêm dự phòng)"),
        (bad_plan, "làm nguyện vọng của Toby khi Henry chưa được hóa giải"),
        (dup_zone, "hai em cùng một khu"),
        (day_hunt, "hồn ma săn cả ban ngày"),
        (annie_edge, "(vòng 2) hóa giải Annie ở mép sương, nơi em không đếm"),
        (hamte_label, "(vòng 2) hầm tế \"chỉ mở đêm cuối\" dù lối tắt tới được xà lim"),
        (optional_as_a, "(vòng 2) manh mối tùy chọn bị xếp là đồ mở đường"),
    ]


def run():
    return [mutated(fn, label) for fn, label in cases()]


if __name__ == "__main__":
    base = C.run()
    print("Dữ liệu gốc:", sum(ok for _, ok, _ in base), "/", len(base), "đạt")
    for label, caught, first in run():
        print(("BẮT ĐƯỢC  " if caught else "BỎ LỌT    ") + label + (f"  -> {first}" if caught else ""))
