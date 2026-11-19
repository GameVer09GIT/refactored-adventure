# -*- coding: utf-8 -*-
# Được exec bên trong make_kichban_v9.py (dùng chung doc, H, P, B, T, NOTE, D).
Z = D.ZONES

# =============================================================== PHẦN 15: vòng khép kín
H("PHẦN 15: VÒNG KHÉP KÍN", 1)
P("Phần này nối mọi điểm bắt đầu của trò chơi với một điểm quay về: giấc mơ bắt đầu ở đâu và kết thúc ở đâu, thua thì đi đâu, Julian ra sao, "
  "và vì sao người chơi muốn chơi lại.")

H("15.1. Giấc mơ có điểm bắt đầu và điểm kết thúc", 2)
B("Lần ngủ đầu tiên ở Ngày 1, đúng lúc màn hướng dẫn bảo \"Ngủ trên giường để lưu\". Mọi thứ từ đó trở đi (7 ngày, các em, con quỷ) diễn ra trong giấc mơ mà con quỷ giam người chơi.", "Bắt đầu: ")
B("Kết Siêu Thoát là lúc tỉnh dậy khỏi chính giấc ngủ ấy: nắng sớm, điện thoại hiện đúng ngày người chơi tới nơi.", "Kết thúc: ")
B(D.ENDING_TOKEN["how"] + " Khi tỉnh dậy, chiếc vỏ ốc nằm trong túi áo: bằng chứng duy nhất rằng mọi chuyện là thật.", "Vật chứng: ")
B("Trại, ghi chú và 7 vạch khắc của Julian được tìm thấy trước lần ngủ đầu tiên, nên chúng là thật: Julian đã thật sự không tỉnh dậy.", "Ranh giới mơ và thật: ")

H("15.2. Các ván nối tiếp nhau và chế độ Ác Mộng", 2)
th, am = D.META["thuong"], D.META["acmong"]
T(["", th["name"], am["name"]], [
    [("Mở khi nào", ""), th["unlock"], am["unlock"]],
    [("Thua sau 7 ngày", ""), th["lose"].capitalize() + ".", am["lose"].capitalize() + "."],
    [("Mang sang ván sau", ""), "; ".join(th["carry"]) + ".", "Không gì cả."],
    [("Ghi chú cũ giúp gì", ""), "Ghi chú ghi tên thật của một em thay cho 1 trong 2 manh mối ★ của em đó; vẫn phải tự đọc manh mối ★ còn lại.", "—"],
    [("Độ khó", ""), "Chuẩn.", f"Các em nhanh hơn {int(am['kid_speed_bonus'] * 100)}%; không có ghi chú."],
], [3.0, 6.8, 6.8])
B("Trong mơ, ngôi nhà tua lại từ lúc người chơi tới cổng. Ở trại Nhà Hale, bên cạnh đồ của Julian, có thêm ghi chú viết tay và vạch khắc của chính người chơi ở ván trước. "
  "Câu đầu tiên của nhân vật khi thấy chúng: \"Đây là… chữ của mình?\"", "Ván sau bắt đầu thế nào: ")
B("Luật 4 có thêm một vế: khi một người lạ bị nuốt, những gì họ đã biết vẫn ở lại trong ngôi nhà. Đó là lý do ghi chú của Julian còn ở đó, và ghi chú của người chơi cũng vậy.", "Vì sao hợp cốt truyện: ")
B("Không mang theo: " + ", ".join({"do_vat": "đồ đạc", "ky_vat": "kỷ vật", "giai_doan": "giai đoạn hóa giải", "khac_che": "món khắc chế"}[k] for k in D.NEVER_CARRIED) +
  ". Vì bí ẩn đổi mỗi ván, ghi chú chỉ nói khu đã thấy kỷ vật, không chỉ đúng chỗ.", "Giữ độ khó: ")

H("15.3. Khép lại số phận Julian", 2)
P(f"Julian được giải thoát khi người chơi {D.JULIAN_FREED_WHEN}. Khi đó, ở cảnh cuối, sau lưng 5 em có thêm bóng Julian; cậu gật đầu với người chơi rồi tan vào nắng.")
T(["Cuộn băng", "Khu", "Nội dung"], [[t[0], Z[t[1]], t[2]] for t in D.JULIAN_TAPES], [4.4, 5.0, 7.2])
P("Mỗi khu của các em có một cuộn băng, nằm ở chỗ đi được ban ngày; cuộn cuối ở xà lim hầm tế. Băng không bắt buộc để thắng.", italic=True, color=MUTED)

