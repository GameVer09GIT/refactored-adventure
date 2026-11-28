# ChangeLog — Blackwood Manor (Lời Nguyền Khóa Hồn)

Nhật ký thay đổi theo thời gian, viết cho thành viên trong nhóm đọc nhanh và **test đúng chỗ**.
Mỗi dòng: `giờ` · **loại** · nội dung · → *cách kiểm tra* · `commit`.

- **Thêm** = tính năng mới · **Sửa** = sửa lỗi · **Cải tiến** = làm tốt hơn cái đã có · **Dọn** = sắp xếp, không đổi cách chơi.
- Bản chi tiết kỹ thuật (theo đợt/Phase): [`Docs/Blackwood/CHANGELOG.md`](Docs/Blackwood/CHANGELOG.md).
- Nhánh làm việc: `Minh-Huy`. Scene chơi chính: `Assets/BlackwoodManor/Scenes/BW_Main.unity` (bấm Play là vào menu chính).
- Chế độ chơi: **Thường** (chiến dịch cũ: dinh thự, nghi lễ, 3 kết) và **Năm Ngày** (kịch bản v10/v11: 5 ngày 5 đêm, 5 em, 2 quái). Chọn ở màn chọn nhân vật.
- Commit gần nhất nằm cuối file. Ghi chú `⚠ chưa thử thật` = mới kiểm bằng công cụ tự động/giả lập.

---

## Trạng thái hiện tại (2026-11-28)

**Đã xong:** chơi đơn trọn bộ (Thường + Năm Ngày + Ác Mộng), lồng tiếng 48/48 câu VI+EN, co-op 2 người qua LAN/IP (3 đợt), micro, 117/117 test tự động, chơi thử tự động đạt hết.

**Chưa làm:**
- Build file `.exe` để chơi ngoài Unity.
- Steam (co-op qua Internet, mời bạn) — cần App ID Steamworks.
- Model Sketchfab cho xích đu / giếng / hầm ngục (đang dùng model tự dựng) — cần đăng nhập Sketchfab.

**⚠ Cần người test thật:** micro + giọng thật, co-op trên 2 máy khác nhau, nghe thử âm thanh tổng hợp bằng tai, chơi trọn một ván Năm Ngày rồi bấm "Menu chính".

---

## 2026-11-03 — Khởi đầu
- `12:23` · **Thêm** · Tiếng bước chân theo mặt sàn, túi đồ, AI con ma, cài đặt game. → *Đi trên gỗ/đá/cỏ nghe khác nhau.* `07fc6f1`

## 2026-11-05 — Nền móng (Phase 0–1)
- `00:17` · **Thêm** · Font tiếng Việt Be Vietnam Pro + Noto Serif (không lỗi dấu). → *Mọi chữ tiếng Việt hiển thị đủ dấu.* `735d7ef`
- `01:04` · **Thêm** · Hệ thống lõi: cờ cốt truyện, lưu/checkpoint, HUD, hộp thoại. `a8826d2`
- `01:04` · **Thêm** · Tương tác (phím E), cửa có khóa/chìa, nhặt đồ, đọc tài liệu, sổ tay. → *Nhặt chìa, mở cửa khóa.* `39819d4`
- `03:32` · **Thêm** · AI Quản gia (Bà Peake): tuần tra, nghi ngờ, săn; chỗ trốn (tủ), nín thở, tiếng động. → *Trốn tủ khi bà đi qua, nín thở.* `be3bac3`
- `03:32` · **Thêm** · Đạo cụ Blender, icon đồ, âm thanh tổng hợp. `238c50d`
- `03:32` · **Thêm** · "Hướng B": dựng scene chính từ bản sao map biệt thự. `8374242`
- `08:12` · **Thêm** · Hậu kỳ kinh dị, jumpscare, hù dọa ngẫu nhiên. → *Đi lâu trong nhà sẽ gặp hiện tượng lạ.* `ee0e4fc`
- `08:12` · **Thêm** · Menu chính kiểu Steam, Cài đặt, menu tạm dừng (Esc). → *Esc trong ván.* `0709304`
- `08:12` · **Thêm** · Âm thanh kinh dị tổng hợp, model máu/xương. `5a6b799` `f25000f`

