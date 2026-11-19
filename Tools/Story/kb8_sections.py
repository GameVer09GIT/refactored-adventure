# -*- coding: utf-8 -*-
# Được exec bên trong make_kichban_v8.py (dùng chung doc, H, P, B, T, NOTE, D).

# =============================================================== PHẦN 11: chế độ chơi
H("PHẦN 11: CHẾ ĐỘ CHƠI — CHƠI ĐƠN VÀ CO-OP", 1)
H("11.1. Đánh giá", 2)
T(["Câu hỏi", "Đánh giá theo bối cảnh game", "Quyết định"], [
    ["Bao nhiêu người?", "Cốt truyện có đúng hai người tìm Julian: anh trai (Alex) và cộng sự (Evelyn). Thêm người thứ 3–4 phải bịa nhân vật mới và làm đêm đầu (5 em săn) quá dễ.", "Co-op tối đa 2 người."],
    ["Chơi đơn hay co-op làm trước?", "Dự án chưa có package mạng nào; mọi hệ thống hiện có (AI, lưu game, cốt truyện) đều là chơi đơn.", "Chơi đơn trước; co-op ở giai đoạn 3."],
    ["Có đối kháng (một người làm ma)?", "Phá vỡ chủ đề \"giúp các em siêu thoát\" và cần cân bằng rất khó.", "Không."],
], [3.4, 8.8, 4.4])
H("11.2. So sánh hai chế độ", 2)
mS, mC = D.MODES["single"], D.MODES["coop"]
T(["", mS["name"], mC["name"]], [
    [("Nhân vật", ""), "Chọn Evelyn hoặc Alex. Người còn lại không tới (Alex không nghe máy / tòa soạn cấm Evelyn đi).",
     "Evelyn và Alex cùng tới bằng xe của Alex. Mỗi người một nhân vật, không trùng."],
    [("Cuốn lịch", ""), "7 ngày.", "Dùng chung một cuốn lịch 7 ngày."],
    [("Bị giết", ""), "Mất phần còn lại của đêm, tỉnh dậy sáng hôm sau.",
     "Người bị giết tỉnh dậy ngay trên giường, đêm vẫn tiếp tục; chỉ mất đêm khi cả hai cùng bị giết."],
    [("Đồ đạc khi chết", ""), "Mọi thứ quay về như lần ngủ gần nhất (trừ manh mối đã đọc).",
     "Một người chết: thế giới không quay lại, người đó giữ đồ, chỉ chịu lý trí 60% và em vừa bắt nhanh thêm 3%. Cả hai cùng chết: quay về lần ngủ gần nhất như chơi đơn."],
    [("Độ khó", ""), "Chuẩn.", "Các em nhanh hơn 10%; 3 lần dùng món khắc chế mỗi đêm là của cả nhóm (không nhân đôi)."],
    [("Việc hai người", ""), "—", "Một số lối tắt cần hai người (một người giữ con lắc đồng hồ, người kia gỡ đồng hồ bỏ túi) nhưng không bắt buộc."],
    [("Con quỷ nhại giọng", ""), mS["mimic_voice"], mC["mimic_voice"]],
    [("Lưu game", ""), "Trên máy người chơi.", "Trên máy chủ phòng; người vào sau dùng tiến trình của chủ phòng."],
], [3.0, 6.8, 6.8])
NOTE("Vì sao co-op vẫn khớp cốt truyện:",
     "Luật 4 (Bảy Ngày) áp cho \"người lạ\" nên cả hai cùng chung một hạn. Các em kéo linh hồn từng người về giường như trong chơi đơn. "
     "Câu hứa \"Không ai bị bỏ lại\" có thêm nghĩa: nếu một người ở lại tới hết ngày thứ bảy, cả hai cùng thua.")

