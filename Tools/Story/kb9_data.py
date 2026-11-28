# -*- coding: utf-8 -*-
"""Dữ liệu v9 = v8 + vòng khép kín (giấc mơ, các ván nối tiếp, Julian, ban ngày có lựa chọn, co-op bất đối xứng, chủ đề)."""
import copy
from kb8_data import *          # noqa: F401,F403
import kb8_data as _v8

RULES = dict(_v8.RULES)
RULES.update(
    sanity_effects="chỉ hiệu ứng giác quan: nhịp tim, méo hình, tiếng thì thầm",
    fake_clues=False,               # người dùng bỏ đề xuất 5 (2026-11-19): không có manh mối giả
    fake_ghosts=False,              # không có ma giả do lý trí thấp
    dream_starts="lần ngủ đầu tiên ở Ngày 1",
    day_zone_limit=2,               # mỗi ban ngày chỉ đủ chuẩn bị kỹ tối đa 2 khu
)

# ------------------------------------------------------------------ Lộ trình (sắp lại để mỗi ban ngày chuẩn bị tối đa 2 khu)
PLAN = [
    (1, "Đêm mở đầu: bị cả 5 em truy sát, bị Annie bắt trong sương (bắt buộc).", {}),
    (2, "Ban ngày: tầng trệt (va li có túi đất, thuyền gỗ, manh mối ★ của Ollie) và ngoài trời (chuông bạc, chai rỗng, xà beng, can dầu, manh mối ★ của Rosie). "
        "Đêm: hóa giải Ollie.", {"ollie": 3}),
    (3, "Ban ngày: mép sương (búp bê, manh mối ★ của Annie) và ngoài trời (ruy băng). Đêm (chờ mưa): hóa giải Annie rồi Rosie; làm nguyện vọng của Ollie.",
     {"annie": 3, "rosie": 3, "ollie": 4}),
    (4, "Ban ngày: tầng 2 (đồng hồ bỏ túi, hộp nhạc, nến, manh mối ★ của Henry) và tầng hầm (manh mối ★ của Toby, viên bi). "
        "Đêm: hóa giải Henry và Toby; làm nguyện vọng của Annie.", {"henry": 3, "toby": 3, "annie": 4}),
    (5, "Đêm: làm nguyện vọng của Rosie, Toby, Henry.", {"rosie": 4, "toby": 4, "henry": 4}),
    (6, "Đêm: phá lời nguyền ở hầm tế.", {}),
]
PLAN_DAY_ZONES = {1: set(), 2: {"tret", "ngoai"}, 3: {"suong", "ngoai"}, 4: {"lau2", "ham"}, 5: set(), 6: set()}

# ------------------------------------------------------------------ Co-op bất đối xứng: manh mối ban đêm chia cho hai người
# (chơi đơn: công cụ của nhân vật nào cũng đọc được mọi manh mối ban đêm)
COOP_NIGHT_READER = {"ollie": "Evelyn", "annie": "Alex", "rosie": "Evelyn", "toby": "Alex", "henry": "Evelyn"}
CHILDREN = copy.deepcopy(_v8.CHILDREN)
for c in CHILDREN:
    c["clues"] = [cl + ((COOP_NIGHT_READER[c["key"]] if cl[3] else None),) for cl in c["clues"]]   # phần tử thứ 6: ai đọc trong co-op

# ------------------------------------------------------------------ Vòng nối tiếp giữa các ván
META = {
    "thuong": dict(name="Thường (mặc định)", unlock="có sẵn", carry=["tên thật các em đã biết", "khu đã thấy kỷ vật (không chỉ chỗ cụ thể)", "vạch khắc đếm ngày trên khung giường"],
                   carry_kinds=["kien_thuc", "kien_thuc", "dau_vet"],
                   lose="giấc mơ tua lại từ lúc tới cổng; ván mới có ghi chú của chính người chơi ở trại Nhà Hale",
                   note_counts_as_star=1),
    "acmong": dict(name="Ác Mộng", unlock="sau khi thắng một lần", carry=[], carry_kinds=[],
                   lose="con quỷ nuốt linh hồn thật sự; thua hoàn toàn, về màn hình chính, xóa màn chơi",
                   note_counts_as_star=0, kid_speed_bonus=0.15),
}
# Loại thứ được mang sang ván sau: kien_thuc (điều đã biết), dau_vet (vạch khắc, ghi chú). Không bao giờ: do_vat, ky_vat, giai_doan, khac_che
NEVER_CARRIED = ["do_vat", "ky_vat", "giai_doan", "khac_che"]

# ------------------------------------------------------------------ Giấc mơ và vật chứng
ENDING_TOKEN = dict(item="Vỏ ốc biển", origin="henry",
                    how="Ở trận cuối, sau khi Cổ Vật vỡ, Ollie dúi lại chiếc vỏ ốc vào tay người chơi: \"Giữ lấy, nghe tiếng biển thay bọn em.\"")

# ------------------------------------------------------------------ Băng ghi âm của Julian (một cuộn mỗi khu, đọc được ban ngày)
JULIAN_TAPES = [
    ("Băng 1 — trại Nhà Hale", "hale", "Julian tới nơi, tìm thấy bức vẽ \"Nhà mới 1924\"."),
    ("Băng 2 — tủ chén Phòng Ăn", "tret", "Julian nghe tiếng nước nhỏ giọt và gọi được tên Ollie."),
    ("Băng 3 — xích đu mép sương", "suong", "Julian đặt búp bê lại hốc cây; Annie ngừng đếm một lúc."),
    ("Băng 4 — kho dụng cụ", "ngoai", "Julian hiểu vì sao Rosie ghét ánh sáng."),
    ("Băng 5 — Thư Viện tầng 2", "lau2", "Julian thấy đồng hồ lớn dừng ở 12 giờ ban ngày."),
    ("Băng 6 — hầm Nhà Hale", "ham", "Julian nghe tiếng đào dưới đất, ngày thứ sáu."),
    ("Băng cuối — xà lim hầm tế", "hamte", "\"Nếu ai nghe được… các em ở đây không xấu. Cứu chúng.\""),
]
JULIAN_FREED_WHEN = "hóa giải đủ 5 em và nghe đủ 7 cuộn băng"

# ------------------------------------------------------------------ Chủ đề xuyên suốt: "Không ai bị bỏ lại"
MOTIF = [
    ("Mở đầu", "Bức vẽ \"Nhà mới 1924\" có dòng chữ trẻ con: \"Không ai bị bỏ lại.\""),
    ("Giữa game", "Vòng nguyện vọng cuối: các em chỉ siêu thoát khi cả năm cùng xong."),
    ("Trận cuối", "Cả năm em cùng giữ chân con quỷ cho người chơi."),
    ("Kết Siêu Thoát", "Năm em vẫy tay; nếu đủ băng thì Julian cũng không bị bỏ lại."),
    ("Kết thua", "Người chơi là người bị bỏ lại; ván sau tìm thấy ghi chú của chính mình."),
    ("Co-op", "Một người ở lại tới hết ngày thứ bảy thì cả hai cùng thua."),
]

# ------------------------------------------------------------------ Tân Chủ Nhân nối vòng
NEW_MASTER_NEXT = "Ở chế độ Thường, ván sau con quỷ mang khuôn mặt nhân vật đã nhận lời ở ván trước."

# ------------------------------------------------------------------ Kiểm thử bằng người chơi thật (đề xuất 10)
VERTICAL_SLICE = dict(child="ollie", measure=["thời gian mỗi đêm", "số lần chết", "chỗ người chơi bị kẹt", "tỉ lệ dùng đúng món khắc chế"])
