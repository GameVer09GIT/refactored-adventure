# -*- coding: utf-8 -*-
"""Dữ liệu v11 (2 quái, 5 hồn ma hiền): v10 + Bà Peake hóa quỷ (trong nhà, dưới đất) + con quỷ Blackwood (ngoài trời, sương);
5 em không có model người — mỗi em là một đốm sáng màu theo hành, giọng nói, đồ vật tự dịch chuyển."""
import copy
from kb10_data import *          # noqa: F401,F403
import kb10_data as _v10

# ================================================================== Năm em: hồn ma hiền (đốm sáng)
WISP = {  # key: (màu, hình dạng, cách xuất hiện, hiệu quả vật gọi hồn, hành động giải trói, việc em giúp)
    "ollie": ("xanh lam",
              "đốm sáng xanh lam cỡ nắm tay, lơ lửng ngang tầm một đứa trẻ; nơi em dừng lại đọng một vệt nước nhỏ",
              "ban đêm, đốm sáng hiện ở Nhà Bếp và Phòng Ăn, hay đậu bên mép bể nước; nghe tiếng chìa khóa của Bà Peake là em tắt ngấm",
              "vệt đất làm đốm sáng rõ hẳn, nghe tiếng em khóc gọi mẹ; em đứng yên 30 giây để được trao kỷ vật",
              "ban đêm rắc đất cho em hiện rõ, gọi \"Ollie\", rồi đặt con thuyền gỗ vào đốm sáng",
              "vệt nước của Ollie dẫn tới những chỗ giấu đồ ở tầng trệt; em mở tủ chén bị kẹt; em gõ ly báo khi Bà Peake vào bếp"),
    "annie": ("xanh lá",
              "đốm sáng xanh lá nhỏ nhất, chập chờn như đom đóm; quanh em hơi thở đọng thành sương",
              "ban đêm, đốm sáng đậu trên xích đu ở mép sương; khi người chơi vào nấc 2 của màn sương, em đếm từ một tới mười để báo con quỷ đang tới",
              "Annie reo \"Giờ cơm rồi!\" và đốm sáng bay vụt về; sương mỏng đi, con quỷ mất dấu người chơi 20 giây",
              "ban đêm bước vào nấc 2 của màn sương cho tới khi nghe em đếm, rung chuông để em chạy về, rồi theo đốm sáng ra mép sương và đặt búp bê vào hốc cây sồi",
              "Annie thì thầm cảnh báo sớm hơn khi người chơi tới gần màn sương và đếm chậm lại cho người chơi kịp quay về; em chỉ ra những dấu vết trẻ con giấu ở rìa khuôn viên"),
    "rosie": ("cam",
              "đốm sáng màu cam, tàn lửa nhỏ bay quanh, có mùi khói",
              "ban đêm, đốm sáng đậu trên chiếc đèn lồng vỡ ở bãi tro sau Nhà Hale, làm đèn sáng lờ mờ như gọi người chơi lại gần",
              "lửa quanh đốm sáng tắt, nghe tiếng em cười như đứng dưới mưa; em đứng yên 30 giây",
              "ban đêm lúc trời mưa, tạt nước cho lửa quanh em tắt, rồi buộc dải ruy băng lên chiếc đèn lồng của em",
              "Rosie thắp sáng những ngọn đèn dọc đường giữa các nhà; con quỷ không bước vào vùng sáng của em"),
    "toby": ("vàng đất",
             "đốm sáng vàng đất, mờ, hay nằm sát mặt đất; nơi em ở có tiếng cào đất khe khẽ",
             "ban đêm, đốm sáng nằm ở đoạn hầm sập; em khóc khi nghe tiếng chân đi xa, vì sợ ở một mình",
             "tiếng khóc của Toby lặng đi theo tiếng nhạc; đốm sáng nằm yên tới hết bài (≈40 giây)",
             "ban đêm mở hộp nhạc, ngồi cạnh em tới hết bài, rồi đặt viên bi vào đốm sáng",
             "Toby mở đoạn hầm sập thành lối tắt từ hầm Nhà Hale tới hành lang xà lim của hầm tế (cửa Sảnh Tế vẫn bị 5 dấu ấn phong kín)"),
    "henry": ("trắng bạc",
              "đốm sáng trắng bạc, đều đặn sáng lên tối xuống theo tiếng tích tắc",
              "ban đêm, đốm sáng đứng trước chiếc đồng hồ lớn ở tầng 2; trước khi chuông điểm, em nhấp nháy nhanh để báo người chơi trốn",
              "đốm sáng thôi nhấp nháy trước ngọn lửa, sáng đều và đứng yên 30 giây",
              "ban đêm thắp nến trước đồng hồ lớn, lên dây chiếc đồng hồ bỏ túi cho chạy lại rồi đặt vào đốm sáng: \"Không cần chặn nữa. Mọi người được về rồi.\"",
              "đồng hồ lớn ngừng điểm chuông nên Bà Peake thôi bị gọi lên tầng 2; Henry cho biết 5 dấu ấn trên cửa Sảnh Tế sẽ tắt khi các em sẵn sàng"),
}
CHILDREN = copy.deepcopy(_v10.CHILDREN)
for c in CHILDREN:
    color, look, appear, effect, action, help_ = WISP[c["key"]]
    c["wisp_color"] = color
    c["look"] = look
    c["hunt"] = appear          # v11: trường cũ "hunt" giữ tên để không vỡ dữ liệu cũ, nội dung là "cách xuất hiện"
    c["appear"] = appear
    c["counter"] = c["counter"][:4] + (effect,)
    c["action"] = action
    c["help"] = help_
    c["dream"] = "(góc nhìn của em) " + c["dream"]
    c["wish"] = c["wish"][:2] + (c["wish"][2].replace("hóa giải", "giải trói"),) + c["wish"][3:]

