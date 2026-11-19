# -*- coding: utf-8 -*-
"""Kịch bản v10 — bản sản xuất. Sinh toàn bộ từ kb10_data, kèm kết quả kiểm tra logic."""
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
exec(open(os.path.join(HERE, "docx_helpers.py"), encoding="utf-8").read())
import kb10_data as D
import kb10_checks
import kb10_mutation

CH, Z = D.CHILDREN, D.ZONES
BYK = {c["key"]: c for c in CH}
MODE = {"single": "Đơn", "coop": "Co-op"}
KIND = {"local": "Chạy trên máy", "dev": "Lúc làm game", "online": "Cần mạng", "p2p": "Qua mạng, chỉ tới đồng đội"}


def PART(title):
    p = doc.add_paragraph()
    r = p.add_run(title); r.bold = True; r.font.size = Pt(16); r.font.color.rgb = ACCENT
    p.paragraph_format.space_before = Pt(18); p.paragraph_format.keep_with_next = True


# ================================================================== Bìa
t = doc.add_paragraph(style="Title"); t.add_run("BLACKWOOD MANOR: THE SOUL-LOCK CURSE")
P("Kịch bản game — Bản v10 (bản sản xuất): Năm Ngày ở Blackwood", color=ACCENT).runs[0].bold = True
P("Kinh dị tâm lý Gothic · Khám phá – giải đố – sinh tồn · Góc nhìn thứ nhất · Chơi đơn và co-op 2 người", color=MUTED)
P("Windows (sau đó Steam Deck) · Khoảng 2,5 giờ cho lần thắng đầu · 16+", color=MUTED)
P("Cập nhật 19/11/2026 · Thay cho mọi bản trước · Sinh từ Tools/Story (kb10_data.py)", color=MUTED)
NOTE("Một câu:",
     "Đi tìm người thân mất tích ở dinh thự Blackwood, người chơi bị nhốt trong một giấc mơ 5 ngày, bị 5 hồn ma trẻ con truy sát mỗi đêm, "
     "và chỉ thoát được bằng cách hiểu, xoa dịu rồi giúp từng em siêu thoát trước khi con quỷ Blackwood nuốt mất linh hồn mình.")
T(["Khối", "Phần", "Dành cho"], [
    ["A. Cốt truyện", "1–5", "Cả nhóm"],
    ["B. Lối chơi", "6–14", "Thiết kế, lập trình"],
    ["C. Nội dung chữ và lời thoại", "15–19", "Viết, lồng tiếng, dịch"],
    ["D. Sản xuất", "20–30", "Lập trình, đồ họa, âm thanh, kiểm thử"],
], [5.0, 3.0, 8.6])

# ================================================================== A. CỐT TRUYỆN
PART("A. CỐT TRUYỆN")
H("1. Tổng quan", 1)
T(["Mục", "Nội dung"], [
    ["Mục tiêu", "Trong 5 ngày, đưa cả 5 hồn ma trẻ con tới trạng thái sẵn sàng siêu thoát rồi phá lời nguyền ở hầm tế."],
    ["Vòng chơi", "Ban ngày (an toàn, ngắn): chuẩn bị tối đa 2 khu. Ban đêm (nguy hiểm, dài): bị săn, tìm manh mối ban đêm, hóa giải các em. Ngủ trên giường ở Nhà Hale để lưu và chuyển buổi."],
    ["Thắng", "Kết Siêu Thoát: tỉnh dậy khỏi giấc ngủ đầu tiên, trong túi còn chiếc vỏ ốc; ra cổng thì 5 em vẫy tay tạm biệt."],
    ["Thua", "Hết Năm Ngày. Chế độ Thường: giấc mơ bắt đầu lại, có ghi chú của chính mình. Chế độ Ác Mộng: thua hoàn toàn, về màn hình chính."],
    ["Chế độ", "Chơi đơn (Evelyn hoặc Alex) và co-op 2 người (Evelyn + Alex)."],
    ["Thời lượng", "Mỗi ngày khoảng 30 phút (ngày 7, đêm 23); 5 ngày ≈ 2,5 giờ."],
], [3.0, 13.6])

H("2. Luật của thế giới", 1)
B("Năm 1924, Lord Arthur Blackwood vỡ nợ, lập giao kèo với một con quỷ: đổi linh hồn 5 đứa trẻ, mỗi em giữ một hành của Ngũ Hành, lấy của cải và tuổi thọ.", "Luật 1 — Giao kèo. ")
B("Linh hồn 5 em bị trói vào Khối Cổ Vật. Ban đêm con quỷ bắt các em đi săn người lạ trong khu của mỗi em; các em không muốn nhưng không cưỡng lại được.", "Luật 2 — Năm đứa trẻ. ")
B("Ai đã vào khuôn viên thì không rời đi được: đi ra xa là lạc vào màn sương và bị giết.", "Luật 3 — Giữ Mồi. ")
B("Mỗi người lạ có 5 ngày. Bình minh sau đêm thứ 5, con quỷ nuốt linh hồn người đó; nhưng những gì người ấy đã biết vẫn ở lại trong ngôi nhà.", "Luật 4 — Năm Ngày. ")
B("Vật thuộc hành khắc một em, gắn với ký ức thật của em, làm em tỉnh lại chốc lát. Mỗi món dùng được 3 lần mỗi đêm, hồi lại lúc bình minh.", "Luật 5 — Tương Khắc. ")
B("Em nào được nhớ đúng tên, được trả lại kỷ vật và hoàn thành nguyện vọng cuối thì thoát khỏi con quỷ, sẵn sàng siêu thoát. Đủ 5 em thì con quỷ có thể bị tiêu diệt.", "Luật 6 — Hóa Giải. ")
B("Từ lần ngủ đầu tiên ở Ngày 1, mọi chuyện diễn ra trong giấc mơ con quỷ giam người chơi. Đồ nhặt trước khi ngủ vẫn có trong giấc mơ.", "Luật 7 — Giấc Mơ. ")

