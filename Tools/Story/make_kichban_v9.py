# -*- coding: utf-8 -*-
"""Kịch bản v9: v8 + vòng khép kín; sinh từ kb9_data."""
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
exec(open(os.path.join(HERE, "docx_helpers.py"), encoding="utf-8").read())
import kb9_data as D
import kb9_checks as kb7_checks
import kb9_mutation as kb7_mutation

CH = D.CHILDREN
Z = D.ZONES
BYK = {c["key"]: c for c in CH}

# =============================================================== Trang bìa
t = doc.add_paragraph(style="Title")
t.add_run("BLACKWOOD MANOR: THE SOUL-LOCK CURSE")
P("Kịch bản game — Bản v9: Bảy Ngày ở Blackwood (vòng khép kín)", color=ACCENT).runs[0].bold = True
P("Thể loại: Kinh dị tâm lý Gothic · Khám phá – giải đố – sinh tồn · Góc nhìn thứ nhất", color=MUTED)
P("Bối cảnh: Nông thôn New England, tháng 12/2026 · Quy mô: Indie PC, 1–2 lập trình viên", color=MUTED)
P("Cập nhật: 19/11/2026 · Bản này tự đứng một mình, thay cho mọi bản trước (v3–v8)", color=MUTED)

NOTE("Một câu:",
     "Đi tìm người thân mất tích ở dinh thự Blackwood, người chơi bị nhốt lại trong 7 ngày, bị 5 hồn ma trẻ con truy sát mỗi đêm, "
     "và chỉ có thể thoát ra bằng cách hiểu, xoa dịu rồi giúp từng em siêu thoát trước khi con quỷ Blackwood nuốt mất linh hồn mình.")

# =============================================================== PHẦN 1
H("PHẦN 1: TỔNG QUAN", 1)
T(["Mục", "Nội dung"], [
    ["Mục tiêu", "Trong 7 ngày, đưa cả 5 hồn ma trẻ con tới trạng thái sẵn sàng siêu thoát rồi phá lời nguyền ở hầm tế."],
    ["Vòng chơi", "Ban ngày (an toàn): nhặt đồ, đọc tài liệu, lấy kỷ vật. Ban đêm (nguy hiểm): bị săn, tìm manh mối chỉ hiện ban đêm, hóa giải các em. Ngủ trên giường ở Nhà Hale để lưu và chuyển buổi."],
    ["Thắng", "Kết Siêu Thoát: tỉnh dậy khỏi giấc ngủ đầu tiên như sau một giấc mơ, trong túi còn chiếc vỏ ốc của các em; ra tới cổng thì 5 em hiện lên vẫy tay, cúi đầu cảm ơn."],
    ["Thua", "Hết Bảy Ngày: tới bình minh sau đêm thứ 7 mà chưa phá được lời nguyền. Chế độ Thường: giấc mơ tua lại, ván sau có ghi chú của chính mình. Chế độ Ác Mộng: thua hoàn toàn, về màn hình chính, màn chơi bị xóa (PHẦN 15)."],
    ["Kết phụ", "Tân Chủ Nhân: nhận lời con quỷ ở Sảnh Tế."],
    ["Chế độ", "Chơi đơn (chọn Evelyn hoặc Alex) và co-op 2 người (Evelyn + Alex) — PHẦN 11."],
    ["AI", "Micro phản ứng tiếng động, khán giả livestream viết sẵn, bí ẩn khác nhau mỗi ván, con quỷ nhại giọng — PHẦN 12."],
    ["Nền tảng", "Windows trước, rồi Steam Deck; macOS để sau; không làm console và điện thoại — PHẦN 13."],
    ["Cấu hình", "Từ GTX 1050 Ti (mức Thấp, 30 FPS) tới máy mạnh; chơi đơn không cần mạng — PHẦN 14."],
], [3.0, 13.6])

# =============================================================== PHẦN 2: thế giới
H("PHẦN 2: THẾ GIỚI VÀ LỊCH SỬ", 1)
H("2.1. Luật của thế giới", 2)
B("Năm 1924, Lord Arthur Blackwood vỡ nợ, lập giao kèo với một con quỷ: đổi linh hồn 5 đứa trẻ, mỗi em giữ một hành của Ngũ Hành, lấy của cải và tuổi thọ.", "Luật 1 — Giao kèo. ")
B("Linh hồn 5 em bị trói vào Khối Cổ Vật dưới hầm tế. Ban đêm con quỷ bắt các em đi săn người lạ trong khu của mỗi em. Các em không muốn, nhưng không cưỡng lại được.", "Luật 2 — Năm đứa trẻ. ")
B("Ai đã vào khuôn viên thì không rời đi được: đi ra xa là lạc vào màn sương và bị giết.", "Luật 3 — Giữ Mồi. ")
B("Mỗi người lạ có 7 ngày. Bình minh sau đêm thứ 7, con quỷ nuốt linh hồn người đó. Nhưng những gì người ấy đã biết vẫn ở lại trong ngôi nhà (vì thế còn ghi chú của Julian).", "Luật 4 — Bảy Ngày. ")
B("Một vật thuộc hành khắc một em, gắn với ký ức thật của em, làm em tỉnh lại trong chốc lát. Mỗi món như vậy chỉ đánh thức ký ức được 3 lần mỗi đêm, và hồi lại lúc bình minh.", "Luật 5 — Tương Khắc. ")
B("Em nào được nhớ đúng tên, được trả lại kỷ vật và hoàn thành nguyện vọng cuối thì thoát khỏi con quỷ và sẵn sàng siêu thoát. Đủ 5 em thì con quỷ có thể bị tiêu diệt và các em siêu thoát cùng nhau.", "Luật 6 — Hóa Giải. ")