# ================================================================== Hai quái
MONSTERS = [
    dict(key="peake", name="Bà Peake hóa quỷ", zones=["tret", "lau2", "ham"],
         senses="săn bằng tai: tiếng chạy, cửa, đồ vỡ, ly chén, giọng nói (cả micro nếu bật); trong tối nhìn kém nhưng thấy ánh đèn trong nhà",
         cannot="không ra ngoài trời; không vào tầng trệt và tầng trên Nhà Hale",
         escape="ra ngoài trời hoặc vào Nhà Hale; trong nhà thì cắt tầm nhìn rồi trốn",
         counters=["chiếu thẳng đèn pin vào mặt làm bà khựng lại 3 giây (một lần mỗi cuộc đuổi)", "trốn trong tủ, gầm giường", "ném chai dụ bà đi chỗ khác"],
         habit="đi tuần từng phòng, lẩm bẩm gọi tên các em; mỗi lần đồng hồ lớn điểm chuông (15 phút một lần) bà lên hành lang tầng 2 kiểm tra Phòng Trẻ Em; đi giữa dinh thự và hầm Nhà Hale bằng đường hầm thi công dưới bếp",
         look="người phụ nữ cao gầy trong bộ váy quản gia đen đã mục, tạp dề trắng ố, chùm chìa khóa bên hông; đầu cúi, mắt trắng đục, cổ nghiêng như bị dây kéo",
         fate="đêm cuối các em gọi tên bà: \"Bà Peake, không ai bị bỏ lại.\" Bà ngừng săn; ở trận cuối bà chắn cửa Sảnh Tế giữ chân con quỷ"),
    dict(key="demon", name="Con quỷ Blackwood", zones=["ngoai", "suong"],
         senses="bị ánh sáng thu hút: bật đèn pin ngoài trời là nó thấy từ xa; nghe tiếng động lớn; trong màn sương nó luôn biết người chơi ở đâu",
         cannot="không vào dinh thự và Nhà Hale trước đêm cuối; ban ngày rút vào sương",
         escape="vào dinh thự hoặc Nhà Hale; ngoài trời thì tắt đèn rồi trốn",
         counters=["tắt đèn pin và đứng yên", "trốn trong xe hoặc kho dụng cụ", "trong sương, rung chuông bạc (từ khi Annie ở giai đoạn 2): Annie chạy về, sương mỏng đi, nó mất dấu 20 giây"],
         habit="đi chậm quanh sân, đường, cổng, Nhà Hale và kho dụng cụ; trong màn sương nó nhanh hơn; lúc mưa to nó chậm lại",
         look="một bóng người rất cao mặc lễ phục, đầu là khoảng tối có sừng; bước đi không tiếng động, chỉ có tiếng cành gãy và hơi lạnh",
         fate="không được giải thoát: bị tiêu diệt khi Cổ Vật vỡ"),
]
RULES = dict(_v10.RULES)
RULES.update(kids_hunt=False, monsters=2, peake_outdoors=False, demon_indoors_before_final=False,
             bell_needs_annie_stage=2, monster_speed_cap=0.45, kids_have_models=False)