H("3. Lịch sử", 1)
T(["Mốc", "Sự kiện"], [
    ["1921–1924", "Lord Blackwood xây dinh thự. Thợ cả Thomas Hale và 8 thợ xây sống ở Nhà Hale bên kia đường, đào đường hầm thi công tới hầm tế."],
    ["Thu 1924", "Lord giết Thomas và chôn 8 người thợ trong vách đường hầm. Linh hồn họ canh giữ Nhà Hale, nơi con quỷ không vào được."],
    ["12/1924", "Lord nhận nuôi 5 đứa trẻ từ trại mồ côi Thánh Agnes ở Ashford. Bà quản gia Eleanor Peake chăm sóc các em."],
    ["18–22/12/1924", "Tuần lễ đông chí: 5 em chết trong 5 đêm liền theo vòng tương sinh, mỗi em chết vì cố cứu một em khác."],
    ["23/12/1924", "Bà Peake định đốt sổ tà thuật và bị con quỷ giết. Nhật ký của bà là nguồn manh mối chính."],
    ["1953", "Giao kèo nuốt luôn Lord: ông hóa thành con quỷ Blackwood dưới hầm tế."],
    ["1978, 1996, 2009", "Gia đình Miller, tỉ phú Harrison Sterling, đội thợ cải tạo: đều mất tích sau 5 ngày (tài liệu đọc thêm)."],
    ["14 ngày trước", "Julian Vance tới, tìm ra tên và kỷ vật của Ollie và Annie, nhưng hết 5 ngày trước khi kịp hóa giải."],
    ["12/2026", "Người chơi tới tìm Julian."],
], [3.2, 13.4])

H("4. Nhân vật", 1)
T(["", "Evelyn Reid", "Alex Vance"], [
    [("Là ai", ""), "Nhà báo điều tra, cộng sự của Julian; chính cô giao cho cậu hồ sơ Blackwood.", "Streamer tâm linh, anh trai Julian."],
    [("Công cụ", ""), "Máy ghi âm EVP, máy ảnh film có flash, sơ đồ trinh thám.", "Điện thoại livestream (chat ma), kính nhìn đêm."],
    [("Pin riêng", ""), "Pin AA, cuộn phim.", "Sạc dự phòng, pin máy quay."],
    [("Chơi đơn", ""), "Alex không nghe máy nên cô đi một mình.", "Tòa soạn cấm Evelyn đi nên anh đi một mình."],
], [3.0, 6.8, 6.8])
B("Mất tích 14 ngày; trại, ghi chú, 5 vạch khắc và 7 cuộn băng của cậu dẫn đường người chơi. Thi thể cậu ở xà lim hầm tế.", "Julian Vance — ")
B("Lord Blackwood đã hóa quỷ: thân người đàn ông mặc lễ phục, đầu là một khoảng tối có sừng. Chỉ xuất hiện trong giấc mơ và ở Sảnh Tế.", "Con quỷ Blackwood — ")
B("Bà Peake (nhật ký), sơ Agnes (thư, ghi chú), thợ cả Thomas và 8 thợ xây (canh giữ Nhà Hale). Không ai là hồn ma săn người.", "Người lớn năm 1924 (chỉ trong lore) — ")

H("5. Năm đứa trẻ", 1)
T(["Hành", "Em", "Tuổi, tính cách", "Khu săn", "Kỷ vật", "Khắc chế (hành)"],
  [[c["el"], c["name"], f"{c['age']} tuổi, {c['trait']}", Z[c["zone"]], c["relic"][0], f"{c['counter'][0]} ({c['counter'][1]})"] for c in CH],
  [1.3, 2.6, 3.8, 3.4, 2.6, 2.9])
P("Câu hứa chung của các em, học từ trại mồ côi: \"Không ai bị bỏ lại.\"", italic=True, color=ACCENT)
H("5.1. Tuần lễ đông chí 1924", 2)
T(["Đêm", "Em", "Chuyện gì đã xảy ra", "Chết vì cố cứu"],
  [[c["death_date"], f"{c['short']} ({c['el']})", c["death"], "cả nhóm" if c["saved_for"] == "all" else BYK[c["saved_for"]]["short"]] for c in CH],
  [2.2, 2.4, 9.6, 2.4])