H("2.2. Lịch sử", 2)
T(["Mốc", "Sự kiện"], [
    ["1921–1924", "Lord Blackwood xây dinh thự. Thợ cả Thomas Hale và 8 thợ xây sống ở căn nhà nhỏ bên kia đường (Nhà Hale) và đào một đường hầm thi công từ hầm Nhà Hale tới hầm tế dưới bếp."],
    ["Thu 1924", "Đường hầm xong. Lord giết Thomas và chôn 8 người thợ trong vách đường hầm để giữ bí mật. Linh hồn họ canh giữ Nhà Hale từ đó, nơi con quỷ không bao giờ bước vào được."],
    ["12/1924", "Lord nhận nuôi 5 đứa trẻ từ trại mồ côi Thánh Agnes ở Ashford. Bà quản gia Eleanor Peake chăm sóc các em."],
    ["18–22/12/1924", "Tuần lễ đông chí: 5 em chết trong 5 đêm liền theo vòng tương sinh, mỗi em chết vì cố cứu một em khác (PHẦN 4.2)."],
    ["23/12/1924", "Bà Peake định đốt cuốn Vademecum (sổ tà thuật) và bị con quỷ giết. Nhật ký bà để lại là nguồn manh mối chính."],
    ["1953", "Giao kèo nuốt luôn Lord: ông hóa thành con quỷ Blackwood, sống dưới hầm tế. Từ đó mỗi người lạ bước vào khuôn viên đều chỉ có 7 ngày."],
    ["1978, 1996, 2009", "Gia đình Miller, tỉ phú Harrison Sterling, đội thợ cải tạo 6 người: đều mất tích sau 7 ngày ở Blackwood (tài liệu đọc thêm, không bắt buộc)."],
    ["14 ngày trước", "Julian Vance tới, cắm trại ở Nhà Hale, tìm ra tên và kỷ vật của Ollie và Annie, nhưng hết 7 ngày trước khi kịp hóa giải."],
    ["Hiện tại (12/2026)", "Người chơi tới tìm Julian."],
], [3.2, 13.4])

# =============================================================== PHẦN 3: nhân vật
H("PHẦN 3: NHÂN VẬT", 1)
H("3.1. Nhân vật chính (chọn 1 ở đầu game)", 2)
T(["", "Evelyn Reid", "Alex Vance"], [
    [("Là ai", ""), "Nhà báo điều tra, cộng sự của Julian.", "Streamer tâm linh, anh trai Julian."],
    [("Công cụ", ""), "Máy ghi âm EVP (nghe hướng các em), máy ảnh film có flash (làm hiện dấu vết ẩn), sơ đồ trinh thám.",
     "Điện thoại livestream (chat ma báo trước nguy hiểm), kính nhìn đêm (thấy dấu vết ẩn)."],
    [("Manh mối ban đêm", ""), "Chụp flash để đọc dấu vết ẩn.", "Bật kính nhìn đêm để đọc dấu vết ẩn."],
    [("Pin riêng", ""), "Pin AA, cuộn phim.", "Sạc dự phòng, pin máy quay."],
], [3.0, 6.8, 6.8])
P("Hai nhân vật đi cùng một mạch truyện; mọi manh mối \"chỉ hiện ban đêm\" đều đọc được bằng công cụ của cả hai. Ở co-op, hai người chơi là hai nhân vật này (PHẦN 11).", italic=True, color=MUTED)
H("3.2. Nhân vật khác", 2)
B("Kỹ thuật viên, mất tích 14 ngày. Trại, ghi chú, băng ghi âm và 7 vạch khắc trên khung giường của cậu dẫn đường người chơi. Thi thể và cuộn băng cuối của cậu ở xà lim hầm tế.", "Julian Vance — ")
B("Năm đứa trẻ mồ côi, mỗi em một hành (PHẦN 4).", "Ollie, Annie, Rosie, Toby, Henry — ")
B("Lord Arthur Blackwood đã hóa quỷ: thân người đàn ông mặc lễ phục, đầu là một khoảng tối có sừng. Chỉ xuất hiện trong giấc mơ (từ lần chết thứ 5) và ở Sảnh Tế.", "Con quỷ Blackwood — ")
B("Bà quản gia Eleanor Peake (nhật ký), sơ Agnes của trại mồ côi (thư, ghi chú), thợ cả Thomas Hale và 8 thợ xây (canh giữ Nhà Hale). Không ai trong số họ xuất hiện như hồn ma săn người.", "Người lớn năm 1924 (chỉ trong lore) — ")

# =============================================================== PHẦN 4: năm em
H("PHẦN 4: NĂM ĐỨA TRẺ", 1)
H("4.1. Tổng quan", 2)
T(["Hành", "Em", "Tuổi, tính cách", "Khu săn", "Kỷ vật", "Khắc chế (hành)"],
  [[c["el"], c["name"], f"{c['age']} tuổi, {c['trait']}", Z[c["zone"]], c["relic"][0], f"{c['counter'][0]} ({c['counter'][1]})"] for c in CH],
  [1.3, 2.6, 3.8, 3.4, 2.6, 2.9])
P("Câu hứa chung của các em, học từ trại mồ côi: \"Không ai bị bỏ lại.\"", italic=True, color=ACCENT)

H("4.2. Tuần lễ đông chí 1924", 2)
T(["Đêm", "Em (hành)", "Chuyện gì đã xảy ra", "Chết vì cố cứu"],
  [[c["death_date"], f"{c['short']} ({c['el']})", c["death"], "cả nhóm" if c["saved_for"] == "all" else BYK[c["saved_for"]]["short"]] for c in CH],
  [2.2, 2.4, 9.6, 2.4])
P("Thứ tự chết trùng vòng tương sinh Thủy → Mộc → Hỏa → Thổ → Kim. Đó cũng là thứ tự các em đặt kỷ vật ở trận cuối.", italic=True, color=MUTED)

H("4.3. Hồ sơ từng em", 2)
for c in CH:
    H(f"{c['short']} ({c['el']}) — {Z[c['zone']]}", 3)
    B(c["look"] + ".", "Dáng vẻ: ")
    B(c["hunt"] + ".", "Cách săn: ")
    T(["#", "Manh mối — nơi tìm", "Hé lộ điều gì"],
      [[f"{i + 1}{' ★' if cl[2] else ''}{(' (đêm · co-op: ' + cl[5] + ')') if cl[3] else ''}", cl[0], cl[4]] for i, cl in enumerate(c["clues"])],
      [1.8, 6.2, 8.6])
    rn, rwhere, _, rwhen, rwhy = c["relic"]
    B(f"{rn}, ở {rwhere}" + (f" ({rwhy})." if rwhy else "."), "Kỷ vật: ")
    cn, cel, cwhere, _, ceff = c["counter"]
    B(f"{cn} ({cel} khắc {c['el']}), lấy ở {cwhere}. Hiệu quả: {ceff}.", "Khắc chế: ")
    B(c["action"] + ".", "Hóa giải (giai đoạn 3): ")
    B(c["help"] + ".", "Khi đã chuyển sang giúp đỡ: ")
    w = c["wish"]
    B(f"{w[0]}. Vật: {w[1]} ({w[2]}); {w[4]}.", "Nguyện vọng cuối: ")
    B(c["dream"], "Giấc mơ khi bị em bắt lần đầu: ")

