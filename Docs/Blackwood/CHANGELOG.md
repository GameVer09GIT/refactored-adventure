# CHANGELOG — Khóa Hồn

## Phase 0 — Khảo sát & kế hoạch (2026-11-05)
- Commit WIP của MapKinhDi lên `main` (`8def707`), tạo nhánh `feature/khoa-hon-v2`.
- Khảo sát dự án qua Unity MCP; ghi kết quả vào `PLAN.md` mục 1.
- Thêm font OFL Be Vietnam Pro + Noto Serif và 4 TMP Font Asset Dynamic trong `Assets/_KhoaHon/Fonts/`; đã kiểm chứng hiển thị dấu tiếng Việt.
- Tạo `CLAUDE.md`, `Docs/KhoaHon/PLAN.md`, `ASSETS_NEEDED.md`, `CHANGELOG.md`.
- Chưa sửa scene hay code gameplay nào.

## Phase 1 — Greybox & điều khiển (2026-11-05)
- Scene mới `Assets/_KhoaHon/Scenes/KH_Main.unity` (đã thêm vào Build Settings sau `SampleScene`), dựng hoàn toàn bằng công cụ `KhoaHon/Build/2. Greybox Scene KH_Main`:
  - Sân, cổng, hàng rào, đường 270 m, xe `Prop_Car_A`.
  - Biệt thự 2 tầng, 10 phòng (`Room_*` có `RoomMarker`), cầu thang lên tầng 2 (dốc collider + bậc hiển thị), cửa bản lề.
  - Hầm: cầu thang đá sâu 10 m, chiếu nghỉ + đống đá sập 2009, hành lang, xà lim, sảnh tế bát giác.
  - NavMesh có area mới `Floor2` (index 3 trong NavMeshAreas): tầng 2 + nửa trên cầu thang.
- Player: bản sao Player/Canvas/DeathScreenManager/EventSystem/SpawnPoint từ MapKinhDi (không lưu scene nguồn) → prefab `KH_Player.prefab`. Hotbar: Đèn pin · Máy ghi âm · Máy ảnh film · Xà beng (Radar gỡ khỏi hotbar chiến dịch).
- Code mới (`Assets/_KhoaHon/Scripts`):
  - Core: StoryFlags, GameEvents, SaveData/SaveSystem, GameManager, Checkpoint/CheckpointManager, HUD, ModalUI, TextTable, UIStyle, FlagActivator, RoomMarker.
  - Interaction: PlayerInteractor (E, 2.2 m), DoorInteractable (khóa/chìa, mở ra xa người chơi), Pickup, ReadableDocument + DocumentReaderUI, InfoInteractable, StoryTrigger, KeyRing.
  - Items: BatteryPool, FilmStock, FlashlightBatteryDrain (hook, không sửa FlashlightItem), Recorder/FilmCamera/Crowbar (cầm được), HotbarGate, RelicInventory, ToolsConfig.
  - Notebook: NotebookManager + NotebookUI 5 tab, dữ liệu Document/Tape/Talisman/Relic/PhotoClue, KhoaHonDatabase.
  - Debug: KhoaHonCheatPanel (F10), KhoaHonAutoWalker.
- Dữ liệu: văn bản PROMPT mục 8 (tài liệu 1921–2009, 3 băng của Quân, 5 kỷ vật + 5 trang bùa, ảnh Quân gửi), TextTable tiếng Việt.
- Code dùng chung bị sửa: chỉ thêm `Recorder, FilmCamera, Crowbar` vào cuối enum `ItemType`.
- Test EditMode: 10 test (`Assets/_KhoaHon/Tests/Editor/KhoaHonCoreTests.cs`).

## Hướng B — dùng map cũ, AI mới, model Blender (2026-11-05)
- `KH_Main` giờ là bản sao `MapKinhDi_Ver1`, dựng bằng `KhoaHon/Build/3. Convert MapKinhDi → KH_Main (Hướng B)`. Greybox Phase 1 giữ ở `KH_Greybox.unity`. File map gốc không bị sửa.
- Bố cục 10 phòng + hầm đặt trong biệt thự Villa1 (xem PLAN.md mục 10). Cửa gốc được chuyển thành cửa tương tác, tầng 2 chia phòng bằng mảnh tường gốc, vá 3 lỗ sàn hư, gỡ rào chắn cầu thang của bản demo, thêm dốc vô hình cho cầu thang chữ U.
- Bà Quản Gia thay GhostAI demo: `HousekeeperBrain` (thuần, 11 test) + `HousekeeperAI` với tuần tra 16 waypoint, nghi ngờ (tiếng động, đèn pin rọi mặt), truy sát ×1.15 runSpeed, choáng (flash 3 s / lược 20 s), chế độ yếu, bắt → jumpscare → màn hình chết → hồi sinh ở checkpoint. Chỉ hoạt động ở area Floor2.
- Trốn tủ / gầm giường (`HidingSpot`, 6 chỗ) + nín thở (`BreathHold`) + tiếng bước chân/chạy (`PlayerNoiseEmitter`).
- Model `civilian_girl` mặc áo bà ba đen (thân, vạt, tay), tóc dài, chùm chìa khóa, da tái, mắt đục; Animator Idle/Walk/Run.
- Blender (chạy nền): 22 model đạo cụ + icon hotbar + ảnh xem trước (`Tools/Blender/khoahon_props.py`). Vật cầm tay (máy ghi âm, máy ảnh, xà beng) dùng model Blender.
- Âm thanh tự tổng hợp (`KhoaHonAudioSynth`): chùm chìa khóa kéo lê, hát ru "ầu ơ" (giai điệu tự viết), nhịp truy đuổi, thì thầm "chạy đi".
- Ánh sáng: nến leo lét ở Phòng Thờ (`CandleFlicker`), đèn chập chờn ở hành lang tầng 2, ánh trăng rọi qua cửa sổ sảnh.
- Test EditMode: 21/21.

## Bản kinh dị + giao diện kiểu game Steam (2026-11-05)
- **Luồng vào game như game thương mại** (`Scripts/UI`): màn cảnh báo nội dung → chỉnh độ sáng (lần đầu) → menu chính điện ảnh (biệt thự gothic trong đêm, cửa sổ đỏ ánh máu, sét chớp, nhạc hộp nhạc, tiêu đề chập chờn) → intro chữ gõ → vào game. Nút: Tiếp tục · Trò chơi mới · Cài đặt · Thông tin · Thoát, hộp xác nhận.
- **Cài đặt đầy đủ** 4 tab — Hình ảnh (chế độ màn hình, độ phân giải, VSync, giới hạn FPS, chất lượng, FOV, làm mờ chuyển động, nhiễu hạt), Âm thanh (Tổng/Nhạc/Hiệu ứng/Môi trường/Giọng nói, phụ đề), Điều khiển (độ nhạy, bảng phím), Hiển thị (độ sáng, FPS, ngôn ngữ). Lưu PlayerPrefs; nút Mặc định/Áp dụng/Quay lại.
- **Menu tạm dừng (Esc)**: Tiếp tục · Cài đặt · Tải lại điểm lưu · Về menu chính · Thoát. HUD tối giản: chấm tâm phóng to khi nhắm vật, thanh pin 5 ô, đếm FPS.
- **Hậu kỳ kinh dị** (`KH_HorrorVolume` + `HorrorPostFX`): vignette, quang sai, nhiễu hạt, méo ống kính tăng khi bà Quản Gia lại gần; nhịp đỏ + tim đập khi bị truy sát.
- **Máu me**: ~90 vết máu (vũng, vệt kéo, dấu tay, dấu tay trẻ con, máu chảy trên tường) đặt theo cốt truyện từng phòng; máu nhỏ giọt (particle) ở 5 điểm; sọ + xương lòi ra từ vách đường hầm (8 phu hồ), đống xương và móc treo trong sảnh tế; xác Quân bọc vải liệm thấm máu (model Blender `KH_XacQuan`) nằm trong vũng máu ở xà lim.
- **Bà Quản Gia đáng sợ hơn**: máu thấm vào texture áo bà ba và da (mắt chảy máu, vạt áo đẫm máu), mắt đen ánh đỏ, dáng đi khập khiễng/giật cổ (`HousekeeperCreep`), tiếng thở, tiếng thét, nhạc truy đuổi mới; jumpscare mặt 3D áp sát ống kính + nhiễu đỏ + rung → màn "BẠN ĐÃ CHẾT" tiếng Việt.
- **Âm thanh tự tổng hợp mới** (15 file): không khí nhà cũ, tiếng gõ/kẽo kẹt/thì thầm/đập cửa ngẫu nhiên sau lưng (dày hơn khi tỉnh táo thấp), stinger khi bị phát hiện, tim đập nhanh, jumpscare, hộp nhạc menu, âm UI.
- Sửa: ảnh ma chụp người thật của `DeathScreenManager` cũ không còn hiện (tắt RawImage + tắt tiếng hét cũ, không sửa file gốc); ký tự `▮ ● →` không có trong font được thay.
- Test EditMode: 21/21. Console 0 lỗi.


## Blackwood A — Đa ngôn ngữ + nội dung kịch bản mới (2026-11-07)
- Kịch bản mới `Kich_Ban_Game.docx` (Blackwood Manor: The Soul-Lock Curse). Định danh nội bộ giữ nguyên (`StoryFlag`, `Hanh`, id asset) để không vỡ save/test; chỉ đổi nội dung hiển thị. Ánh xạ kỷ vật: Moc → búp bê Annabelle, Thuy → thư khách trọ, Tho → lược Mrs. Peake (giữ choáng 20 s), Kim → búa Thomas, Hoa → giày Isabella (bài chú thứ 5).
- `Loc` (Core/Localization.cs): ngôn ngữ Việt/Anh, mặc định Việt, lưu PlayerPrefs `kh_lang`, sự kiện `Changed`.
- `TextTable` có cột `en`; `NotebookSource` có `titleEn/bodyEn`; `TapeData.Line.textEn`, `RelicData.pickupLineEn`, `TalismanData.chantLinesEn`.
- Toàn bộ chữ song ngữ nằm ở `Editor/KhoaHonContent.cs`; `KhoaHonDataBuilder` đọc từ đó (175 key, 9 tài liệu, 3 băng, 5 kỷ vật + 5 trang Vademecum, thoại Lord Blackwood, 3 kết).
- `CharacterProfile` (Evelyn, Alex) + `PlayerCharacter`; `GameManager.Character`, `GameFlow.PendingCharacter`; `SaveData` v2 có `character` (v1 tự chuyển, mặc định Evelyn). Intro theo nhân vật.
- Cài đặt: chọn Tiếng Việt / English, đổi ngay; menu chính và menu tạm dừng dựng lại sau khi đóng Cài đặt.
- Test: 27/27 (thêm 6 `LocalizationTests`). Ảnh: `Temp/KhoaHon/a_boot.png`, `a_settings_en.png`, `a_menu_en.png`.

## Blackwood B — Nâng đồ họa URP (2026-11-07)
- Giữ URP (người dùng chọn). Không sửa `Assets/Settings/*`: tạo bản riêng bằng `KhoaHon/Build/4. Graphics (URP + Quality)` (`KhoaHonGraphicsBuilder`).
  - `Assets/_KhoaHon/Settings/KH_Renderer.asset` (Forward+): SSAO chất lượng cao, Decal, **sương thể tích**.
  - `KH_URP_Low/Medium/High/Ultra`: bóng 1024→4096 (đèn phụ tới 8192), khoảng cách 25→70 m, 2→4 cascade, soft shadow; STP cho High/Ultra, render scale 0.75/0.85/1/1.
  - QualitySettings thêm Low/Medium/High/Ultra (Mobile/PC giữ nguyên), mặc định Standalone = High. Cài đặt chỉ hiện 4 mức mới, lưu theo tên (`kh_quality_name`).
- Sương thể tích tự viết cho Render Graph: `Scripts/Rendering/KHVolumetricFogFeature.cs` + `KHVolumetricFog` (VolumeComponent) + `Shaders/KH_VolumetricFog.shader`. Raymarch nửa độ phân giải, tán xạ ánh trăng có bóng (tia sáng qua cửa sổ) và đèn phụ Forward+ (chùm đèn pin, đèn treo), blur giữ cạnh theo depth, trộn `Blend One SrcAlpha`. Bỏ 0,8 m đầu và kẹp suy giảm gần nguồn để không chói ở tay cầm đèn. Chất lượng theo mức đồ họa.
- Hậu kỳ `KH_HorrorVolume`: thêm Lift/Gamma/Gain, Split Toning (bóng lạnh, sáng ấm), Bloom chất lượng cao + lens dirt sinh thủ tục, DoF Bokeh (tự bật khi đọc tài liệu/sổ tay hoặc `HorrorPostFX.CinematicFocus`). Các Volume toàn cục cũ của MapKinhDi/greybox bị tắt — chỉ còn 1 profile.
- Converter: đèn treo tầng 2 có bóng mềm; trăng lạnh bóng mềm; ambient gần đen; LightingSettings riêng `KH_LightingSettings` (không còn trỏ vào Flooded_Grounds); bake 40 reflection probe thành cubemap riêng (`Textures/Probes`, chế độ Custom).
- Quyết định: máu vẫn là quad URP Lit (giữ độ bóng ướt; Decal Shader Graph mặc định không có smoothness). Decal để dành cho chữ máu/dấu chân night vision (Phase D). Chưa bake GI/APV (scene ~2.300 prefab Flooded_Grounds, bake rất lâu) — ánh sáng trực tiếp realtime phù hợp phong cách "một nguồn sáng".
- Đo: editor 1080p mức High ~51 fps trên RTX 3050 Laptop. Test 27/27. Ảnh: `Temp/KhoaHon/b2_hall.png`, `b2_f2.png`, `b_fog_dense.png` (thử mật độ cao).