P("Cái chết của các em không bao giờ được thể hiện trực diện: chỉ qua giấc mơ mờ, âm thanh, nhật ký và hậu quả (PHẦN 29).", italic=True, color=MUTED)
H("5.2. Hồ sơ từng em", 2)
for c in CH:
    H(f"{c['short']} ({c['el']}) — {Z[c['zone']]}", 3)
    B(c["look"] + ".", "Dáng vẻ: ")
    B(c["hunt"] + ".", "Cách săn: ")
    T(["#", "Manh mối — nơi tìm", "Hé lộ điều gì"],
      [[f"{i + 1}{' ★' if cl[2] else ''}{(' (đêm · co-op: ' + cl[5] + ')') if cl[3] else ''}", cl[0], cl[4]] for i, cl in enumerate(c["clues"])],
      [2.4, 6.0, 8.2])
    rn, rwhere, _, _, rwhy = c["relic"]
    B(f"{rn}, ở {rwhere}" + (f" ({rwhy})." if rwhy else "."), "Kỷ vật: ")
    cn, cel, cwhere, _, ceff = c["counter"]
    B(f"{cn} ({cel} khắc {c['el']}), lấy ở {cwhere}. Hiệu quả: {ceff}.", "Khắc chế: ")
    B(c["action"] + ".", "Hóa giải (giai đoạn 3): ")
    B(c["help"] + ".", "Khi đã chuyển sang giúp đỡ: ")
    w = c["wish"]
    B(f"{w[0]}. Vật: {w[1]} ({w[2]}); {w[4]}.", "Nguyện vọng cuối: ")
    B(c["dream"], "Giấc mơ khi bị em bắt lần đầu: ")

# ================================================================== B. LỐI CHƠI
PART("B. LỐI CHƠI")
H("6. Khuôn viên", 1)
T(["Khu", "Gồm", "Ai săn ban đêm"], [
    [Z["tret"], "Tiền Sảnh, Phòng Ăn, Nhà Bếp (bể nước, nắp hầm), Phòng Khách, Phòng Làm Việc (két sắt).", "Ollie"],
    [Z["lau2"], "Hành lang có đồng hồ lớn, Phòng Trẻ Em, Phòng Gia Nhân, Thư Viện, Phòng Ngủ Chủ Nhân.", "Henry"],
    [Z["ham"], "Hầm Nhà Hale (ván chắn), hành lang thi công, Phòng Tám Người, đoạn hầm sập.", "Toby"],
    [Z["ngoai"], "Sân, giếng, con đường, cổng và trạm gác, xe, kho dụng cụ, bãi tro sau Nhà Hale.", "Rosie"],
    [Z["suong"], "Dải rừng quanh khuôn viên: xích đu, cây sồi già; ra xa là màn sương.", "Annie (chỉ trong sương)"],
    [Z["hale"], "Tầng trệt: trại Julian. Tầng trên: Phòng Ngủ An Toàn. (Hầm Nhà Hale thuộc khu tầng hầm.)", "Không ai"],
    [Z["hamte"], "Xà lim (thi thể Julian), Sảnh Tế (Khối Cổ Vật, cửa có 5 dấu ấn).", "Con quỷ, đêm cuối"],
], [4.6, 8.6, 3.4])
B("Mỗi em không rời khu của mình; chạy sang khu khác là thoát. Con quỷ và các em không vào được tầng trệt và tầng trên của Nhà Hale vì 8 người thợ canh giữ.", "Ranh giới: ")
H("6.1. Màn sương", 2)
T(["Nấc", "Khoảng cách", "Ban ngày", "Ban đêm"], [
    ["Mép sương", "Dải rừng", "An toàn; lấy búp bê, đọc manh mối của Annie.", "Lạnh, tiếng cười; vẫn an toàn."],
    ["1. Sương dày", "0–8 m", "Vẫn chặn đường.", "Âm thanh nhỏ dần, nhịp tim nhanh, cảnh báo theo nhân vật."],
    ["2. Trắng xóa", "8–16 m", "Bị đẩy về cổng.", "Annie đếm từ một tới mười."],
    ["3. Bị bắt", "Quá 16 m / đếm xong", "—", "Annie (sau khi hóa giải Annie: bóng tay con quỷ). Chết."],
], [2.6, 2.6, 5.4, 6.0])
H("6.2. Phòng Ngủ An Toàn", 2)
B("Giường gỗ của thợ cả ở tầng trên Nhà Hale. Ngủ để lưu; ngủ hồi lý trí lên 75%. Câu khắc trên đầu giường: \"Ngủ yên, chúng tôi gác.\"", "Chiếc giường: ")
B("Khi bị giết, chính các em kéo linh hồn người chơi về chiếc giường (đầu tiên là Ollie và Annie, hai em còn nhớ Julian đã gọi đúng tên mình).", "Vì sao tỉnh dậy ở đây: ")

H("7. Thời gian: 5 ngày, ngày ngắn – đêm dài", 1)
T(["Buổi", "Giờ trong game", "Phút thật (Thường)", "Cảm giác"], [[p[0], p[1], str(p[2]), p[3]] for p in D.DAY_TIMELINE], [2.6, 3.0, 2.6, 8.4])
B("Ngủ ban ngày thì sang ban đêm; ngủ ban đêm thì sang sáng hôm sau. Mỗi lần ngủ là một lần lưu.", "Ngủ: ")
B("Tỉnh dậy ngay trên giường, đồng hồ trong game nhảy thêm 2 giờ, lý trí 60%, em vừa bắt mình nhanh thêm 3%. Đồ nhặt sau lần ngủ gần nhất quay về chỗ cũ; manh mối đã đọc thì vẫn nhớ. (Ác Mộng: mất phần còn lại của đêm.)", "Bị giết: ")
B(f"Xuất hiện trên tường cạnh giường sáng Ngày 2, dù đêm 1 chết hay sống tới sáng. 5 ô, mỗi ô do một em vẽ theo nét riêng; {D.CALENDAR['last_box']} "
  f"Dòng chữ: \"{D.CALENDAR['text']}\" Mỗi sáng một ô bị gạch.", "Cuốn lịch: ")