# =============================================================== PHẦN 5: khuôn viên
H("PHẦN 5: KHUÔN VIÊN", 1)
H("5.1. Các khu", 2)
T(["Khu", "Gồm", "Ai săn ban đêm"], [
    [Z["tret"], "Tiền Sảnh, Phòng Ăn, Nhà Bếp (bể nước, nắp hầm), Phòng Khách, Phòng Làm Việc (két sắt).", "Ollie"],
    [Z["lau2"], "Hành lang có đồng hồ lớn, Phòng Trẻ Em, Phòng Gia Nhân, Thư Viện, Phòng Ngủ Chủ Nhân.", "Henry"],
    [Z["ham"], "Hầm Nhà Hale (ván chắn, nạy bằng xà beng), hành lang thi công, Phòng Tám Người, đoạn hầm sập.", "Toby"],
    [Z["ngoai"], "Sân, giếng, con đường, cổng và trạm gác, xe của người chơi, kho dụng cụ, bãi tro sau Nhà Hale.", "Rosie"],
    [Z["suong"], "Dải rừng quanh khuôn viên: xích đu, cây sồi già; ra xa hơn là màn sương.", "Annie (chỉ trong màn sương)"],
    [Z["hale"], "Tầng trệt: trại của Julian. Tầng trên: Phòng Ngủ An Toàn (giường của thợ cả).", "Không ai"],
    [Z["hamte"], "Xà lim (thi thể Julian, tới được qua lối tắt của Toby), Sảnh Tế bát giác (Khối Cổ Vật, vạc máu đen; cửa có 5 dấu ấn).", "Không ai ở xà lim; con quỷ ở Sảnh Tế đêm cuối"],
], [4.6, 8.6, 3.4])
B("Mỗi em không rời khu của mình (không qua cầu thang, cửa chính, nắp hầm hay ra khỏi màn sương). Chạy sang khu khác là thoát.", "Ranh giới khu: ")
H("5.2. Màn sương", 2)
T(["Nấc", "Khoảng cách", "Ban ngày", "Ban đêm"], [
    ["Mép sương", "Dải rừng quanh khuôn viên", "Đi lại an toàn; lấy búp bê, đọc manh mối của Annie.", "Lạnh, tiếng cười trẻ con; vẫn an toàn."],
    ["1. Sương dày", "0–8 m ra ngoài mép", "Sương lùi xa hơn; vẫn chặn đường.", "Âm thanh nhỏ dần, nhịp tim nhanh, cảnh báo theo nhân vật."],
    ["2. Trắng xóa", "8–16 m", "Đi quá xa thì bị đẩy về cổng.", "Annie bắt đầu đếm từ một tới mười."],
    ["3. Bị bắt", "Quá 16 m, hoặc đếm tới mười", "—", "Annie hiện ra (sau khi Annie được hóa giải: bóng tay của con quỷ). Chết."],
], [2.6, 3.4, 5.2, 5.4])
B("Evelyn: máy ghi âm bắt tiếng đếm trước khi tai nghe thấy. Alex: chat ma gõ \"CON BÉ ĐANG ĐẾM\".", "Cảnh báo: ")
H("5.3. Nhà Hale và Phòng Ngủ An Toàn", 2)
B("Con quỷ và các em không vào được tầng trệt và tầng trên của Nhà Hale vì 8 người thợ canh giữ căn nhà của mình. Ban đêm các em chỉ đứng ngoài cửa sổ nhìn vào. Riêng hầm Nhà Hale là đầu Đường Hầm Thợ Xây nên thuộc khu của Toby; em không leo lên cầu thang hầm được.", "Vì sao an toàn: ")
B("Chiếc giường gỗ của thợ cả. Ngủ để lưu; ngủ hồi lý trí lên 75%. Trên đầu giường: ghi chú của Julian và câu khắc \"Ngủ yên, chúng tôi gác.\"", "Chiếc giường: ")
B("Khi bị giết, chính các em kéo linh hồn người chơi về chiếc giường, nơi duy nhất các em có thể để người chơi an toàn. Đầu tiên chỉ có Ollie và Annie (hai em còn nhớ Julian đã gọi đúng tên mình); các em khác cùng kéo khi đã dịu lại.", "Vì sao tỉnh dậy ở đây: ")

# =============================================================== PHẦN 6: ngày đêm
H("PHẦN 6: VÒNG NGÀY – ĐÊM VÀ CUỐN LỊCH", 1)
T(["", "Ban ngày", "Ban đêm"], [
    [("Không khí", ""), "Trời xám, mưa phùn. Ngôi nhà như nơi bỏ hoang.", "Tối đen, giông, sương dày, đồ chơi tự di chuyển."],
    [("Các em", ""), "Ngủ, không săn.", "Săn trong khu của mình (trừ em đã được hóa giải)."],
    [("Làm gì", ""), "Nhặt đồ, đọc manh mối ★, lấy kỷ vật (có kỷ vật chỉ lấy được ban ngày), lấy món khắc chế.",
     "Đọc manh mối chỉ hiện ban đêm, gặp các em, dùng món khắc chế, hóa giải, làm nguyện vọng."],
    [("Độ dài", ""), "Khoảng 10 phút thực, chỉ đủ chuẩn bị kỹ tối đa 2 khu.", "Khoảng 20 phút thực, tới bình minh."],
], [2.6, 7.0, 7.0])
B("Ngủ ban ngày thì sang ban đêm cùng ngày; ngủ ban đêm thì sang sáng hôm sau. Mỗi lần ngủ là một lần lưu.", "Ngủ: ")
B("Bị giết ban đêm thì mất phần còn lại của đêm: tỉnh dậy trên giường sáng hôm sau, lý trí 60%, em vừa bắt mình nhanh thêm 3%. "
  "Đồ nhặt sau lần ngủ gần nhất quay về chỗ cũ, nhưng mọi manh mối đã đọc thì vẫn nhớ.", "Bị giết: ")
B("Xuất hiện trên tường cạnh giường ở lần tỉnh dậy đầu tiên (sáng Ngày 2), dù đêm 1 người chơi chết hay sống tới sáng. Tờ giấy vẽ bút sáp 7 ô, ô thứ bảy vẽ một người đàn ông có sừng. "
  "Mỗi sáng một ô bị gạch bằng nét trẻ con. Dòng chữ: \"Ngày thứ bảy, nó sẽ ăn chị/anh. Giống như anh Julian. Cứu bọn em đi.\"", "Cuốn lịch: ")
