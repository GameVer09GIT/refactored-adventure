# -*- coding: utf-8 -*-
"""Dữ liệu v8 = toàn bộ dữ liệu v7 + chế độ chơi, AI, nền tảng, đóng gói."""
from kb7_data import *          # noqa: F401,F403  (SINH, KHAC, ZONES, CHILDREN, ITEMS, PLAN, RULES…)
import kb7_data as _v7

RULES = dict(_v7.RULES)

# ------------------------------------------------------------------ Chế độ chơi
MODES = {
    "single": dict(name="Chơi đơn", players=(1, 1), characters=["Evelyn", "Alex"], pick="chọn 1",
                   night_lost_when="người chơi bị giết", mimic_voice="Julian (giọng làm sẵn)"),
    "coop": dict(name="Co-op 2 người", players=(2, 2), characters=["Evelyn", "Alex"], pick="mỗi người một nhân vật, không trùng",
                 night_lost_when="cả hai cùng bị giết", mimic_voice="đồng đội (phát lại câu đã ghi, có đồng ý)"),
}
COOP = dict(
    shared_calendar=True,           # dùng chung cuốn lịch 7 ngày
    dead_player_wakes_in_bed_same_night=True,
    kid_speed_bonus=0.10,           # các em nhanh hơn 10% khi có 2 người
    counter_uses_shared=True,       # 3 lần mỗi đêm là của cả nhóm, không nhân đôi
    save_owner="máy chủ phòng",
    two_person_tasks_required=False,  # việc hai người chỉ là lối tắt, không bắt buộc (cân bằng với chơi đơn)
)

# ------------------------------------------------------------------ Ứng dụng AI
# kind: "local" = chạy trên máy người chơi | "dev" = chỉ dùng lúc làm game | "online" = cần mạng lúc chơi
AI_FEATURES = [
    dict(key="mic", name="Micro phản ứng tiếng động", modes=["single", "coop"], kind="local", consent=True, voice=True,
         leaves_device=False, required=False, phase=1,
         what="Đo độ to giọng thật của người chơi. La hét, nói to khi đang trốn thì em trong khu nghe thấy và lao tới; thì thầm thì an toàn.",
         fallback="Tắt micro: chỉ còn tiếng động trong game (chạy, đồ đổ, đèn pin)."),
    dict(key="voicechat", name="Voice chat theo khoảng cách", modes=["coop"], kind="p2p", consent=True, voice=True,
         leaves_device=True, required=False, phase=3,
         what="Hai người nói chuyện nghe to nhỏ theo khoảng cách; các em nghe được độ to của voice chat như tiếng động.",
         fallback="Chat chữ và ra hiệu (ping) trên bản đồ sổ tay."),
    dict(key="stream", name="Khán giả livestream", modes=["single", "coop"], kind="dev", consent=False, voice=False,
         leaves_device=False, required=False, phase=1,
         what="Dùng AI viết sẵn vài nghìn bình luận theo tình huống (troll, cảnh báo ma sau lưng, tài khoản ma nói về Lord Blackwood), duyệt lại, lưu trong dữ liệu song ngữ. "
              "Lúc chơi, ChatDirector chọn câu theo sự kiện.",
         fallback="Không cần: chạy offline sẵn."),
    dict(key="mystery", name="Bí ẩn khác nhau mỗi ván", modes=["single", "coop"], kind="local", consent=False, voice=False,
         leaves_device=False, required=False, phase=2,
         what="Mỗi ván có một mã ván: kỷ vật giấu ở 1 trong 2–3 chỗ trong cùng khu; mã két và bài thơ gợi ý sinh từ mẫu soạn sẵn. "
              "Bộ kiểm tra logic chạy trên mã ván trước khi bắt đầu để chắc ván đó giải được.",
         fallback="Mã ván cố định (bố cục chuẩn của kịch bản)."),
    dict(key="mimic", name="Con quỷ nhại giọng", modes=["single", "coop"], kind="local", consent=True, voice=True,
         leaves_device=False, required=False, phase=4,
         what="Chơi đơn: con quỷ giả giọng Julian (giọng làm sẵn) gọi từ màn sương hoặc đường hầm. "
              "Co-op: game ghi vài câu đồng đội thật sự đã nói trong ván, cắt ghép và làm méo, phát lại sai ngữ cảnh để dụ người kia. Không sao chép giọng bằng AI.",
         fallback="Từ chối ghi âm: con quỷ dùng giọng Julian ở cả hai chế độ."),
    dict(key="keyword", name="Con quỷ nghe lén từ khóa", modes=["coop"], kind="local", consent=True, voice=True,
         leaves_device=False, required=False, phase=4,
         what="Một mô hình nhận dạng từ khóa nhỏ chạy trên máy (Unity AI Inference đã có trong dự án). Nói to tên phòng hoặc tên kỷ vật thì em trong khu đó đổi hướng tới nơi được nhắc.",
         fallback="Tắt: các em chỉ dựa vào tiếng động."),
    dict(key="dev", name="AI trong sản xuất", modes=[], kind="dev", consent=False, voice=False,
         leaves_device=False, required=False, phase=0,
         what="Giọng lồng tiếng (ElevenLabs), model 3D (TRELLIS / Tripo), viết nháp chữ và bình luận (mô hình ngôn ngữ). Khóa API giữ ngoài repo và ngoài bản build.",
         fallback="—"),
]
SHIP_API_KEYS = False               # bản build không chứa khóa API nào
COOP_PHASE = 3                      # co-op có từ giai đoạn 3 của lộ trình sản xuất