B("Đêm 4 và đêm 5, lịch rỉ mực đỏ, tiếng con quỷ vọng từ dưới đất, các em nhanh thêm 10%.", "Gần hết hạn: ")
B(f"Ban ngày chỉ đủ chuẩn bị kỹ tối đa {D.RULES['day_zone_limit']} khu: người chơi phải chọn đêm nay tập trung vào em nào.", "Ban ngày có lựa chọn: ")
B("Ẩn, không có thanh. Lý trí thấp chỉ gây hiệu ứng giác quan (nhịp tim, méo hình, tiếng thì thầm); không có ma giả hay manh mối giả.", "Lý trí: ")

H("8. Mạch truyện", 1)
H("8.1. Ngày 1", 2)
T(["Bước", "Diễn biến", "Dạy người chơi"], [
    ["1. Tới nơi (chiều)", "Trời xám. Người chơi tới tìm Julian; cổng sắt mở hé. (Co-op: hai người cùng xe của Alex.)", "Di chuyển."],
    ["2. Khám phá ban ngày", "Sân, tầng trệt, kho dụng cụ. Pin trong hộc xe. Có thể lấy sẵn va li, chuông bạc, chai rỗng, xà beng, can dầu.", "Nhặt [E], thay pin [R]."],
    ["3. Nhà Hale", "Trại Julian: túi ngủ, ghi chú, băng 1, đèn bão cạn dầu, nhật ký bà Peake trang đầu, bức vẽ \"Nhà mới 1924\".", "Đọc tài liệu, nghe băng."],
    ["4. Hoàng hôn", "Ghi chú của Julian trên đầu giường: \"Trời tối thì đừng ra ngoài. Ngủ ở đây. Cái giường này an toàn.\"", "\"Ngủ trên giường để lưu.\""],
    ["5. Ngủ — giấc mơ bắt đầu", "Màn hình tối, tiếng mưa trên mái, đồng hồ nhảy sang 21:00.", "Ngủ ban ngày thì sang đêm."],
    ["6. Dấu hiệu", "Tiếng cười trẻ con, đồ chơi đổi chỗ, vệt chân ướt trên sàn bếp.", "Nỗi sợ tăng dần."],
    ["7. Bị cả 5 em truy sát", "Tầng trệt: Ollie lao ra. Cầu thang: đồng hồ điểm, Henry bò ra. Ra sân bật đèn: Rosie quay về phía ánh sáng. Dưới đất: tiếng Toby cào. (Các em xuất hiện lần lượt theo đường chạy, không vây cùng lúc.)",
     "Chạy, trốn, đổi khu là thoát."],
    ["8. Cố rời đi", "Xe không nổ máy. Đi bộ ra đường: sương dày dần, Annie đếm tới mười.", "Rời khuôn viên là chết."],
    ["9. Sáng Ngày 2", "Giấc mơ của Annie, rồi tỉnh dậy trên giường. Cuốn lịch 5 ô xuất hiện. 5 vạch khắc của Julian trên khung giường.", "Có hạn 5 ngày; các em là nạn nhân."],
], [3.2, 9.4, 4.0])
H("8.2. Lộ trình 5 ngày (gợi ý, đã kiểm tra tự động)", 2)
T(["Ngày", "Việc làm"], [[str(n), txt] for n, txt, _ in D.PLAN] + [[str(D.SPARE_NIGHT), "Dự phòng: phá lời nguyền nếu đêm 4 chưa kịp, hoặc bù cho những lần chết."]], [1.6, 15.0])
H("8.3. Đêm cuối", 2)
B("Mỗi em tới giai đoạn 4 thì một dấu ấn trên cửa Sảnh Tế tắt và một sợi xích trên nắp hầm bếp đứt. Đủ 5: dinh thự rung chuyển, nắp hầm bật mở.", "Mở đường: ")
B("Thi thể Julian và cuộn băng cuối (có thể đã tới sớm hơn qua lối tắt của Toby).", "Xà lim: ")
B("Con quỷ dụ: \"Ở lại làm chủ nơi này. Ta sẽ trả Julian cho ngươi.\" Nhận lời là Kết Tân Chủ Nhân.", "Cám dỗ: ")
B("Từ chối thì con quỷ đuổi theo; năm em giữ chân nó: " + "; ".join(f"{c['short']} {c['final']}" for c in CH) +
  ". Lần lượt theo thứ tự tương sinh, mỗi em đặt kỷ vật của mình lên một góc bệ đá; đủ 5 góc, người chơi đập vỡ Cổ Vật. " + D.ENDING_TOKEN["how"], "Trận cuối: ")