B("Đêm 6 và đêm 7, lịch rỉ mực đỏ, tiếng con quỷ vọng lên từ dưới đất, các em nhanh thêm 10%.", "Gần hết hạn: ")
B("Ẩn, không có thanh. Lý trí thấp chỉ gây hiệu ứng giác quan (nhịp tim, méo hình, tiếng thì thầm); không có ma giả hay manh mối giả (PHẦN 15.8).", "Lý trí: ")

# =============================================================== PHẦN 7: mạch truyện
H("PHẦN 7: MẠCH TRUYỆN", 1)
H("7.1. Ngày 1 — tới nơi và đêm đầu tiên", 2)
T(["Bước", "Diễn biến", "Dạy người chơi"], [
    ["1. Tới nơi (chiều)", "Trời xám. Người chơi lái xe tới tìm Julian; cổng sắt mở hé.", "Di chuyển."],
    ["2. Khám phá ban ngày", "Sân, tầng trệt dinh thự, kho dụng cụ. Pin trong hộc xe.", "Nhặt [E], thay pin [R]."],
    ["3. Nhà Hale", "Trại của Julian: túi ngủ, ghi chú, băng 1, đèn bão cạn dầu, nhật ký bà Peake trang đầu (kể chuyện 5 em được nhận nuôi). "
     "Bức vẽ \"Nhà mới 1924\" của các em dán trên tường.", "Đọc tài liệu, nghe băng."],
    ["4. Hoàng hôn", "Ghi chú của Julian trên đầu giường: \"Trời tối thì đừng ra ngoài. Ngủ ở đây. Cái giường này an toàn.\"", "Gợi ý: \"Ngủ trên giường để lưu.\""],
    ["5. Ngủ — trời tối", "Màn hình tối, tiếng mưa trên mái, đồng hồ nhảy sang 21:00.", "Ngủ ban ngày thì sang đêm."],
    ["6. Dấu hiệu", "Tiếng cười trẻ con ngoài sân, đồ chơi đổi chỗ, vệt chân ướt trên sàn bếp.", "Nỗi sợ tăng dần."],
    ["7. Bị cả 5 em truy sát", "Tầng trệt: Ollie lao ra. Lên cầu thang: đồng hồ điểm, Henry bò ra. Ra sân bật đèn: Rosie quay đầu về phía ánh sáng. Dưới đất: tiếng Toby cào.",
     "Chạy, trốn, đổi khu là thoát."],
    ["8. Cố rời đi", "Xe không nổ máy. Đi bộ ra đường: sương dày dần, Annie đếm tới mười.", "Rời khỏi khuôn viên là chết."],
    ["9. Sáng Ngày 2", "Tỉnh dậy trên giường sau giấc mơ của Annie. Cuốn lịch xuất hiện. Người chơi để ý 7 vạch khắc của Julian trên khung giường.",
     "Có hạn 7 ngày; các em là nạn nhân."],
], [3.2, 9.4, 4.0])
H("7.2. Ngày 2 đến Ngày 7 — tự do khám phá", 2)
P("Từ Ngày 2, người chơi tự chọn em nào trước. Lộ trình dưới đây chứng minh 7 ngày là đủ và còn dư 1 đêm cho những lần chết (bộ kiểm tra tự động đã xác nhận, PHẦN 17); mỗi ban ngày chuẩn bị tối đa 2 khu:")
T(["Đêm", "Việc làm gợi ý"], [[str(n), txt] for n, txt, _ in D.PLAN], [1.6, 15.0])
H("7.3. Đêm cuối — phá lời nguyền", 2)
B("Mỗi em tới giai đoạn 4 thì một trong 5 dấu ấn trên cửa Sảnh Tế tắt, một sợi xích trên nắp hầm bếp đứt. Đủ 5: cả dinh thự rung chuyển, nắp hầm bật mở.", "Mở đường: ")
B("Đi qua xà lim (người chơi có thể đã tới đây sớm hơn qua lối tắt của Toby): thi thể Julian và cuộn băng cuối: \"Nếu ai nghe được… các em ở đây không xấu. Cứu chúng.\"", "Xà lim: ")
B("Con quỷ dụ: \"Ở lại làm chủ nơi này. Ta sẽ trả Julian cho ngươi.\" Nhận lời là Kết Tân Chủ Nhân.", "Cám dỗ: ")
B("Từ chối thì con quỷ đuổi theo. Năm em hiện ra giữ chân nó: " + "; ".join(f"{c['short']} {c['final']}" for c in CH) + ". "
  "Lần lượt theo thứ tự tương sinh, mỗi em đặt kỷ vật người chơi đã trả lại cho mình lên một góc bệ đá. Đủ 5 góc, người chơi đập vỡ Cổ Vật; con quỷ bị hút vào trong và tan biến.", "Trận cuối: ")

# =============================================================== PHẦN 8: hóa giải
H("PHẦN 8: HÀNH TRÌNH HÓA GIẢI", 1)
T(["Giai đoạn", "Điều kiện để sang", "Em cư xử thế nào"], [
    [("1. Truy sát", ""), "Mặc định từ đêm đầu.", "Săn ngay khi thấy người chơi. Món khắc chế chưa có tác dụng. Chỉ có chạy, trốn, ném đồ, đổi khu."],
    [("2. Dịu lại", ""), "Đọc 2 manh mối ★ của em (biết tên thật và nỗi khổ).",
     "Vẫn bị bắt đi săn nhưng chậm hơn 15%, khựng lại khi được gọi đúng tên, thì thầm \"Chạy đi…\". Món khắc chế bắt đầu có tác dụng."],
    [("3. Giúp đỡ", ""), "Có kỷ vật; ban đêm dùng món khắc chế rồi làm hành động hóa giải của em.",
     "Cúi đầu \"Cảm ơn\". Không săn nữa, khu của em an toàn, em giúp người chơi một việc. Vật nguyện vọng của em xuất hiện."],
    [("4. Sẵn sàng siêu thoát", ""), "Hoàn thành nguyện vọng cuối (em nhận phải đang ở giai đoạn 3 trở lên).",
     "Ban đêm ngồi chờ trên bậc thềm Nhà Hale. Một dấu ấn trên cửa Sảnh Tế tắt."],
    [("Siêu thoát", ""), "Phá lời nguyền.", "Cả 5 em cùng siêu thoát (Kết Siêu Thoát)."],
], [3.2, 5.4, 8.0])
H("8.1. Vòng nguyện vọng cuối", 2)
T(["Em", "Nguyện vọng", "Vật (nơi)", "Gửi tới"],
  [[c["short"], c["wish"][0], f"{c['wish'][1]} ({c['wish'][2]})", CH[(i + 1) % 5]["short"]] for i, c in enumerate(CH)],
  [2.2, 5.6, 5.6, 3.2])
