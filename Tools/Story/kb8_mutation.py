# -*- coding: utf-8 -*-
"""Kiểm thử ngược v8: các ca của v7 + ca mới cho chế độ chơi, AI, nền tảng, đóng gói."""
import sys, copy, types
import kb8_data as D, kb8_checks as C
import kb7_mutation


def _clone():
    return types.SimpleNamespace(**{k: copy.deepcopy(getattr(D, k)) for k in dir(D) if k.isupper()})


def mutated(fn, label):
    m = _clone()
    fn(m)
    fails = [n for n, ok, _ in C.run(m) if not ok]
    return (label, bool(fails), fails[0] if fails else "")


def cases():
    def coop3(m): m.MODES["coop"]["players"] = (2, 3)
    def coop_dup(m): m.MODES["coop"]["characters"] = ["Alex", "Alex"]
    def coop_one_dies(m): m.MODES["coop"]["night_lost_when"] = "một người bị giết"
    def coop_double(m): m.COOP["counter_uses_shared"] = False
    def two_person(m): m.COOP["two_person_tasks_required"] = True
    def mic_no_consent(m): m.AI_FEATURES[0]["consent"] = False
    def online_req(m): m.AI_FEATURES[2]["kind"] = "online"; m.AI_FEATURES[2]["required"] = True
    def keys(m): m.SHIP_API_KEYS = True
    def leak(m): m.AI_FEATURES[0]["leaves_device"] = True
    def clone_voice(m): m.AI_FEATURES[4]["what"] = "Sao chép giọng đồng đội bằng AI."
    def early_coop(m): m.AI_FEATURES[5]["phase"] = 1
    def bad_mode(m): m.AI_FEATURES[1]["modes"] = ["pvp"]
    def tiers(m): m.TIERS[3]["shadow_lights"] = 2
    def dx12(m): m.PACKAGING["windows_gfx_order"] = ["D3D12", "D3D11"]
    def basement(m): m.PACKAGING["old_basement_lights_max"] = 96
    def netmix(m): m.PLATFORMS[2]["net"] = "Epic"
    def label_local(m): m.AI_FEATURES[1]["kind"] = "local"
    return [
        (coop3, "[v8] co-op cho tới 3 người"), (coop_dup, "[v8] hai người cùng chọn Alex"),
        (coop_one_dies, "[v8] co-op mất đêm khi chỉ một người chết"), (coop_double, "[v8] co-op nhân đôi lượt khắc chế"),
        (two_person, "[v8] có việc bắt buộc hai người"), (mic_no_consent, "[v8] micro không hỏi đồng ý"),
        (online_req, "[v8] bình luận livestream bắt buộc có mạng"), (keys, "[v8] bản build chứa khóa API"),
        (leak, "[v8] giọng chơi đơn gửi ra khỏi máy"), (clone_voice, "[v8] nhại giọng bằng sao chép giọng AI"),
        (early_coop, "[v8] nghe lén từ khóa làm trước khi có co-op"), (bad_mode, "[v8] tính năng gắn chế độ không tồn tại"),
        (tiers, "[v8] mức Cao ít bóng đổ hơn mức thấp"), (dx12, "[v8] Windows ưu tiên D3D12"),
        (basement, "[v8] giữ 96 đèn ở tầng hầm cũ"), (netmix, "[v8] nền tảng dùng hệ mạng khác (không chơi chéo)"),
        (label_local, "[v8] voice chat gửi qua mạng nhưng ghi là chạy trên máy"),
    ]


def run():
    v7 = []
    for fn, label in kb7_mutation.cases():
        v7.append(mutated(fn, label))
    return v7 + [mutated(fn, label) for fn, label in cases()]


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    base = C.run()
    print("Dữ liệu gốc:", sum(ok for _, ok, _ in base), "/", len(base))
    res = run()
    for label, caught, first in res:
        if not caught:
            print("BỎ LỌT  " + label)
    print("Bắt được", sum(c for _, c, _ in res), "/", len(res))