H("9. Hành trình hóa giải", 1)
T(["Giai đoạn", "Điều kiện để sang", "Em cư xử thế nào"], [
    [("1. Truy sát", ""), "Mặc định từ đêm đầu.", "Săn ngay khi thấy người chơi; món khắc chế chưa có tác dụng."],
    [("2. Dịu lại", ""), "Đọc 2 manh mối ★ (chế độ Thường: ghi chú ván trước thay được 1).", "Vẫn bị bắt đi săn nhưng chậm hơn 15%, khựng lại khi được gọi đúng tên; món khắc chế có tác dụng."],
    [("3. Giúp đỡ", ""), "Có kỷ vật; ban đêm dùng món khắc chế rồi làm hành động hóa giải.", "Cúi đầu cảm ơn; không săn nữa; khu an toàn; em giúp một việc; vật nguyện vọng xuất hiện."],
    [("4. Sẵn sàng siêu thoát", ""), "Hoàn thành nguyện vọng cuối (em nhận đã ở giai đoạn 3).", "Ngồi chờ trên bậc thềm Nhà Hale; một dấu ấn tắt."],
    [("Siêu thoát", ""), "Phá lời nguyền.", "Cả 5 em cùng siêu thoát."],
], [3.2, 5.4, 8.0])
T(["Em", "Nguyện vọng", "Vật (nơi)", "Gửi tới"],
  [[c["short"], c["wish"][0], f"{c['wish'][1]} ({c['wish'][2]})", CH[(i + 1) % 5]["short"]] for i, c in enumerate(CH)], [2.2, 5.6, 5.6, 3.2])
T(["Yếu tố (chỉ ban đêm)", "Tốc độ em trong khu"], [
    ["Nhặt vật phẩm / đọc manh mối / làm một việc trong khu", "+2% / +3% / +4%"], ["Nhặt kỷ vật của chính em đó", "+8%"],
    ["Em vừa bắt được người chơi", "+3% mỗi lần"], ["Đêm 4 và đêm 5", "+10%"], ["Em ở giai đoạn 2", "−15%"],
    ["Em trước trong vòng tương sinh đã ở giai đoạn 3", "−20%"], ["Giới hạn", "Không quá +45% so với tốc độ gốc"],
], [11.0, 5.6])

H("10. Vật phẩm", 1)
T(["Món", "Loại", "Ai dùng", "Tác dụng", "Tối đa", "Nơi tìm"],
  [[it[0], {"A": "Mở đường", "B": "Sống còn", "C": "Tùy chọn"}[it[1]], it[2], it[3], it[4], it[5]] for it in D.ITEMS], [2.8, 2.0, 1.7, 4.6, 1.6, 3.9])
T(["Em", "Món khắc chế (nơi)", "Kỷ vật (nơi)", "Vật nguyện vọng (nơi)"],
  [[c["short"], f"{c['counter'][0]} ({c['counter'][2]})", f"{c['relic'][0]} ({c['relic'][1]})", f"{c['wish'][1]} ({c['wish'][2]})"] for c in CH], [2.0, 4.8, 4.8, 5.0])
B("Đồ mở đường, kỷ vật, vật nguyện vọng không vứt được, không mất hẳn khi chết. Món khắc chế 3 lần mỗi đêm, hồi lúc bình minh. "
  "Hết sạch pin D thì túi ngủ ở trại Julian có thêm 1 viên mỗi sáng (tối đa 3 lần). Quá 10 phút không tiến triển thì sổ tay hiện gợi ý.", "Chống kẹt: ")

H("11. Các kết thúc", 1)
T(["Kết thúc", "Điều kiện", "Cảnh cuối"], [
    [["KẾT SIÊU THOÁT", "(True)"], "Cả 5 em ở giai đoạn 4 và phá lời nguyền trước bình minh sau đêm thứ 5.",
     ["Bật dậy trên giường ở Nhà Hale, nắng sớm; cuốn lịch và vạch khắc đã biến mất. Điện thoại hiện đúng ngày tới nơi: \"Chỉ là… một giấc mơ?\"",
      "Ra cổng, xe nổ máy, sương đã tan. Ngoái lại: 5 em đứng trên bậc thềm Nhà Hale. Annie vẫy tay, Rosie vẫy đèn lồng, Ollie và Toby cười, Henry cúi đầu cảm ơn.",
      "Nếu đã nghe đủ 7 cuộn băng: sau lưng các em có bóng Julian, gật đầu rồi tan vào nắng.",
      "Trong túi áo: chiếc vỏ ốc. Áp vào tai, nghe tiếng biển. (Co-op: hai người cùng ngoái lại từ trong xe.)"]],
    [["HẾT NĂM NGÀY", "(Thua)"], "Bình minh sau đêm thứ 5 mà chưa phá được lời nguyền.",
     ["Không còn ai kéo người chơi về giường. Con quỷ đứng cuối giường: \"Năm ngày. Giống hệt cậu ta.\" Năm em đứng quanh, khóc.",
      "Chế độ Thường: giấc mơ tua lại từ lúc tới cổng; ở trại Nhà Hale có ghi chú và vạch khắc của chính người chơi.",
      "Chế độ Ác Mộng: thua hoàn toàn, về màn hình chính, xóa màn chơi."]],
    [["TÂN CHỦ NHÂN", "(Kết phụ)"], "Nhận lời con quỷ.",
     "Người chơi thay con quỷ làm chủ; năm em bị trói chặt hơn. Vài tháng sau một chiếc xe dừng trước cổng: \"Vào đi… nhà đang đợi.\" Chế độ Thường: ván sau con quỷ mang khuôn mặt nhân vật này."],
], [3.0, 3.8, 9.8])