P("Lời hứa \"Không ai bị bỏ lại\" chỉ trọn vẹn khi cả năm em đều xong nguyện vọng; thiếu một em, các em còn lại không chịu siêu thoát.", italic=True, color=MUTED)
H("8.2. Tốc độ các em (chỉ tính ban đêm)", 2)
T(["Yếu tố", "Tốc độ em trong khu đó"], [
    ["Nhặt một vật phẩm trong khu", "+2%"],
    ["Đọc một manh mối trong khu", "+3%"],
    ["Hoàn thành một việc trong khu (mở két, thắp đèn bão…)", "+4%"],
    ["Nhặt kỷ vật của chính em đó", "+8%"],
    ["Em vừa bắt được người chơi", "+3% mỗi lần"],
    ["Đêm 6 và đêm 7", "+10%"],
    ["Em ở giai đoạn 2", "−15%"],
    ["Em trước trong vòng tương sinh đã ở giai đoạn 3", "−20%"],
    ["Giới hạn", "Tổng cộng không quá +45% so với tốc độ gốc"],
], [11.0, 5.6])
P("Việc làm ban ngày và trong Nhà Hale không làm em nào nhanh hơn.", italic=True, color=MUTED)

# =============================================================== PHẦN 9: vật phẩm
H("PHẦN 9: VẬT PHẨM", 1)
H("9.1. Đồ mở đường và đồ sống còn", 2)
T(["Món", "Loại", "Ai dùng", "Tác dụng", "Tối đa", "Nơi tìm"],
  [[it[0], {"A": "Mở đường", "B": "Sống còn", "C": "Tùy chọn"}[it[1]], it[2], it[3], it[4], it[5]] for it in D.ITEMS],
  [2.8, 2.0, 1.7, 4.6, 1.6, 3.9])
H("9.2. Món khắc chế, kỷ vật, vật nguyện vọng", 2)
T(["Em", "Món khắc chế (nơi)", "Kỷ vật (nơi)", "Vật nguyện vọng (nơi)"],
  [[c["short"], f"{c['counter'][0]} ({c['counter'][2]})", f"{c['relic'][0]} ({c['relic'][1]})", f"{c['wish'][1]} ({c['wish'][2]})"] for c in CH],
  [2.0, 4.8, 4.8, 5.0])
B("Đồ mở đường, kỷ vật và vật nguyện vọng không vứt được và không mất hẳn khi chết (quay về chỗ cũ).", "Luật chung: ")
B("Mỗi món khắc chế dùng được 3 lần mỗi đêm và hồi lại lúc bình minh, nên không bao giờ hết vĩnh viễn. Nước giếng múc lại thoải mái; nến lấy lại ở hộp nến Phòng Trẻ Em.", "Chống kẹt: ")
B("Hết sạch pin D mà trên bản đồ không còn viên nào thì túi ngủ ở trại Julian có thêm 1 viên mỗi sáng (tối đa 3 lần). Loanh quanh quá 10 phút không tiến triển thì sổ tay hiện gợi ý.", "Lưới an toàn: ")
H("9.3. Câu nói khi nhặt (ví dụ)", 2)
T(["Món", "Evelyn", "Alex"], [
    ["Đèn bão", "\"Đèn của Julian. Cạn dầu rồi.\"", "\"Cái đèn của nó. Phải kiếm dầu.\""],
    ["Túi đất mộ mẹ", "\"Đất… cậu bé mang theo đất từ mộ mẹ.\"", "\"Ai lại để đất trong va li chứ…\""],
    ["Búp bê vải", "\"Lạnh ngắt… như vừa ở ngoài tuyết.\"", "\"Chat đang hoảng thật kìa.\""],
    ["Đồng hồ bỏ túi", "\"Dừng ở mười hai giờ.\"", "\"Đồng hồ bạc. Kim đứng yên ở 12.\""],
], [3.4, 6.6, 6.6])

# =============================================================== PHẦN 10: kết
H("PHẦN 10: CÁC KẾT THÚC", 1)
T(["Kết thúc", "Điều kiện", "Cảnh cuối"], [
    [["KẾT SIÊU THOÁT", "(True)"], "Cả 5 em ở giai đoạn 4 và phá lời nguyền trước bình minh sau đêm thứ 7.",
     ["Người chơi bật dậy trên giường ở Nhà Hale. Nắng sớm. Cuốn lịch và 7 vạch khắc đã biến mất.",
      "Điện thoại hiện đúng ngày người chơi tới nơi: \"Chỉ là… một giấc mơ?\"",
      "Ra cổng, xe nổ máy ngay lần đầu, sương đã tan.",
      "Ngoái lại: trên bậc thềm Nhà Hale, 5 đứa trẻ đứng thành hàng. Annie vẫy tay, Rosie vẫy đèn lồng, Ollie và Toby cười, Henry cúi đầu cảm ơn. Chớp mắt, các em biến mất.",
      "Nếu đã nghe đủ 7 cuộn băng: sau lưng các em có thêm bóng Julian, gật đầu rồi tan vào nắng.",
      "Trong túi áo: chiếc vỏ ốc Ollie dúi lại ở trận cuối. Áp vào tai, nghe tiếng biển."]],
    [["HẾT BẢY NGÀY", "(Thua)"], "Tới bình minh sau đêm thứ 7 mà chưa phá được lời nguyền.",
     ["Không còn ai kéo người chơi về giường. Con quỷ đứng ở cuối giường. Năm em đứng quanh, khóc.",
      "Cuốn lịch có thêm hình người chơi đứng cạnh Julian. Màn hình: \"BẠN ĐÃ Ở LẠI BLACKWOOD.\"",
      "Chế độ Thường: giấc mơ tua lại từ lúc tới cổng; ở trại Nhà Hale có ghi chú và vạch khắc của chính người chơi.",
      "Chế độ Ác Mộng: thua hoàn toàn, về màn hình chính, màn chơi bị xóa."]],
    [["TÂN CHỦ NHÂN", "(Kết phụ)"], "Nhận lời con quỷ ở Sảnh Tế.",
     "Người chơi thay con quỷ làm chủ; năm em bị trói chặt hơn, mãi canh giữ năm khu. Vài tháng sau một chiếc xe dừng trước cổng; trên cửa sổ có người mỉm cười: \"Vào đi… nhà đang đợi.\" Chế độ Thường: ván sau con quỷ mang khuôn mặt nhân vật này."],
], [3.0, 3.8, 9.8])
NOTE("Trong co-op:",
     "Hai người dùng chung cuốn lịch; hết bảy ngày thì cả hai cùng thua. Kết Siêu Thoát có thêm cảnh hai người ngồi trên xe, cùng ngoái lại thấy 5 em vẫy tay (PHẦN 11).")

