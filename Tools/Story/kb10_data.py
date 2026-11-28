# -*- coding: utf-8 -*-
"""Dữ liệu v10 (bản sản xuất): v9 + 5 ngày + nội dung chữ + dữ liệu sản xuất."""
import copy
from kb9_data import *          # noqa: F401,F403
import kb9_data as _v9

# ================================================================== 5 ngày
DAYS = 5
RULES = dict(_v9.RULES)
RULES.update(
    lose_at="bình minh sau đêm thứ 5",
    death_skips_rest_of_night=False,
    death_costs_game_hours=2,           # chết: tỉnh dậy ngay trên giường, đồng hồ nhảy thêm 2 giờ trong game
    nightmare_death_skips_night=True,   # Ác Mộng giữ luật cũ: chết là mất phần còn lại của đêm
    day1_counts_as_prep=True,           # đồ nhặt trước lần ngủ đầu tiên vẫn còn trong giấc mơ
    calendar_appears="sáng Ngày 2",
)
PLAN = [
    (1, "Ban ngày (thật, trước lần ngủ đầu): tầng trệt (va li có túi đất) và ngoài trời (chuông bạc, chai rỗng, xà beng, can dầu). Đêm mở đầu: bị cả 5 em truy sát, chết trong sương.", {}),
    (2, "Ban ngày: tầng trệt (thuyền gỗ, manh mối ★ của Ollie) và mép sương (búp bê, manh mối ★ của Annie). Đêm: hóa giải Ollie và Annie; làm nguyện vọng của Ollie.",
     {"ollie": 4, "annie": 3}),
    (3, "Ban ngày: ngoài trời (ruy băng, manh mối ★ của Rosie) và tầng 2 (đồng hồ bỏ túi, hộp nhạc, nến, manh mối ★ của Henry). "
        "Đêm (chờ mưa lúc nửa đêm): hóa giải Rosie và Henry; làm nguyện vọng của Annie và Henry.",
     {"rosie": 3, "henry": 4, "annie": 4}),
    (4, "Ban ngày: tầng hầm (viên bi, manh mối ★ của Toby) và ngoài trời (chăn len). Đêm: hóa giải Toby; làm nguyện vọng của Rosie và Toby; phá lời nguyền nếu kịp.",
     {"toby": 4, "rosie": 4}),
]
PLAN_DAY_ZONES = {1: {"tret", "ngoai"}, 2: {"tret", "suong"}, 3: {"ngoai", "lau2"}, 4: {"ham", "ngoai"}, 5: set()}
SPARE_NIGHT = 5

# Nhịp trong một ngày (độ khó Thường)
DAY_TIMELINE = [
    ("Sáng", "07:00–17:00", 6, "Yên ắng, trời xám; các em ngủ. Chuẩn bị tối đa 2 khu."),
    ("Hoàng hôn", "17:00–21:00", 1, "Trời sập tối, nhạc đổi; nhắc quay về Nhà Hale."),
    ("Chập tối", "21:00–00:00", 7, "Các em bắt đầu lang thang, chưa hung hăng."),
    ("Nửa đêm", "00:00–03:00", 9, "Cao điểm: đồng hồ lớn điểm chuông, mưa to (dịp hóa giải Rosie), các em nhanh nhất."),
    ("Gần sáng", "03:00–06:00", 7, "Dịu dần, sương lùi; lúc an toàn hơn để làm nguyện vọng."),
]
DIFFICULTY = [
    # tên, phút ban ngày, phút ban đêm, tốc độ các em, cái giá khi chết, ghi chú ván trước
    ("Dễ", 9, 23, "−10%", "+2 giờ trong game", "Có"),
    ("Thường", 7, 23, "Chuẩn", "+2 giờ trong game", "Có"),
    ("Ác Mộng (chế độ)", 5, 25, "+15%", "Mất phần còn lại của đêm", "Không"),
]

# sửa các dòng còn nhắc 7 ngày ở v9
JULIAN_TAPES = [t if t[1] != "ham" else (t[0], t[1], "Julian nghe tiếng đào dưới đất, ngày thứ tư.") for t in _v9.JULIAN_TAPES]
MOTIF = [m if m[0] != "Co-op" else ("Co-op", "Một người ở lại tới hết ngày thứ năm thì cả hai cùng thua.") for m in _v9.MOTIF]