## 2026-11-07 → 11-08 — Nội dung chính
- `11-07 23:39` · **Thêm** · Nội dung song ngữ Việt/Anh, hồ sơ 2 nhân vật. → *Cài đặt > Ngôn ngữ, đổi qua lại.* `4e8c48c`
- `11-07 23:58` · **Cải tiến** · Đồ họa URP: sương thể tích, các mức chất lượng, chỉnh màu. → *Cài đặt > Đồ họa: Thấp → Ultra.* `df4b809`
- `11-08 00:17` · **Thêm** · Câu đố: két sắt, bàn thờ nến, xích hầm, máy băng, cửa sổ cạy. → *Chế độ Thường: mở két, thắp nến đúng thứ tự.* `f62f212`
- `11-08 03:16` · **Thêm** · 2 nhân vật chơi được (Evelyn, Alex): chat livestream, kính nhìn đêm, EVP định hướng, bảng điều tra. → *Chơi Alex: thấy chat livestream góc màn hình.* `bee2f10`
- `11-08 03:23` · **Thêm** · Độ tỉnh táo ẩn, ảo giác, đồ vật vật lý gây tiếng động. → *Ở trong tối lâu → ảo giác.* `eed64f9`
- `11-08 03:56` · **Thêm** · Cắt cảnh: vòng lặp sương ở cổng, đàm phán nghi lễ, 3 kết thúc. `37743ad`
- `11-08 04:12` · **Thêm** · Ô lưu, màn tải, mục Thêm, thành tích, cài đặt trợ năng. → *Menu > Thêm > Thành tích.* `6552276`
- `11-08 13:16` · **Sửa** · Bản build release biên dịch được; công cụ build Windows. `68a682a`
- `11-08 14:52` · **Cải tiến** · Cầm đồ tự nhiên hơn, đồ lơ lửng được đặt xuống bàn, vệt máu decal, Quản gia kiểu banshee. `a04a04a`

## 2026-11-16 — Nâng cấp (đợt J)
- `22:39` · **Thêm** · Chống trả bằng đèn pin: chiếu làm Quản gia chậm lại / choáng, có thời gian miễn nhiễm. → *Chiếu đèn pin thẳng vào bà khi bị đuổi.* `289c611`
- `22:39` · **Cải tiến** · Ngoại hình Bà Peake: váy tang, khăn choàng, tóc dài (Blender). `5d7b0e9`
- `22:39` · **Thêm** · Giông bão, bụi bay, hiện tượng khi ma ở gần, che âm thanh qua tường, bước chân ma, nhạc căng thẳng động. `e00e9f8`
- `22:39` · **Thêm** · Mục tiêu nhiệm vụ, thẻ phím, chọn độ khó. → *Cài đặt > Độ khó.* `ca95e38`

## 2026-11-17 — Gom thư mục + sửa lỗi lớn (đợt K–N)
- `03:33` · **Dọn** · Gom toàn bộ vào `Assets/BlackwoodManor` + `Assets/ThirdParty`, đổi tiền tố `KH_` → `BW_`. `8501fd4`
- `14:32` · **Sửa** · Vật liệu phát sáng tạo bằng script không còn tự tắt. → *Màn hình điện thoại/máy quay sáng.* `418ac52`
- `14:32` · **Cải tiến** · Vật liệu PBR cho toàn bộ đạo cụ Blender; làm lại điện thoại, máy quay, xe, máy đánh chữ, ma Lord. `e8baa1d`
- `14:32` · **Thêm** · Thân người chơi theo nhân vật (áo khoác Evelyn). → *Nhìn xuống thấy thân.* `81cc737`
- `14:32` · **Sửa** · Mục tiêu nhiệm vụ đúng giai đoạn khi nạp save. `c537f61`
- `19:08` · **Sửa** · Hộp xác nhận trong ván: hiện chuột, chặn bấm xuyên, Esc để hủy. → *Esc > Menu chính > hộp xác nhận.* `666dd00`
- `19:08` · **Thêm** · Công cụ chơi thử tự động (đủ các kết, trốn tủ, đi bộ thật) + quét lỗi chữ/vật lơ lửng. → *Menu Unity `Blackwood/Test/...`* `7a4416a`
- `19:08` · **Sửa** · Âm thanh không cắt đỉnh (limiter −1 dBFS), tiếng thét cũ bớt chói. `b76027c`
- `19:08` · **Sửa** · Bóng đổ vừa atlas, tiếng rít dựng sẵn, lựa chọn nghi lễ dễ đọc. `34c0382`
- `19:08` · **Sửa** · Tờ giấy ở cửa chính đi theo cửa, đồ đặt đúng mặt bàn, đồ nhặt có model thật, chặn khe cầu thang. `6feab30`
- `21:53` · **Thêm** · Pin riêng từng dụng cụ (đèn pin pin D, máy ghi âm AA…), phím **R** thay pin; đèn pin tắt khi hết pin. → *Dùng đèn pin tới hết pin, bấm R.* `2ccad2e`
- `21:53` · **Thêm** · 10 cục pin nhặt được quanh dinh thự (có model). `90cd33a`
- `21:53` · **Thêm** · Tay áo + găng da 3D; Alex mặc áo nỉ có găng. `9c869cd`
- `21:53` · **Cải tiến** · Soát âm thanh (lọc ồn thấp, không lách tách), âm sai mã/cào riêng, âm thay pin. `d9f222b`
- `21:53` · **Sửa** · Thẻ phím dời sang phải khi chat livestream đang hiện. `3ca9218`