exec(open(os.path.join(HERE, "kb8_sections.py"), encoding="utf-8").read())
exec(open(os.path.join(HERE, "kb9_sections.py"), encoding="utf-8").read())

# =============================================================== PHẦN 17: kiểm tra & đánh giá
H("PHẦN 17: KIỂM TRA LOGIC VÀ ĐÁNH GIÁ", 1)
results = kb7_checks.run()
mut = kb7_mutation.run()
passed = sum(1 for r in results if r[1])
caught = sum(1 for m in mut if m[1])
P(f"Toàn bộ số liệu của kịch bản (5 em, khu vực, manh mối, vật phẩm, nguyện vọng, lộ trình) nằm trong một nguồn dữ liệu duy nhất; mọi bảng trong tài liệu được sinh ra từ đó. "
  f"Bộ kiểm tra tự động chạy trên nguồn ấy: {passed}/{len(results)} phép kiểm tra đạt. "
  f"Để chắc bộ kiểm tra không dễ dãi, đã cố tình làm sai dữ liệu theo {len(mut)} cách; bộ kiểm tra bắt được {caught}/{len(mut)}.")

H("17.1. Vòng 1 — lỗ hổng tìm thấy ở các bản trước và cách vá", 2)
T(["#", "Lỗ hổng", "Cách vá trong v7"], [
    ["1", "Bản v6 dựa vào v5 (\"giữ như v5\"), không tự đứng được.", "Viết lại toàn bộ thành một tài liệu duy nhất."],
    ["2", "Món khắc chế dùng hữu hạn (chuông 3 lần, đất 3 nắm) có thể hết trước khi hóa giải → kẹt game.", "3 lần mỗi đêm, hồi lại lúc bình minh (Luật 5)."],
    ["3", "Lối tắt của Toby có thể dẫn vào Sảnh Tế trước khi đủ 5 em.", "Lối tắt chỉ tới xà lim; cửa Sảnh Tế có 5 dấu ấn."],
    ["4", "Cuốn lịch chỉ hiện \"sau lần chết đầu\": nếu đêm 1 người chơi không chết thì không có lịch.", "Lịch hiện ở lần tỉnh dậy đầu tiên (sáng Ngày 2) trong mọi trường hợp."],
    ["5", "Manh mối của Annie (thư sơ Agnes) và Isabella/Thomas (bản v4–v5) nằm ngoài khu của em đó.", "Mọi manh mối nằm trong khu của em (kiểm tra tự động)."],
    ["6", "Manh mối ★ chỉ hiện ban đêm buộc người chơi đọc giữa lúc bị săn.", "Manh mối ★ đọc được ban ngày; manh mối ban đêm chỉ là phụ."],
    ["7", "Hai lý do \"vì sao an toàn\" chồng nhau (8 người thợ / các em kéo về).", "Tách rõ: 8 người thợ giữ Nhà Hale an toàn; các em kéo linh hồn về giường."],
    ["8", "v6 bỏ mất hai nhân vật chính Evelyn/Alex.", "Khôi phục, mọi manh mối ban đêm đọc được bằng công cụ của cả hai."],
    ["9", "Trận cuối bắt người chơi đặt kỷ vật đã trả lại cho các em.", "Các em tự đặt kỷ vật của mình."],
    ["10", "Chưa chứng minh 7 ngày là đủ.", "Lộ trình gợi ý xong ở đêm 6, dư 1 đêm (kiểm tra tự động)."],
    ["11", "Julian \"đã giải cứu\" Ollie và Annie nhưng hai em vẫn săn người chơi.", "Julian chỉ tìm ra tên và kỷ vật, hết hạn trước khi kịp hóa giải."],
    ["12", "Công thức tốc độ rải rác qua nhiều bản, không có giới hạn tổng.", "Gộp thành một bảng, giới hạn +45%."],
    ["13", "Kết Kẻ Hèn Nhát mâu thuẫn với luật \"rời đi là chết\".", "Bỏ."],
], [0.8, 8.4, 7.4])