# =============================================================== PHẦN 12: AI
H("PHẦN 12: ỨNG DỤNG AI", 1)
H("12.1. Nguyên tắc", 2)
B("Vòng chơi chính chạy hoàn toàn offline, không cần tài khoản hay mạng (trừ co-op qua Steam).", "Offline trước: ")
B("Mọi tính năng dùng giọng người chơi đều tắt mặc định cho tới khi người chơi đồng ý ở màn hình riêng; có biểu tượng micro khi đang nghe; không lưu file ghi âm sau khi ván kết thúc.", "Đồng ý rõ ràng: ")
B("Không dùng AI để sao chép giọng người thật. Con quỷ nhại giọng bằng giọng làm sẵn (Julian) hoặc phát lại chính câu đồng đội đã nói, có đồng ý.", "Không sao chép giọng: ")
B("AI tạo sinh chủ yếu dùng lúc làm game (viết sẵn bình luận, lồng tiếng, model 3D). Nội dung đó được duyệt rồi lưu trong dữ liệu, nên chạy được trên mọi máy, không tốn phí khi chơi, không lo AI nói bậy.", "Sinh trước, duyệt rồi mới đưa vào: ")
B("Bản build không chứa bất kỳ khóa API nào.", "Bảo mật: ")
H("12.2. Các tính năng", 2)
KIND = {"local": "Chạy trên máy", "dev": "Lúc làm game", "online": "Cần mạng", "p2p": "Qua mạng, chỉ tới đồng đội"}
MODE = {"single": "Đơn", "coop": "Co-op"}
T(["Tính năng", "Chế độ", "Loại", "Làm gì", "Khi tắt / từ chối", "Giai đoạn"],
  [[f["name"], ", ".join(MODE[m] for m in f["modes"]) or "—", KIND[f["kind"]], f["what"], f["fallback"], str(f["phase"]) if f["phase"] else "Đang dùng"]
   for f in D.AI_FEATURES],
  [2.6, 1.6, 1.8, 5.6, 3.4, 1.6])
H("12.3. Các tính năng AI gắn vào cốt truyện thế nào", 2)
B("Ollie, Toby, Henry vốn săn bằng tiếng động; micro chỉ cho thêm một nguồn tiếng động mới. Trốn trong tủ mà hét lên thì em trong khu nghe thấy.", "Micro: ")
B("Livestream là công cụ có sẵn của Alex. Tài khoản ma nhắc tới tội ác năm 1924 và có lúc gõ đúng tên thật của các em, thành một nguồn manh mối phụ.", "Khán giả livestream: ")
B("Con quỷ là kẻ nói dối: từ đêm 4, nó bắt đầu giả giọng người thân để dụ người chơi vào sương hoặc đường hầm. Đây là lý do cốt truyện cho tính năng nhại giọng.", "Nhại giọng: ")
B("Mỗi ván, con quỷ \"giấu\" kỷ vật ở chỗ khác; nhật ký bà Peake luôn mô tả đúng chỗ của ván đó.", "Bí ẩn mỗi ván: ")
NOTE("Về các ý tưởng gốc:",
     "Bản ý tưởng ban đầu để Mrs. Peake nghe lén và phục kích; ở v8 vai đó thuộc về các em (theo khu) và con quỷ. "
     "Ý \"đo cảm xúc, thở gấp\" được thu lại thành đo độ to và tiếng hét đột ngột, vì nhận dạng hơi thở rất dễ sai và phạt oan người chơi ở phòng ồn.")

# =============================================================== PHẦN 13: nền tảng
H("PHẦN 13: NỀN TẢNG", 1)
T(["Nền tảng", "Hỗ trợ", "Điều khiển", "Micro", "Đồ họa", "Lý do"],
  [[p["name"], (f"Giai đoạn {p['phase']}" if p["supported"] else "Không"),
    " + ".join(x for x, ok in (("Bàn phím/chuột", p["kbm"]), ("Tay cầm", p["gamepad"])) if ok) or "—",
    p["mic"], p["gfx"], p["why"]] for p in D.PLATFORMS],
  [2.8, 1.8, 2.4, 1.8, 3.0, 4.8])
B("Windows và Steam Deck cùng dùng Steam, nên chơi co-op chéo được với nhau. macOS (nếu làm) cũng qua Steam.", "Chơi chéo: ")
B("Game đã dùng Input System mới, nên thêm sơ đồ tay cầm cho mọi thao tác (nhặt, thay pin, dùng món khắc chế, sổ tay) là đủ cho Steam Deck. Chữ trong sổ tay cần cỡ lớn hơn ở màn hình 7 inch.", "Tay cầm: ")