## 2026-11-18 — Âm thanh thật + Alex 3D (đợt O–T)
- `13:37` · **Thêm** · Quy trình nhập âm thanh ElevenLabs (cắt lặng, nối vòng, khớp độ to) + 10 âm đầu tiên. `1b5d4f8`
- `13:37` · **Cải tiến** · Ma Lord Blackwood bay lơ lửng, áo khoác bay, không chân. `4c96f98`
- `13:37` · **Cải tiến** · Thu gọn map quanh dinh thự (bớt 2 triệu tam giác, 101 đèn), sương dày xanh hơn, tầm nhìn 170 m, 12 probe phản chiếu. → *FPS cao hơn.* `802cfdb`
- `14:45` · **Thêm** · Nhạc ElevenLabs (menu, rượt đuổi, u ám), các hiệu ứng còn lại, bước chân Bà Peake. `c9b31b2`
- `14:45` · **Thêm** · Giọng Lord Blackwood (VI + EN) trong cảnh nghi lễ. `0328bf7` `5cd394e`
- `15:18` · **Sửa** · Tờ giấy ở cửa chính không còn lơ lửng khi mở cửa. → *Mở cửa chính, nhìn tờ giấy.* `3eb55a5`
- `19:16 → 20:24` · **Thêm / Cải tiến** · Alex có thân 3D riêng (TRELLIS.2, texture 4K) gắn xương người chơi. → *Chơi Alex, nhìn xuống/nhìn bóng.* `4184aad` `f92849f` `f16cd4b`

## 2026-11-19 → 11-20 — Kịch bản v10
- `11-19 22:27` · **Thêm** · Giữ khu ngầm 2 tầng dưới Nhà Hale, vòng sương ranh giới (ra xa quá bị bắt), bụi cây thật thay cục rêu. → *Đi ra rìa map: sương dày dần.* `5df07d5`
- `11-20 01:18` · **Thêm** · Dữ liệu kịch bản v10 nhập vào Unity + bộ kiểm tra logic (106 mục). `5c7e323`
- `11-20 01:23` · **Thêm** · Logic chu kỳ 5 ngày (đồng hồ, tiến độ các em…) + 11 test. `e9593a8`
- `11-20 02:16` · **Thêm** · **Chế độ Năm Ngày**: ngày/đêm, giường Nhà Hale (ngủ = lưu, chết = tỉnh dậy), lịch sáp màu. → *Chọn Năm Ngày, ngủ ở giường Nhà Hale.* `c4a2f7b`
- `11-20 02:55` · **Thêm** · Em Ollie + các điểm manh mối. `e781de7`
- `11-20 12:10` · **Thêm** · Đủ 5 em, chuỗi nguyện vọng, phong ấn, đêm cuối, các kết. `43f1aa9`