## Blackwood C — Lớp giải đố (2026-11-08)
- Logic thuần + test: `Scripts/Puzzles/PuzzleLogic.cs` (`SafeLock`, `AltarPuzzle`); `Tests/Editor/PuzzleTests.cs` (5 test).
- `SafeKeypad`: két 4 vòng số ở Phòng Làm Việc, mã 1921 (ảnh gia tộc). UI lớp trên cùng: A/D chọn vòng, W/S/cuộn chuột/gõ số, Enter thử; sai 3 lần hiện gợi ý "năm cơ nghiệp bắt đầu". Mở xong nhấn E lấy đồ (Pickup không hình: chìa khóa cầu thang + Vademecum tập I + bản thiết kế hầm, tự mở tài liệu). Cờ `SafeOpened`.
- `CandleStand` ×5 + `CandleAltar` ở Phòng Thờ: mỗi bệ dưới một tấm bia tên Mắt Trận (Annabelle, Vị khách không tên, Eleanor Peake, Thomas Hale, Isabella). Chọn trang Vademecum trong túi; đúng → nến bùng sáng; sai → nến tắt, −8 lý trí, tiếng động bán kính 14 m (Mrs. Peake nghe được). Đủ 5 → nhà rung (`CameraShake`), 5 xích rơi bằng vật lý, `CellarOpened` + Stage3 + lưu tại CP_Shrine.
- `TapePlayer`: phát băng (rè + clip nếu có + phụ đề "Julian:" theo thời gian), vẫn đi lại được, dừng khi chết/tạm dừng, nghe hết hồi lý trí. Sổ tay: chọn băng + [Space]/Enter để phát.
- `PryableWindow` ở cửa sổ sảnh (đóng ván): cần xà beng → hỏi xác nhận → `EndingDirector.Play(Coward)`.
- `EndingDirector` (bản đầu): đặt cờ kết, lưu thành tích `kh_ending_*`, hook cutscene cho Phase F, màn chữ kết (tiêu đề, lời kể, thống kê thời gian/số lần chết/tài liệu), xóa save rồi về menu.
- Âm thanh tổng hợp mới (`KhoaHonAudioSynthPuzzle.cs`): rè băng, click, núm két, mở két, sai mã, rung nhà, xích đứt, nến bùng/tắt, nạy cửa sổ.
- Sửa: lỗi `GetComponent<Rigidbody>() ?? AddComponent` (null giả của Unity) khiến xích không rơi.
- Ghi nhận cho Phase D: bàn thờ còn dáng Á Đông (bài vị sơn đỏ, đài sen) và các vệt máu nhỏ giọt trên cửa sổ trông như thanh nhựa → thay bằng bia đồng + giá nến sắt kiểu phương Tây, làm lại vệt máu.
- Test 32/32. Ảnh: `Temp/KhoaHon/c_safe_wrong.png`, `c_altar_choice.png`, `c_altar_lit.png`, `c_tape2.png`, `c_flee_confirm.png`, `c_ending_coward.png`.

## Blackwood D — Hai nhân vật và công cụ riêng (2026-11-08)
- **Màn chọn nhân vật** (sau Trò chơi mới): 2 thẻ Evelyn / Alex (tên, vai trò, động cơ, công cụ, icon). `GameFlow.PendingCharacter`; nạp save tự lấy nhân vật trước khi thanh đồ khởi tạo. `CharacterLoadout` (thứ tự −150) gán slot 2–4 theo `CharacterProfile.hotbar`; slot 1 đèn pin không đụng.
- **Evelyn**: máy ghi âm định hướng (`RecorderItem`): khi nghe, tiếng chìa khóa của Mrs. Peake pan trái/phải theo hướng + to dần khi gần, la bàn EVP trên HUD, thỉnh thoảng bắt được giọng EVP. Máy ảnh film có flash (`FilmCameraItem`, tốn phim, làm choáng). **Sơ đồ trinh thám** (phím M, `DetectiveMindMap`): bảng ghim 15 manh mối, 11 sợi chỉ đỏ có chú thích suy luận.
- **Alex**: `ItemType.Phone`, `ItemType.NightVision` (thêm cuối enum). Điện thoại: flash tốn pin, cầm thì khung livestream phóng to. **Livestream** (`LivestreamChat` + logic thuần `ChatDirector`): LIVE, số người xem tăng theo độ sâu, người xem trêu chọc/sợ hãi theo tầng, tài khoản ma (chữ đỏ) báo trước khi Mrs. Peake đến gần hoặc đang săn (từ tầng 2). Máy quay nhìn đêm (`NightVisionItem`): khuếch đại sáng, tông xanh, hạt, đèn hồng ngoại, tốn pin, hiện **dấu vết ẩn** (`HiddenInk`): dấu chân huỳnh quang Sảnh → nắp hầm, chữ "1921", lời cảnh báo của Julian.
- `FlashUtil` dùng chung cho 2 loại flash (nón 30°, tầm 9 m, kiểm tra che khuất → `HousekeeperAI.OnFlashed`). Tham số mới trong `ToolsConfig`.
- **Model Blender mới** (`Tools/Blender/blackwood_props.py`, `KH_BW_*`): bia đồng, giá nến sắt rèn, Vademecum, Khối Cổ Vật, điện thoại, máy quay, xe sedan, biển báo, máy chữ, bóng ma Lord Blackwood. Phòng thờ đổi sang kiểu phương Tây (13 bia đồng treo tường, giá nến sắt, tủ gỗ sồi + khăn đỏ).
- **Sửa lỗi lớn**: camera người chơi (từ MapKinhDi) tắt `renderPostProcessing` và không có tag MainCamera → mọi hậu kỳ chưa từng hiện khi chơi. Converter bật lại + khóa cứng trong `KhoaHonSettings.ApplyLive`. Cân lại tông màu: Tonemapping Neutral (ACES làm tối/ám xanh), phơi sáng nền +0.9, tắt Split Toning/LGG/SMH.
- Test 35/35 (thêm `ChatDirectorTests`). Ảnh: `Temp/KhoaHon/d_alex_phone.png`, `d_nv_pp.png`, `d_evelyn_compass.png`, `d_mindmap.png`, `d_grade_test1.png`, `d_bw_preview.png`.

## Blackwood E — Lý trí ẩn & Mrs. Peake (2026-11-08)
- `Sanity/SanityModel` (thuần, 4 test) + `SanitySystem`: lý trí 5–100 không có thanh hiển thị. Giảm trong bóng tối (0.35/s), nhìn thẳng Mrs. Peake (3.5/s), bị săn (1.2/s); trốn trong tối không giảm; chỗ sáng (đèn pin bật hoặc gần đèn) hồi 0.6/s tới 75. 4 bậc → `GameEvents.SanityTierChanged`.
- Hiệu ứng: quang sai dao động + nhịp tim to dần khi lý trí thấp (HorrorPostFX), bóng người thoáng qua ở rìa tầm nhìn biến mất khi quay sang nhìn, ảo thanh tiếng chìa khóa một bên tai (bậc 2–3).
- `NoisyProp` (5 đồ vật ở hành lang tầng 2) + `PlayerPushProps` (người chơi xô ngã đồ, chạy thì mạnh hơn) → tiếng động bán kính 11 m → Mrs. Peake nghi ngờ. Đã kiểm chứng: xô ấm đổ → bà tới và bắt người chơi.
- Âm thanh mới: `sfx_prop_clatter`, `sfx_prop_thud`.
- Test 39/39.

## Blackwood F — Cutscene & 3 kết thúc (2026-11-08)
- `Sequences/CutsceneKit`: camera điện ảnh tạm thời (tắt camera + điều khiển người chơi, ẩn HUD/thanh đồ), letterbox, màn mờ đen/trắng, phụ đề cutscene, hình người tối.
- **Giai đoạn 0 — vòng lặp cổng** (`GateLoopSequence`, chạy sau chữ mở đầu của Trò chơi mới): ngồi trong xe sedan (model Blender) trên đường z=−18, giữ W lái / S phanh / chuột nhìn quanh, đèn pha có bóng xuyên sương dày (Volume riêng). Lần 1 bóng phụ nữ giữa đường → phanh rít → tỉnh dậy trước cổng; lần 2 ba biển báo đổi thành tên người mất tích + radio khóc; lần 3 chết máy, đèn tắt, 2 cánh cổng sắt tự mở. Cờ GateLoop1–3. Đã kiểm chứng chạy trọn vẹn và trao quyền điều khiển trước bậc thềm dinh thự.
- **Xà lim**: `JulianBody` — xem thi thể Julian → dòng chữ khắc, phản ứng riêng của Alex/Evelyn, nhận chiếc còi (FoundQuan, HasWhistle), −12 lý trí.
- **Sảnh Tế** (`RitualSequence`): Khối Cổ Vật obsidian lơ lửng xoay trên vạc, bóng ma Lord Blackwood (vật liệu bán trong suốt phát sáng). Bước vào → 4 câu đàm phán với góc máy riêng (thoại riêng khi nói với Alex), DoF lấy nét theo chủ thể (`HorrorPostFX.FocusDistance`), rồi bảng lựa chọn. `EndingRules` (thuần, 2 test): Kết 1 cần đủ 5 kỷ vật + búa Thomas; Kết 2 cần bài chú thứ năm.
- **3 kết** (`EndingCutscenes` → `EndingDirector.CutsceneHook`, có lưới an toàn timeout):
  - I Giải thoát: kỷ vật vào vạc, lửa bùng, Cổ Vật vỡ (chớp trắng, rung), Lord tan biến, nhà rung → bình minh ngoài dinh thự (Volume trời quang).
  - II Tân Chủ Nhân: đọc ngược bài chú thứ năm (chữ đỏ), oan hồn quỳ → "Vài tháng sau": cửa sổ tầng 2 có bóng người, xe đỗ trước cổng, "Vào đi…".
  - Ẩn Kẻ Hèn Nhát: lái xe lúc 2 giờ sáng, quay lại thấy bóng quản gia ở ghế sau → Phòng 13 bệnh viện tâm thần (dựng trong converter, hình bát giác cào trên tường, tiếng cào).
- Đếm số lần chết cho màn thống kê (`kh_deaths_run`, reset khi chơi mới).
- Âm thanh mới: động cơ, phanh rít, chết máy, radio khóc, tiếng cào, Cổ Vật vỡ.
- Sửa: camera cutscene là con của xe nên bị xóa theo xe (kết ẩn kẹt màn đen).
- Test 41/41. Ảnh: `Temp/KhoaHon/f_gate1.png`, `f_gate3.png`, `f_after_gate.png`, `f_lord2.png`, `f_choice.png`, `f_nm1.png`, `f_release_end.png`.

## Blackwood G — Giao diện & hệ thống chuẩn Steam (2026-11-08)
- **3 ô lưu** (`SaveSystem`): `khoahon_save_{0..2}.json`, ô hiện tại nhớ trong PlayerPrefs, file cũ tự chuyển sang ô 1. Save thêm `savedAtTicks` + `playSeconds` (GameManager đếm giờ chơi).
- **Menu chính**: Tiếp tục (ô mới nhất) · Trò chơi mới (chọn ô → hỏi ghi đè → chọn nhân vật) · Tải trò chơi (danh sách ô: nhân vật, chương, giờ chơi, ngày lưu) · Cài đặt · Thêm · Thoát.
- **Thêm**: 3 thẻ kết thúc (khóa/mở), 11 thành tựu (`AchievementService`, có `IAchievementBackend` để gắn Steamworks sau), credits cuộn dọc.
- **Màn tải** (`LoadingScreen`): nạp scene bất đồng bộ, tên dinh thự, mẹo chơi ngẫu nhiên (9 mẹo), thanh tiến trình, mờ dần — dùng cho Trò chơi mới/Tiếp tục/Tải/Về menu/Kết thúc.
- **Cài đặt**: thêm Sương thể tích bật/tắt, nhóm Hỗ trợ (cỡ phụ đề 100/125/150%, rung camera bật/tắt).
- Tên vật phẩm trên thanh đồ theo ngôn ngữ (bản sao ItemData lúc chạy, không ghi asset; đổi ngôn ngữ cập nhật ngay). `HotbarGate.ReplaceItem`.
- Thống kê màn kết dùng giờ chơi thật. Phiên bản hiển thị 1.0.
- Test 41/41. Ảnh: `Temp/KhoaHon/g_menu.png`, `g_slots.png`, `g_extras.png`, `g_loading.png`.

## Blackwood H — Build Windows (2026-11-08)
- Sửa lỗi có sẵn khiến bản build phát hành không biên dịch được: `PlayerArmIKTuningUI` chỉ tồn tại trong Editor/Development nhưng `PlayerController` và `HotbarInventory` gọi vô điều kiện → thêm bản rỗng cho bản phát hành (`IsVisible` luôn false). Không sửa PlayerController/HotbarInventory/IK.
- `KhoaHon/Build/5. Windows Build (Blackwood Manor)` (`KhoaHonBuildTool`): chỉ KH_Main, mở lại scene từ đĩa trước khi build, productName "Blackwood Manor", xuất `Builds/BlackwoodManor/BlackwoodManor.exe`.
- Kết quả: **Succeeded**, 0 lỗi, 490 cảnh báo, 1.516 MB, 73 phút (lần đầu biên dịch shader; URP Lit 6144 biến thể). Chạy thử 30 giây ở chế độ cửa sổ: không crash, Player.log không có exception (chỉ lỗi chứng chỉ mạng vô hại).
- Chưa commit: thay đổi URP tự ghi khi build (`m_Prefiltering*` trong `Assets/Settings/*`, `KH_URP_*`, preloadedAssets/batching trong ProjectSettings, LightingData).

## Blackwood I — Sửa lỗi hình ảnh: tay cầm, vật lơ lửng, máu, con ma (2026-11-08)
- **Tay cầm đồ**: `PlayerArmIK` gập ngón cho mọi vật (trước chỉ đèn pin; Radar giữ nguyên tư thế cũ). Xà beng dùng chung HandPose/IK của đèn pin, nắm kín cán (thân dày ×1.35, thép sơn đỏ sẫm `M_KH_CrowbarSteel`). Máy ghi âm, máy ảnh, điện thoại, camera quay đêm xoay đúng mặt (ống kính ra trước, màn hình về người chơi). Thông số nằm trong `TuneHeldGrips` của converter.
- **Vật lơ lửng** (`FixPlacement` chạy cuối converter): tờ biên bản 2009 dán sát cửa chính có đinh ghim (trước cách cửa 0,5 m), ván đóng cửa sổ sảnh áp mặt tường + đinh + texture gỗ thật, 13 bia tưởng niệm gắn lên bảng gỗ dựng trên bàn thờ (trước treo lơ lửng trước cửa sổ). Giấy tờ dùng texture giấy cũ có chữ viết tay (`T_PaperNote`). Balo của Julian là model Blender thật (`KH_BW_Backpack`) thay khối hộp trắng. Giá nến làm lại bằng thân tiện (bản cũ bị xoắn méo thành khối bát diện).
- **Máu**: bỏ quad chữ nhật alpha-clip; thay bằng 103 URP Decal Projector chiếu lên sàn/tường/thảm (ôm theo gờ ván, không lộ khung). Texture sinh mới (`KhoaHonBloodTextures`): vết bắn có tia + giọt nòng nọc + sương li ti, vũng loang nhiều thùy, vệt kéo lê có sọc, dấu tay tách ngón/vân in/vệt trượt, máu chảy trên tường có hạt đọng; mép mềm, viền khô sẫm, normal map theo độ dày. Thêm ~25 vết máu dọc sảnh → cầu thang → hành lang tầng 2 (tường tìm bằng raycast).
- **Con ma (Mrs. Peake)**: bỏ áo bà ba khối cứng + màu phẳng. Giữ lưới skinned và normal map gốc của civilian_girl, albedo xử lý thành xác chết kiểu Banshee (`KhoaHonBansheeTextures`): da xám tái có gân, hốc mắt thâm đen, tròng trắng đục phát sáng nhẹ, nước mắt máu, máu trào miệng xuống cổ, khoang miệng tối, tóc xám bết, quần áo vải trắng ngà bẩn đẫm máu. Dáng cao gầy (scale 0.96/1.08/0.96). `HousekeeperCreep` thêm há hàm như đang gào (hàm + môi trên, mở rộng khi truy đuổi).
- Không sửa file asset pack (texture mới ghi vào `Assets/_KhoaHon/Textures/Housekeeper`, `Textures/Gore`).
- Test 41/41. Ảnh: `Temp/KhoaHon/i_crow3.png`, `i_cam3.png`, `i_rec3.png`, `j_phone2.png`, `j_nv2.png`, `v_doc.png`, `v_plaque.png`, `n_ghost2.png`, `n_crowbar_hall.png`, `blood_preview.png`.

