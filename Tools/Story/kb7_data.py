# -*- coding: utf-8 -*-
"""Nguồn dữ liệu duy nhất của kịch bản v7. Mọi bảng trong file Word và mọi phép kiểm tra logic đều đọc từ đây."""

# ------------------------------------------------------------------ Ngũ Hành
SINH = ["Thủy", "Mộc", "Hỏa", "Thổ", "Kim"]                     # Thủy sinh Mộc sinh Hỏa sinh Thổ sinh Kim sinh Thủy
KHAC = {"Thủy": "Hỏa", "Hỏa": "Kim", "Kim": "Mộc", "Mộc": "Thổ", "Thổ": "Thủy"}   # X khắc KHAC[X]

# ------------------------------------------------------------------ Khu vực
ZONES = {
    "tret":  "Tầng trệt dinh thự",
    "lau2":  "Tầng 2 dinh thự",
    "ham":   "Tầng hầm (hầm Nhà Hale + Đường Hầm Thợ Xây)",
    "ngoai": "Ngoài trời (sân, đường, cổng, quanh Nhà Hale, kho dụng cụ)",
    "suong": "Mép sương và màn sương",
    "hale":  "Nhà Hale (an toàn)",
    "hamte": "Hầm tế dưới bếp (xà lim tới được qua lối tắt của Toby; Sảnh Tế chỉ mở đêm cuối)",
}
SAFE_ZONES = {"hale"}
DAY_REACHABLE = {"tret", "lau2", "ham", "ngoai", "suong", "hale"}   # ban ngày sương lùi nên mép sương đi được