H("12. Vòng khép kín", 1)
th, am = D.META["thuong"], D.META["acmong"]
T(["", th["name"], am["name"]], [
    [("Mở khi nào", ""), th["unlock"], am["unlock"]],
    [("Thua sau 5 ngày", ""), th["lose"].capitalize() + ".", am["lose"].capitalize() + "."],
    [("Mang sang ván sau", ""), "; ".join(th["carry"]) + ".", "Không gì cả."],
    [("Độ khó", ""), "Chuẩn.", f"Các em nhanh hơn {int(am['kid_speed_bonus'] * 100)}%; chết mất cả đêm."],
], [3.0, 6.8, 6.8])
B("Ván sau, câu đầu tiên của nhân vật khi thấy ghi chú cũ: \"Đây là… chữ của mình?\"", "Ván sau bắt đầu: ")
B(f"Julian được giải thoát khi người chơi {D.JULIAN_FREED_WHEN}.", "Julian: ")
T(["Cuộn băng", "Khu", "Nội dung"], [[t[0], Z[t[1]], t[2]] for t in D.JULIAN_TAPES], [4.4, 5.0, 7.2])
T(["Chủ đề \"Không ai bị bỏ lại\" ở đâu", "Thể hiện thế nào"], [list(m) for m in D.MOTIF], [4.6, 12.0])

H("13. Chế độ chơi", 1)
T(["", "Chơi đơn", "Co-op 2 người"], [
    [("Nhân vật", ""), "Evelyn hoặc Alex.", "Evelyn và Alex, không trùng."],
    [("Cuốn lịch", ""), "5 ngày.", "Dùng chung 5 ngày; hết hạn thì cả hai cùng thua."],
    [("Bị giết", ""), "+2 giờ trong game.", "Một người chết: tỉnh dậy ngay, không mất giờ, giữ đồ. Cả hai cùng chết: +2 giờ, quay về lần ngủ gần nhất."],
    [("Độ khó", ""), "Chuẩn.", "Các em nhanh hơn 10%; lượt khắc chế dùng chung."],
    [("Manh mối ban đêm", ""), "Ai cũng đọc được.", "Chia cho từng người (Evelyn nghe EVP, Alex nhìn đêm); phải trao đổi."],
    [("Con quỷ nhại giọng", ""), "Giọng Julian làm sẵn.", "Phát lại câu đồng đội đã nói (có đồng ý)."],
    [("Lưu game", ""), "Trên máy.", "Trên máy chủ phòng."],
], [3.0, 5.2, 8.4])

H("14. Độ khó", 1)
T(["Mức", "Ban ngày (phút)", "Ban đêm (phút)", "Tốc độ các em", "Khi chết", "Ghi chú ván trước"], [list(map(str, d)) for d in D.DIFFICULTY], [3.4, 2.4, 2.4, 2.6, 3.4, 2.4])

# ================================================================== C. NỘI DUNG CHỮ
PART("C. NỘI DUNG CHỮ VÀ LỜI THOẠI")
P("Bản tiếng Việt dưới đây là bản gốc; bản tiếng Anh dịch khi đưa vào bảng chữ của game. \"anh/chị\" đổi theo nhân vật người chơi (Alex/Evelyn).", italic=True, color=MUTED)
H("15. Lời dẫn mở đầu", 1)
for who, label in (("Evelyn", "Evelyn"), ("Alex", "Alex"), ("coop", "Co-op")):
    P(" ".join(D.INTRO[who]), bold_lead=label + ": ")
H("16. Nhật ký bà Peake", 1)
T(["Trang", "Nơi tìm", "Nội dung"], [[e[0], Z[e[1]], e[2]] for e in D.PEAKE_DIARY], [3.0, 3.8, 9.8])
H("17. Băng ghi âm của Julian", 1)
T(["Cuộn", "Nội dung"], [[t[0], t[2]] for t in D.JULIAN_TAPES], [5.0, 11.6])
H("18. Lời các em theo giai đoạn", 1)
T(["Em"] + D.KID_STAGE_NAMES, [[BYK[k]["short"]] + D.KID_LINES[k] for k in [c["key"] for c in CH]], [1.6, 3.0, 3.0, 3.0, 3.0, 3.0])
H("19. Lời con quỷ và chữ hệ thống", 1)
T(["Lúc nào", "Câu"], [list(d) for d in D.DEMON_LINES], [5.0, 11.6])
T(["Màn hình", "Chữ"], [list(s) for s in D.SYSTEM_TEXTS], [4.4, 12.2])

# ================================================================== D. SẢN XUẤT
PART("D. SẢN XUẤT")
H("20. Ứng dụng AI", 1)
B("Chơi offline; mọi tính năng dùng giọng người chơi tắt mặc định và cần đồng ý; không sao chép giọng người thật; nội dung AI tạo sinh được sinh trước và duyệt; bản build không có khóa API.", "Nguyên tắc: ")
T(["Tính năng", "Chế độ", "Loại", "Làm gì", "Khi tắt", "Mốc"],
  [[f["name"], ", ".join(MODE[m] for m in f["modes"]) or "—", KIND[f["kind"]], f["what"], f["fallback"], {0: "Đang dùng", 1: "M1", 2: "M2", 3: "M4", 4: "M5", 5: "Sau"}.get(f["phase"], "—")]
   for f in D.AI_FEATURES], [2.6, 1.6, 1.8, 5.6, 3.4, 1.6])

H("21. Nền tảng, đóng gói, cấu hình", 1)
PHASE_TO_MILESTONE = {1: "Có (M1)", 3: "Có (M4)"}
T(["Nền tảng", "Hỗ trợ", "Lý do"],
  [[p["name"], (PHASE_TO_MILESTONE.get(p["phase"], "Để sau") if p["supported"] else "Không"), p["why"]] for p in D.PLATFORMS], [4.4, 1.8, 10.4])