## Blackwood J — Nâng cấp toàn diện: tự vệ bằng đèn pin, con ma mới, giông bão, âm thanh, giao diện (2026-11-16)
- **Tự vệ bằng đèn pin** (`AI/LightExposure` thuần + 6 test): rọi thẳng tia đèn (hướng thật của bóng đèn) vào mặt Mrs. Peake trong 8,5 m → bà chậm dần (tới 42% tốc độ), đủ 1,7 s thì chói mắt choáng 3,5 s, loạng choạng lùi, sau đó còn lóa 2,2 s (chỉ thấy trong 2,5 m) và mất dấu (Suspicious) thay vì lao tới ngay. Bà "nhờn" đèn 15 s sau mỗi lần (mắt rực đỏ, vòng báo đỏ) nên không lạm dụng được; rọi làm chói tốn thêm 2,2% pin/giây. `StunCause.Light`, `HousekeeperBrain.OnBlinded`. Thông số ở `HousekeeperConfig` (nhóm "Chống lại bằng đèn pin"). Vòng tròn quanh tâm ngắm đầy dần khi rọi trúng; gợi ý hiện 2 lần đầu bị đuổi; thành tựu `first_blind`; 3 mẹo màn tải mới.
- **Con ma làm lại bằng Blender** (`Tools/Blender/housekeeper_garments.py` → `Tools/Blender/out/characters/KH_HK_Garments.fbx`): váy tang dài thời Victoria xòe có nếp, gấu rách chấm đất; khăn choàng vai bám theo thân; tóc đen dài rũ hai bên má (3 lớp, ~150 lọn dải phẳng, texture sợi alpha). `KhoaHonHousekeeperLook` gắn lưới vào đúng xương civilian_girl (tính lại bindpose theo xương gốc — lệch 0,0 cm), vẽ thân áo bó/tay dài/cổ cao + viền ren thẳng lên texture thân theo vùng UV (bàn tay vẫn là da tử thi), sinh texture vải đen sờn + normal, texture tóc. Xem trước không đụng scene: menu `KhoaHon/Build/Preview Housekeeper Look` → `Temp/KhoaHon/hk_look_*.png`. Không sửa file asset pack.
- **Chuyển động mượt**: bỏ khựng hình/random tốc độ mỗi khung; ngưỡng blend = tốc độ thật của clip (đi 1,68 m/s, chạy 5,58 m/s) và tốc độ phát khớp tốc độ di chuyển → hết trượt chân; tự xoay người mượt (không bẻ góc tức thời), giảm tốc khi quay gắt, nghiêng người vào cua; giật cổ có nội suy; khập khiễng theo quãng đường. `HousekeeperBodyIK` (IK Pass): quay đầu dõi theo người chơi, giơ hai tay che mặt về phía nguồn sáng khi bị rọi.
- **Không khí**: `StormDirector` (mưa trên mái + gió rít stereo, đục đi khi ở trong nhà; chớp dùng chính đèn trăng nên hắt qua cửa sổ thành luồng sáng trong sương, sấm đến sau), `DustMotes` (bụi chỉ hiện trong luồng đèn), `PresenceFX` (bà ở gần mà chưa thấy bạn: đèn pin nhiễu chập chờn + rè điện, hơi thở hóa khói).
- **Âm thanh**: `AudioOcclusion` (tiếng bà bị tường che thì đục), `HousekeeperFootsteps` (bước chân nặng trên sàn gỗ theo sải chân), `TensionMusic` (drone nền + cụm dây nghịch tai dâng theo mức nguy hiểm/lý trí). Clip tổng hợp mới (`KhoaHonAudioSynthAtmos`, `KhoaHonAudioSynthCombat`): mưa, gió, 3 tiếng sấm, cụm dây, drone (đều stereo), 4 bước chân, rè điện, tiếng rít khi bị rọi, tiếng thét chói mắt.
- **Giao diện**: `ObjectiveTracker` (mục tiêu theo chương ở góc trên trái, tự mờ, bấm [O] để xem lại) + thẻ phím điều khiển lần đầu vào chơi; Cài đặt thêm **Độ khó** (Dễ/Thường/Ác mộng — `Core/Difficulty`: tốc độ đuổi, tầm nhìn, thời gian rọi/nhờn đèn) và bật/tắt bụi không khí; nền menu chính chuyển mượt (bỏ 2 tấm phẳng lộ mép).
- **Chưa làm (chờ duyệt)**: gom thư mục về `Assets/BlackwoodManor` + `Assets/ThirdParty` và đổi tên đồng bộ `KhoaHon`/`KH_` → `Blackwood`/`BW_` — đụng tới quy tắc "không sửa asset pack" trong CLAUDE.md nên cần người dùng xác nhận.

## Blackwood K — Gom thư mục và đổi tên thống nhất (2026-11-17)
- `Assets/` chỉ còn `BlackwoodManor/` (code + asset của game), `ThirdParty/` (Flooded_Grounds, Abandoned_Asylum, FpsHorrorKit, civilian_girl, ZNS3D), `Plugins/`, `TextMesh Pro/`, `Resources/DOTweenSettings.asset`. Các thư mục cũ ở gốc (`_KhoaHon`, `Scripts`, `Editor`, `Audio`, `Ghost`, `Items`, `Prefabs`, `UI`, `Animation`, `Settings`, `MapKinhDi*`, `_Recovery`, terrain, báo cáo .txt) đã gộp vào `BlackwoodManor/` theo loại (script cũ → `Scripts/`, công cụ cũ → `Editor/Setup/`, scene gốc → `Scenes/Source/`, URP → `Settings/URP/`…). Di chuyển bằng `AssetDatabase.MoveAsset` nên GUID và mọi tham chiếu giữ nguyên; không sửa nội dung asset pack.
- Đổi tên: 149 asset `KH_*`/`KhoaHon*` → `BW_*`/`Blackwood*` (scene chính nay là `BW_Main.unity`), namespace `KhoaHon.*` → `Blackwood.*`, `HorrorGame.Inventory` → `Blackwood.Inventory`, `HorrorGame.Lighting` → `Blackwood.Lighting`, `HorrorAudio` → `Blackwood.PlayerAudio`, lớp `KhoaHonX` → `BlackwoodX`, `KHVolumetricFog*`/`KHButtonFX` → `BW*`, menu `Blackwood/Build/...`, shader `Hidden/Blackwood/VolumetricFog`. 173 file code được sửa đường dẫn cứng + tên. `Tools/Blender/khoahon_props.py` → `props_common.py`, FBX/icon trong `Tools/Blender/out` đổi tiền tố theo. Tài liệu chuyển sang `Docs/Blackwood/`.
- Giữ nguyên có chủ ý: khóa PlayerPrefs `kh_*`, file lưu `khoahon_save_*.json`, các lớp global cũ (`PlayerController`, `GhostAI`, `DeathScreenManager`…), tên object bên trong file FBX.
- Kiểm chứng: biên dịch 0 lỗi, test 47/47 (`Blackwood.Tests`), converter dựng lại `BW_Main` trọn vẹn (41 model Blender, 13 cửa, NavMesh, 40/40 reflection probe), chơi thử: menu → sảnh → rượt đuổi/chói mắt chạy như trước. Ảnh: `Temp/Blackwood/r_*.png`.
- Các mục lịch sử phía trên vẫn ghi đường dẫn/tên cũ (`Assets/_KhoaHon`, `KH_*`, `KhoaHon*`) — đọc theo bảng đổi tên này.

## Blackwood L — Chất liệu đạo cụ, model mới, ngoại hình người chơi, sửa lỗi vật liệu tự đổi (2026-11-17)
- **Chất liệu PBR cho toàn bộ 41 model Blender** (trước chỉ là màu phẳng): `props_common.box_uv` trải UV chiếu hộp theo kích thước thật (mét × mật độ của từng vật liệu, vân gỗ/thớ xương chạy dọc mảnh, vật nhỏ tối thiểu 2,5 lần lặp). `BlackwoodPropTextures` sinh texture lặp liền mạch cho 16 loại bề mặt (sắt gỉ rỗ, gỉ bong vảy, đồng thau xỉn xanh + xước, crôm, gỗ vân + nứt, sơn mài rạn, vải dệt, da nhăn, giấy ố, nhựa, sơn tróc, sáp chảy, đá, xương rỗ, da người, máu khô) gồm albedo riêng từng vật liệu + normal + mask (kim loại/AO/độ nhẵn), áp cho 39 vật liệu đạo cụ và thân đèn pin (khía nhám, không đụng transform/IK/đèn). Menu `Blackwood/Build/Prop Textures (regenerate)`, `Preview Props` (→ `Temp/Blackwood/props_*.png`), `2b. Import Blender Models` (chỉ nhập lại model, không dựng scene).
- **Model làm lại**: điện thoại (khung kim loại, mặt kính, cụm camera viền crôm, nút bên), máy quay đêm (ống kính nhiều nấc, vòng hồng ngoại, báng + quai da, ống ngắm, màn lật mở), ô tô sedan (biên dạng nắp máy/cốp, khoang kính thu hẹp, trụ A/B/C, hốc bánh, cản, lưới tản nhiệt, gương, tay nắm, biển số), máy chữ (40 phím tròn chân crôm, quạt cần chữ, cuộn ruy băng, trục cao su, cần xuống dòng), biển báo (bu lông), bóng ma Lord Blackwood (dáng người tiện tròn, mặt có râu quai nón, gậy; hợp thành một lớp vỏ kín bằng voxel remesh nên vật liệu trong suốt không lộ "ruột"). Màn hình điện thoại hiện giao diện livestream, màn lật máy quay hiện khung ngắm nhìn đêm (UV màn hình khít 0..1, `ScreenMaterial`).
- **Ngoại hình người chơi** (`BlackwoodPlayerLook` + `Characters/PlayerLook`): Evelyn mặc áo khoác len dài tay sơn thẳng vào bản sao texture thân (albedo/normal/mask, viền cổ tay), Alex giữ áo thun tay trần; cả hai có normal chi tiết dày cho da (lỗ chân lông, nếp) và vải (sợi dệt) nên tay nhìn sát camera không còn bệt. Đổi theo nhân vật lúc chạy, không đụng xương/IK/tư thế. Xem trước: `Blackwood/Build/Preview Player Look` → `Temp/Blackwood/pl_*.png`.
- **Sửa lỗi cũ "vật liệu tự đổi sau khi Play"**: trên Unity 6, ShaderGUI của URP chỉ giữ `_EMISSION` khi cờ GI có `RealtimeEmissive`; vật liệu tạo bằng script để `None`/`EmissiveIsBlack` nên bị tắt phát sáng và đổi blend mỗi lần Unity kiểm tra lại. Hậu quả thật: mắt Mrs. Peake không đỏ/lóe được khi bị rọi, bóng ma Lord không phát sáng. `BlackwoodMaterialUtil.Emissive` + `Validate` dùng ở mọi chỗ tạo vật liệu; Lord Blackwood chuyển sang blend Additive. Sau khi Play không còn file `.mat` nào bị ghi đè. (`M_RadarScreen` của Slot 2 cũng mất phát sáng theo lỗi này — chưa sửa vì quy tắc cô lập Slot 2; Radar không còn trên thanh đồ.)
- **Mục tiêu sau khi nạp save**: `ObjectiveTracker` tự bắt kịp chương khi nạp file lưu (trước hiện "Vào dinh thự Blackwood" dù đang ở tầng 2).
- Kiểm chứng: biên dịch 0 lỗi, test 47/47, converter dựng lại `BW_Main`. Nạp được file lưu cũ (`khoahon_save_1.json`, Alex, tầng 2) sau khi đổi tên: đúng nhân vật, chương, checkpoint, thanh đồ. Chơi mới với Evelyn qua trọn intro → cổng; đi qua 6 checkpoint: 67–79 FPS trong Editor. Rọi đèn vào Mrs. Peake: độ chói đầy → che mặt → choáng → nhờn đèn. Ảnh: `Temp/Blackwood/props_*.png`, `pl_*.png`, `v5_*.png`, `v6_hk_*.png`, `t_tour_*.png`.
- Lưu ý khi test: game tự lưu đè slot đang chơi (khi chết, khi qua checkpoint) — thử trên bản chép (slot 2), không thử trên save thật.