# ------------------------------------------------------------------ Năm đứa trẻ (thứ tự = thứ tự chết = vòng tương sinh)
# clue: (tên + nơi tìm, zone, sao, chỉ hiện ban đêm, hé lộ)
CHILDREN = [
    dict(key="ollie", name="Oliver \"Ollie\"", short="Ollie", el="Thủy", zone="tret", age=9,
         trait="mơ làm thủy thủ, bơi giỏi nhất trại",
         death_date="18/12", death="Lord ném búp bê của Annie xuống bể nước dưới bếp. Ollie lặn xuống nhặt cho em; Lord đậy nắp bể lại.",
         saved_for="annie",
         look="cậu bé ướt sũng, môi tím, để lại vệt chân nước trên sàn",
         hunt="nghe tiếng nước, ly chén, tiếng chạy; tuần tra Nhà Bếp – Phòng Ăn – Tiền Sảnh; không lên cầu thang, không ra khỏi cửa chính",
         clues=[
             ("Nhật ký bà Peake, trang 18/12 — ngăn kéo Nhà Bếp", "tret", True, False, "Ollie lặn xuống bể nhặt búp bê cho Annie; Lord đậy nắp."),
             ("Vết cào nhỏ ở mặt trong nắp bể — Nhà Bếp", "tret", False, True, "Cậu bé đã cố đẩy nắp lên."),
             ("Va li của Ollie — tủ áo khoác Tiền Sảnh", "tret", True, False, "Ảnh mẹ và túi đất lấy từ mộ mẹ: \"Mẹ ơi, con sắp có nhà mới.\""),
             ("Sổ nhận nuôi trại Thánh Agnes — két sắt Phòng Làm Việc (mã 1924)", "tret", False, False, "Tên thật và mùa sinh của cả 5 em."),
         ],
         dream="Dưới làn nước tối, tay nắm chặt con búp bê, nắp bể sập xuống trên đầu.",
         relic=("Con thuyền gỗ nhỏ", "đáy bể nước Nhà Bếp", "tret", "day", "ban ngày nước rút mới với tới"),
         counter=("Túi đất mộ mẹ", "Thổ", "va li ở tủ áo khoác Tiền Sảnh", "tret",
                  "Ollie quỳ xuống ôm nắm đất, khóc gọi mẹ 15 giây, không bước qua vệt đất trong 30 giây"),
         action="ban đêm rắc đất cho em dừng lại, gọi \"Ollie\", rồi trao lại con thuyền gỗ",
         help="vệt chân nước của Ollie dẫn tới những chỗ giấu đồ ở tầng trệt; em mở tủ chén bị kẹt",
         wish=("muốn Annie biết anh đã lặn xuống lấy được búp bê cho em", "Bức vẽ của Ollie (hai anh em và con búp bê)", "gầm bàn Phòng Ăn", "tret",
               "mang tới hốc cây sồi ở mép sương cho Annie xem"),
         final="dội nước dập tắt bước chân con quỷ"),
    dict(key="annie", name="Annabelle \"Annie\"", short="Annie", el="Mộc", zone="suong", age=6,
         trait="út, thích leo cây và xích đu",
         death_date="19/12", death="Annie chạy vào rừng tìm người cứu anh Ollie. Bị bắt, bị trói vào gốc sồi già ở mép rừng, chết vì lạnh trong đêm.",
         saved_for="ollie",
         look="bé gái gầy, váy ngủ trắng lấm bùn, chân trần, môi tái vì lạnh",
         hunt="chỉ ở trong màn sương: đi vào nấc 2 là em bắt đầu chơi trốn tìm, đếm từ một tới mười; đếm xong mà người chơi chưa quay lại là bị bắt",
         clues=[
             ("Nhật ký bà Peake, trang 19/12 — hộp thư gắn trên cây sồi", "suong", True, False, "Annie chạy đi tìm người cứu anh Ollie; bà Peake đặt lại búp bê ở gốc sồi."),
             ("Sợi dây thừng mục quanh gốc sồi — mép sương phía tây", "suong", False, False, "Nơi em bị trói."),
             ("Thư sơ Agnes buộc trên xích đu — mép sương", "suong", True, False, "\"Nghe chuông là giờ cơm, các con nhớ về nhé.\""),
             ("Dấu chân trẻ con hướng vào rừng — mép sương phía nam", "suong", False, True, "Con đường em đã chạy đêm 19/12."),
         ],
         dream="Chạy trong rừng tuyết gọi người cứu anh Ollie. Tiếng chuông giờ cơm vọng từ ngôi nhà, mà em không về được nữa.",
         relic=("Búp bê vải", "hốc cây sồi ở mép sương", "suong", "day", "ban ngày sương lùi nên tới được an toàn"),
         counter=("Chuông bạc gọi giờ cơm", "Kim", "trạm gác cạnh cổng", "ngoai",
                  "Annie reo \"Giờ cơm rồi!\" và chạy về, sương mỏng đi, người chơi quay lại được an toàn"),
         action="ban đêm bước vào nấc 2 của màn sương cho tới khi em bắt đầu đếm, rung chuông để em chạy về, rồi theo em ra mép sương và đặt búp bê vào hốc cây sồi",
         help="Annie thì thầm cảnh báo khi người chơi đi quá gần màn sương; em chỉ ra những dấu vết trẻ con giấu ở rìa khuôn viên",
         wish=("muốn cảm ơn chị Rosie đã mang đèn ra rừng tìm em", "Vòng hoa dại Annie kết", "xích đu ở mép sương", "suong",
               "đặt lên chiếc đèn lồng của Rosie ở bãi tro sau Nhà Hale"),
         final="rễ cây trồi lên quấn chân con quỷ"),
    dict(key="rosie", name="Rosalind \"Rosie\"", short="Rosie", el="Hỏa", zone="ngoai", age=8,
         trait="gan dạ, luôn mang theo đèn lồng",
         death_date="20/12", death="Rosie lén mang đèn lồng và chăn ra rừng cho Annie. Bị bắt quả tang, bị thiêu trên đống lửa sau Nhà Hale.",
         saved_for="annie",
         look="bé gái tóc cháy xém, váy đen muội, cầm chiếc đèn lồng vỡ, tàn lửa bay quanh",
         hunt="bị ánh sáng thu hút: bật đèn pin ngoài trời là em thấy từ xa; tuần tra sân, đường, cổng, quanh Nhà Hale và kho dụng cụ; không vào dinh thự và Nhà Hale",
         clues=[
             ("Nhật ký bà Peake, trang 20/12 — kho dụng cụ", "ngoai", True, False, "Rosie mang đèn và chăn ra rừng cho Annie; bị thiêu, em xin nước."),
             ("Đống tro và cọc cháy — sau Nhà Hale", "ngoai", False, False, "Nơi em chết."),
             ("Hình vẽ than trên vách giếng — giữa sân", "ngoai", True, False, "Một bé gái đứng dưới mưa, cười. \"Rosie thích mưa.\""),
             ("Chiếc đèn lồng vỡ — bãi tro", "ngoai", False, True, "Ban đêm đèn tự sáng lờ mờ: nơi hồn em quay về."),
         ],
         dream="Bị trói trên đống củi, lửa liếm chân. Em xin nước. Mưa đổ xuống, nhưng đã quá muộn.",
         relic=("Ruy băng đỏ cháy sém", "trong đống tro sau Nhà Hale", "ngoai", "any", ""),
         counter=("Nước giếng (trong chai)", "Thủy", "giếng giữa sân + chai rỗng quanh sân", "ngoai",
                  "lửa trên người em tắt, em ngẩng mặt như đứng dưới mưa, biến mất 25 giây; lúc mưa to em yếu và chậm hơn"),
         action="ban đêm lúc trời mưa, tạt nước cho lửa tắt, rồi buộc dải ruy băng lên chiếc đèn lồng của em",
         help="Rosie thắp sáng những ngọn đèn dọc đường giữa các nhà; ngoài trời bớt tối",
         wish=("muốn đắp chăn cho Toby, vì Toby sợ lạnh và sợ ở một mình", "Tấm chăn len Rosie giấu", "kệ trên cùng kho dụng cụ", "ngoai",
               "mang xuống đường hầm đắp cho Toby"),
         final="dựng một vòng lửa chặn đường con quỷ"),
    dict(key="toby", name="Tobias \"Toby\"", short="Toby", el="Thổ", zone="ham", age=7,
         trait="ít nói, thích đào đất, sợ ở một mình",
         death_date="21/12", death="Toby lén đào một lối thoát trong đường hầm cho mình và anh Henry. Con quỷ làm sập đường hầm, chôn sống em cạnh vách của 8 người thợ.",
         saved_for="henry",
         look="cậu bé lấm đầy đất, móng tay tróc, thở khò khè như ngạt",
         hunt="chui lên từ đất, lần theo tiếng bước chân, bám riết vì sợ ở một mình; đường hầm tối đen, phải có đèn bão",
         clues=[
             ("Nhật ký bà Peake, trang 21/12 — hầm Nhà Hale", "ham", True, False, "Toby đào lối thoát cho mình và anh Henry; đường hầm sập."),
             ("Cái xẻng gỗ đồ chơi gãy — đoạn hầm sập", "ham", False, False, "Em đã đào bằng thứ này."),
             ("Bản nhạc ru của trại Thánh Agnes — Phòng Tám Người", "ham", True, False, "\"Mỗi tối sơ mở hộp nhạc, Toby mới chịu ngủ.\""),
             ("Hình vẽ bằng phấn trên vách — đoạn hầm sập", "ham", False, True, "Hai cậu bé nắm tay nhau bước ra ánh sáng: \"Toby + Henry.\""),
         ],
         dream="Đào, đào mãi. Đất trút xuống. Bóng tối. Xa xa, tiếng hộp nhạc.",
         relic=("Viên bi đất nung", "bàn tay xương nhỏ thò ra ở đoạn hầm sập", "ham", "any", ""),
         counter=("Hộp nhạc gỗ của trại", "Mộc", "Phòng Trẻ Em, tầng 2", "lau2",
                  "Toby ngồi xuống ôm gối nghe nhạc như được ru ngủ trong 20 giây"),
         action="ban đêm mở hộp nhạc, ngồi cạnh em tới hết bài, rồi đặt viên bi vào tay em",
         help="Toby mở đoạn hầm sập thành lối tắt từ hầm Nhà Hale tới hành lang xà lim của hầm tế (cửa Sảnh Tế vẫn bị 5 dấu ấn phong kín)",
         wish=("muốn báo cho anh Henry rằng lối thoát đã đào xong", "Bản đồ đường hầm Toby vẽ bằng phấn trên tấm ván", "đoạn hầm sập", "ham",
               "mang tới chiếc đồng hồ lớn ở tầng 2 cho Henry"),
         final="kéo đất sụt dưới chân con quỷ"),
    dict(key="henry", name="Henry", short="Henry", el="Kim", zone="lau2", age=11,
         trait="anh cả, mê đồng hồ, sợ bóng tối",
         death_date="22/12 (đông chí)", death="Nghi lễ phải hoàn tất lúc nửa đêm theo chiếc đồng hồ lớn ở tầng 2. Henry trèo vào trong đồng hồ chặn bánh răng, bị nghiến chết đúng lúc chuông điểm mười hai.",
         saved_for="all",
         look="cậu bé cao gầy, thân người gãy gập như bị bánh răng nghiến, đi theo tiếng tích tắc",
         hunt="nghe tiếng chân trong hành lang tầng 2; mỗi khi đồng hồ lớn điểm chuông (15 phút một lần) em lao tới chỗ người chơi; không xuống cầu thang",
         clues=[
             ("Nhật ký bà Peake, trang 22/12 — Phòng Gia Nhân", "lau2", True, False, "Henry trèo vào đồng hồ để chặn nghi lễ, chết lúc nửa đêm."),
             ("Bánh răng dính máu trong thân đồng hồ lớn — hành lang tầng 2", "lau2", False, False, "Nơi em chết."),
             ("Ghi chú của sơ Agnes — Phòng Trẻ Em", "lau2", True, False, "\"Henry sợ tối. Mỗi đêm phải để cho nó một cây nến.\""),
             ("Sổ tay vẽ bánh răng của Henry — Thư Viện", "lau2", False, True, "\"Nếu đồng hồ không điểm mười hai, nghi lễ không thành.\" (chữ ẩn)"),
         ],
         dream="Trong ruột đồng hồ, bánh răng siết dần. Em đếm tiếng chuông, gọi tên từng đứa em.",
         relic=("Đồng hồ bỏ túi bạc", "kẹt trong bánh răng đồng hồ lớn", "lau2", "day", "ban ngày con lắc đứng yên mới gỡ ra được"),
         counter=("Cây nến của sơ Agnes", "Hỏa", "hộp nến trong Phòng Trẻ Em, tầng 2", "lau2",
                  "Henry dừng lại trước ngọn lửa, thở chậm lại, không bước qua trong 30 giây"),
         action="ban đêm thắp nến trước đồng hồ lớn, lên dây chiếc đồng hồ bỏ túi cho chạy lại rồi trao cho em: \"Không cần chặn nữa. Mọi người được về rồi.\"",
         help="đồng hồ lớn ngừng điểm chuông; Henry cho biết 5 dấu ấn trên cửa Sảnh Tế sẽ tắt khi các em sẵn sàng",
         wish=("đã hứa với Ollie sẽ đưa cả nhóm ra biển", "Vỏ ốc biển", "Henry đưa khi được hóa giải (tầng 2)", "lau2",
               "đưa cho Ollie áp vào tai nghe tiếng sóng"),
         final="hãm thời gian lại, làm con quỷ chậm như trong mơ"),
]