KID_LINES = {
    # giai đoạn: lạc lối, nhận ra, cảm ơn (giai đoạn 3), xin nguyện vọng, sẵn sàng siêu thoát
    "ollie": ["Lạnh quá… nắp bể nặng lắm…", "Anh/chị biết tên tớ à? Trốn đi, bà ấy tới đấy!", "Thuyền của tớ… Cảm ơn anh/chị.",
              "Annie có biết tớ lấy được búp bê cho em ấy không?", "Tớ nghe thấy biển rồi."],
    "annie": ["…tám… chín… mười… (khóc)", "Anh/chị chạy về đi! Em đếm chậm thôi, nó tới bây giờ!", "Búp bê của em! Anh Ollie lấy cho em đấy.",
              "Em muốn cảm ơn chị Rosie… chị ấy mang đèn đi tìm em.", "Giờ cơm rồi. Mình về thôi."],
    "rosie": ["Nóng quá… ai có nước không…", "Đừng bật đèn ngoài này… nó thấy đấy!", "Ruy băng của tớ… đèn sáng lại rồi.",
              "Toby sợ lạnh lắm. Tớ giấu tấm chăn trong kho…", "Ấm rồi."],
    "toby": ["Đừng đi… đừng để tớ một mình…", "Bài hát của sơ… anh/chị có biết không?", "Viên bi… tớ giữ mãi đấy.",
             "Anh Henry phải biết… lối ra đào xong rồi.", "Không tối nữa."],
    "henry": ["Sắp mười hai giờ… sắp rồi…", "Chuông sắp điểm. Bà Peake sẽ lên đây. Trốn đi!", "Đồng hồ của bố… nó chạy lại rồi.",
              "Tớ hứa với Ollie… cả nhóm sẽ ra biển.", "Không ai bị bỏ lại."],
}
KID_STAGE_NAMES = ["Lạc lối", "Nhận ra", "Được giải trói (giai đoạn 3)", "Xin nguyện vọng", "Sẵn sàng siêu thoát"]
PEAKE_LINES = [
    ("Đi tuần", "Giờ đi ngủ rồi. Ai còn thức?"),
    ("Đi tuần", "Ollie… Annie… Rosie… Toby… Henry… đủ cả chưa?"),
    ("Nghe tiếng động", "Đừng chạy trong nhà."),
    ("Thấy người chơi", "Ông chủ không thích khách."),
    ("Bị chiếu đèn", "Tắt đi… tôi không muốn nhìn…"),
    ("Khi đồng hồ điểm", "Mười hai giờ… lại mười hai giờ…"),
    ("Người chơi trốn thoát", "Tôi đã đứng đó. Tôi đã đứng đó."),
    ("Đêm cuối, khi các em gọi tên", "Các con… các con vẫn gọi ta sao?"),
]
DEMON_LINES = [
    ("Giấc mơ, từ lần chết thứ 5", "Sao phải tỉnh dậy? Ở lại đây. Cậu ta cũng đang ngủ ở đây mà."),
    ("Nhại giọng Julian, từ đêm 3", "Anh/chị ơi! Em ở đây! Trong sương này!"),
    ("Sảnh Tế — mở đầu", "Lại một vị khách. Ta đã thôi đếm từ lâu rồi."),
    ("Sảnh Tế — về các em", "Năm đứa trẻ chết vì cố cứu nhau. Thật cảm động. Thật vô ích."),
    ("Sảnh Tế — cám dỗ", "Ở lại làm chủ nơi này. Ta sẽ trả Julian cho ngươi."),
    ("Sảnh Tế — khi bị từ chối", "Vậy thì ngươi sẽ ở lại theo cách của ta."),
    ("Kết Hết Năm Ngày", "Năm ngày. Giống hệt cậu ta."),
    ("Sảnh Tế — về Bà Peake", "Bà ta muốn cứu chúng. Giờ bà ta canh chúng cho ta."),
]
DAY_TIMELINE = [
    ("Sáng", "07:00–17:00", 6, "Yên ắng, trời xám; hai quái nghỉ, các em ngủ. Chuẩn bị tối đa 2 khu."),
    ("Hoàng hôn", "17:00–21:00", 1, "Trời sập tối, nhạc đổi, tiếng chìa khóa vọng trong dinh thự; nhắc quay về Nhà Hale."),
    ("Chập tối", "21:00–00:00", 7, "Bà Peake bắt đầu đi tuần; con quỷ còn ở mép sương. Các em hiện ra."),
    ("Nửa đêm", "00:00–03:00", 9, "Cao điểm: đồng hồ lớn điểm chuông gọi Bà Peake lên tầng 2; mưa to (dịp giải trói Rosie, con quỷ chậm lại); hai quái nhanh nhất."),
    ("Gần sáng", "03:00–06:00", 7, "Dịu dần, sương lùi, con quỷ rút về sương; lúc an toàn hơn để làm nguyện vọng."),
]
PLAN = copy.deepcopy(_v10.PLAN)
PLAN[0] = (1, "Ban ngày (thật, trước lần ngủ đầu): tầng trệt (va li có túi đất) và ngoài trời (chuông bạc, chai rỗng, xà beng, can dầu). "
              "Đêm mở đầu: bị Bà Peake đuổi trong dinh thự, bị con quỷ đuổi ngoài sân, chết trong sương.", {})