## Blackwood M — Chơi thử trọn game tự động, sửa lỗi vặt (2026-11-17)
- **Tờ biên bản trên cửa chính** không còn lơ lửng giữa khung cửa khi cửa mở: giấy (kèm đinh ghim) là con của bản lề cánh cửa nó dán lên, cửa sập sau lưng thì tờ giấy nằm đúng mặt trong cánh cửa.
- **Chơi thử tự động** (`Editor/BlackwoodPlaytest`, menu `Blackwood/Test/...`): đi trọn từ menu → cổng → cửa chính → két sắt (1921) → cửa cầu thang → 5 kỷ vật → trốn tủ khi Mrs. Peake đứng ngoài → bàn thờ nến → hầm → thi thể Julian → đàm phán với Lord Blackwood → kết thúc → về menu, bằng đúng các tương tác thật; kiểm tra cờ/chương/chìa sau từng bước, đếm lỗi Console, chụp ảnh mốc. Kết quả: Evelyn/Giải thoát 36/36, Alex/Tân Chủ Nhân 36/36, kết ẩn (cửa sổ) 11/11, đi bộ thật qua 15 chặng 18/19 (bước còn lại do điểm đích đặt lẫn vào giường, đã sửa). 0 lỗi Console, 0 lần chết. Chạy trên slot lưu 2 — không đụng save thật.
- **Hộp xác nhận "bỏ trốn qua cửa sổ" không bấm được**: trong lúc chơi, hộp này không mở khóa chuột và không chặn điều khiển (mỗi lần bấm chuột PlayerController lại khóa chuột). Nay mở qua `ModalUI` khi đang chơi/tạm dừng, Esc = Không, menu tạm dừng nhường phím Esc.
- **Vật lún sàn / đặt sai** (`BlackwoodAudit` dò, converter `Settle` sửa): búp bê kỷ vật lún 21 cm (chỉ ló đầu), két sắt lún 45 cm, búa của Thomas cắm đứng xuống sàn (nay nằm nghiêng), lược lún vào bàn, băng cassette lơ lửng 4 cm; "đèn bàn" là đèn chùm treo nằm dưới gầm bàn → thay bằng cây nến trên mặt bàn.
- **Đồ nhặt là hộp vàng giữ chỗ** → model Blender thật: pin cỡ D, hộp phim 35 mm, băng cassette (nhãn giấy, ô kính, 2 lõi), tờ báo 1953 gấp quăn.
- **Bóng đổ**: 17 đèn điểm/đèn chiếu cùng đổ bóng (84 shadow map > atlas 4096) làm URP bóp độ phân giải mỗi khung — Console báo 6.021 lần trong một lượt chơi. `Rendering/ShadowBudget` chỉ cho 2 đèn điểm + 2 đèn chiếu gần camera đang hiển thị nhất đổ bóng (kể cả menu, cảnh cắt); đèn pin không bị đụng.
- **Cầu thang chữ U**: NavMesh (leo 0,75 m) cho Mrs. Peake đi tắt trèo qua đầu vách giữa hai vế thang; thêm tấm chặn vô hình dọc vách, đường NavMesh giờ đi qua chiếu nghỉ.
- **Âm thanh** (đo bằng số: đỉnh, RMS, DC, cắt đỉnh, tiếng tách chỗ nối vòng lặp): `sfx_jumpscare` bị cắt đỉnh, `jumpscare_scream` cũ quá to (RMS −2,5 dB, gần sóng vuông) → hạ còn −10 dB và lọc bớt phần chói; khử lệch DC. Bộ tổng hợp có tầng master (khử DC + giới hạn −1 dBFS) nên clip sinh mới không bao giờ cắt đỉnh. Mọi vòng lặp nối mượt. Sau sửa: 0/186 file có vấn đề.
- **Lỗi khác**: nguồn tiếng rít của Mrs. Peake tạo bằng `AddComponent` tự phát khi chưa có clip (cảnh báo "Only custom filters…") → tạo sẵn trong builder; converter từng dừng giữa chừng vì Windows khóa file `T_PaperNote.png` (IOException 1224) → mọi chỗ ghi PNG dùng `BlackwoodDataBuilder.WriteBytesIfChanged` (bỏ qua nếu không đổi, thử lại khi bị khóa); Build Settings để `SampleScene` demo đứng đầu → `BW_Main` đứng đầu, scene cũ tắt; component mất script trong `BW_Player.prefab` (greybox); màn hình Radar mất phát sáng (cờ GI) — quy tắc không đụng Slot 2 được người dùng bỏ; bóng ma Lord bớt chói, nền chữ lựa chọn ở Sảnh Tế tối hơn cho dễ đọc, bỏ viền răng cưa ở băng mũ.
- Kiểm chứng chữ: 397 khóa TextTable đủ tiếng Việt + tiếng Anh, mọi khóa dùng trong code đều có.

## Blackwood N — Pin riêng cho từng dụng cụ, sửa đèn pin, trang phục 3D người chơi, soát âm thanh (2026-11-17)
- **Đèn pin hết pin vẫn sáng / không tắt được / đổi slot vẫn sáng** — nguyên nhân: coroutine tăng sáng của `FlashlightItem` chạy xong mới đặt cường độ tối đa, đè lên lệnh tắt của hệ thống pin; nhịp chập chờn khi pin yếu (và khi Mrs. Peake ở gần) "khôi phục" bằng cách bật lại đèn. Nay `SetLightStateImmediate` dừng coroutine trước, coroutine kết thúc bằng trạng thái hiện tại, chập chờn tách thành `SetFlicker` (không đổi trạng thái bật). Hết pin thì đèn tắt hẳn, bấm lại chỉ nghe tiếng công tắc + gợi ý; đổi slot thì tắt. Không đụng IK/tư thế/vị trí/thông số đèn.
- **Pin riêng cho từng dụng cụ** (`Items/PowerCells`, thuần + 6 test): đèn pin = pin đại D, máy ghi âm = pin tiểu AA, điện thoại = sạc dự phòng (đèn flash + hao nhẹ khi cầm, hết thì màn hình tắt), kính nhìn đêm = pin máy quay. HUD hiện thanh pin của dụng cụ đang cầm + số pin dự phòng. **Phím R** thay pin (`Items/BatteryReload`, 1,1 s, tiếng tháo/lắp), hết dự phòng thì báo phải đi tìm; đang bật đèn mà thay (pin yếu) thì lắp xong đèn tự sáng lại, dòng gợi ý "nhấn [R]" tự tắt khi đã thay. Mỗi nhân vật bắt đầu với 1 viên dự phòng mỗi loại.
- **Hết pin nhanh**: trước đây mọi dụng cụ ăn chung một cục pin (kính nhìn đêm của Alex 1,1 %/s + rọi Mrs. Peake 2,2 %/s rút cạn đèn pin). Nay đèn pin 1/6 %/s (≈ 10 phút liên tục), rọi Mrs. Peake 0,5 %/s, máy ghi âm 0,2 %/s, kính nhìn đêm 0,42 %/s (≈ 4 phút), flash điện thoại 4 %/lần.
- **Pin rải trong dinh thự**: 10 viên mới (2 D, 3 AA, 2 sạc dự phòng, 3 pin máy quay) đặt sát tường phòng gia nhân, phòng làm việc, phòng ngủ chủ, phòng khách, bếp, thư viện, phòng trẻ, hầm; model Blender mới `BW_BatteryAA`, `BW_PowerBank`, `BW_CamPack`. Pin của dụng cụ mà nhân vật không có thì tự ẩn. File lưu ghi điện + dự phòng từng loại (save cũ tự chuyển).
- **Trang phục 3D cho tay người chơi** (`BlackwoodPlayerGarments`): tay áo dày có cổ tay áo phồng, dựng thẳng từ lưới tay civilian_girl (giữ UV/bindpose/trọng số → khớp IK cầm đồ, không cần Blender). Alex: áo nỉ xám than + **găng tay da** (bàn tay nữ của model gốc không còn lộ), Evelyn: áo khoác len có tay áo nổi khối. Găng chỉ bật khi chơi Alex.
- **Soát âm thanh** (đo LUFS trọng số K, phân bố phổ, dò tiếng tách, mép đầu/cuối, mối nối vòng lặp + ảnh phổ từng file): tầng `Polish` mới — lọc thông cao 24 Hz (hạ âm vô ích, mối nối vòng lặp không giật), vào 1 ms/tắt 8 ms cho âm một lần (hết "tách" ở đầu/cuối, vd. `sfx_jumpscare`, `sfx_safe_tick`), hạ jumpscare/tiếng thét/rít chói/phanh xe ~3 dB (gần sóng vuông, chói tai). Sửa riêng: `sfx_safe_wrong` từng là bản sao y hệt `sfx_prop_thud` → âm chốt két bị chặn riêng (2 cú cạch + chốt rung + đùng); `sfx_scratch_loop` chỉ là tiếng xì trên 10 kHz → tiếng cào móng tay dải giữa có hạt dính-trượt; chìa khóa leng keng bớt chói; tiếng xèo khi bị rọi bớt rít; nhạc truy đuổi thêm quãng tám cho nền trầm nghe được trên loa nhỏ.
- **Lỗi giao diện**: với Alex, khung chat livestream đè lên thẻ phím điều khiển lúc mới vào game (chữ chồng nhau) → thẻ phím dời sang góc dưới phải khi có khung chat. `BlackwoodHUD.ClearSubtitle` để lại ô nền trống (gặp khi dừng băng cassette) → ẩn luôn nền.
- Kiểm chứng: biên dịch 0 lỗi; test 53/53 (thêm 6 `PowerCellsTests`); converter dựng lại `BW_Main` không cảnh báo (48 model Blender, trang phục cho 2 cánh tay, 40/40 reflection probe). Chơi thử tự động trên slot 2: Evelyn/Giải thoát 47/47, Alex/Tân Chủ Nhân 48/48, 0 lỗi Console, 0 lần chết — gồm các bước pin: cạn thì đèn tắt hẳn, bấm lại không sáng, R thay đúng, hết dự phòng không thay được, thay lúc đèn còn sáng thì lắp xong tự sáng lại, đổi slot thì tắt, (Alex) kính nhìn đêm cạn pin máy quay thì tắt và không ăn pin đèn pin. `BlackwoodAudit`: 10 viên pin mới nằm sát sàn, không lơ lửng/lún. Âm thanh soát bằng số đo + ảnh phổ, **chưa có người nghe thẩm định bằng tai**. Ảnh: `Temp/Blackwood/pl_*.png`, `pt_*_bat_swapped.png`, `audio/spec_*.png`.

## Blackwood O — Thu gọn map + sương mù, bóng ma Lord mới, âm thanh ElevenLabs (đợt 1) (2026-11-18)
- **Thu gọn map** (`BlackwoodVillaConverter.TrimPlayArea`, vùng `VisibleArea` x −45..225, z −130..100 quanh dinh thự): xóa 427 vật thể của map gốc nằm hẳn ngoài vùng (≈ 2 triệu tam giác, 101 đèn), gồm cả tầng hầm cũ `MapDuoiLongDat` dưới sân nam (1.483 renderer + 96 đèn, không ai tới được — hầm của game nằm dưới Nhà Bếp). Sương exp² 0,012 → 0,017 (còn ≈ 4 % ở 100 m) và camera người chơi chỉ vẽ tới 170 m nên ngoài vùng là sương mù. Người chơi vẫn bị chặn trong sân bởi tường vô hình có sẵn (`Bound_*`, nằm gọn trong vùng).
- **Probe phản chiếu**: 40 probe của map gốc đều nằm trong tầng hầm cũ (cách dinh thự ~100 m, không phục vụ phòng nào) → thay bằng 12 probe đặt đúng từng khu (sảnh, bếp, phòng làm việc, thư viện, 5 khu tầng 2, hầm, Sảnh Tế, sân), hộp chiếu theo kích thước phòng.
- **Bóng ma Lord Blackwood** làm lại (Blender, vì tài khoản API Tripo đang 0 credit): bỏ hai chân ghép khối, áo choàng đuôi tôm dài loe rồi rủ thành viền vải rách lơ lửng, tay áo nhiều nấc, ve áo, ngón tay; một lớp vỏ kín (voxel 6,5 mm) làm mịn 17 lượt + nếp vải bằng nhiễu (84k tam giác). `Horror/GhostFloat`: nhấp nhô, nghiêng nhẹ, hào quang phập phồng.
- **Âm thanh ElevenLabs (đợt 1, 10 file)**: mưa trên mái, gió hú, sấm gần, chùm chìa khóa kéo lê, tiếng thét Mrs. Peake, tiếng rít khi bị rọi, tiếng xèo, hơi thở khò khè, jumpscare, cửa kẽo kẹt. `BlackwoodAudioEL`: giải mã bằng Unity, cắt lặng, nối vòng, khớp độ to BS.1770 với bản tổng hợp cũ (giữ cân bằng âm lượng đã chỉnh), nén mềm cho âm có đỉnh nhọn → `Audio/EL/*.wav`; mọi công cụ nạp clip qua `BlackwoodAudioSynth.Load` (ưu tiên bản ElevenLabs). Còn ~30 hiệu ứng, 3 bản nhạc, giọng Lord Blackwood chờ đợt sau (gói miễn phí giới hạn số lượt tạo mỗi phút).
- Kiểm chứng: biên dịch 0 lỗi, test 53/53, converter dựng lại `BW_Main` (13 cửa, 12/12 probe), chơi thử tự động Evelyn/Giải thoát 47/47, 0 lỗi Console, 0 lần chết; trong Editor 107 FPS ở cổng (trước 67–79). Lần dựng đầu lỡ xóa gốc `Door` (chứa 13 cửa của dinh thự, tưởng thuộc tầng hầm) — chơi thử bắt được, đã sửa. Âm thanh soát bằng số đo, chưa có người nghe bằng tai.

## Blackwood P — Âm thanh ElevenLabs đợt 2: nhạc, giọng Lord Blackwood, toàn bộ hiệu ứng (2026-11-18)
- **Nhạc mới (ElevenLabs Music)**: chủ đề menu (hộp nhạc lệch tông + dây trầm + hợp xướng xa, 58 s), nhạc truy đuổi (trống taiko + dây tremolo + kèn đồng, 43 s), nền u ám khi khám phá (drone cello/contrabass, 43 s). Nối vòng đan chéo 2,5 s.
- **Giọng Lord Blackwood** (giọng "Romulus II — Deep, Mysterious", `eleven_v4` có chỉ dẫn diễn xuất: thì thầm, cười khẽ, thở dài): 10 câu tiếng Việt + tiếng Anh, có bản riêng cho Alex (xưng "anh", "em trai anh"). `RitualSequence` phát giọng theo ngôn ngữ đang chọn, phụ đề giữ đến hết câu, tiếng thì thầm nền nhỏ lại khi có giọng. Thiếu 3 câu (câu 3 tiếng Anh, câu 3 bản Alex cả hai thứ tiếng) vì ElevenLabs khóa gói miễn phí giữa chừng — các câu này chỉ hiện phụ đề, không lùi về câu của Evelyn (khác xưng hô).
- **Hiệu ứng ElevenLabs** thay bản tổng hợp: nền nhà, sấm xa, hát ru, stinger phát hiện, gõ cửa, thì thầm, đập cửa, tim đập, két mở/sai mã, xích đứt, vỡ Cổ Vật, nhà rung sập, cạy ván, quẹt diêm/tắt nến, cào cửa, xe chạy/phanh/chết máy, radio khóc, bấm cassette, tháo/lắp pin, đồ rơi, đèn rè, 4 biến thể bước chân Mrs. Peake. Giữ bản tổng hợp cho `sfx_safe_tick` (bản ElevenLabs là 6 tiếng tách thay vì 1) và `sfx_prop_clatter` (bản ElevenLabs gần như im lặng, chỉ còn tiếng xì) — soát bằng ảnh phổ.
- ElevenLabs: tổng cộng ~4.000/10.000 credit tháng; tài khoản miễn phí bị khóa tạo mới ("Unusual activity… Free Tier access has been disabled") sau khi chạy liên tục nhiều đợt.
- Kiểm chứng: biên dịch 0 lỗi, test 53/53, converter dựng lại `BW_Main`, chơi thử tự động Evelyn/Giải thoát 47/47 và Alex/Tân Chủ Nhân 48/48, 0 lỗi Console, 0 lần chết; cảnh Lord đàm phán dài 32–35 s (trước 24 s) do phụ đề chờ giọng đọc hết. Âm thanh soát bằng số đo + ảnh phổ, chưa có người nghe bằng tai (nhất là giọng tiếng Việt của Lord).