H("17.2. Vòng 2 — đọc toàn bộ bản v7 và tìm thấy thêm", 2)
P("Sau khi bộ kiểm tra tự động đạt hết, đọc lại toàn bộ tài liệu vẫn tìm thấy 5 chỗ vênh mà máy chưa bắt được. Đã sửa, và thêm phép kiểm tra cho những lỗi kiểm tra được để chúng không quay lại.")
T(["#", "Chỗ vênh", "Cách sửa", "Có kiểm tra tự động?"], [
    ["1", "Hóa giải Annie ghi \"đứng ở mép sương khi em đang đếm\", nhưng em chỉ đếm ở nấc 2.", "Bước vào nấc 2, rung chuông, theo em ra mép sương đặt búp bê.", "Có"],
    ["2", "Hầm tế ghi \"chỉ mở đêm cuối\" trong khi lối tắt của Toby tới được xà lim.", "Xà lim mở sớm qua lối tắt; Sảnh Tế mở đêm cuối.", "Có"],
    ["3", "Hầm Nhà Hale thuộc khu của Toby nhưng \"Nhà Hale an toàn\" không nói rõ phạm vi.", "An toàn là tầng trệt và tầng trên; hầm thuộc khu tầng hầm.", "Không (câu chữ)"],
    ["4", "Lộ trình bắt đọc manh mối ★ của Toby vào ban đêm, lúc em đang săn.", "Đọc ban ngày lúc em ngủ.", "Không (câu chữ)"],
    ["5", "Mã két 1924 xếp là đồ mở đường dù két chỉ có manh mối phụ.", "Xếp là tùy chọn.", "Có"],
], [0.8, 6.8, 6.0, 3.0])
H("17.3. Vòng 3 — đánh giá 4 yếu tố (chế độ chơi, AI, nền tảng, đóng gói)", 2)
T(["#", "Vấn đề", "Cách giải trong v8"], [
    ["1", "Ý tưởng gốc để Mrs. Peake nghe lén và phục kích, nhưng từ v7 bà không còn là kẻ săn.", "Chuyển vai cho các em (theo khu) và con quỷ."],
    ["2", "Sao chép giọng đồng đội bằng AI cần sự đồng ý của chính người đó, có nơi coi giọng nói là dữ liệu sinh trắc; dịch vụ giọng của dự án đang bị khóa.", "Không sao chép giọng: phát lại câu thật đã ghi (có đồng ý) hoặc giọng Julian làm sẵn."],
    ["3", "Mô hình ngôn ngữ sinh bình luận lúc chơi tốn tiền, cần mạng, có thể nói bậy hoặc tiết lộ trước.", "Sinh trước lúc làm game, duyệt, lưu trong dữ liệu; chạy offline."],
    ["4", "Câu đố do AI viết lúc chơi có thể không giải được; kỷ vật lại bị ràng buộc theo khu.", "Ngẫu nhiên trong cùng khu + mẫu câu đố soạn sẵn + bộ kiểm tra chạy trên từng ván."],
    ["5", "Co-op 4 người phải bịa thêm nhân vật và làm đêm đầu quá dễ.", "Co-op 2 người, đúng Evelyn và Alex."],
    ["6", "Co-op dễ làm lịch 7 ngày mất áp lực (người này chết, người kia gánh).", "Chỉ mất đêm khi cả hai cùng chết, nhưng các em nhanh hơn 10% và lượt khắc chế dùng chung."],
    ["7", "Dự án chưa có package mạng; quy ước dự án yêu cầu hỏi trước khi thêm package.", "Co-op để giai đoạn 3, sau khi bạn duyệt chọn package mạng."],
    ["8", "D3D12 làm GPU treo 2 lần; tầng hầm cũ 96 đèn.", "Windows ưu tiên D3D11; tầng hầm giảm còn tối đa 12 đèn."],
    ["9", "Console và điện thoại vượt khả năng nhóm 1–2 người.", "Chỉ Windows, Steam Deck, macOS (sau)."],
], [0.8, 8.4, 7.4])
H("17.4. Vòng 4 — khép kín vòng chơi (theo các đề xuất đã duyệt, bỏ đề xuất 5)", 2)
T(["#", "Chỗ còn hở ở v8", "Cách khép trong v9"], [
    ["1", "Thua sau 7 ngày là mất hết vài giờ chơi, dễ làm người chơi bỏ game.", "Chế độ Thường: ván sau có ghi chú của chính mình; Ác Mộng giữ luật thua hoàn toàn."],
    ["2", "Kết \"như một giấc mơ\" chưa nói giấc mơ bắt đầu từ đâu.", "Giấc mơ bắt đầu ở lần ngủ đầu tiên; tỉnh dậy còn vỏ ốc làm vật chứng."],
    ["3", "Số phận Julian còn lửng.", "7 cuộn băng; đủ băng và đủ 5 em thì Julian được giải thoát ở cảnh cuối."],
    ["4", "Kết Tân Chủ Nhân là ngõ cụt.", "Ván sau con quỷ mang khuôn mặt nhân vật đã nhận lời."],
    ["5", "Ban ngày dễ thành đi gom đồ.", "Ban ngày chỉ đủ chuẩn bị kỹ tối đa 2 khu; lộ trình vẫn xong ở đêm 6."],
    ["6", "Co-op hai người làm cùng một việc.", "Manh mối ban đêm chia cho từng người; phải trao đổi qua voice chat."],
    ["7", "Chủ đề chưa có mặt ở mọi điểm mốc.", "\"Không ai bị bỏ lại\" ở mở đầu, giữa game, trận cuối, hai kết và co-op."],
    ["8", "Kịch bản và dữ liệu trong game là hai nơi riêng.", "Một nguồn dữ liệu (Tools/Story) xuất JSON cho Unity."],
    ["9", "Lý trí: đề xuất cho ma giả và manh mối giả.", "Đã bỏ theo yêu cầu; có kiểm tra tự động chặn ý này quay lại."],
], [0.8, 7.4, 8.4])
H("17.5. Kết quả kiểm tra tự động (sau vòng 4)", 2)
groups = [
    ("Vòng khép kín", lambda n: n.startswith("[Vòng]")),
    ("Julian", lambda n: n.startswith("[Julian]")),
    ("Ban ngày có lựa chọn", lambda n: n.startswith("[Ngày]")),
    ("Co-op bất đối xứng", lambda n: n.startswith("[Co-op]")),
    ("Chủ đề", lambda n: n.startswith("[Chủ đề]")),
    ("Chế độ chơi", lambda n: n.startswith("[Chế độ]")),
    ("Ứng dụng AI", lambda n: n.startswith("[AI]")),
    ("Nền tảng", lambda n: n.startswith("[Nền tảng]")),
    ("Đóng gói", lambda n: n.startswith("[Đóng gói]")),
    ("Ngũ Hành và thứ tự", lambda n: "hành" in n or "tương sinh" in n or "Ngày chết" in n or "cố cứu" in n),
    ("Khu vực", lambda n: "khu" in n and "manh mối" not in n and "kỷ vật" not in n and "nguyện vọng" not in n),
    ("Manh mối", lambda n: "manh mối" in n),
    ("Kỷ vật", lambda n: "kỷ vật" in n),
    ("Món khắc chế và chống kẹt", lambda n: "khắc chế" in n or "Lối tắt" in n or "dấu ấn" in n or "Ban ngày" in n),
    ("Nguyện vọng cuối", lambda n: "nguyện vọng" in n and "Lộ trình" not in n),
    ("Giấc mơ, giúp đỡ, trận cuối", lambda n: "giấc mơ" in n),
    ("Đồ mở đường", lambda n: "Đồ mở đường" in n or "Đèn bão" in n),
    ("Lộ trình 7 ngày", lambda n: "Lộ trình" in n or "Phá lời nguyền" in n),
]
rows, used = [], set()
for title, f in groups:
    sel = [r for r in results if f(r[0]) and r[0] not in used]
    used |= {r[0] for r in sel}
    rows.append([title, f"{sum(1 for r in sel if r[1])}/{len(sel)}", "Đạt" if all(r[1] for r in sel) else "LỖI"])
rest = [r for r in results if r[0] not in used]
if rest:
    rows.append(["Khác", f"{sum(1 for r in rest if r[1])}/{len(rest)}", "Đạt" if all(r[1] for r in rest) else "LỖI"])