# ================================================================== Nội dung chữ
INTRO = {
    "Evelyn": ["Julian là cộng sự của tôi. Chính tôi giao cho cậu ấy hồ sơ Blackwood.",
               "Mười bốn ngày rồi không một tin nhắn. Tòa soạn bảo tôi bỏ đi.",
               "Tôi không bỏ được."],
    "Alex": ["Ba trăm người xem. Tuần trước còn ba nghìn.",
             "Julian bảo nó tìm được thứ sẽ cứu cái kênh này. Đó là tin nhắn cuối.",
             "Đêm nay tôi lên sóng ở Blackwood. Và tôi đưa em tôi về."],
    "coop": ["Alex: \"Cô chắc là muốn đi cùng?\"",
             "Evelyn: \"Tôi là người gửi cậu ấy tới đây. Tôi phải đi.\""],
}
PEAKE_DIARY = [
    ("Trang đầu — 12/1924", "hale", "Hôm nay ông chủ đón năm đứa trẻ từ trại Thánh Agnes. Ollie, Annie, Rosie, Toby, Henry. Chúng vẽ ngay một bức tranh \"Nhà mới\" và viết bên dưới: Không ai bị bỏ lại. Tôi không hiểu vì sao ông chủ lại hỏi kỹ ngày sinh của từng đứa."),
    ("18/12", "tret", "Ông chủ ném búp bê của Annie xuống bể nước. Ollie lặn theo. Ông đậy nắp lại. Tôi đứng đó. Tôi đã đứng đó."),
    ("19/12", "suong", "Annie chạy vào rừng tìm người cứu anh nó. Họ trói con bé vào cây sồi già. Sáng nay tôi đặt búp bê lại dưới gốc cây."),
    ("20/12", "ngoai", "Rosie mang đèn và chăn ra rừng cho Annie. Đêm đó họ dựng một đống lửa sau nhà người thợ. Tôi nghe tiếng con bé xin nước, rồi không nghe gì nữa."),
    ("21/12", "ham", "Toby đào một lối ra dưới đất cho nó và Henry. Đêm qua đường hầm sập. Tôi nghe tiếng hộp nhạc dưới lòng đất cả đêm."),
    ("22/12", "lau2", "Henry trèo vào trong chiếc đồng hồ lớn. Nó nói nếu đồng hồ không điểm mười hai giờ thì nghi lễ không thành. Đồng hồ vẫn điểm."),
    ("23/12", "hamte", "Tôi sẽ đốt cuốn sổ của ông ta. Nếu ai đọc được những dòng này: chúng không xấu. Chúng chỉ đang chờ ai đó gọi đúng tên."),
]
KID_LINES = {
    # giai đoạn: truy sát, dịu lại, cảm ơn (giai đoạn 3), xin nguyện vọng, sẵn sàng siêu thoát
    "ollie": ["Xuống đây với tớ… nước lạnh lắm…", "Chạy đi… tớ không muốn… (ho sặc nước)", "Thuyền của tớ… Cảm ơn anh/chị.",
              "Annie có biết tớ lấy được búp bê cho em ấy không?", "Tớ nghe thấy biển rồi."],
    "annie": ["Một… hai… ba… trốn kỹ vào nhé…", "Anh/chị về đi… em đếm chậm thôi…", "Búp bê của em! Anh Ollie lấy cho em đấy.",
              "Em muốn cảm ơn chị Rosie… chị ấy mang đèn đi tìm em.", "Giờ cơm rồi. Mình về thôi."],
    "rosie": ["Tắt đèn đi! Tắt đi!", "Mưa… mưa đi mà…", "Ruy băng của tớ… đèn sáng lại rồi.",
              "Toby sợ lạnh lắm. Tớ giấu tấm chăn trong kho…", "Ấm rồi."],
    "toby": ["Đừng đi… đừng để tớ một mình…", "Bài hát của sơ… hát nữa đi…", "Viên bi… tớ giữ mãi đấy.",
             "Anh Henry phải biết… lối ra đào xong rồi.", "Không tối nữa."],
    "henry": ["Sắp mười hai giờ… sắp rồi…", "Đừng để đèn tắt… làm ơn…", "Đồng hồ của bố… nó chạy lại rồi.",
              "Tớ hứa với Ollie… cả nhóm sẽ ra biển.", "Không ai bị bỏ lại."],
}
KID_STAGE_NAMES = ["Truy sát", "Dịu lại", "Cảm ơn (giai đoạn 3)", "Xin nguyện vọng", "Sẵn sàng siêu thoát"]
DEMON_LINES = [
    ("Giấc mơ, từ lần chết thứ 5", "Sao phải tỉnh dậy? Ở lại đây. Cậu ta cũng đang ngủ ở đây mà."),
    ("Nhại giọng Julian, từ đêm 3", "Anh/chị ơi! Em ở đây! Trong sương này!"),
    ("Sảnh Tế — mở đầu", "Lại một vị khách. Ta đã thôi đếm từ lâu rồi."),
    ("Sảnh Tế — về các em", "Năm đứa trẻ chết vì cố cứu nhau. Thật cảm động. Thật vô ích."),
    ("Sảnh Tế — cám dỗ", "Ở lại làm chủ nơi này. Ta sẽ trả Julian cho ngươi."),
    ("Sảnh Tế — khi bị từ chối", "Vậy thì ngươi sẽ ở lại theo cách của ta."),
    ("Kết Hết Năm Ngày", "Năm ngày. Giống hệt cậu ta."),
]
CALENDAR = dict(boxes=5, drawn_by=["ollie", "annie", "rosie", "toby", "henry"],
                text="Năm ngày nữa nó sẽ ăn anh/chị. Giống anh Julian. Cứu bọn em đi.",
                last_box="Ô thứ năm (Henry vẽ): người đàn ông có sừng đang há miệng.")