## Blackwood Q — Tờ biên bản trên cửa chính hết lơ lửng (2026-11-18)
- **Nguyên nhân thật**: đợt M đã gắn tờ giấy làm con của cánh cửa, nhưng nó vẫn mang cờ **Static** (do `GB.Readable` đặt). Unity gộp lưới mọi vật Static lúc chạy game (static batching) nên tờ giấy + đinh vẫn được vẽ ở chỗ cũ dù transform đã quay theo cửa → mở cửa là thấy tờ giấy đứng giữa khung cửa. Bài chạy thử cũ chỉ kiểm tra quan hệ cha–con nên không bắt được.
- Sửa: bỏ cờ Static cho tờ giấy và đinh khi gắn vào cửa; thêm bước chung trong converter bỏ cờ Static cho mọi vật con của `DoorInteractable` (sau này gắn gì lên cửa cũng không bị lại). `BlackwoodPlaytest` kiểm tra thêm cờ Static.
- Kiểm chứng: trong Play mở cửa chính — cửa xoay 100°, tờ giấy dời theo (80,00; 7,44) → (79,32; 7,90), `isPartOfStaticBatch = False`; ảnh trước/sau (`Temp/Blackwood/note_closed.png`, `note_open.png`) khung cửa trống. Chơi thử Evelyn 47/47, 0 lỗi Console.

## Blackwood R — Thân 3D riêng cho Alex (2026-11-18)
- **Nguồn model**: Tripo Studio tạo được model nhưng muốn xuất file phải mua gói trả phí, còn API Tripo đang 0 credit → dùng **TRELLIS** (Microsoft, giấy phép MIT) qua Hugging Face Space miễn phí (`Tools/Tripo/trellis_gen.py`) để dựng model từ ảnh tham chiếu Alex (`Tools/Tripo/alex_ref.png`): áo nỉ có mũ, ba lô, jean, giày, texture 2048.
- **Gắn xương trong Blender** (`Tools/Blender/alex_body.py`, chỉ đọc `civilian_girl.FBX`):
  - Bỏ tấm nền dưới chân, đưa về cùng chiều cao.
  - Nắn tay: đường tâm tay của model được đặt trùng đường xương tay khung gốc ở tư thế chữ T. Giữ bề rộng vai nam, chỉ co chiều dài nách → ngón; chỉ áp dụng từ ngang vai trở lên.
  - Lấy trọng số xương theo thân gốc (IDW 16 điểm, làm mượt 4 lượt theo cạnh lưới), rồi tháo tư thế về chữ A bằng nghịch đảo phép skin.
  - Bỏ cẳng tay + bàn tay (góc nhìn thứ nhất vẫn dùng tay gốc + tay áo/găng đã khớp IK), bề mặt mượt (không còn mặt phẳng gãy khối).
  - Tách đầu ra lưới riêng, chỉ đổ bóng.
  - Xem trước: `alex_preview.py` → `Temp/Blackwood/alex_*.png`.
- **Unity** (`BlackwoodAlexBody`, menu `Blackwood/Build/Alex Body (3D)`, converter gọi sau Garments): nhập FBX + texture, vật liệu URP `M_PL_Alex_Outfit3D` (vân vải chi tiết), gắn vào xương Player. Bindpose lấy từ bindpose gốc của civilian_girl nên không phụ thuộc tư thế đang lưu trong scene (lệch xương đầu 0,0 cm).
- **PlayerLook**: thêm danh sách `evelynOnly`. Khi chơi Alex thì ẩn 14 lưới thân/đầu gốc và hiện `PL_Alex_Body` (đổ bóng) + `PL_Alex_Head` (chỉ bóng). Evelyn giữ nguyên.
- Kiểm chứng:
  - Biên dịch 0 lỗi, test 53/53.
  - Converter dựng lại `BW_Main` (13 cửa).
  - Trong Play với Alex: nhìn từ ngoài thấy thân mới cầm đèn pin bằng IK, găng + tay áo khớp. Góc nhìn thứ nhất nhìn thẳng/40°/75° không bị mũ áo che camera; cúi xuống thấy áo nỉ và giày.
  - Chơi thử tự động Alex/Tân Chủ Nhân 48/48, 0 lỗi Console, 0 lần chết.
  - Ảnh: `Temp/Blackwood/alex3p_front.png`, `alexfp_*_lit.png`.
- Giới hạn còn lại: mặt và găng của model AI hơi mờ (chỉ thấy qua bóng đổ, đầu không hiện trước camera); vai áo có nếp mũ hơi dày.

## Blackwood S — Thân Alex: vai gọn, đầu không lọt camera (2026-11-18)
- **Vai**: bản R tháo tư thế chữ T → A bằng nghịch đảo phép skin, làm vai nhăn như bèo nhún (khớp vai của khung gốc nằm sâu trong thân Alex rộng vai hơn).
  - Nay giữ lưới ở chữ T và lấy chính tư thế T làm bind của khung xương xuất ra; Unity dùng bindpose theo FBX.
  - Cắt tay ngay tại nách, hạ dốc vai 28° trước khi cắt, bịt kín (pháp tuyến hướng ra, màu vải). Cả cánh tay là tay áo/găng 3D đã khớp IK.
  - Trọng số vai chuyển mượt thân → cánh tay (tối đa 35 %).
- **Đầu**: đầu của model AI thấp hơn xương đầu khung gốc nên cằm/miệng từng nằm trong lưới thân. Nay cắt theo mặt phẳng ngang tại mép dưới vùng da trên texture, nên mặt, cổ, mũ áo và đỉnh vai nằm trong lưới chỉ đổ bóng. Bóng đổ vẫn đủ hình.
- `Tools/Tripo/trellis2_gen.py` (TRELLIS.2 — bản mới, texture PBR 4096) đã sẵn sàng. Lần chạy đầu hết hạn mức GPU miễn phí của khách (ZeroGPU), cần token Hugging Face (đặt ngoài repo) để tạo lại model chi tiết hơn.
- Kiểm chứng:
  - Biên dịch 0 lỗi, converter dựng lại `BW_Main`.
  - Trong Play với Alex: cúi 75° chỉ thấy bụng áo nỉ, giày, tay cầm đèn pin; hết cục vai lấn góc màn hình. Bóng đổ đủ người.
  - Chơi thử tự động Alex 48/48 và Evelyn 44/44, 0 lỗi Console, 0 lần chết.
  - Ảnh: `Temp/Blackwood/alexfp2_down.png`, `alex3p2_*.png`.

## Blackwood T — Alex dựng lại bằng TRELLIS.2 (2026-11-18)
- Model Alex tạo lại bằng **TRELLIS.2** (Microsoft, MIT; Space `microsoft/TRELLIS.2`, độ phân giải 1536, 20 bước lấy mẫu, texture PBR 4096) với token Hugging Face miễn phí của người dùng (lưu ngoài repo).
  - Chi tiết hơn hẳn bản TRELLIS 1: mặt rõ, tóc xoăn, dây rút áo, ba lô, giày buộc dây, nếp quần jean.
  - Không còn tấm nền dưới chân.
- `alex_body.py`:
  - Giảm 400k → 70k tam giác.
  - Lấy đúng ảnh nối vào Base Color (model PBR có nhiều ảnh).
  - Chỉ cắt tấm nền khi có.
  - Tràn màu texture ra nền đen giữa các mảnh UV (hết đường nứt đen khi mipmap).
  - Unity nhập texture 4096.
- Sửa: `BlackwoodAudioSynth.WriteStereo` ghi qua `WriteBytesIfChanged`. Converter từng dừng vì Windows khóa `sfx_thunder_02.wav` (IOException 1224).
- Kiểm chứng:
  - Converter dựng lại `BW_Main`.
  - Trong Play với Alex: góc nhìn thứ nhất sạch, nhìn từ ngoài rõ chi tiết, không còn đường nứt.
  - Chơi thử tự động Alex 48/48. Evelyn lần đầu hỏng 3 bước kiểm tra pin đèn pin (Unity không focus, đèn chưa kịp sáng), chạy lại 44/44. 0 lỗi Console.

## Blackwood U — Kịch bản v10, đợt 1: sửa map theo ghi chú nhóm (2026-11-19)
Nguồn: `Note_Fix_Map.docx` + kịch bản v10 (`Docs/Blackwood/PLAN_v10.md`).
- **Giữ tầng hầm map cũ** (đợt O đã xóa): khu ngầm hai tầng `MapDuoiLongDat` nằm ngay dưới Nhà Hale (Villa2), đúng chỗ "hầm Nhà Hale + Đường Hầm Thợ Xây" của v10.
  - 100 → 12 đèn (theo v10 §21), 40 → 4 probe.
  - Chỉ vẽ khi người chơi ở trong hoặc dưới Nhà Hale (`UndergroundCulling`). FPS ở cổng 88–94, dưới hầm 100–133.
  - 16 cửa tĩnh đóng cứng → cửa mở được.
  - Gỡ tượng khỏa thân của trại tâm thần ở sảnh.
- **Lối xuống từ Nhà Hale**: cầu thang có sẵn nhưng không đi được vì ba chỗ hở đầu: tấm sàn đè lên ô cầu thang, đoạn tường trong nhà chắn ngang, lanh tô cửa vòm thấp.
  - Đã khoét sàn, thay tường bằng xà ngang và thêm lan can.
  - Hạ cầu thang thứ hai 0,3 m và đổi va chạm thành dốc chạm sàn trước cửa.
  - 4 cửa Nhà Hale mở được.
  - Kiểm chứng: tự đi bộ từ Nhà Hale tới hành lang khu ngầm trong 9 giây.
- **Ranh giới vòng đỏ / vòng xanh**: bỏ tường chặn chỉ bao dinh thự (trước đây không tới được Nhà Hale).
  - Vùng chơi (x 0..150, z −110..55) gồm dinh thự, Nhà Hale, nhà kính.
  - Ra ngoài thì sương dày dần, tiếng gió và nhịp tim to dần. Trời và cây xa cũng chìm trong sương, tầm nhìn rút còn 14 m.
  - Ra quá 28 m thì bị hù và chết (màn "Bạn đã chết"; hồi sinh ở cổng thì sương trở lại bình thường).
  - Thông số chỉnh trong `Data/Configs/FogBoundaryConfig.asset`.
  - Annie đếm trong sương (v10) sẽ gắn vào ở đợt các em.
- **"Cục rêu"**: 153 bụi `DecoBush` (khối hàng rào đặc của Flooded Grounds) → 305 bụi cây thật + 271 đá.
- Sửa thêm:
  - `PeriodicFlickerLight` tự tắt khi mất đèn, thay vì báo lỗi mỗi khung hình.
  - `WriteStereo` không còn kẹt khi Windows khóa file (đợt T).
- Kiểm chứng:
  - Test 56/56 (thêm 3 test `FogBandTests`).
  - Converter dựng lại `BW_Main`, 17 cửa dinh thự/Nhà Hale.
  - Chơi thử tự động Alex 48/48, Evelyn 44/44, 0 lỗi Console.
  - Ảnh: `Temp/Blackwood/d1c_bush.png`, `d1c_fog26.png`, `d1e_hall.png`, `d1_screen.png`.

## Blackwood V — Kịch bản v10, đợt 2 (M0b): dữ liệu kịch bản vào Unity (2026-11-20)
- Đưa nguồn dữ liệu kịch bản vào repo:
  - `Tools/Story/` (bộ dữ liệu + kiểm tra Python của nhóm).
  - `Docs/Blackwood/story_data_v10.json`, `Kich_Ban_Game_v10.docx/.pdf`.
  - Chạy lại trong repo: 135/135 kiểm tra, kiểm thử ngược 61/61, JSON xuất ra trùng khớp file được gửi.
- `Scripts/Story/`:
  - `StoryJson`: bộ đọc JSON nhỏ, vì JsonUtility không đọc được mảng lẫn kiểu.
  - `StoryData`: ScriptableObject chứa 5 em (manh mối, kỷ vật, món khắc chế, nguyện vọng, 5 câu thoại), khu vực, vật phẩm, luật, lộ trình, nhịp ngày/đêm, độ khó, vòng khép kín, co-op, nhật ký, băng, lời con quỷ, cuốn lịch, chữ hệ thống, câu nhặt đồ, thành tựu, chủ đề.
  - `StoryDataLoader`: đổ JSON vào StoryData.
  - `StoryChecks`: 106 kiểm tra, gồm toàn bộ lớp 7 và các phần có dữ liệu trong game của lớp 8–10.
- `BlackwoodStoryImporter` (menu `Blackwood/Build/Story Data (kịch bản v10)`, gọi cả trong `1. Data Assets`) → `Data/Story/BW_StoryData.asset`, lưu mã băm SHA-1 của JSON.
- `StoryDataTests`:
  - Đọc đúng hình dạng dữ liệu, mọi kiểm tra đạt.
  - 20 kiểm thử ngược (cài lỗi như kb10_mutation, bộ kiểm tra phải bắt được).
  - Asset khớp mã băm file JSON; bộ đọc JSON xử lý ký tự thoát và báo lỗi cú pháp.
- Kiểm chứng: biên dịch 0 lỗi; nhập 5 em / 20 manh mối / 12 vật phẩm, 106/106 kiểm tra đạt; EditMode 80/80 (thêm 24); chữ tiếng Việt trong asset giữ nguyên dấu.

## Blackwood W — Kịch bản v10, đợt 3 (M0): chế độ Năm Ngày + bản thử Ollie (2026-11-20)
- **3a. Logic thuần** (`Scripts/Cycle`, 11 test `CycleTests`):
  - `GameClock`: 5 ngày, 5 buổi.
  - `ChildProgress`: giai đoạn 1→4.
  - `CounterCharges`: 3 lượt mỗi đêm.
  - `ZoneRage`: trần +45%.
- **3b. Chế độ "Năm Ngày"** (`GameMode.FiveDays`, chọn ở màn chọn nhân vật; chiến dịch cũ vẫn là `Classic`):
  - `FiveDaysDirector`:
    - Đồng hồ và ánh sáng ngày/đêm.
    - Tắt bà Peake và objective cũ.
    - Lưu `mode/day/minute/childStates/...` vào SaveData.
  - Giường thợ cả ở tầng trên Nhà Hale (`SleepBed`): ngủ để lưu và chuyển buổi.
  - Bị giết thì tỉnh trên giường: +2 giờ, lần đầu có giấc mơ.
  - Cuốn lịch vẽ sáp màu (`CycleCalendar`, texture sinh bằng code) hiện từ Ngày 2.
  - Thua lúc bình minh sau đêm 5.
  - `DeathScreenManager.RespawnNow()` tắt màn "Bạn đã chết" khi tỉnh dậy.
