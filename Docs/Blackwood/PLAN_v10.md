# Kế hoạch thực hiện kịch bản v10 + ghi chú sửa map (2026-11-19)

Nguồn yêu cầu (người dùng tải lên 19/11/2026, bản gốc ở `C:\Users\ngomi\Downloads\`):
- `Kich_Ban_Game_v10.docx` / `Blackwood_KichBan_HoanChinh/` (kịch bản v10 "Năm Ngày ở Blackwood", `story_data_v10.json`, `Tools_Story/` = nguồn dữ liệu + bộ kiểm tra Python).
- `Note_Fix_Map.docx` (ghi chú của nhóm: Huy, Khiêm).
- Yêu cầu chat: dùng thêm asset miễn phí (Unity Asset Store lọc giá 0, Sketchfab free / tag mixamo) — chỉ dùng khi đẹp và hợp game kinh dị; làm hết, chỉn chu, không lỗi vặt.

Quy trình: mỗi đợt làm xong → kiểm tra (Console, ảnh Play, playtest) → commit + CHANGELOG → báo cáo → **dừng chờ duyệt** (CLAUDE.md).

## Ghi chú sửa map (Note_Fix_Map)
1. Các "cục" rêu cong (ảnh 1) → thay bằng bụi cây gọn hoặc tảng đá (dùng DecoBush_* / CobbleRock_* có sẵn trong map gốc, hoặc asset mới).
2. Giới hạn map (ảnh 2): vòng ĐỎ (quanh dinh thự + Nhà Hale) = không vượt qua được; từ đỏ ra XANH sương dày dần, gần xanh thì không thấy gì; vượt quá → bị hù và thua. Khớp "Màn sương" của kịch bản (§6.1: mép sương → nấc 1 0–8 m → nấc 2 8–16 m Annie đếm → nấc 3 chết).
   → Người chơi vẫn đi được vào dải sương (tường chặn chuyển ra vòng xanh), vượt ngưỡng thì hù + chết.
3. **Giữ tầng hầm map cũ** (`Map/MapDuoiLongDat` — đợt O đã xóa, phải khôi phục), đồng bộ với căn nhà cho hợp lý. Theo v10: tầng hầm = hầm Nhà Hale + Đường Hầm Thợ Xây (hành lang thi công, Phòng Tám Người, đoạn hầm sập) → lối tắt của Toby tới xà lim hầm tế. Tối đa 12 đèn (§21, §31.2).
4. Nhân vật: chỉnh lại hoặc lấy từ store; nhiều nhân vật làm skin (vai: cầm camera/điện thoại, cầm EMF + EVP, cầm sách cổ, mang balo hậu cần).
5. Tìm 5 con ma đại diện ngũ hành trên store (= 5 em: Ollie Thủy, Annie Mộc, Rosie Hỏa, Toby Thổ, Henry Kim; §29: không vết thương hở, không máu me lên trẻ em).
6. Giọng nói / chữ viết quái vật nguệch ngoạc, giống ký tự cổ (cuốn lịch bút sáp của các em, chữ con quỷ).

## Các đợt
| Đợt | Nội dung | Mốc v10 |
|---|---|---|
| 1 | Map: khôi phục tầng hầm cũ (≤12 đèn, nối Nhà Hale = Villa2), ranh giới đỏ/xanh + sương 3 nấc + chết khi vượt (FogBoundary), thay cục rêu bằng bụi/đá | — |
| 2 | Dữ liệu: đưa `Tools/Story` + `story_data_v10.json` vào repo; công cụ Editor đọc JSON → ScriptableObject; port bộ kiểm tra thành EditMode test | M0b |
| 3 | Bản thử Ollie: DayNightClock (5 buổi), giường Nhà Hale lưu/tỉnh dậy, cuốn lịch 5 ô, ChildStage/WishChain/ZoneRage (thuần, có test), Ollie săn tầng trệt đủ 4 giai đoạn | M0 |
| 4 | Trọn mạch chơi đơn: 4 em còn lại + đạo cụ (bể nước, đồng hồ lớn, giếng, xích đu, cây sồi, bãi tro, trạm gác…), Nhà Hale nội thất, con quỷ + Sảnh Tế mới, Kết Siêu Thoát / Hết Năm Ngày / Tân Chủ Nhân, chữ VN/EN, lồng tiếng | M1 |
| 5 | Vòng khép kín: Thường/Ác Mộng, ghi chú ván trước, 7 cuộn băng + giải thoát Julian, mã ván | M2 |
| 6 | Hoàn thiện: âm thanh/nhạc theo buổi, trợ năng, cảnh báo nội dung, mức đồ họa, build Windows | M3 |
| 7 | Co-op 2 người (cần duyệt package mạng), micro, nhại giọng | M4–M5 |

## Asset ngoài
- Unity Asset Store: người dùng phải tự "Add to My Assets" (chấp nhận giấy phép là việc của chủ tài khoản), rồi tải trong Package Manager → My Assets. Nhập vào `Assets/ThirdParty/<tên>` (không sửa nội dung pack).
- Sketchfab: chỉ model giấy phép CC-BY / CC0 cho phép dùng thương mại; ghi công trong `Docs/Blackwood/CREDITS.md`. Tải cần đăng nhập → hỏi người dùng trước.
- Danh sách đề xuất: `Docs/Blackwood/ASSETS_V10.md` (soạn ở đợt 1).

## Trạng thái
- [x] Đợt 1 — map (2026-11-19, CHANGELOG U). Còn lại của ghi chú: mục 4–6 (nhân vật/skin, 5 hồn ma, chữ/giọng quái vật) làm ở đợt 3–4 cùng asset ngoài.
- [x] Đợt 2 — M0b dữ liệu kịch bản (2026-11-20, CHANGELOG V).
- [x] Đợt 3 — chế độ Năm Ngày + bản thử Ollie (M0) (2026-11-20, CHANGELOG W).
- [x] Đợt 4 — trọn mạch chơi đơn (M1) (2026-11-20, CHANGELOG X). Còn: model 3D 4 em (TRELLIS.2 khi hạn mức hồi), giọng 5 em (người dùng chọn giọng).

## Thiết kế đợt 3 (M0 — bản thử Ollie)
Chế độ chơi mới **"Năm Ngày"** (`GameMode.FiveDays`) song song với chiến dịch cũ (`Classic`) cho tới đợt 4. Dữ liệu từ `BW_StoryData`.
- **3a. Logic thuần + test** (`Scripts/Cycle`, namespace `Blackwood.Cycle`):
  - `GameClock`: ngày 1..5, phút trong ngày; 5 buổi (Sáng 07–17, Hoàng hôn 17–21, Chập tối 21–00, Nửa đêm 00–03, Gần sáng 03–06).
    - Phút thật mỗi buổi lấy từ StoryData.dayTimeline × hệ số độ khó.
    - Ngủ ban ngày thì sang 21:00; ngủ ban đêm thì sang 07:00 hôm sau. Chết +2 giờ.
    - Thua lúc bình minh sau đêm 5.
  - `ChildProgress` (giai đoạn 1→4 của từng em):
    - Lên 2 khi đọc 2 manh mối ★.
    - Lên 3 khi có kỷ vật + đang đêm + đã dùng món khắc chế + làm hành động hóa giải.
    - Lên 4 khi giao vật nguyện vọng cho em kế tiếp, và em đó đã ở giai đoạn ≥3.
  - `CounterCharges`: 3 lượt mỗi đêm, hồi lúc bình minh.
  - `ZoneRage`: hệ số tốc độ theo bảng §9, trần +45%.
- **3b. Vòng ngày/đêm** (`FiveDaysDirector`):
  - Tắt bà Peake và chuỗi chiến dịch cũ; ánh sáng ngày xám / đêm tối.
  - Giường thợ cả ở tầng trên Nhà Hale: ngủ để lưu và chuyển buổi.
  - Bị giết thì tỉnh dậy trên giường (+2 giờ, giấc mơ lần đầu).
  - Cuốn lịch 5 ô cạnh giường, hiện từ sáng Ngày 2, gạch một ô mỗi sáng.
  - Lưu `mode/day/minute/childStages/...` vào SaveData.
  - Menu: thêm lựa chọn chế độ khi bắt đầu trò chơi mới.
- **3c. Ollie** (Thủy, săn tầng trệt dinh thự):
  - Model: ảnh tham chiếu → TRELLIS.2 → gắn xương civilian_girl (tư thế A), cỡ trẻ 9 tuổi.
  - AI: dùng lại `HousekeeperBrain` (FSM thuần), chỉ trong tầng trệt (không lên cầu thang, không ra cửa chính).
  - Đạo cụ: bể nước có nắp ở Nhà Bếp (thuyền gỗ dưới đáy, vết cào), va li ở tủ áo khoác Tiền Sảnh (túi đất), bức vẽ dưới gầm bàn Phòng Ăn, sổ nhận nuôi trong két.
  - Câu thoại 5 giai đoạn, nguyện vọng (mang bức vẽ tới hốc cây sồi ở mép sương).
- **3d. Kiểm chứng**: test logic; chơi thử tự động một vòng Ollie đủ 4 giai đoạn; playtest chiến dịch cũ vẫn đạt.

### Tiến độ đợt 3 (cập nhật 20/11/2026)
- [x] 3a logic thuần + 11 test (commit feff88b).
- [x] 3b chế độ Năm Ngày (commit 92ccabf).
  - Đã thử trong Play: ngủ ngày → 21:00; chết → tỉnh trên giường +2 giờ; ngủ đêm → Ngày 2, lịch hiện + gạch ô 1, có lưu.
  - Ánh sáng ngày dùng màu tuyệt đối; scene không có đèn hướng.
- [x] Model Ollie: `Tools/Blender/out/characters/BW_Child_Ollie.fbx` + `T_CH_Ollie_A.png`.
  - Nguồn: ảnh ElevenLabs `Tools/Tripo/ollie_ref.png` → TRELLIS.2 `ollie_trellis2.glb` → `child_body.py`.
  - Khung xương xuất ra ở tư thế tay đã khớp (bind), nên Unity lấy bindpose theo FBX như `BlackwoodAlexBody`.
- [x] 3c Ollie: `BlackwoodChildGhostBuilder` + `ChildGhostAI` + `StoryClueSpot` + `ChildGhostConfig`. Đã chơi thử trong Play đủ 4 giai đoạn.
- [x] 3d Kiểm chứng: EditMode 91/91; chiến dịch cũ Alex 48/48, Evelyn 47/47.
  - Chưa có công cụ chơi thử tự động riêng cho vòng Ollie; vòng đã thử bằng script trong Play. Sẽ thêm vào `BlackwoodPlaytest` ở đợt 4, khi đủ 5 em.


### Tiến độ đợt 4 (20/11/2026) — đã biên dịch, dựng BW_Main, chơi thử tự động đạt
- [x] Ảnh tham chiếu 4 em: `Tools/Tripo/{annie,rosie,toby}_ref.png` (ElevenLabs), `henry_ref.png` (FLUX.1-schnell qua HF, `Tools/Tripo/flux_ref.py`, vì hết lượt ảnh ElevenLabs trong ngày).
- [ ] Model 3D 4 em: TRELLIS.2 hết hạn mức ZeroGPU trong ngày → chạy lại khi hạn mức hồi (`python -I Tools/Tripo/trellis2_gen.py Tools/Tripo/<em>_input.png Tools/Tripo/<em>_trellis2.glb 1 1536 4096`, rồi `child_body.py`). Trong lúc chờ, builder dùng thân civilian_girl phủ vật liệu ma.
- [x] 36 đạo cụ Blender `Tools/Blender/v10_props.py` → `BW10_*` (đồng hồ lớn, bể nước + nắp, giếng, xích đu, đèn lồng vỡ, bãi tro, hộp nhạc, chuông bạc, kho dụng cụ, cửa 5 dấu ấn, bệ đá 5 góc, con quỷ…); texture PBR thêm 11 vật liệu `M_V10_*`.
- [x] Code: `CycleInventory`/`LanternFuel`/`ClockChime` (thuần, test `CycleWorldTests`), `ChildZone`, `ChildGhostAI` tổng quát (Henry lao tới khi chuông điểm, Rosie biến mất khi bị tạt nước + chậm khi mưa, Toby ngồi nghe nhạc tới hết bài), `AnnieFogGame` (đếm 1–10 trong sương, chuông bạc, ban ngày sương đẩy về cổng), `StoryClueSpot` nhiều hành động (+ đồ trong túi, giếng, ván chắn, ghi chú, trang nhật ký), `GrandClockChime`, `StormLanternLight`, `TunnelPassage` (lối tắt của Toby → chiếu nghỉ hầm tế), `SealsAndChains`, `RitualV10` + `ArtifactTarget` (đêm cuối), `CycleWorldFX` (mưa nửa đêm, đèn đường Rosie), `ChildVoice`, `StoryText` (VI từ StoryData / EN từ TextTable).
- [x] Kết thúc: `EndingId.Liberation/FiveDaysLost/MasterV10` + thành tích "Không ai bị bỏ lại", "Tân Chủ Nhân".
- [x] Chữ: `BlackwoodContentStoryEn` (bản tiếng Anh toàn bộ chữ kịch bản), ~70 khóa giao diện mới trong `BlackwoodContentCycle`.
- [x] Giọng con quỷ VI/EN (5 câu × 2, giọng Romulus II): `Audio/EL/Raw/demon_<2..6>_<vi|en>.mp3`.
- [ ] Giọng 5 em: chờ người dùng thiết kế/chọn giọng trẻ con (công cụ thiết kế giọng cần người dùng chọn câu mẫu + bản xem trước).
- [x] Builder `BlackwoodChildGhostBuilder` cho 5 em + toàn bộ thế giới; vị trí soát bằng ảnh chụp từ trên cao (`Temp/Blackwood/v10_top.png`, `v_under_top0.png`); chơi thử tự động Năm Ngày 72/72 + 71/71, chiến dịch cũ 48/48 + 47/47.