## 2026-11-25 — Kịch bản v11 + lồng tiếng
- `15:44` · **Thêm** · **v11**: 2 quái (Bà Peake trong nhà/hầm ban đêm, con quỷ ngoài trời), 5 em thành đốm sáng, model Poly Haven. → *Đêm: ra ngoài gặp quỷ, vào nhà gặp Bà Peake.* `75d6870`
- `16:52` · **Thêm** · 7 băng của Julian ở Năm Ngày, xích đu chi tiết, máy cassette/ghế/rìu, lời tiếng Anh của các em. `905558c`
- `17:02 → 19:25` · **Thêm** · Giọng 5 em: 25 câu VI + 25 câu EN. → *Đến gần từng em khi đổi ngôn ngữ.* `03dee30` … `c20d850`
- `19:39 → 20:50` · **Thêm** · Giọng 7 băng Julian VI + EN. → *Nhặt băng, nghe bằng máy cassette.* `a3a38be` … `14978fc`
- `21:24` · **Thêm** · Bà Peake nói khi tuần tra/nghe tiếng/thấy người/bị đèn chiếu…; câu con quỷ, quỷ giả giọng Julian. `adddbb9`
- `21:52` · **Thêm** · **Vòng khép kín**: thua thì tua lại, giữ điều đã biết, ghi chú của chính mình ở trại Nhà Hale. **Ác Mộng** mở sau khi thắng (quái +15%, chết là mất cả đêm). → *Thua 1 ván Năm Ngày: game tự tua lại; thắng 1 lần: menu có "Năm Ngày — Ác Mộng".* `419c85c`
- `22:09` · **Thêm** · Trang nhật ký thứ 7 trước Sảnh Nghi Lễ; thành tích đọc đủ 7 trang, đêm im lặng. `95abd20`
- `23:19` · **Thêm** · Cắt cảnh kết Năm Ngày: dấu tay trên kính mờ, các em bay lên từ hiên Nhà Hale, Bà Peake cúi đầu rồi tan. `9917716`
- `23:29 → 11-26 00:15` · **Thêm** · Giọng Bà Peake + con quỷ VI + EN → **đủ 48/48 câu**. `854649f` `b60d7d0` `11120e1`

## 2026-11-26 — Co-op + micro
- `01:25` · **Thêm** · **Co-op đợt 1** (LAN/IP): mở phòng / vào phòng bằng IP, thấy bạn (thân, dáng đi, đèn pin), chung đồng hồ 5 ngày. → *Menu > Co-op 2 người.* `7f2ce1a`
- `02:10` · **Thêm** · **Co-op đợt 2**: chung quái (quái săn người gần nhất), chết tỉnh ở giường, cả hai chết mới mất đêm; chung đồ/manh mối/tiến độ các em. `d8400f9`
- `02:10` · **Sửa** · Khôi phục icon/model cầm tay của đồ bị mất ở đợt 1. `d8400f9`
- `02:54` · **Thêm** · **Co-op đợt 3**: ngủ chung (cả hai đứng cạnh giường), nghi lễ đêm cuối chung, thua cùng thua, tiếp tục phòng cũ, nghe lời Bà Peake ở máy kia, thành tích "Cùng nhau". `56e0ae7`
- `02:54` · **Sửa** · Thanh đồ cũ không còn hiện sau menu khi về từ trong ván. `56e0ae7`
- `09:49` · **Thêm** · **Micro** (mặc định tắt, bật trong Cài đặt > Âm thanh): nói to → quái nghe thấy; voice chat co-op theo khoảng cách; con quỷ nhại giọng đồng đội (phải cho phép). → *Bật micro, la to gần Bà Peake. ⚠ chưa thử thật với micro.* `b703566`
- `11:32` · **Sửa** · Đèn bàn nằm lung tung dưới đất: đèn đường của Rosie thành cột gỗ treo đèn lồng; gỡ đèn bàn gốc của map nằm ngoài trời. → *Năm Ngày: lối đi giữa dinh thự và Nhà Hale.* `6cffeb5`

## 2026-11-28
- `19:36` · **Dọn** · Cập nhật ánh sáng scene, font SDF, danh sách prefab mạng, cấu hình Multiplayer Play Mode. `505e646`
- `19:41` · **Sửa** · Nền menu chính không còn tối sau khi về từ một ván Năm Ngày. → *Chơi Năm Ngày > Esc > Menu chính: nền phải giống lúc mở game.* `8c2e8f8`