PLAN = [(n, t.replace("hóa giải", "giải trói"), g) for n, t, g in PLAN]
ACHIEVEMENTS = [
    ("Gọi đúng tên", "Đưa một em lên giai đoạn 2"), ("Ollie", "Giải trói Ollie"), ("Annie", "Giải trói Annie"),
    ("Rosie", "Giải trói Rosie"), ("Toby", "Giải trói Toby"), ("Henry", "Giải trói Henry"),
    ("Không ai bị bỏ lại", "Đạt Kết Siêu Thoát"), ("Anh ấy cũng được về", "Giải thoát Julian (đủ 5 em và 7 cuộn băng)"),
    ("Bà ấy cũng được tha", "Giải thoát Bà Peake (Kết Siêu Thoát + đủ 7 trang nhật ký)"), ("Chữ của chính mình", "Tìm thấy ghi chú ván trước"),
    ("Tân Chủ Nhân", "Nhận lời con quỷ"), ("Bốn đêm", "Phá lời nguyền ở đêm 4"), ("Tỉnh táo", "Thắng mà không chết lần nào"),
    ("Ác Mộng", "Thắng ở chế độ Ác Mộng"), ("Cùng nhau", "Thắng ở co-op"), ("Người chép sử", "Đọc hết 7 trang nhật ký bà Peake"),
    ("Không một tiếng động", "Qua một đêm trong dinh thự mà Bà Peake không phát hiện lần nào"),
]
ENDING_TOKEN = dict(_v10.ENDING_TOKEN)
ENDING_TOKEN["how"] = "Ở trận cuối, sau khi Cổ Vật vỡ, đốm sáng của Ollie đặt lại chiếc vỏ ốc vào tay người chơi: \"Giữ lấy, nghe tiếng biển thay bọn em.\""
PEAKE_FREED_WHEN = "đạt Kết Siêu Thoát và đọc đủ 7 trang nhật ký của bà"