- **3c. Ollie** (hồn ma Thủy, săn tầng trệt dinh thự):
  - Model:
    - Ảnh tham chiếu (ElevenLabs) → TRELLIS.2 → `Tools/Blender/child_body.py`, gắn lên xương civilian_girl và lấy chính tư thế tay làm bind.
    - Ghép trong Unity bằng bindpose của FBX, thu nhỏ 0,67 (trẻ 9 tuổi).
    - Dùng animator `BW_Housekeeper`.
  - `ChildGhostAI` dùng lại FSM thuần `HousekeeperBrain`:
    - Chỉ đi trong khung tầng trệt; area Floor2 bị loại khỏi mặt nạ NavMesh.
    - Chỉ hiện ban đêm và khi em còn dưới giai đoạn 3.
    - Bắt được người chơi → jumpscare → tỉnh trên giường; Ollie vắng 8 giây sau mỗi lần bắt.
  - Thông số ở `Data/Configs/BW_ChildGhost_Ollie.asset` (`ChildGhostConfig`).
  - `StoryClueSpot` (manh mối / kỷ vật / món khắc chế / vật nguyện vọng / nơi giao), chữ lấy từ `BW_StoryData`:
    - 4 manh mối: vết cào trong bể, trang nhật ký bà Peake (nguyên văn trang 1924), va li, sổ nhận nuôi.
    - Bể nước có nắp ở Nhà Bếp, thuyền gỗ dưới đáy, chỉ lấy ban ngày.
    - Túi đất trong va li.
    - Bức vẽ dưới gầm bàn ăn.
    - Hốc cây sồi ở mép sương.
  - Vòng chơi: đọc 2 manh mối ★ → nguôi → đêm rắc đất (choáng 15 s) → trao thuyền → giai đoạn 3 (Ollie cúi chào rồi biến mất) → bức vẽ → hốc cây → giai đoạn 4.
  - Bản thử M0 coi Annie đã ở giai đoạn 3 để giao nguyện vọng.
  - `BlackwoodChildGhostBuilder` dựng toàn bộ, gọi từ converter ngay sau `BlackwoodCycleBuilder`.
  - Chữ song ngữ `cycle.*` trong `BlackwoodContentCycle`; nhãn tương tác theo mẫu "[E] …".
- Sửa trong lúc thử:
  - Điểm tương tác tự tắt trước khi director bật → chuyển sang kiểm tra ở Update.
  - Đạo cụ bị nhân đôi vị trí (`GB.Box` đặt theo cha) → dùng helper `BoxW`.
  - Một lần bị bắt tính thành 5 lần chết (nhiều `WakeRoutine` chồng nhau) → thêm cờ `waking` và cho Ollie vắng 8 giây.
  - Director tắt cả GameObject của ObjectiveTracker (dùng chung với menu) → chỉ tắt component.
- Kiểm chứng:
  - EditMode 91/91.
  - Chơi thử trong Play cả vòng Ollie, đủ 4 giai đoạn; bị bắt = 1 lần chết, +2 giờ, tỉnh trên giường.
  - Chiến dịch cũ: Alex 48/48, Evelyn 47/47, 0 lỗi Console, 0 lần chết.
  - Ảnh: `Temp/Blackwood/ol2_tank.png`, `ol2_hunt.png`, `ol2_dream.png`, `ol2_woke.png`.
- Còn tạm:
  - Âm thanh của Ollie là âm có sẵn.
  - Bể / va li / hốc cây là khối đơn giản; thay bằng asset ngoài ở đợt 4.

## Blackwood X — Kịch bản v10, đợt 4 (M1): trọn mạch chơi đơn 5 em + đêm cuối (2026-11-20)
- **Năm em đủ vòng chơi** (chế độ Năm Ngày):
  - Ollie (tầng trệt, có từ đợt 3).
  - Annie (`AnnieFogGame`):
    - Chỉ ở trong sương. Ban đêm vào nấc 2 (8–16 m ngoài vòng đỏ) là em đếm từ một tới mười; quá 16 m là bị bắt.
    - Rung chuông bạc thì em chạy về; đặt búp bê lại vào hốc cây sồi để hóa giải.
    - Ban ngày sương đẩy người chơi về cổng (không chết). Sau khi hóa giải, em thì thầm cảnh báo.
  - Rosie (ngoài trời):
    - Thấy ánh đèn pin từ 30 m, không vào nhà.
    - Múc nước giếng vào chai rồi tạt cho em biến mất 25 s. Lúc mưa to nửa đêm buộc ruy băng lên đèn lồng để hóa giải; khi mưa em chậm lại.
    - Hóa giải xong thì đèn dọc đường giữa các nhà sáng lên.
  - Toby (khu ngầm dưới Nhà Hale):
    - Phải có xà beng để nạy ván ở chân cầu thang, đèn bão + dầu (90 s mỗi can) để đi trong hầm.
    - Hộp nhạc làm em ngồi nghe; phải ngồi cạnh tới hết bài mới trao viên bi được.
    - Hóa giải xong thì mở lối tắt (`TunnelPassage`) tới chiếu nghỉ hầm tế, đúng chỗ đoạn hầm sập năm 2009.
  - Henry (tầng 2, NavMesh Floor2):
    - Đồng hồ lớn điểm chuông 15 phút game một lần (`GrandClockChime`), mỗi lần chuông em lao tới.
    - Cây nến làm em dừng lại; trao đồng hồ bỏ túi để hóa giải, em đưa lại vỏ ốc.
  - `ChildGhostAI` tổng quát: khu săn nhiều hộp (`ChildZone`), luật tầng (`NavRule`), khắc chế đứng yên hoặc biến mất, hóa giải tại em hoặc tại một chỗ.
  - Lượt khắc chế tính riêng từng em (3 lần mỗi đêm).
  - Em sẵn sàng siêu thoát thì ra đứng chờ ở bậc thềm Nhà Hale.
- **Vòng nguyện vọng 5 em**:
  - Bức vẽ của Ollie → hốc cây sồi; vòng hoa của Annie → đèn lồng của Rosie.
  - Chăn len của Rosie → Toby; bản đồ phấn của Toby → đồng hồ lớn; vỏ ốc của Henry → Ollie (bể nước).
  - `StoryClueSpot` có nhiều hành động trên cùng một chỗ, thêm các loại: đồ trong túi, giếng, ván chắn, ghi chú, trang nhật ký.
  - Túi đồ `CycleInventory` + `LanternFuel` (thuần, có test), lưu vào SaveData.
- **Đêm cuối**:
  - Mỗi em sẵn sàng thì tắt một dấu ấn trên cửa đá Sảnh Tế và đứt một sợi xích nắp hầm bếp (`SealsAndChains`). Đủ 5 thì dinh thự rung, nắp hầm mở.
  - Sảnh Tế (`RitualV10`): con quỷ Blackwood dựng mới dựa trên bóng ma Lord (lễ phục, đầu là khoảng tối có sừng) nói 3 câu cám dỗ, có giọng Việt/Anh.
    - Nhận lời → Kết Tân Chủ Nhân.
    - Từ chối → trận cuối: 5 em lần lượt giữ chân con quỷ, đặt kỷ vật lên bệ đá 5 góc; người chơi đập vỡ Cổ Vật (`ArtifactTarget`) → Kết Siêu Thoát (Ollie trao vỏ ốc, 4 câu kết).
    - Bị bắt thì tỉnh dậy trên giường, quay lại là vào thẳng lựa chọn.
  - Hết đêm 5 → Kết Hết Năm Ngày.
  - `EndingId` thêm Liberation / FiveDaysLost / MasterV10; thêm thành tích "Không ai bị bỏ lại" và "Tân Chủ Nhân".
- **Thế giới**:
  - 36 đạo cụ Blender mới (`Tools/Blender/v10_props.py`, tiền tố `BW10_*`, 11 vật liệu PBR `M_V10_*`).
  - Trại Julian ở Nhà Hale: túi ngủ, ghi chú, đèn bão, trang nhật ký đầu, bức vẽ "Nhà mới 1924".
  - Kho dụng cụ, giếng, trạm gác ngoài cổng, cây sồi già + xích đu ở mép sương phía tây, bãi tro sau Nhà Hale, Phòng Tám Người, đồng hồ lớn, tủ đầu giường Phòng Trẻ Em.
  - Mưa to lúc nửa đêm (hạt mưa + tiếng mưa to hơn).
  - Âm tổng hợp mới: chuông và tích tắc đồng hồ.
  - NavMesh mở rộng ra toàn khu chơi (Nhà Hale, sân sau, khu ngầm).
  - Ở chế độ Năm Ngày ẩn nội dung của chiến dịch cũ (kỷ vật, bàn thờ nến, ba lô, băng, điểm lưu, chữ ẩn), mở khóa cửa, két dùng mã 1924.
- **Chữ**:
  - Bản tiếng Anh toàn bộ chữ kịch bản v10 (`BlackwoodContentStoryEn`, đọc qua `StoryText`).
  - Lời kể song ngữ cho tác dụng món khắc chế và việc giao nguyện vọng (dữ liệu gốc là ghi chú thiết kế có số giây).
  - Câu thoại các em xếp hàng hiện lần lượt (`FiveDaysDirector.Say`), không còn đè chữ.
- **Model 4 em**:
  - Ảnh tham chiếu đã có (`Tools/Tripo/<em>_ref.png`); Henry dùng FLUX qua `Tools/Tripo/flux_ref.py` vì hết lượt ảnh ElevenLabs trong ngày.
  - TRELLIS.2 hết hạn mức GPU miễn phí trong ngày, nên tạm dùng thân civilian_girl phủ vật liệu ma riêng từng em.
- **Sửa thêm**:
  - Khối vàng giữ chỗ `Bones_Wall` trong hành lang hầm tế được ẩn (lỗi cũ của chiến dịch).
  - `HotbarUI` không báo lỗi coroutine khi HUD đang ẩn (màn chết).
  - `RitualSequence` cũ không chạy ở chế độ Năm Ngày.
- **Kiểm chứng**:
  - EditMode 96/96 (thêm 5 test `CycleWorldTests`).
  - Chơi thử tự động mới `Blackwood/Test/Auto Playthrough - Five Days`: Kết Siêu Thoát 72/72 bước, Kết Tân Chủ Nhân 71/71 bước, 0 lần chết, 0 lỗi game.
  - Chiến dịch cũ: Alex 48/48, Evelyn 47/47.

## Kịch bản v11 — hai con quái, năm em là đốm sáng, model Poly Haven (2026-11-25)
- **Dữ liệu**: `Tools/Story/kb11_data.py` / `kb11_checks.py` (153/153) / `kb11_export.py` → `Docs/Blackwood/story_data_v11.json` → `BW_StoryData` (schema `blackwood-story/11`: thêm `monsters`, `peakeLines`, `peakeFreedWhen`, `appear`/`wispColor` cho từng em). `StoryChecks` 106/106.
- **Bà Peake** (`HousekeeperAI`, chế độ Năm Ngày qua `EnterFiveDays`):
  - Săn hai tầng dinh thự + hầm Nhà Hale/Đường Hầm Thợ Xây, chỉ ban đêm; ban ngày rút khỏi thế giới.
  - Không ra ngoài trời, không vào Nhà Hale.
  - Mỗi lần đồng hồ lớn điểm chuông, bà lên kiểm tra Phòng Trẻ Em.
  - Rọi đèn pin vào mặt làm bà khựng 3 giây, mỗi lần bị đuổi chỉ được một lần.
  - Giữa dinh thự và hầm bà "đi đường hầm" (dịch chuyển khi người chơi không thấy).
  - Đêm cuối các em gọi tên bà, bà thôi săn và chắn cửa Sảnh Tế.
  - Chiến dịch cũ không đổi.
- **Con quỷ ngoài trời** (`DemonAI` + bộ não thuần `DemonBrain`, thông số `BW_DemonConfig`):
  - Bị ánh đèn pin thu hút; thấy cả quầng sáng phía trên người chơi, nên hàng rào thấp và xe không che được.
  - Trong sương luôn biết người chơi ở đâu, đi nhanh hơn; mưa to thì chậm.
  - Không vào dinh thự hay Nhà Hale, không bước vào vùng đèn Rosie thắp.
  - Trốn được trong kho dụng cụ khi tắt đèn; chuông bạc làm nó mất dấu 20 giây.
  - Annie đếm xong thì con quỷ hiện ra sau lưng và bắt.
- **Năm em = đốm sáng** (`ChildGhostAI` viết lại, không còn thân người):
  - Mỗi em một lõi phát sáng màu theo hành, quầng mềm, hạt bụi sáng (Rosie có tàn lửa) và đèn điểm.
  - Các em lượn quanh chỗ mình đã chết và bay tới báo khi quái tới gần.
  - Ollie tắt ngấm khi nghe tiếng chìa khóa; Henry nhấp nháy nhanh trước khi chuông điểm.
  - Vật gọi hồn làm em hiện rõ 30 giây (Toby 40 giây, phải ngồi hết bài hát 30 giây); kỷ vật tan vào đốm sáng.
  - Trận cuối, năm đốm sáng giữ chân con quỷ.
- **Tốc độ quái theo khu**: `ZoneRage.MonsterMultiplier` (cộng dồn theo việc làm trong khu, đêm 4–5 +10%, khu em đã giải trói −15%, trần +45%), `FiveDaysDirector.MonsterSpeed/ZoneKidAt`.
- **Model Poly Haven (CC0)**:
  - `Tools/PolyHaven/ph_fetch.py` tải 34 model; `ph_optimize.py` giảm lưới 9 model nặng.
  - `BlackwoodPolyHaven` (menu `2c. Import Poly Haven Models`, `2d. Preview`) tạo vật liệu URP Lit đầy đủ: màu, normal, mask kim loại/AO/độ nhẵn sinh từ ARM; kính trong suốt, lửa phát sáng.
  - Đưa vào game:
    - Đồng hồ lớn, thuyền gỗ, đồng hồ bỏ túi, vỏ ốc, va li.
    - Can dầu, chai, thùng, xô giếng.
    - Đèn bão, đèn lồng Rosie, đèn dầu ở trại Julian.
    - Phòng Trẻ Em: tủ đầu giường, ghế bập bênh, rương đồ chơi; guồng quay sợi ở Phòng Gia Nhân.
    - Bãi tro: vòng đá + khúc gỗ cháy.
    - Đoạn hầm sập bằng đá thật + xà gỗ gãy.
    - Mép sương: gốc cây chết, rễ, đá rêu, tảng đá.
    - Nến đồng ở Sảnh Tế.
- **Đạo cụ Blender làm lại cho hết "khối"**:
  - Kho dụng cụ: ván dọc từng tấm, mái tôn gợn sóng, cửa chữ Z mở ra ngoài, kệ có giá đỡ, móc treo.
  - Giếng: đá xếp so le từng viên, mái lợp ván.
  - `finish()` đặt gốc model về giữa đáy.