SYSTEM_TEXTS = [
    ("Cảnh báo nội dung (trước menu)", "Trò chơi có nội dung kinh dị, cái chết của trẻ em (không mô tả trực diện) và những tình huống có thể gây ám ảnh. Có thể giảm cường độ hù dọa trong Cài đặt."),
    ("Đồng ý dùng micro", "Các hồn ma có thể nghe thấy giọng thật của bạn qua micro. Trò chơi chỉ đo độ to ngay trên máy, không ghi âm, không gửi đi đâu. Bạn có thể tắt bất cứ lúc nào."),
    ("Đồng ý ghi câu nói (co-op)", "Con quỷ có thể phát lại vài câu đồng đội bạn đã nói trong ván, cắt ghép và làm méo. Các đoạn này chỉ ở trên máy và bị xóa khi ván kết thúc. Cả hai người phải đồng ý."),
    ("Chế độ Thường", "Thua sau 5 ngày, giấc mơ bắt đầu lại; bạn sẽ tìm thấy ghi chú của chính mình."),
    ("Chế độ Ác Mộng", "Không có lần thứ hai. Thua là thua hoàn toàn."),
]

# ================================================================== Sản xuất
ASSETS = [
    # khu, vật, phục vụ cho, đã có / cần làm
    ("tret", "Bể nước có nắp đậy (nước rút ban ngày)", "Ollie: nơi chết, kỷ vật, manh mối vết cào", "Cần làm"),
    ("tret", "Tủ chén, bàn tiệc, va li nhỏ, két sắt", "Ollie: manh mối, túi đất; băng 2", "Có một phần (bàn tiệc, két sắt)"),
    ("lau2", "Đồng hồ lớn mở được thân, có bánh răng và con lắc", "Henry: nơi chết, kỷ vật, săn theo chuông", "Cần làm"),
    ("lau2", "Hộp nhạc gỗ, hộp nến, Phòng Trẻ Em", "Khắc chế Toby và Henry", "Cần làm"),
    ("ham", "Ván chắn đầu hầm, Phòng Tám Người (vách lộ xương), đoạn hầm sập, xẻng đồ chơi, bàn tay xương nhỏ", "Toby", "Có tầng hầm cũ (phải giảm đèn); đạo cụ cần làm"),
    ("ngoai", "Giếng có gàu, bãi tro + cọc cháy + đèn lồng vỡ, trạm gác cổng, chuông bạc", "Rosie, Annie (chuông)", "Cần làm"),
    ("ngoai", "Kho dụng cụ, xe của người chơi", "Xà beng, dầu, chăn len; pin trong hộc xe", "Có (nhà kho nhỏ, xe sedan)"),
    ("suong", "Xích đu gỗ, cây sồi già có hốc và hộp thư, dây thừng mục", "Annie", "Cần làm"),
    ("hale", "Giường gỗ của thợ cả, trại Julian, bức vẽ \"Nhà mới 1924\", cuốn lịch bút sáp 5 ô", "Lưu game, mở đầu", "Có nhà (Villa2); nội thất cần làm"),
    ("hamte", "Xà lim, Sảnh Tế bát giác, bệ đá 5 góc, Khối Cổ Vật, vạc máu đen", "Đêm cuối", "Có một phần (Sảnh Tế, Cổ Vật)"),
    ("nhan_vat", "5 em: một khung chung + 5 biến thể theo hành (ướt, lấm bùn, cháy xém, lấm đất, gãy gập)", "Kẻ săn / người được cứu", "Cần làm"),
    ("nhan_vat", "Con quỷ Blackwood (lễ phục, đầu là khoảng tối có sừng)", "Sảnh Tế, giấc mơ", "Cần làm (có thể dựa trên bóng ma Lord đã có)"),
]
AUDIO = [
    ("Nhạc", "Ban ngày (piano thưa), hoàng hôn (chuyển cảnh), chập tối, nửa đêm cao điểm, gần sáng, truy sát, Sảnh Tế, siêu thoát"),
    ("Chủ đề âm nhạc", "Bài ru \"Ngủ đi\" của trại Thánh Agnes: phát từ hộp nhạc, biến tấu trong nhạc nền, bản đầy đủ ở Kết Siêu Thoát"),
    ("Tiếng của từng em", "Ollie: nước nhỏ giọt, ho sặc · Annie: tiếng cười, tiếng đếm · Rosie: lửa lách tách · Toby: cào đất, thở khò khè · Henry: tích tắc, bánh răng"),
    ("Đồ vật", "Chuông bạc, hộp nhạc, đồng hồ lớn điểm chuông, gàu múc nước, rắc đất, nến bùng"),
    ("Môi trường", "Mưa, gió, sấm (đã có StormDirector), sương, sàn gỗ, cửa"),
    ("Lồng tiếng", "5 em × 5 câu, con quỷ 7 câu, Julian 7 cuộn băng, Evelyn/Alex câu nhặt đồ và lời dẫn; tiếng Việt và tiếng Anh"),
]
UI_SCREENS = [
    ("Cảnh báo nội dung", "Trước menu, một lần mỗi lần mở game."),
    ("Menu chính", "Chơi tiếp, Chơi mới, Co-op, Cài đặt, Thành tựu."),
    ("Chơi mới", "Chế độ (Thường / Ác Mộng – khóa tới khi thắng), độ khó, chọn nhân vật."),
    ("Đồng ý micro / ghi câu nói", "Bật tắt riêng từng thứ; đổi lại được trong Cài đặt."),
    ("HUD", "Tối giản: gợi ý tương tác, pin, biểu tượng micro khi đang nghe. Không có thanh lý trí."),
    ("Sổ tay", "Các em (manh mối, giai đoạn), Dòng thời gian 1924, Nhật ký bà Peake, Băng ghi âm, Ghi chú ván trước, Bản đồ."),
    ("Cuốn lịch", "Nhìn trên tường cạnh giường, không phải menu."),
    ("Tỉnh dậy / giấc mơ", "Giấc mơ ký ức (bỏ qua được), tỉnh dậy, đồng hồ trong game."),
    ("Kết thúc", "Cảnh cuối, thống kê, ghi chú cho ván sau (chế độ Thường)."),
    ("Co-op", "Tạo / vào phòng qua Steam, chọn nhân vật, trạng thái đồng ý ghi câu nói."),
    ("Cài đặt", "Đồ họa (mức, D3D11/D3D12), âm thanh, micro, phụ đề, cỡ chữ, cường độ hù dọa, rung màn hình, điều khiển."),
]
# hệ thống: tên, việc, tái dùng code hiện có (tên class trong dự án) hoặc "Mới"
SYSTEMS = [
    ("AI săn của các em", "Tuần tra, nghi ngờ, săn theo khu; giác quan riêng từng em", "HousekeeperBrain / HousekeeperAI (FSM thuần, có test) — cấu hình theo em"),
    ("Annie trong sương", "Đếm theo khoảng cách ra ngoài vùng chơi", "Mới (FogBoundary) + PresenceFX"),
    ("Rosie bị ánh sáng thu hút", "Đọc hướng và trạng thái đèn pin", "LightExposure (chỉ đọc đèn, không sửa đèn)"),
    ("Lý trí", "Ẩn, chỉ hiệu ứng giác quan", "SanityModel / SanitySystem + HorrorPostFX"),
    ("Pin và thay pin", "Pin theo dụng cụ, phím R", "PowerCells / BatteryPool / BatteryReload"),
    ("Livestream", "Bình luận theo sự kiện", "LivestreamChat / ChatDirector (+ thư viện câu viết sẵn)"),
    ("Nhặt đồ, tài liệu, sổ tay", "Đồ mở đường, đồ sống còn, manh mối", "Pickup / ReadableDocument / Notebook / DetectiveMindMap"),
    ("Băng ghi âm", "7 cuộn của Julian", "TapePlayer"),
    ("Dấu vết ban đêm", "Chỉ hiện với kính nhìn đêm / flash / EVP", "HiddenInk + NightVisionItem / FilmCameraItem / RecorderItem"),
    ("Trốn", "Tủ, gầm giường", "HidingSpot"),
    ("Mưa, gió, sấm", "Mưa to lúc nửa đêm", "StormDirector"),
    ("Nhạc căng thẳng, hù dọa", "Theo khu và giai đoạn", "TensionMusic / JumpscareFX / AmbientScares"),
    ("Kết thúc, Sảnh Tế", "Cám dỗ, trận cuối", "EndingRules / EndingDirector / RitualSequence"),
    ("Nhân vật, độ khó, luồng game", "Evelyn/Alex, Dễ/Thường/Ác Mộng", "CharacterProfile / CharacterLoadout / Difficulty / GameFlow"),
    ("Đồng hồ ngày/đêm và cuốn lịch", "5 ngày, 5 buổi, chết +2 giờ", "Mới (DayNightClock, Calendar)"),
    ("Giường và tỉnh dậy", "Lưu khi ngủ, tỉnh dậy sau khi chết, giấc mơ", "Mới (Bed, DreamDirector) — thay CheckpointManager"),
    ("Giai đoạn hóa giải và nguyện vọng", "4 giai đoạn mỗi em, vòng nguyện vọng", "Mới (ChildStage, WishChain) — logic thuần, có test"),
    ("Tốc độ theo tiến độ", "Thanh giận theo khu", "Mới (ZoneRage) — logic thuần, có test"),
    ("Micro", "Đo độ to trên máy", "Mới (MicLoudness)"),
    ("Bí ẩn mỗi ván", "Mã ván, chỗ giấu, câu đố mẫu", "Mới (MysterySeed) + bộ kiểm tra chạy trên mã ván"),
    ("Ghi chú giữa các ván", "Lưu ngoài file save của ván", "Mới (LoopNotes)"),
    ("Dữ liệu từ kịch bản", "Đọc story_data JSON tạo ScriptableObject", "Mới (công cụ Editor)"),
    ("Co-op", "2 người qua Steam", "Mới (cần duyệt package mạng)"),
]
SAVE_FIELDS = [
    ("Ván", "chế độ, độ khó, nhân vật, mã ván, ngày, buổi, giờ trong game"),
    ("Các em", "giai đoạn từng em, manh mối đã đọc, nguyện vọng đã xong, số lần bị từng em bắt, giấc mơ đã xem"),
    ("Đồ đạc", "đồ đang mang, đồ đã nhặt (để không hiện lại), số lần dùng món khắc chế trong đêm"),
    ("Khác", "băng đã nghe, số lần chết, lý trí, thanh giận từng khu"),
    ("Ngoài ván (giữ qua các ván)", "ghi chú ván trước, vạch khắc, các kết đã xem, Ác Mộng đã mở, khuôn mặt Tân Chủ Nhân, thành tựu"),
]
ACHIEVEMENTS = [
    ("Gọi đúng tên", "Đưa một em lên giai đoạn 2"), ("Ollie", "Hóa giải Ollie"), ("Annie", "Hóa giải Annie"), ("Rosie", "Hóa giải Rosie"),
    ("Toby", "Hóa giải Toby"), ("Henry", "Hóa giải Henry"), ("Không ai bị bỏ lại", "Đạt Kết Siêu Thoát"),
    ("Anh ấy cũng được về", "Giải thoát Julian (đủ 5 em và 7 cuộn băng)"), ("Chữ của chính mình", "Tìm thấy ghi chú ván trước"),
    ("Tân Chủ Nhân", "Nhận lời con quỷ"), ("Bốn đêm", "Phá lời nguyền ở đêm 4"), ("Tỉnh táo", "Thắng mà không chết lần nào"),
    ("Ác Mộng", "Thắng ở chế độ Ác Mộng"), ("Cùng nhau", "Thắng ở co-op"), ("Người chép sử", "Đọc hết 7 trang nhật ký bà Peake"),
]
ACCESSIBILITY = [
    ("Phụ đề", "Luôn có, cỡ chữ chỉnh được, có tên người nói và mô tả âm thanh quan trọng (tiếng đếm, tiếng chuông)."),
    ("Cường độ hù dọa", "Đầy đủ / Giảm (bớt âm lớn đột ngột, bớt nháy sáng) / Nhẹ."),
    ("Micro", "Tắt mặc định; chơi trọn vẹn không cần micro."),
    ("Điều khiển", "Đổi phím, giữ hoặc bấm để chạy/ngồi, hỗ trợ tay cầm đầy đủ."),
    ("Thị giác", "Gợi ý không chỉ dựa vào màu đỏ; tắt rung màn hình, méo hình, hạt phim."),
    ("Nghe kém", "Tiếng động quan trọng có biểu tượng hướng trên màn hình (tùy chọn)."),
]
CONTENT_POLICY = dict(
    child_violence_on_screen=False,     # không hiển thị cảnh bạo lực trực tiếp lên trẻ em
    deaths_shown="qua giấc mơ mờ, âm thanh, hậu quả và nhật ký; không cận cảnh",
    gore_on_children=False,
    target_rating="16+ (PEGI 16 / ESRB M)",
    warning_screen=True,
)
MILESTONES = [
    ("M0", "Bản thử một em (Ollie)", "Chơi được 1 vòng ngày/đêm; Ollie đi đủ 4 giai đoạn; giường lưu và tỉnh dậy; cuốn lịch; ghi log thời gian, số lần chết, chỗ kẹt; 3 người chơi thử."),
    ("M0b", "Dữ liệu từ kịch bản vào Unity", "Công cụ Editor đọc story_data JSON tạo ScriptableObject; bộ kiểm tra logic chạy thành EditMode test và đạt hết."),
    ("M1", "Trọn mạch chơi đơn", "5 em, 5 ngày, Kết Siêu Thoát và Hết Năm Ngày; chơi từ đầu tới cuối không kẹt; 5 người chơi thử, ít nhất 3 người thắng trong 2 lần."),
    ("M2", "Vòng khép kín", "Chế độ Thường/Ác Mộng, ghi chú ván trước, 7 cuộn băng và giải thoát Julian, bí ẩn mỗi ván (bộ kiểm tra chạy trên 100 mã ván ngẫu nhiên đều giải được)."),
    ("M3", "Hoàn thiện và đóng gói", "Âm thanh, lồng tiếng Việt/Anh, trợ năng, cảnh báo nội dung, các mức đồ họa; build Windows chạy trên 3 máy (yếu/vừa/mạnh) đạt FPS mục tiêu."),
    ("M4", "Co-op và Steam Deck", "Co-op 2 người qua Steam; Steam Deck 30 FPS, tay cầm đủ thao tác."),
    ("M5", "Tính năng AI nâng cao và phát hành", "Con quỷ nhại giọng, nghe lén từ khóa; trang Steam, bản demo."),
]