# =============================================================== PHẦN 14: đóng gói
H("PHẦN 14: ĐÓNG GÓI VÀ CHẠY TRÊN NHIỀU MÁY", 1)
H("14.1. Cấu hình máy", 2)
T(["", "Tối thiểu", "Khuyến nghị"], [
    [("Hệ điều hành", ""), D.MIN_SPEC["os"], D.REC_SPEC["os"]],
    [("CPU", ""), D.MIN_SPEC["cpu"], D.REC_SPEC["cpu"]],
    [("RAM", ""), D.MIN_SPEC["ram"], D.REC_SPEC["ram"]],
    [("Card đồ họa", ""), D.MIN_SPEC["gpu"], D.REC_SPEC["gpu"]],
    [("Ổ đĩa", ""), D.MIN_SPEC["disk"], D.REC_SPEC["disk"]],
    [("Mức đồ họa / FPS", ""), f"{D.MIN_SPEC['tier']} · {D.MIN_SPEC['fps']} FPS", f"{D.REC_SPEC['tier']} · {D.REC_SPEC['fps']} FPS"],
], [3.4, 6.6, 6.6])
P("Các con số trên là mục tiêu, phải đo lại trên máy thật ở bước kiểm thử (14.4).", italic=True, color=MUTED)
H("14.2. Mức đồ họa", 2)
T(["Mức", "Độ phân giải render", "Đèn có bóng đổ", "Sương thể tích", "Tầm nhìn", "Hậu kỳ", "FPS mục tiêu"],
  [[t["name"], f"{int(t['scale'] * 100)}%", str(t["shadow_lights"]), t["fog"], f"{t['draw']} m", t["post"], str(t["fps"])] for t in D.TIERS],
  [2.4, 2.2, 2.0, 3.2, 1.8, 2.6, 2.4])
B("Lần chạy đầu, game đọc dung lượng VRAM để chọn mức phù hợp; người chơi đổi lại được trong Cài đặt.", "Tự chọn mức: ")
H("14.3. Đóng gói", 2)
PK = D.PACKAGING
T(["Mục", "Quyết định", "Lý do"], [
    ["Graphics API (Windows)", " rồi ".join(PK["windows_gfx_order"]), "D3D12 làm GPU treo 2 lần trong Editor ở phiên làm việc này; D3D11 ổn định hơn trên card cũ. Có tùy chọn chạy D3D12 trong trình khởi động."],
    ["Biên dịch", PK["scripting"], "IL2CPP chạy nhanh hơn và khó bị sửa code hơn."],
    ["Mạng", f"Chơi đơn: không cần mạng. Co-op: {PK['coop_needs']}.", "Người chơi đơn không phải tạo tài khoản."],
    ["File lưu", PK["save_dir"], "Giữ tên file cũ để không mất tiến trình của người đã chơi bản thử."],
    ["Dung lượng", f"Dưới {PK['build_size_target_gb']} GB", "Thư mục Assets hiện 4,7 GB; nén texture và bỏ asset demo không dùng."],
    ["Tầng hầm cũ", f"Giảm từ 96 đèn xuống tối đa {PK['old_basement_lights_max']} đèn", "Đã gây treo GPU khi bake; vượt ngân sách bóng đổ."],
    ["Phát hành", "Steam (thành tựu, Steam Cloud, co-op); bản demo trên itch.io", "Thành tựu đã có sẵn trong game."],
], [3.2, 5.6, 7.8])
H("14.4. Kiểm thử trên nhiều máy", 2)
T(["Máy", "Kiểm tra gì"], [
    ["Máy yếu (GTX 1050 Ti, 8 GB RAM)", "Mức Thấp giữ 30 FPS ở đêm đầu (5 em) và ở Đường Hầm Thợ Xây; không treo khi đổi khu."],
    ["Máy tầm trung (GTX 1660 / RTX 2060)", "Mức Cao giữ 60 FPS; sương thể tích và bóng đổ đúng."],
    ["Máy mạnh", "Mức Rất cao; không lỗi khi chạy D3D12."],
    ["Steam Deck", "Mức Steam Deck 30 FPS; điều khiển tay cầm đủ mọi thao tác; chữ đọc được."],
    ["Co-op (Windows + Steam Deck)", "Vào phòng, đồng bộ cuốn lịch, một người chết – một người sống, cả hai cùng chết."],
], [5.2, 11.4])