- **Âm thanh tổng hợp mới**: `sfx_wisp_warn` (tiếng gõ ly), `sfx_wisp_water_loop`, `sfx_demon_breath_loop`, `sfx_twig_snap` (menu `Audio v11`).
- **Chữ** (`BlackwoodContentV11`, song ngữ): lời báo của các em, lời kể khi dùng vật gọi hồn (bản đốm sáng), 8 câu của Bà Peake, kết thúc v11 (dấu tay trên kính xe, Bà Peake ở cửa nếu đọc đủ nhật ký), 8 thành tựu mới.
- **Công cụ**:
  - `BlackwoodQuietShot`: chụp kiểm tra trong scene, không Play, không hiện cửa sổ.
  - Converter kiểm tra file probe bị khóa bằng cách thử ghi đè thật (trước đây hộp thoại "Opening file failed" làm treo).
- **Kiểm chứng**:
  - EditMode 102/102 (thêm 6 test `MonsterTests`).
  - Chơi thử Năm Ngày: Kết Siêu Thoát 76/76, Kết Tân Chủ Nhân 75/75, có bước kiểm tra Bà Peake đi tuần và con quỷ thấy đèn pin.
  - Chiến dịch cũ Evelyn 47/47.
  - 0 lỗi Console, 0 lần chết.
- **Còn lại**:
  - Xích đu / giếng / bộ hầm ngục trên Sketchfab cần đăng nhập.
  - Giọng 5 em cần chọn mẫu ElevenLabs.
  - Băng của Julian chưa có ở chế độ Năm Ngày, nên dấu tay Julian trong kết thúc chưa hiện.

## v11 bổ sung — băng Julian, xích đu, giọng các em (2026-11-25)
- **7 cuộn băng của Julian** ở chế độ Năm Ngày (`StoryClueSpot.Kind.Tape`, cờ `tape_0..6` trong `CycleInventory`, `FiveDaysDirector.TapesHeard`):
  - Đặt đúng 7 chỗ theo kịch bản: trại Nhà Hale, tủ chén Phòng Ăn, xích đu mép sương, kệ kho dụng cụ, Thư Viện, hầm Nhà Hale, xà lim cạnh thi thể Julian.
  - Lời băng song ngữ viết đầy đủ (`v11.tape.*`).
  - Nghe đủ 7 cuộn và giải trói đủ 5 em thì kết thúc có cảnh dấu tay người lớn của Julian. Thêm thành tựu "Anh ấy cũng được về" và "Bảy cuộn băng".
  - Giọng băng nạp qua `ChildVoice.PlayTape` (`julian_tape_<i>_<vi|en>` nếu có file).
- **Xích đu làm lại trong Blender**: khung chữ A gỗ đẽo có giằng và thanh chống, xà tròn, móc sắt, dây thừng 3 sợi xoắn quấn quanh xà, ván ngồi dày có nút thắt.
- **Model Poly Haven thêm**: máy cassette của Julian, ghế băng gỗ trước Nhà Hale, rìu trong kho. Builder tự chạy `BlackwoodPolyHaven.ImportAll()` trước khi đặt đạo cụ.
- **Lời các em bản tiếng Anh** cập nhật theo v11 (ghi đè bản v10).
- **Kiểm chứng**: chơi thử Năm Ngày 83/83 (có 7 bước nghe băng; cảnh Julian và thành tựu đã chạy), 0 lỗi Console.
- **Giọng 5 em — đủ 50/50 câu** (25 tiếng Việt + 25 tiếng Anh):
  - ElevenLabs `eleven_v4`, giọng trẻ con trong thư viện: Ollie — Piku, Annie — Kiran, Rosie — Sunny, Toby — Teddy Twinkle, Henry — VALF. Mỗi câu có chỉ dẫn cảm xúc riêng (thì thầm, run rẩy, mừng rỡ…).
  - File gốc ở `Audio/EL/Raw/kid_<em>_<i>_<vi|en>.mp3`, đã qua `ImportElevenLabs` (cắt lặng, độ to −16 dB).
  - Gắn vào scene bằng menu mới `Blackwood/Build/Refresh Voices (Five Days)` (không cần dựng lại BW_Main).
  - Dùng khoảng 2.700 credit; tài khoản còn khoảng 1.000.
- **Giọng Julian — đủ 7 cuộn băng, tiếng Việt + tiếng Anh (14 bản)**: giọng ElevenLabs "Arthur" (nam trẻ), mỗi cuộn một sắc thái (tò mò, thì thầm sợ hãi, mệt mỏi, yếu ớt ở cuộn cuối). `ImportElevenLabs` thêm màu băng cassette cho `julian_tape_*` (lọc dải tiếng, chao tốc độ, rè nền); gắn qua `ChildVoice.PlayTape`.

## v11 — vòng khép kín + chế độ Ác Mộng (2026-11-25)
- **Vòng khép kín (chế độ Thường)**: thua sau 5 ngày thì giấc mơ tua lại. Màn chơi mới bắt đầu lại từ cổng, không còn về menu.
  - `LoopMemory` là logic thuần, có test. Nó nhớ tên các em đã gọi được (giai đoạn 2 trở lên) và khu đã thấy kỷ vật.
  - Lưu ở PlayerPrefs `kh_v11_loop` qua `LoopMemoryStore`; xóa khi thắng.
  - Ở trại Nhà Hale có "Ghi chú của chính mình" (`LoopNote`) kèm vạch khắc cạnh túi ngủ, chỉ hiện khi đã từng tua lại.
  - Đọc ghi chú lần đầu: câu "Đây là… chữ của mình?" và thành tựu "Chữ của chính mình". Mỗi em đã biết tên được tính thêm 1 manh mối ★ (`ChildProgress.Reevaluate`).
- **Chế độ Ác Mộng** (mở sau khi thắng Năm Ngày một lần, cờ `kh_v11_won`):
  - Ô chọn chế độ có thêm "Năm Ngày — Ác Mộng" (`GameFlow.PendingNightmare`, lưu ở `SaveData.nightmare`).
  - Thời gian lấy theo dòng cuối bảng độ khó (ngày 5 phút, đêm 25 phút), quái nhanh hơn 15%.
  - Chết là mất phần còn lại của đêm; không có ghi chú ván trước; thua là thua hẳn.
- **Thành tựu mới**: Chữ của chính mình, Tỉnh táo (thắng mà không chết lần nào), Ác Mộng.
- **Màn chọn nhân vật**: ô chọn chế độ không còn đè lên tiêu đề.
- **Kiểm chứng**: EditMode 105/105 (thêm 3 test `LoopMemoryTests`); chơi thử Năm Ngày 84/84 (có bước đọc ghi chú); 0 lỗi Console; đã chụp ảnh màn chọn chế độ.

## v11 — thành tựu còn thiếu (2026-11-25)
- **Trang nhật ký thứ 7 (23/12)** của bà Peake nằm trên sàn hành lang trước cửa đá Sảnh Tế, chỉ tới được ở đêm cuối.
  - `FiveDaysDirector.DiaryPagesRead` đếm đủ 7 trang: trang đầu, 5 manh mối "Nhật ký…" của các em và trang cuối.
  - Điều kiện tha Bà Peake giờ là đọc đủ 7 trang, đúng kịch bản.
- **Thành tựu mới**:
  - "Người chép sử" — đọc hết 7 trang nhật ký.
  - "Không một tiếng động" — ở trong lãnh thổ Bà Peake ít nhất 2 phút trong một đêm mà bà không chuyển sang Nghi ngờ/Truy sát lần nào. Xét lúc bình minh.
  - "Cùng nhau" (co-op) để lại tới khi có co-op.
- Vạch khắc cạnh túi ngủ to và sáng hơn (vết khắc lộ thớ gỗ).
- **Kiểm chứng**: chơi thử Năm Ngày 86/86 (có bước đọc trang đầu + trang cuối, mở "Người chép sử" và tha Bà Peake), 0 lỗi Console. "Không một tiếng động" chưa được chơi thử tự động vì bản chơi thử tắt AI phần lớn thời gian.

## v11 — cảnh kết thúc dạng hình ảnh (2026-11-25)
- **Sửa lỗi**: trước đây các kết Năm Ngày (Siêu Thoát, Hết Năm Ngày, Tân Chủ Nhân) rơi vào nhánh `default` của `EndingCutscenes`, nên chạy nhầm cảnh "Kẻ Hèn Nhát" (lái xe lúc 2 giờ sáng) của chiến dịch cũ.
- **`Cycle/FiveDaysEnding`** (builder đặt trong nhóm FinalNight) dựng cắt cảnh theo kịch bản v11:
  - **Siêu Thoát**, theo thứ tự:
    - Tỉnh dậy ở giường Nhà Hale, có nắng sớm và nhạc hộp nhạc.
    - Xe ở cổng nổ máy; quay từ phía sau xe vào kính sau mờ hơi sương (`MistGlass`, texture hơi nước sinh lúc chạy). Năm dấu tay trẻ con lần lượt "lau" hơi nước thành hình bàn tay, dấu nhỏ nhất vẫy để lại vệt quạt.
    - Cảnh rộng ở bậc thềm Nhà Hale: năm đốm sáng màu theo hành bay lên, kèm câu "Henry: Cảm ơn anh chị."
    - Đủ 7 cuộn băng: thêm dấu tay người lớn của Julian.
    - Đủ 7 trang nhật ký: qua kính trước thấy Bà Peake thật ở cửa dinh thự cúi đầu (`BowPose`), nắng dâng lên trùm lấy bà rồi bà tan thành hạt sáng.
    - Kết bằng câu về vỏ ốc.
  - **Hết Năm Ngày** (Ác Mộng): con quỷ đứng cuối giường trong ánh đỏ, năm đốm sáng run rẩy quanh giường, tiếng chùm chìa khóa ngoài cửa.
  - **Tân Chủ Nhân**: vài tháng sau, bóng người ở ô cửa sổ sáng đỏ. Camera tự dò đường nhìn thông tới cửa sổ.
- `RitualV10` chỉ tính chuyện giải thoát Julian/Bà Peake (mở thành tựu) rồi giao cho cắt cảnh. Nếu không có cắt cảnh thì vẫn kể bằng chữ như cũ.
- Thân người chơi bị ẩn trong cắt cảnh. Bà Peake tan biến bằng ánh sáng + chớp sáng chứ không đổi vật liệu sang trong suốt lúc chạy, vì biến thể shader đó có thể chưa biên dịch hoặc bị lược khi build.
- **Kiểm chứng**:
  - Chơi thử Năm Ngày 86/86, 0 lỗi Console; EditMode 105/105.
  - Chụp chuỗi ảnh cả ba cắt cảnh và tự xem lại.
  - Cảnh Hết Năm Ngày và Tân Chủ Nhân được gọi trực tiếp (ban ngày), chưa qua một ván thua/nhận lời thật.

## v11 — lồng tiếng hoàn tất (2026-11-26)
- **Bà Peake**: đủ 8 câu tiếng Việt + 8 câu tiếng Anh. Dùng giọng ElevenLabs "Beatrice", `eleven_v4`, mỗi câu một chỉ dẫn cảm xúc:
  - đếm tên các em trong bóng tối, quát khẽ "Đừng chạy trong nhà", lạnh lùng về ông chủ;
  - đau đớn khi bị rọi đèn, ám ảnh lúc chuông điểm, day dứt "Tôi đã đứng đó";
  - nghẹn ngào ở đêm cuối.
- **Con quỷ**: thêm câu 0 (giấc mơ sau lần chết thứ năm), câu 1 (giả giọng Julian gọi từ trong sương) và câu 7 (về Bà Peake), mỗi câu cả tiếng Việt lẫn tiếng Anh. Con quỷ giờ đủ 8/8.
  - Câu 0 và 7 dùng giọng Romulus II.
  - Câu 1 dùng giọng "Arthur" của Julian, đọc vui quá mức, nghe không tự nhiên.
- **Lord**: đủ 14 bản. `lord_4a_en` chép từ `lord_4_en` vì câu tiếng Anh giống hệt.
- Toàn bộ giọng chế độ Năm Ngày giờ đủ **48/48 mục, mỗi mục cả tiếng Việt và tiếng Anh**. Trước đây bộ đếm ghi nhầm mẫu số là 56.
- Đã nhập bằng `ImportElevenLabs` (cắt lặng, độ to −16 dB) và gắn bằng `RefreshVoices`. Dùng khoảng 1.700 credit trong hai ngày; tài khoản còn khoảng 5.000.

## v11 — co-op 2 người, đợt 1: vào phòng, thấy nhau, chung đồng hồ (2026-11-26)
- **Package mới** (đã hỏi người dùng): Netcode for GameObjects 2.14.0 (kéo theo Unity Transport 2.7.4) và Multiplayer Play Mode 2.0.2. Đợt này kết nối bằng LAN/IP; lớp Steam để sau khi có App ID.
- **Menu**: nút "Co-op 2 người" → bảng Tạo phòng / ô địa chỉ IP + Vào phòng → chọn nhân vật.
  - Chế độ cố định Năm Ngày; ô chọn chế độ được thay bằng dòng mô tả phòng.
  - Chủ phòng lưu vào file riêng `khoahon_save_coop.json`, không đụng 3 ô lưu chơi đơn. Máy khách không ghi file lưu (`SaveSystem.OverrideFile/Suppressed`).
- **`Scripts/Net`** (namespace `Blackwood.Net`):
  - `CoopSession` giữ trạng thái phiên. `CoopRules` là logic thuần, có test: tối đa 2 người, nhân vật không trùng, khớp giao thức `BW11`.
  - `CoopBootstrap` (đặt trong BW_Main) tạo NetworkManager + UnityTransport lúc chạy, không dùng quản lý scene của Netcode.
    - Mở phòng ở UDP 7777 hoặc kết nối theo IP. Máy chủ duyệt người vào và báo lý do nếu từ chối.
    - Hết 12 giây không kết nối được thì báo lỗi; mất kết nối thì máy khách về menu.
  - `NetAvatar`: hình người chơi kia. Máy sở hữu bám theo PlayerController thật (NetworkTransform quyền chủ sở hữu) và gửi nhân vật, tốc độ đi, đèn pin bật/tắt. Máy kia thấy thân đầy đủ, hoạt cảnh đi và quầng đèn pin.
  - `CoopWorldSync`: đồng hồ năm ngày và cuốn lịch dùng chung. Máy chủ là gốc; máy khách lệch quá 2 phút game thì chỉnh theo (`FiveDaysDirector.ApplyNetClock`).
- **`BlackwoodCoopBuilder`** (menu `Blackwood/Build/Coop (prefabs + bootstrap)`, converter cũng gọi) dựng:
  - `Prefabs/Net/BW_NetAvatar.prefab`: bản sao thân civilian_girl của Player kèm PlayerLook (`followLocalCharacter = false`), renderer Alex/Evelyn ánh xạ theo đường dẫn.
  - `BW_CoopWorld.prefab` và `Data/Configs/BW_CoopConfig.asset`.
