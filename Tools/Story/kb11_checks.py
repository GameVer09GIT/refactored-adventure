# -*- coding: utf-8 -*-
"""Kiểm tra logic v11: toàn bộ v10 + 2 quái (Bà Peake trong nhà/dưới đất, con quỷ ngoài trời/sương) + 5 em là hồn ma hiền."""
import kb10_checks
import kb11_data as D

INDOOR = {"tret", "lau2", "ham"}
OUTDOOR = {"ngoai", "suong"}


def run(data=None):
    data = data or D
    R = list(kb10_checks.run(data))

    def check(name, ok, detail=""):
        R.append((name, bool(ok), detail))

    CH, RU, MO = data.CHILDREN, data.RULES, data.MONSTERS
    keys = [c["key"] for c in CH]
    peake = next((m for m in MO if m["key"] == "peake"), None)
    demon = next((m for m in MO if m["key"] == "demon"), None)
    check("[Quái] Có đúng 2 quái: Bà Peake và con quỷ Blackwood", len(MO) == 2 and peake and demon and RU["monsters"] == 2)
    if peake and demon:
        pz, dz = set(peake["zones"]), set(demon["zones"])
        check("[Quái] Hai quái không chồng lãnh thổ", not (pz & dz), str(pz & dz))
        check("[Quái] Mỗi khu của các em có đúng một quái canh", {c["zone"] for c in CH} <= (pz | dz))
        check("[Quái] Bà Peake chỉ trong nhà và dưới đất (không ra ngoài trời)", pz <= INDOOR and not RU["peake_outdoors"])
        check("[Quái] Tầng hầm có quái canh", "ham" in pz)
        check("[Quái] Con quỷ chỉ ngoài trời và sương, không vào nhà trước đêm cuối", dz <= OUTDOOR and not RU["demon_indoors_before_final"])
        check("[Quái] Không quái nào vào Nhà Hale", "hale" not in (pz | dz) and "hale" in data.SAFE_ZONES)
        check("[Quái] Mỗi quái có ít nhất 2 cách chống trả", all(len(m["counters"]) >= 2 for m in MO))
        check("[Quái] Bà Peake có lối được tha; con quỷ là trùm và bị tiêu diệt",
              "gọi tên" in peake["fate"] and "Cổ Vật" in demon["fate"] and getattr(data, "PEAKE_FREED_WHEN", ""))
        check("[Quái] Chuông bạc trong sương chỉ dùng được từ khi Annie ở giai đoạn 2",
              RU["bell_needs_annie_stage"] == 2 and any("giai đoạn 2" in c for c in demon["counters"]))
    check("[Quái] Tốc độ quái có giới hạn", 0 < RU["monster_speed_cap"] <= 0.5)
    check("[Em] Các em không săn người", not RU["kids_hunt"] and all("truy sát" not in (c["hunt"] + c["look"]) for c in CH))
    check("[Em] Các em không có model người: mỗi em là một đốm sáng có màu riêng",
          not RU["kids_have_models"] and all("đốm sáng" in c["look"] for c in CH) and len({c["wisp_color"] for c in CH}) == len(CH))
    check("[Em] Giấc mơ quay ở góc nhìn của em (không thấy mặt em)", all(c["dream"].startswith("(góc nhìn của em)") for c in CH))
    check("[Em] Vật gọi hồn làm đốm sáng đứng yên để được giúp", all("đứng yên" in c["counter"][4] or "nằm yên" in c["counter"][4] or "bay vụt về" in c["counter"][4] for c in CH))
    check("[Chữ] Bà Peake có câu đi tuần, khi bị chiếu đèn, khi đồng hồ điểm và đêm cuối",
          all(any(k in p[0] for p in data.PEAKE_LINES) for k in ("Đi tuần", "chiếu đèn", "đồng hồ", "Đêm cuối")))
    check("[Chữ] Con quỷ có câu về Bà Peake ở Sảnh Tế", any("Bà Peake" in d[0] for d in data.DEMON_LINES))
    check("[Chữ] Tên giai đoạn 1 không còn là \"Truy sát\"", data.KID_STAGE_NAMES[0] != "Truy sát")
    return R


if __name__ == "__main__":
    import sys
    sys.stdout.reconfigure(encoding="utf-8")
    res = run()
    for name, ok, d in res:
        if not ok:
            print("LỖI  " + name + (f"  [{d}]" if d else ""))
    print(f"{sum(ok for _, ok, _ in res)}/{len(res)} đạt")