H("15.4. Tân Chủ Nhân nối sang ván sau", 2)
P(D.NEW_MASTER_NEXT + " Ở chế độ Ác Mộng, Tân Chủ Nhân là kết thúc cuối cùng của màn chơi đó.")

H("15.5. Ban ngày có lựa chọn", 2)
B(f"Thời gian ban ngày chỉ đủ chuẩn bị kỹ tối đa {D.RULES['day_zone_limit']} khu. Người chơi phải chọn: đêm nay tập trung vào em nào.", "Luật: ")
B("Lộ trình gợi ý (PHẦN 7.2) đã được sắp lại để mỗi ban ngày chuẩn bị không quá 2 khu, vẫn xong ở đêm 6 (kiểm tra tự động).", "Vẫn đủ thời gian: ")
T(["Ngày", "Khu chuẩn bị ban ngày"],
  [[str(n), ", ".join(Z[z] for z in sorted(zs)) or "—"] for n, zs in D.PLAN_DAY_ZONES.items()],
  [2.0, 14.6])

H("15.6. Co-op bất đối xứng", 2)
P("Trong co-op, mỗi manh mối chỉ hiện ban đêm chỉ một người đọc được: Evelyn nghe bằng máy ghi âm EVP, Alex thấy bằng kính nhìn đêm. "
  "Hai người phải nói cho nhau biết, và điều đó nối thẳng vào micro (các em nghe được) và việc con quỷ nhại giọng. "
  "Manh mối ★ thì ai cũng đọc được ban ngày, nên không bao giờ chặn tiến trình. Chơi đơn: công cụ của nhân vật nào cũng đọc được mọi manh mối ban đêm.")
rows = []
for c in D.CHILDREN:
    for i, cl in enumerate(c["clues"]):
        if cl[3]:
            rows.append([c["short"], f"Manh mối {i + 1}: {cl[0]}", cl[5]])
T(["Em", "Manh mối ban đêm", "Ai đọc trong co-op"], rows, [2.4, 10.4, 3.8])

H("15.7. Chủ đề xuyên suốt: \"Không ai bị bỏ lại\"", 2)
T(["Ở đâu", "Thể hiện thế nào"], [list(m) for m in D.MOTIF], [3.6, 13.0])

H("15.8. Lý trí", 2)
P("Lý trí vẫn ẩn, không có thanh hiển thị. Giảm trong bóng tối, khi nhìn thẳng các em, khi bị bắt; hồi khi ngủ (75%) và khi tỉnh dậy sau cái chết (60%). "
  "Lý trí thấp " + D.RULES["sanity_effects"] + ". Không có ma giả hay manh mối giả: người chơi luôn tin được những gì mình đọc.")

# =============================================================== PHẦN 16: một nguồn dữ liệu
H("PHẦN 16: MỘT NGUỒN DỮ LIỆU CHO KỊCH BẢN VÀ GAME", 1)
B("Toàn bộ số liệu của kịch bản (5 em, manh mối, kỷ vật, món khắc chế, nguyện vọng, lộ trình, chế độ chơi, AI, nền tảng, mức đồ họa) nằm trong bộ công cụ ở Tools/Story của dự án. "
  "Tài liệu này được sinh ra từ đó.", "Nguồn: ")
B("Cùng nguồn đó xuất ra file Docs/Blackwood/story_data_v9.json. Khi quay lại Unity, một công cụ Editor sẽ đọc file này để tạo ScriptableObject (thay cho việc gõ tay lại nội dung).", "Cho game: ")
B("Bộ kiểm tra logic được chuyển thành EditMode test trong Assets/BlackwoodManor/Tests/Editor, chạy mỗi khi dữ liệu thay đổi. Tài liệu và game không thể lệch nhau mà không bị phát hiện.", "Kiểm tra trong game: ")
NOTE("Chưa làm ở bản này:", "Công cụ Unity đọc JSON và EditMode test chưa được viết vì đang tạm dừng code Unity; chỉ mới có file JSON và bộ công cụ trong Tools/Story.")