- **Thử tự động hai người trên một máy**: `Debug/CoopAutoTest` (chỉ trong Editor) chạy trong người chơi ảo của Multiplayer Play Mode.
  - Người chơi ảo tự vào phòng 127.0.0.1 bằng Alex, bật đèn pin, đi qua lại, ghi trạng thái ra `%TEMP%/bw_coop_client.txt`.
  - Kết quả đã kiểm:
    - kết nối thành công, chủ phòng thấy 2 người;
    - mỗi bên thấy đúng nhân vật của người kia (Evelyn / thân 3D Alex);
    - vị trí, hoạt cảnh đi và quầng đèn pin đồng bộ (ảnh chụp từ máy chủ);
    - đồng hồ hai bên lệch ≤ 2,3 phút game.
- **Chưa làm (đợt 2–3)**:
  - Quái chỉ săn người chơi máy chủ; mỗi máy đang tự chạy hai con quái riêng.
  - Chết mới tỉnh ở giường và chưa có luật "cả hai chết mới thua đêm".
  - Đồ, manh mối và món khắc chế chưa dùng chung.
  - Ngủ để lưu, đêm cuối, kết thúc và vòng khép kín chưa đồng bộ; thành tựu "Cùng nhau" chưa có.
- EditMode 107/107 (thêm 2 test `CoopRulesTests`); chơi thử Năm Ngày chơi đơn (Alex) vẫn 86/86, 0 lỗi Console.

## v11 — co-op 2 người, đợt 2: quái, luật chết, đồ dùng chung (2026-11-26)
- **Quái dùng chung (`Net/NetMonster`, prefab `BW_NetMonster`, mỗi con một bản)**:
  - AI của Bà Peake / con quỷ chạy nguyên vẹn trên máy của người được giao. Máy đó cảm nhận, đuổi, bắt người chơi của chính nó y như chơi đơn, và gửi vị trí, hoạt cảnh, hiện/ẩn, trạng thái bận.
  - Máy kia tắt AI (`HousekeeperAI` / `DemonAI.SetRemoteControlled`, `ApplyRemote`) và cho quái bám theo.
  - Máy chủ giao quái cho người ở gần nhất trong vùng nó săn: Bà Peake là lãnh thổ trong nhà và dưới đất, con quỷ là ngoài trời.
  - Chỉ đổi khi quái đang rảnh (đi tuần) và người kia gần hơn ít nhất 4 m.
  - Quái nhanh hơn 10% ở co-op (v11 `COOP.kid_speed_bonus`).
- **Luật chết (`CoopDeathLedger`, thuần, có test)**:
  - Người bị giết tỉnh lại ở giường ngay trong đêm, không mất giờ.
  - Cả hai cùng bị giết trong một đêm thì mất đêm như chơi đơn (+2 giờ; Ác Mộng thì tới sáng), số lần chết +1.
  - Người kia nhận thông báo "vừa ngã xuống". Dòng "mất đêm" hiện ngay sau màn tỉnh dậy.
- **Trạng thái dùng chung (`SharedState` / `CoopShared`, thuần, có test)**: túi đồ, lượt món khắc chế, độ giận từng khu, tiến độ 5 em.
  - Máy khách gửi phần thay đổi so với trạng thái chung lần cuối; máy chủ cộng vào rồi phát lại toàn bộ.
  - Số đếm cộng theo chênh lệch: hai người nhặt hai can dầu thì có 2 can, cùng nhặt một xà beng thì vẫn 1, mỗi người dùng một lượt khắc chế thì trừ 2.
  - Tiến độ các em chỉ tăng (`ChildProgress.MergeFrom`). Em lên giai đoạn trên máy kia thì máy này cũng báo (`NotifyStage`).
- **Sửa lỗi do đợt 1 gây ra**: commit `9827656` đã xóa icon và model cầm tay của 5 món đồ, do chạy riêng `BlackwoodDataBuilder.Build()` để dựng bảng chữ.
  - Đã khôi phục từ commit trước.
  - Thêm menu `Blackwood/Build/1b. Text Table only` (`RebuildTextOnly`) để chỉ dựng bảng chữ.
- **Kiểm chứng hai người bằng Multiplayer Play Mode** (máy khách tự làm theo `CoopAutoTest`):
  - Máy khách "nhặt" xà beng → máy chủ có xà beng.
  - Máy khách vào dinh thự → Bà Peake chuyển sang máy khách điều khiển. Trên máy chủ, bà đi theo đúng vị trí và hoạt cảnh (ảnh chụp bà bước xuống cầu thang tầng 2).
  - Máy khách chết → tỉnh ở giường Nhà Hale, đêm chưa mất. Máy chủ chết tiếp → đồng hồ +2 giờ (930 → 1060) ở cả hai máy, số lần chết = 1, có dòng "Cả hai đã ngã xuống…".
- EditMode 113/113 (thêm 6 test `CoopSharedTests`); chơi thử Năm Ngày chơi đơn (Evelyn) vẫn 86/86, 0 lỗi Console.
- **Còn lại (đợt 3)**:
  - Ngủ để lưu / sang ngày.
  - Đêm cuối (nghi lễ, Sảnh Tế) và kết thúc cho cả hai.
  - Vòng khép kín khi thua; thành tựu "Cùng nhau".
  - Lời thoại / tiếng của Bà Peake chỉ phát ở máy đang điều khiển bà.
  - Quái chỉ săn người được giao: người kia đứng cạnh cũng không bị đuổi cho tới khi quái rảnh và đổi máy.

## v11 — co-op 2 người, đợt 3: ngủ, đêm cuối, kết thúc, tiếp tục phòng (2026-11-26)
- **Ngủ để lưu**: bấm giường ở co-op thì hỏi chủ phòng. Chỉ ngủ khi cả hai cùng ở trong 4 m quanh giường, nếu không thì báo "Cả hai phải cùng ở cạnh giường…".
  - Chủ phòng chuyển buổi và lưu file co-op; máy khách tối màn hình rồi theo đồng hồ chủ phòng.
  - Ánh sáng đổi ngay khi đồng hồ nhảy qua ngày/đêm (`ApplyNetClock`).
- **Đêm cuối (`RitualV10`)**: một người bước vào Sảnh Tế thì báo chủ phòng, chủ phòng bắt đầu nghi lễ cho cả hai (`CoopBegin`); ai ở ngoài được đưa tới lối vào.
  - Chỉ chủ phòng chọn từ chối/nhận lời; máy khách hiện "Chủ phòng đang chọn…" rồi làm theo.
  - Trận cuối chạy riêng trên mỗi máy. Ai đập vỡ Cổ Vật trước thì cả hai cùng vào cảnh kết Siêu Thoát (`CoopSmash`).
  - Bị con quỷ bắt thì tỉnh ở giường như mọi đêm.
- **Thua**: hết ngày thứ năm ở máy chủ thì máy khách cũng thua (v11: "một người ở lại tới hết ngày thứ năm thì cả hai cùng thua").
  - Mỗi máy ghi ván thua vào ghi chú vòng lặp rồi xem kết "Hết Năm Ngày". Co-op không tự tua lại ván mới.
  - Chủ phòng thoát vì ván đã kết thúc thì máy khách vẫn xem hết màn kết, không bị đá về menu.
- **Tiếp tục phòng cũ**: bảng Co-op có thêm nút này khi có file `khoahon_save_coop.json`. Chủ phòng nạp lại ván với nhân vật đã lưu; người vào sau nhận tiến độ qua đồng bộ trạng thái chung.
- **Lời Bà Peake ở máy kia**: máy đang điều khiển bà phát câu thoại thì máy kia phát lại cùng câu (`PeakeVoice.Spoke` → `NetMonster.PeakeLineRpc`). Câu lẩm bẩm đi tuần chỉ phát ở máy điều khiển.
- **Thành tựu "Cùng nhau"** (`v11_together`): phá lời nguyền ở co-op.
- **Sửa lỗi có từ trước** (gặp lúc thử): từ trong ván về menu, thanh đồ cũ và thanh thể lực vẫn hiện sau lưng menu.
  - Nguyên nhân: màn tải đặt tên canvas là "Canvas", nên menu `GameObject.Find("Canvas")` tắt nhầm màn tải thay vì thanh đồ cũ. Đã đổi tên thành `BW_LoadingCanvas`.
  - Còn lại: nền menu sau khi về từ trong ván vẫn tối hơn lúc mới khởi động.
- **Kiểm chứng hai người** (Multiplayer Play Mode):
  - Máy khách ngủ một mình bị từ chối. Chủ phòng tới cạnh giường thì cả hai sang 21:00 và file co-op được ghi; ô lưu chơi đơn không đổi.
  - Chủ phòng mở nghi lễ → cả hai được đưa vào Sảnh Tế; máy khách chờ rồi nhận lựa chọn "từ chối" và vào trận cuối.
  - Đập Cổ Vật → cả hai máy cùng vào cảnh kết, "Cùng nhau" mở.
  - Đặt đồng hồ cuối ngày 5 → cả hai cùng vào kết thua, ghi chú vòng lặp `loops=1`.
  - Nút "Tiếp tục phòng cũ" hiện khi có file lưu co-op.
  - File lưu co-op tạo ra trong lúc thử đã được xóa; PlayerPrefs đã khôi phục.
- EditMode 113/113; chơi thử chơi đơn Năm Ngày Siêu Thoát (Evelyn) 86/86 và Tân Chủ Nhân (Alex) 78/78, 0 lỗi Console.
- **Co-op còn để sau**: lớp Steam (cần App ID); co-op không tự tua lại ván khi thua; quái chỉ săn người được giao; trận cuối mỗi máy một con quỷ riêng.

## v11 — micro: phản ứng tiếng động, voice chat co-op, con quỷ nhại giọng (2026-11-26)
- Người dùng chọn 3 tính năng, bỏ "nghe lén từ khóa" vì cần mô hình nhận dạng tiếng Việt.
- Cả ba **mặc định tắt**; người chơi tự bật trong Cài đặt > Âm thanh > Micro. Bên dưới có chữ nói rõ âm thanh đi đâu.
- **Micro phản ứng tiếng động** (`Voice/MicInput`, logic thuần `MicLevel`):
  - Chỉ mở micro khi có tính năng micro đang bật và đang chơi, hoặc khi bảng Cài đặt cần hiện mức micro.
  - Đo độ to theo dBFS. Thì thầm (dưới −36 dB) thì an toàn; nói to tới la hét (−12 dB) phát tiếng động bán kính 6 → 24 m; đang trốn thì ×1,5. Loại tiếng động mới `NoiseType.Voice` (thêm ở cuối enum).
  - Ở co-op, tiếng động giọng nói được chuyển sang máy kia (`CoopWorldSync.RelayNoise`), vì quái có thể đang do máy kia điều khiển.
- **Voice chat theo khoảng cách** (`Net/NetVoice`, gắn trên `BW_NetAvatar`):
  - Chỉ gửi khi đang nói (lọc theo độ to, giữ thêm 0,35 s). Nén μ-law 20 ms/gói (`VoiceCodec`, 16 KB/s), gửi gói không đảm bảo.
  - Máy kia phát 3D tại đầu nhân vật, nghe được trong khoảng 28 m, qua bộ đệm chống giật `VoiceJitterBuffer`.
  - Ai tắt voice chat thì không gửi và không nghe.
- **Con quỷ nhại giọng đồng đội** (`MimicBank`, `MimicPlayer`): chỉ khi người nói bật "Con quỷ nhại giọng mình".
  - Máy nghe gom tối đa 6 câu dài 0,8–4 s, chỉ trong bộ nhớ, xóa khi rời phòng.
  - Đêm thứ 3 trở đi, khi người chơi ở trong sương (chỗ trước đây phát giọng Julian làm sẵn), con quỷ ghép khúc câu của đồng đội, làm méo (bão hòa, rung biên độ, chậm giọng, lọc trầm, vọng) rồi phát từ màn sương. Hướng phát ngược với chỗ đồng đội thật đang đứng, kèm phụ đề "???: (giọng … vọng ra từ màn sương…)".
  - Kho rỗng hoặc chơi đơn thì vẫn dùng giọng Julian.
- **Cài đặt**: ba dòng bật/tắt, thanh mức micro có vạch ngưỡng thì thầm (`UI/MicMeter`), chữ quyền riêng tư song ngữ. Khóa PlayerPrefs `kh_mic_noise`, `kh_voicechat`, `kh_mimic`.
- **Kiểm chứng**:
  - EditMode 117/117 (thêm 4 test `VoiceTests`).
  - Thử hai người bằng micro giả lập: máy khách "nói" 3 câu bằng tín hiệu tiêm vào `MicInput.Inject`; trong lúc thử micro thật không mở (`MicInput.SimulatedOnly`).
    - Máy chủ nhận 228 gói và phát hết bộ đệm.
    - Kho nhại gom được 3 câu.
    - Máy chủ nhận 12 tiếng động giọng nói chuyển sang (bán kính 15 m).
    - Con quỷ phát giọng Alex đã làm méo từ cách 16 m, có phụ đề.
  - Đã chụp ảnh tab Âm thanh.
  - Chưa thử với micro thật và giọng người thật.
- Chơi thử chơi đơn Năm Ngày (Evelyn) vẫn 86/86, 0 lỗi Console.

## Sửa map — đèn nằm dưới đất (2026-11-26)
- 5 đèn đường của Rosie (giữa dinh thự và Nhà Hale) trước đây dùng đèn bàn chao vải `Prop_Lamp_A` đặt thẳng xuống đất. Nay là cột gỗ 2,5 m có tay đòn chìa về phía lối đi, treo đèn lồng `wooden_lantern_01` (Poly Haven). Đèn điểm đặt trong đèn lồng (`BlackwoodChildGhostBuilder.BuildWorldFX`).
- Converter gỡ các đèn bàn gốc của map nằm ngoài trời sát mặt đất (`RemoveGroundLamps`). Đèn trên bàn/sàn trong biệt thự giữ nguyên.
- Đã dựng lại BW_Main và chụp ảnh kiểm tra 3 góc.

## Sửa nền menu tối sau khi về từ ván (2026-11-28)
- Nguyên nhân: `GameFlow.PendingMode` vẫn là `FiveDays` khi nạp lại scene để hiện menu → `FiveDaysDirector` bật ánh sáng đêm sau lưng menu.
- `GameManager.Awake`: khi nạp scene để hiện menu (`PendingStart == None`, không có save chờ nạp) thì `Mode = Classic`. `PendingMode` giữ nguyên để menu nhớ lựa chọn cũ.
- Kiểm chứng: Play, giả lập về menu từ ván Năm Ngày → `Mode = Classic`, director tắt, ảnh menu đúng như lần mở đầu, 0 lỗi Console.