# ------------------------------------------------------------------ Vật phẩm
# (tên, loại, ai dùng, tác dụng, giới hạn, nơi tìm, zone)
ITEMS = [
    # A — mở đường
    ("Đèn bão", "A", "Cả hai", "Đi trong Đường Hầm Thợ Xây", "1", "trại của Julian, Nhà Hale (cạn dầu)", "hale"),
    ("Can dầu", "A", "Cả hai", "Đổ vào đèn bão (~90 giây cháy mỗi lần)", "2 can", "kho dụng cụ", "ngoai"),
    ("Xà beng", "A", "Cả hai", "Nạy ván chắn đầu đường hầm ở hầm Nhà Hale", "1", "kho dụng cụ", "ngoai"),
    ("Mã két 1924", "C", "Cả hai", "Mở két sắt Phòng Làm Việc (chỉ có manh mối phụ)", "—", "bức vẽ \"Nhà mới 1924\" của các em, Nhà Hale", "hale"),
    # B — sống còn
    ("Pin D", "B", "Cả hai", "Đèn pin; thay bằng [R]", "4", "khắp nơi", "any"),
    ("Pin AA", "B", "Evelyn", "Máy ghi âm EVP", "4", "khắp nơi", "any"),
    ("Sạc dự phòng", "B", "Alex", "Điện thoại livestream + flash", "3", "khắp nơi", "any"),
    ("Pin máy quay", "B", "Alex", "Kính nhìn đêm", "3", "khắp nơi", "any"),
    ("Cuộn phim", "B", "Evelyn", "Chụp flash làm hiện dấu vết ẩn", "6 kiểu", "khắp nơi", "any"),
    ("Muối ngửi", "B", "Cả hai", "Hồi nhanh một ít lý trí", "3", "khắp nơi", "any"),
    ("Chai thủy tinh", "B", "Cả hai", "Ném gây tiếng động, dụ các em đi chỗ khác", "3", "sân, bếp, kho", "any"),
    ("Chai rỗng", "B", "Cả hai", "Múc nước giếng", "3", "quanh sân", "ngoai"),
]