T(["", "Tối thiểu", "Khuyến nghị"], [[("Card đồ họa", ""), D.MIN_SPEC["gpu"], D.REC_SPEC["gpu"]], [("CPU / RAM", ""), f"{D.MIN_SPEC['cpu']} / {D.MIN_SPEC['ram']}", f"{D.REC_SPEC['cpu']} / {D.REC_SPEC['ram']}"],
                                  [("Mức / FPS", ""), f"{D.MIN_SPEC['tier']} · {D.MIN_SPEC['fps']}", f"{D.REC_SPEC['tier']} · {D.REC_SPEC['fps']}"]], [3.4, 6.6, 6.6])
T(["Mức đồ họa", "Render", "Đèn có bóng", "Sương thể tích", "Tầm nhìn", "FPS"],
  [[t["name"], f"{int(t['scale'] * 100)}%", str(t["shadow_lights"]), t["fog"], f"{t['draw']} m", str(t["fps"])] for t in D.TIERS], [2.6, 1.8, 2.0, 4.4, 2.2, 1.6])
PK = D.PACKAGING
B(f"Windows: {' rồi '.join(PK['windows_gfx_order'])} (D3D12 từng làm GPU treo). Biên dịch: {PK['scripting']}. Chơi đơn không cần mạng; co-op: {PK['coop_needs']}. "
  f"File lưu: {PK['save_dir']}. Dung lượng dưới {PK['build_size_target_gb']} GB. Tầng hầm cũ tối đa {PK['old_basement_lights_max']} đèn.", "Đóng gói: ")

H("22. Danh sách asset", 1)
T(["Khu", "Asset", "Phục vụ", "Hiện trạng"], [[Z.get(a[0], "Nhân vật"), a[1], a[2], a[3]] for a in D.ASSETS], [3.0, 6.0, 4.6, 3.0])
H("23. Âm thanh và nhạc", 1)
T(["Nhóm", "Nội dung"], [list(a) for a in D.AUDIO], [3.6, 13.0])
H("24. Giao diện", 1)
T(["Màn hình", "Nội dung"], [list(u) for u in D.UI_SCREENS], [4.0, 12.6])
H("25. Hệ thống và code dùng lại", 1)
P("Cột cuối ghi class đã có trong dự án có thể dùng lại, hoặc \"Mới\" nếu phải viết.", italic=True, color=MUTED)
T(["Hệ thống", "Việc", "Dùng lại / Mới"], [list(s) for s in D.SYSTEMS], [4.0, 5.4, 7.2])
H("26. Dữ liệu lưu", 1)
T(["Nhóm", "Trường"], [list(f) for f in D.SAVE_FIELDS], [4.4, 12.2])
H("27. Thành tựu", 1)
T(["Tên", "Điều kiện"], [list(a) for a in D.ACHIEVEMENTS], [5.0, 11.6])
H("28. Trợ năng", 1)
T(["Mục", "Nội dung"], [list(a) for a in D.ACCESSIBILITY], [3.6, 13.0])
H("29. Nội dung nhạy cảm", 1)
CP = D.CONTENT_POLICY
B("Không hiển thị cảnh bạo lực trực tiếp hay máu me lên trẻ em. Cái chết của các em chỉ " + CP["deaths_shown"] + ".", "Nguyên tắc: ")
B("Ở giai đoạn truy sát, các em đáng sợ qua dáng vẻ (ướt sũng, cháy xém, lấm đất…), âm thanh và chuyển động; không có vết thương hở.", "Hình ảnh các em: ")
B(f"{CP['target_rating']}; màn cảnh báo nội dung trước menu; tùy chọn giảm cường độ hù dọa.", "Độ tuổi và cảnh báo: ")
H("30. Mốc sản xuất", 1)
T(["Mốc", "Nội dung", "Thế nào là xong"], [list(m) for m in D.MILESTONES], [1.4, 4.0, 11.2])

# ================================================================== Kiểm tra và đánh giá
H("31. Kiểm tra logic và đánh giá", 1)
results = kb10_checks.run()
mut = kb10_mutation.run()
passed, caught = sum(1 for r in results if r[1]), sum(1 for m in mut if m[1])
P(f"Mọi số liệu nằm trong một nguồn dữ liệu (Tools/Story); tài liệu và file JSON cho Unity đều sinh từ đó. Bộ kiểm tra tự động: {passed}/{len(results)} đạt. "
  f"Kiểm thử ngược (cố tình làm sai dữ liệu): bắt được {caught}/{len(mut)}.")