# ------------------------------------------------------------------ Nền tảng
PLATFORMS = [
    dict(key="win", name="Windows 10/11 64-bit", phase=1, supported=True, gamepad=True, kbm=True, mic="tùy chọn",
         gfx="D3D11 mặc định, D3D12 tùy chọn", net="Steam", why="Đã có công cụ build; đa số người chơi PC."),
    dict(key="deck", name="Steam Deck / Linux (qua Proton)", phase=3, supported=True, gamepad=True, kbm=False, mic="tùy chọn",
         gfx="Vulkan qua Proton; mức đồ họa riêng 800p/30 FPS", net="Steam", why="Chạy bản Windows qua Proton, không cần build riêng; chơi cùng người dùng Windows."),
    dict(key="mac", name="macOS (Apple Silicon)", phase=5, supported=True, gamepad=True, kbm=True, mic="tùy chọn (cần xin quyền)",
         gfx="Metal", net="Steam", why="Có thể sau: cần máy Mac để build và ký ứng dụng; hiệu ứng sương thể tích tự viết phải kiểm tra lại."),
    dict(key="console", name="PlayStation / Xbox / Switch", phase=None, supported=False, gamepad=True, kbm=False, mic="—",
         gfx="—", net="—", why="Cần bộ dev, giấy phép và chứng nhận của hãng; ngoài khả năng nhóm 1–2 người hiện tại. Switch quá yếu cho sương thể tích."),
    dict(key="mobile", name="Android / iOS", phase=None, supported=False, gamepad=False, kbm=False, mic="—",
         gfx="—", net="—", why="URP + sương thể tích + điều khiển góc nhìn thứ nhất không hợp điện thoại."),
]

# ------------------------------------------------------------------ Đóng gói và cấu hình
TIERS = [
    # tên, độ phân giải render, ô bóng đổ tối đa, sương thể tích, tầm nhìn (m), hậu kỳ, FPS mục tiêu
    dict(name="Thấp", scale=0.75, shadow_lights=4, fog="Tắt (dùng sương thường)", draw=120, post="Tối giản", fps=30),
    dict(name="Steam Deck", scale=0.85, shadow_lights=6, fog="Một nửa độ phân giải", draw=140, post="Cơ bản", fps=30),
    dict(name="Trung bình", scale=1.0, shadow_lights=8, fog="Một nửa độ phân giải", draw=150, post="Đầy đủ", fps=60),
    dict(name="Cao", scale=1.0, shadow_lights=12, fog="Đầy đủ", draw=170, post="Đầy đủ", fps=60),
    dict(name="Rất cao", scale=1.0, shadow_lights=16, fog="Đầy đủ + nhiễu chi tiết", draw=170, post="Đầy đủ + DoF", fps=60),
]
MIN_SPEC = dict(os="Windows 10 64-bit", cpu="4 nhân (Intel i5 thế hệ 6 / Ryzen 3)", ram="8 GB", gpu="GTX 1050 Ti / RX 570, 4 GB VRAM", disk="10 GB", tier="Thấp", fps=30)
REC_SPEC = dict(os="Windows 10/11 64-bit", cpu="6 nhân (i5 thế hệ 10 / Ryzen 5 3600)", ram="16 GB", gpu="GTX 1660 Super / RTX 2060, 6 GB VRAM", disk="10 GB SSD", tier="Cao", fps=60)
PACKAGING = dict(
    scripting="IL2CPP (bản phát hành), Mono (bản thử)",
    windows_gfx_order=["D3D11", "D3D12"],       # D3D12 làm GPU treo 2 lần trong Editor (2026-11-19)
    offline_single=True,                       # chơi đơn không cần mạng, không cần tài khoản
    coop_needs="Steam + mạng",
    save_dir="Application.persistentDataPath (giữ tên khoahon_save_*.json)",
    old_basement_lights_max=12,                # tầng hầm cũ phải giảm từ 96 đèn xuống tối đa 12 trước khi phát hành
    build_size_target_gb=5,
)