# ================================================================== Phụ lục
PICKUP_LINES = [
    # món, Evelyn, Alex
    ("Pin D", "Pin. Phải giữ đèn sáng.", "Pin. Đèn còn sống thêm chút nữa."),
    ("Đèn bão", "Đèn của Julian. Cạn dầu rồi.", "Cái đèn của nó. Phải kiếm dầu."),
    ("Can dầu", "Dầu hỏa. Đủ cho cái đèn bão.", "Can dầu. Ok, có lửa rồi."),
    ("Xà beng", "Cái này nạy được ván.", "Xà beng. Chat bảo cầm theo cho chắc."),
    ("Túi đất mộ mẹ", "Đất… cậu bé mang theo đất từ mộ mẹ.", "Ai lại để đất trong va li chứ…"),
    ("Chuông bạc gọi giờ cơm", "Chuông giờ cơm của trại mồ côi.", "Cái chuông bé xíu. Kêu nghe lạnh gáy."),
    ("Chai rỗng", "Một cái chai rỗng. Có thể đựng nước.", "Chai không. Để múc nước giếng."),
    ("Hộp nhạc gỗ của trại", "Hộp nhạc của một đứa trẻ.", "Hộp nhạc. Đừng có tự kêu đấy nhé."),
    ("Cây nến của sơ Agnes", "Một chút ánh sáng thôi cũng được.", "Nến. Đèn pin mà hết thì còn cái này."),
    ("Con thuyền gỗ nhỏ", "Một con thuyền gỗ… khắc chữ O.", "Thuyền đồ chơi. Còn ướt."),
    ("Búp bê vải", "Lạnh ngắt… như vừa ở ngoài tuyết.", "Búp bê. Chat đang hoảng thật kìa."),
    ("Ruy băng đỏ cháy sém", "Ruy băng buộc tóc… cháy dở.", "Ruy băng đỏ. Mùi khét vẫn còn."),
    ("Viên bi đất nung", "Viên bi… em ấy giữ đến cuối cùng.", "Viên bi. Tay nhỏ xíu vẫn nắm chặt."),
    ("Đồng hồ bỏ túi bạc", "Dừng ở mười hai giờ.", "Đồng hồ bạc. Kim đứng yên ở 12."),
]
AI_IN_STORY = [
    ("Micro", "Ollie, Toby, Henry vốn săn bằng tiếng động; micro chỉ thêm một nguồn tiếng động mới. Trốn trong tủ mà hét lên thì em trong khu nghe thấy."),
    ("Khán giả livestream", "Công cụ có sẵn của Alex. Tài khoản ma nhắc tội ác năm 1924 và có lúc gõ đúng tên thật của các em: một nguồn manh mối phụ."),
    ("Nhại giọng", "Con quỷ là kẻ nói dối: từ đêm 3 nó giả giọng Julian (hoặc đồng đội trong co-op) để dụ người chơi vào sương hoặc đường hầm."),
    ("Bí ẩn mỗi ván", "Mỗi ván con quỷ giấu kỷ vật ở chỗ khác trong cùng khu; nhật ký bà Peake luôn mô tả đúng chỗ của ván đó."),
    ("Nghe lén từ khóa", "Trong co-op, nói to tên phòng hay tên kỷ vật thì em trong khu đó nghe thấy và đổi hướng: buộc hai người nói nhỏ, đúng chất kinh dị."),
]
TEST_MATRIX = [
    ("Máy yếu (GTX 1050 Ti, 8 GB RAM)", "Mức Thấp giữ 30 FPS ở đêm đầu (5 em) và ở Đường Hầm Thợ Xây; không treo khi đổi khu."),
    ("Máy tầm trung (GTX 1660 / RTX 2060)", "Mức Cao giữ 60 FPS; sương thể tích và bóng đổ đúng."),
    ("Máy mạnh", "Mức Rất cao; không lỗi khi chạy D3D12."),
    ("Steam Deck", "Mức Steam Deck 30 FPS; tay cầm đủ mọi thao tác; chữ đọc được."),
    ("Co-op (Windows + Steam Deck)", "Vào phòng, đồng bộ cuốn lịch, một người chết – một người sống, cả hai cùng chết."),
]
ROUNDS = [
    # vòng, vấn đề, cách giải
    ("1", "Bản v6 dựa vào v5, không tự đứng được.", "Viết lại thành một tài liệu duy nhất."),
    ("1", "Món khắc chế dùng hữu hạn có thể hết trước khi hóa giải (kẹt game).", "3 lần mỗi đêm, hồi lại lúc bình minh."),
    ("1", "Lối tắt của Toby có thể vào Sảnh Tế quá sớm.", "Lối tắt chỉ tới xà lim; cửa Sảnh Tế có 5 dấu ấn."),
    ("1", "Cuốn lịch chỉ hiện sau lần chết đầu.", "Hiện ở lần tỉnh dậy đầu tiên trong mọi trường hợp."),
    ("1", "Có manh mối nằm ngoài khu của em đó.", "Mọi manh mối nằm trong khu của em (kiểm tra tự động)."),
    ("1", "Manh mối ★ chỉ hiện ban đêm.", "Manh mối ★ đọc được ban ngày."),
    ("1", "Hai lý do \"vì sao an toàn\" chồng nhau.", "8 người thợ giữ Nhà Hale; các em kéo linh hồn về giường."),
    ("1", "Mất hai nhân vật chính Evelyn/Alex.", "Khôi phục; manh mối ban đêm đọc được bằng công cụ của cả hai."),
    ("1", "Trận cuối bắt người chơi đặt kỷ vật đã trả cho các em.", "Các em tự đặt kỷ vật."),
    ("1", "Chưa chứng minh đủ thời gian.", "Lộ trình gợi ý được kiểm tra tự động."),
    ("1", "Julian \"đã giải cứu\" hai em nhưng hai em vẫn săn.", "Julian chỉ tìm ra tên và kỷ vật."),
    ("1", "Công thức tốc độ rải rác, không có giới hạn.", "Một bảng, giới hạn +45%."),
    ("1", "Kết Kẻ Hèn Nhát mâu thuẫn luật rời đi là chết.", "Bỏ."),
    ("2", "Hóa giải Annie ở mép sương trong khi em chỉ đếm ở nấc 2.", "Bước vào nấc 2, rung chuông, theo em ra mép sương."),
    ("2", "Hầm tế ghi chỉ mở đêm cuối dù xà lim tới được sớm.", "Xà lim mở sớm qua lối tắt; Sảnh Tế mở đêm cuối."),
    ("2", "Phạm vi an toàn của Nhà Hale chưa rõ.", "Tầng trệt và tầng trên an toàn; hầm thuộc khu Toby."),
    ("2", "Lộ trình bắt đọc manh mối ★ lúc em đang săn.", "Đọc ban ngày."),
    ("2", "Mã két xếp nhầm là đồ mở đường.", "Xếp là tùy chọn."),
    ("3", "Ý tưởng gốc để Mrs. Peake nghe lén nhưng bà không còn là kẻ săn.", "Chuyển vai cho các em và con quỷ."),
    ("3", "Sao chép giọng đồng đội có rủi ro pháp lý.", "Phát lại câu thật đã ghi (có đồng ý) hoặc giọng Julian làm sẵn."),
    ("3", "AI viết bình luận lúc chơi tốn tiền, cần mạng, có thể nói bậy.", "Sinh trước, duyệt, lưu trong dữ liệu."),
    ("3", "Câu đố do AI viết lúc chơi có thể không giải được.", "Ngẫu nhiên trong cùng khu + mẫu câu đố + kiểm tra từng ván."),
    ("3", "Co-op 4 người làm hỏng nhịp và phải bịa nhân vật.", "Co-op 2 người, đúng Evelyn và Alex."),
    ("3", "Co-op làm mất áp lực thời gian.", "Chỉ mất giờ khi cả hai cùng chết; các em nhanh hơn 10%; lượt khắc chế dùng chung."),
    ("3", "Chưa có package mạng.", "Co-op ở mốc M4, sau khi duyệt package."),
    ("3", "D3D12 làm GPU treo; tầng hầm cũ 96 đèn.", "Ưu tiên D3D11; tối đa 12 đèn."),
    ("3", "Console và điện thoại vượt khả năng nhóm.", "Windows, Steam Deck, macOS (sau)."),
    ("4", "Thua là mất hết vài giờ chơi.", "Chế độ Thường mang ghi chú sang ván sau; Ác Mộng giữ luật thua hoàn toàn."),
    ("4", "Giấc mơ chưa có điểm bắt đầu.", "Bắt đầu ở lần ngủ đầu tiên; tỉnh dậy còn vỏ ốc."),
    ("4", "Số phận Julian còn lửng.", "7 cuộn băng; đủ thì Julian được giải thoát."),
    ("4", "Kết Tân Chủ Nhân là ngõ cụt.", "Ván sau con quỷ mang khuôn mặt nhân vật đó."),
    ("4", "Ban ngày dễ thành đi gom đồ.", "Chỉ đủ chuẩn bị tối đa 2 khu."),
    ("4", "Co-op hai người làm cùng một việc.", "Manh mối ban đêm chia cho từng người."),
    ("4", "Chủ đề chưa có ở mọi điểm mốc.", "\"Không ai bị bỏ lại\" ở mở đầu, giữa game, trận cuối, hai kết, co-op."),
    ("4", "Kịch bản và dữ liệu game là hai nơi riêng.", "Một nguồn dữ liệu xuất JSON cho Unity."),
    ("4", "Đề xuất ma giả và manh mối giả.", "Bỏ theo yêu cầu; có kiểm tra chặn."),
    ("5", "7 ngày quá dài; chết mất cả đêm quá nặng.", "5 ngày, ngày 7 / đêm 23 phút, chết +2 giờ."),
    ("5", "Chỉ có tóm tắt, chưa có chữ thật.", "Lời dẫn, nhật ký, băng, lời các em, lời con quỷ, chữ hệ thống."),
    ("5", "Chưa có asset, âm thanh, giao diện.", "Có danh sách đầy đủ."),
    ("5", "Chưa biết dùng lại code nào.", "Ánh xạ 23 hệ thống sang class đã có hoặc mới."),
    ("5", "Chưa có dữ liệu lưu, thành tựu.", "Có."),
    ("5", "Chưa tính trợ năng và nội dung về cái chết của trẻ em.", "Không thể hiện trực diện, cảnh báo, 16+."),
    ("5", "Lộ trình sản xuất chưa có tiêu chí xong.", "7 mốc có tiêu chí."),
    ("6", "Bản v10 rút gọn, lược mất một số nội dung của các bản trước.", "Bổ sung Phụ lục: câu nhặt đồ, AI trong cốt truyện, kiểm thử trên nhiều máy, lịch sử đánh giá, kiểm thử ngược."),
]