H("31.1. Vòng 5 — mức sẵn sàng để bắt tay làm game", 2)
T(["#", "Còn thiếu ở v9", "Đã bổ sung ở v10"], [
    ["1", "7 ngày quá dài; chết mất cả đêm quá nặng.", "5 ngày (≈ 2,5 giờ), ngày 7 / đêm 23 phút có nhịp 5 buổi; chết +2 giờ; Ngày 1 tính là chuẩn bị."],
    ["2", "Chỉ có tóm tắt, chưa có chữ thật.", "Lời dẫn, 7 trang nhật ký, 7 cuộn băng, 25 câu của các em, 7 câu của con quỷ, chữ hệ thống."],
    ["3", "Chưa có danh sách asset, âm thanh, giao diện.", "PHẦN 22–24."],
    ["4", "Chưa biết dùng lại code nào.", "PHẦN 25: ánh xạ từng hệ thống sang class đã có hoặc \"Mới\"."],
    ["5", "Chưa có dữ liệu lưu, thành tựu.", "PHẦN 26–27."],
    ["6", "Chưa tính tới trợ năng và nội dung về cái chết của trẻ em.", "PHẦN 28–29: không thể hiện trực diện, cảnh báo, 16+."],
    ["7", "Lộ trình sản xuất chưa có tiêu chí hoàn thành.", "PHẦN 30: 7 mốc, mỗi mốc có \"thế nào là xong\"."],
], [0.8, 6.4, 9.4])
groups = {}
for name, ok, _ in results:
    g = name[1:name.index("]")] if name.startswith("[") else "Cốt truyện (5 em, khu, manh mối, vật phẩm, lộ trình)"
    a, b = groups.get(g, (0, 0))
    groups[g] = (a + (1 if ok else 0), b + 1)
T(["Nhóm kiểm tra", "Đạt", "Kết quả"], [[g, f"{a}/{b}", "Đạt" if a == b else "LỖI"] for g, (a, b) in groups.items()], [9.6, 3.0, 4.0])
fails = [r for r in results if not r[1]]
if fails:
    T(["Lỗi", "Chi tiết"], [[r[0], r[2]] for r in fails], [8.0, 8.6])
H("31.2. Rủi ro còn lại", 2)
T(["Rủi ro", "Kế hoạch"], [
    ["Thời lượng thật của ngày/đêm và lộ trình 5 ngày", "Đo ở mốc M0 (bản thử Ollie), chỉnh số liệu trong nguồn dữ liệu, chạy lại kiểm tra."],
    ["Cảm xúc: các em đáng thương, không chỉ đáng sợ", "Hỏi người chơi thử sau M1."],
    ["Làm 5 model trẻ em và con quỷ", "Một khung chung + 5 biến thể; có thể dựng nhanh bằng quy trình ảnh → 3D đã dùng cho Alex."],
    ["Tầng hầm cũ quá nặng", "Giảm còn tối đa 12 đèn trước M1."],
    ["Co-op cần package mạng chưa có", "Hỏi duyệt trước M4."],
], [6.0, 10.6])

H("32. Các lựa chọn cần bạn duyệt", 1)
for s in ["5 ngày; ban ngày 7 phút, ban đêm 23 phút (Thường); chết +2 giờ trong game (Ác Mộng: mất cả đêm).",
          "Đồ nhặt ban ngày Ngày 1 vẫn còn trong giấc mơ.",
          "Cuốn lịch 5 ô do 5 em vẽ; tên game phụ: Năm Ngày ở Blackwood.",
          "Toàn bộ lời thoại và chữ ở khối C (có thể sửa câu chữ thoải mái, không ảnh hưởng logic).",
          "Nguyên tắc nội dung nhạy cảm và mục tiêu 16+.",
          "7 mốc sản xuất, bắt đầu bằng bản thử Ollie (M0)."]:
    B(s)

# ================================================================== PHỤ LỤC
PART("PHỤ LỤC")
H("33. Câu nói khi nhặt đồ", 1)
T(["Món", "Evelyn", "Alex"], [list(p) for p in D.PICKUP_LINES], [4.0, 6.3, 6.3])
H("34. Các tính năng AI gắn vào cốt truyện", 1)
T(["Tính năng", "Gắn vào cốt truyện thế nào"], [list(a) for a in D.AI_IN_STORY], [3.6, 13.0])
H("35. Nền tảng chi tiết", 1)
T(["Nền tảng", "Điều khiển", "Micro", "Đồ họa", "Mạng"],
  [[p["name"], " + ".join(x for x, ok in (("Bàn phím/chuột", p["kbm"]), ("Tay cầm", p["gamepad"])) if ok) or "—", p["mic"], p["gfx"], p["net"]] for p in D.PLATFORMS],
  [3.8, 3.4, 2.8, 4.4, 2.2])
H("36. Kiểm thử trên nhiều máy", 1)
T(["Máy", "Kiểm tra gì"], [list(t) for t in D.TEST_MATRIX], [5.2, 11.4])
H("37. Lịch sử các vòng đánh giá", 1)
P("Mọi lỗ hổng và chỗ vênh đã tìm thấy từ bản v6 tới v10, cùng cách đã vá. Vòng 1: rà soát các bản cũ. Vòng 2: đọc toàn bộ bản hợp nhất. "
  "Vòng 3: chế độ chơi, AI, nền tảng, đóng gói. Vòng 4: vòng khép kín. Vòng 5: mức sẵn sàng sản xuất. Vòng 6: bổ sung phụ lục.", italic=True, color=MUTED)
T(["Vòng", "Vấn đề", "Cách giải"], [list(r) for r in D.ROUNDS], [1.4, 7.6, 7.6])
H("38. Kiểm thử ngược", 1)
P("Cố tình làm sai dữ liệu theo từng cách dưới đây; bộ kiểm tra phải bắt được tất cả.", italic=True, color=MUTED)
T(["Lỗi cài vào", "Kết quả"], [[m[0], "Bắt được" if m[1] else "BỎ LỌT"] for m in mut], [12.6, 4.0])

doc.save(OUT)
print("saved", OUT, "| checks", passed, "/", len(results), "| mutation", caught, "/", len(mut))