# ------------------------------------------------------------------ Luật hệ thống (để kiểm tra chống kẹt)
RULES = dict(
    counter_uses_per_night=3,          # mỗi món khắc chế đánh thức ký ức tối đa 3 lần mỗi đêm, hồi lại lúc bình minh
    counter_recharges_at_dawn=True,
    seals_on_ritual_door=5,            # 5 dấu ấn trên cửa Sảnh Tế, mỗi em sẵn sàng siêu thoát làm tắt một dấu
    toby_shortcut_reaches_ritual_hall=False,
    toby_shortcut_reaches_cell=True,      # lối tắt dẫn tới xà lim (thi thể Julian) trước đêm cuối
    calendar_appears="sáng Ngày 2",   # xuất hiện ở lần tỉnh dậy đầu tiên, dù đêm 1 người chơi chết hay sống tới sáng
    ghosts_hunt_by_day=False,
    death_skips_rest_of_night=True,
    lose_at="bình minh sau đêm thứ 7",
)

# ------------------------------------------------------------------ Lộ trình gợi ý (kiểm tra 7 ngày là đủ)
# mỗi phần tử: (đêm, việc làm) — giai đoạn mỗi em đạt được sau đêm đó
PLAN = [
    (1, "Đêm mở đầu: bị cả 5 em truy sát, bị Annie bắt trong sương (bắt buộc).", {}),
    (2, "Ban ngày: va li (túi đất), thuyền gỗ, búp bê, chuông bạc, đọc nhật ký trang 18–19. Đêm: đọc manh mối ★, hóa giải Ollie và Annie.",
     {"ollie": 3, "annie": 3}),
    (3, "Ban ngày: ruy băng, chai rỗng, nhật ký trang 20; xà beng + dầu. Đêm (chờ mưa): hóa giải Rosie; làm nguyện vọng Ollie.",
     {"rosie": 3, "ollie": 4}),
    (4, "Ban ngày: đồng hồ bỏ túi, hộp nhạc, nến, nhật ký trang 21–22; xuống hầm đọc manh mối ★ của Toby lúc em đang ngủ. Đêm: hóa giải Henry; làm nguyện vọng Annie.",
     {"henry": 3, "annie": 4}),
    (5, "Ban ngày: viên bi, chăn len. Đêm: hóa giải Toby; làm nguyện vọng Rosie, Toby, Henry.",
     {"toby": 4, "rosie": 4, "henry": 4}),
    (6, "Đêm: phá lời nguyền ở hầm tế.", {}),
]
DAYS = 7