T(["Nhóm kiểm tra", "Đạt", "Kết quả"], rows, [9.0, 3.6, 4.0])
fails = [r for r in results if not r[1]]
if fails:
    T(["Lỗi", "Chi tiết"], [[r[0], r[2]] for r in fails], [8.0, 8.6])

H("17.6. Kiểm thử ngược (cố tình làm sai)", 2)
T(["Lỗi cài vào", "Bộ kiểm tra"], [[m[0], "Bắt được" if m[1] else "BỎ LỌT"] for m in mut], [11.6, 5.0])

H("17.7. Rủi ro còn lại và kế hoạch", 2)
T(["Rủi ro", "Vì sao chưa kiểm tra tự động được", "Kế hoạch"], [
    ["Nhịp độ thực tế (10 phút ngày / 20 phút đêm) có đủ cho lộ trình", "Phụ thuộc kích thước map và tốc độ đi thật trong game.", "Chơi thử bản dựng đầu tiên, đo thời gian từng đêm, chỉnh độ dài ngày/đêm."],
    ["Cảm xúc của câu chuyện (các em đáng thương, không chỉ đáng sợ)", "Là cảm nhận, không phải logic.", "Cho 2–3 người chơi thử đọc nhật ký và giấc mơ, hỏi họ cảm thấy gì về các em."],
    ["Độ khó khi bị 5 em săn cùng đêm đầu", "Phụ thuộc AI và bố cục.", "Đêm 1 là đoạn có kịch bản: các em xuất hiện lần lượt theo đường chạy, không vây cùng lúc."],
    ["Tầng hầm cũ của map gốc rất nặng (96 đèn)", "Là vấn đề kỹ thuật.", "Giảm đèn và gộp vật thể trước khi dùng làm Đường Hầm Thợ Xây."],
], [4.6, 5.0, 7.0])

# =============================================================== PHẦN 18: sản xuất
H("PHẦN 18: LỘ TRÌNH VÀ GHI CHÚ SẢN XUẤT", 1)
T(["Giai đoạn", "Nội dung", "Nền tảng"], [
    ["0", "Bản thử một em: làm trọn Ollie (săn, manh mối, khắc chế, hóa giải, nguyện vọng) và cho người chơi thật thử; đo thời gian mỗi đêm, số lần chết, chỗ bị kẹt, tỉ lệ dùng đúng món khắc chế. Chỉnh số liệu trong nguồn dữ liệu rồi chạy lại kiểm tra.", "Windows"],
    ["0b", "Công cụ Unity đọc story_data_v9.json tạo ScriptableObject; chuyển bộ kiểm tra logic thành EditMode test.", "Windows"],
    ["1", "Chơi đơn đầy đủ (5 em, ngày/đêm, lịch 7 ngày), micro phản ứng tiếng động, bình luận livestream viết sẵn, các mức đồ họa, tối ưu tầng hầm cũ.", "Windows"],
    ["2", "Bí ẩn khác nhau mỗi ván (mã ván + bộ kiểm tra chạy trên từng ván).", "Windows"],
    ["3", "Co-op 2 người qua Steam, voice chat theo khoảng cách; sơ đồ tay cầm và mức đồ họa Steam Deck.", "Windows + Steam Deck"],
    ["4", "Con quỷ nhại giọng (co-op), nghe lén từ khóa chạy trên máy.", "Windows + Steam Deck"],
    ["5", "Cân nhắc bản macOS.", "macOS"],
], [2.0, 10.6, 4.0])
B("Dùng chung bộ não AI (tuần tra – nghi ngờ – săn) đang có của Mrs. Peake cho 4 em có NavMesh (Ollie, Rosie, Toby, Henry), mỗi em một cấu hình. Annie là sự kiện theo khoảng cách + bộ đếm, không cần NavMesh.")
B("Mrs. Peake không còn là kẻ săn; model và AI của bà dùng làm nền cho các em hoặc bỏ.")
B("Lưu vào file save: ngày hiện tại, buổi (ngày/đêm), giai đoạn của từng em, manh mối đã đọc, số lần dùng món khắc chế trong đêm, số lần chết.")
B("Bỏ các checkpoint cũ; chỉ còn chiếc giường ở Nhà Hale.")
B("Chữ hiển thị (nhật ký, thư, câu nói khi nhặt) đưa vào bảng chữ song ngữ của game; bản tiếng Anh dịch sau.")

# =============================================================== PHẦN 19: cần duyệt
H("PHẦN 19: CÁC LỰA CHỌN CẦN BẠN DUYỆT", 1)
B("Chế độ Thường (mặc định, các ván nối tiếp) và Ác Mộng (mở sau khi thắng, thua là thua hoàn toàn).")
B("Ghi chú cũ thay được 1 trong 2 manh mối ★ của mỗi em; chỉ nói khu, không chỉ chỗ.")
B("Vật chứng cuối game là vỏ ốc; Julian được giải thoát khi đủ 5 em và 7 cuộn băng.")
B("Ban ngày chuẩn bị tối đa 2 khu; co-op chia manh mối ban đêm cho từng người.")
B("Co-op tối đa 2 người (Evelyn + Alex); chỉ mất đêm khi cả hai cùng chết; các em nhanh hơn 10% khi có 2 người.")
B("AI chạy offline; không sao chép giọng người thật; bình luận livestream sinh trước và duyệt.")
B("Nền tảng: Windows (giai đoạn 1), Steam Deck (giai đoạn 3), macOS để sau; không làm console và điện thoại.")
B("Windows ưu tiên D3D11; bản phát hành dùng IL2CPP; tầng hầm cũ tối đa 12 đèn.")
B("Co-op cần thêm package mạng (Netcode + Steam): sẽ hỏi bạn chọn trước khi cài.")
B("Tên, tuổi, khu săn, kỷ vật và món khắc chế của 5 em như bảng 4.1.")
B("Con quỷ là Lord Blackwood đã hóa quỷ.")
B("Ban ngày ~10 phút, ban đêm ~20 phút; bị giết ban đêm thì mất phần còn lại của đêm.")
B("Món khắc chế dùng 3 lần mỗi đêm, hồi lại lúc bình minh.")
B("Hết 7 ngày: thua hoàn toàn, màn chơi bị xóa.")
B("Giữ Kết Tân Chủ Nhân làm kết phụ; bỏ Kết Kẻ Hèn Nhát.")
B("Người lớn năm 1924 chỉ còn trong lore; Mrs. Peake không còn là kẻ săn.")

doc.save(OUT)
print("saved", OUT, "| checks", passed, "/", len(results), "| mutation", caught, "/", len(mut))
