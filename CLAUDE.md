@GEMINI.md

# Quy ước bổ sung cho Claude Code — dự án "Lời Nguyền Khóa Hồn"

Tài liệu gốc: **kịch bản v11** `Docs/Blackwood/Kich_Ban_Game_v11.docx` + danh sách model `Docs/Blackwood/Model_List_v11.docx` (nguồn dữ liệu `Tools/Story/kb11_*.py`, JSON `Docs/Blackwood/story_data_v11.json`; v10 ở `Kich_Ban_Game_v10.docx`, `PLAN_v10.md`) — thay cốt truyện cũ; `Docs/Blackwood/GDD_Blackwood_v2.md` (cốt truyện cũ), `Docs/Blackwood/PROMPT_ClaudeCode_Blackwood.md` (đặc tả kỹ thuật), `Docs/Blackwood/PLAN.md` (kế hoạch đã duyệt). Quy trình MCP chi tiết: `.agents/skills/unity-mcp-workflow/SKILL.md`.

## Thứ tự ưu tiên
Yêu cầu trực tiếp trong chat → `GEMINI.md` + skill unity-mcp-workflow → PROMPT → GDD. Mâu thuẫn về cốt truyện thì theo GDD; về kỹ thuật/số liệu thì theo PROMPT.

## Quy trình
- Làm theo từng Phase trong PROMPT mục 9. Hết mỗi Phase: commit, cập nhật `Docs/Blackwood/CHANGELOG.md`, báo cáo theo mẫu mục 11, rồi **dừng chờ duyệt**.
- Bước "`view_file` ảnh" trong GEMINI.md: trong Claude Code dùng tool **Read** để mở file PNG.
- Ảnh kiểm tra lưu vào `Temp/Blackwood/` (không commit).
- Chụp ảnh khi không Play: `manage_camera` action `screenshot` với `view_position`/`view_target`. Khi Play: `MCPVisionCapture.Capture("Temp/Blackwood/x.png")`.
  - Khi đang ở menu (camera `BW_MenuCamera`), cả `manage_camera` lẫn `MCPVisionCapture` đều chụp nhầm camera người chơi đang tắt. Dùng `ScreenCapture.CaptureScreenshot("Temp/Blackwood/x.png")` (ảnh màn hình thật có UI) hoặc dựng camera tạm + `Camera.Render()` vào RenderTexture.
- Kiểm tra font/UI mà không đụng scene đang mở: dựng `EditorSceneManager.NewPreviewScene()`, render camera vào RenderTexture rồi ghi PNG.

## Không được làm
- Không sửa các scene gốc trong `Assets/BlackwoodManor/Scenes/Source/` (`MapKinhDi*.unity`, `SampleScene.unity`) và scene demo của asset pack. Không **lưu** scene MapKinhDi đang mở, kể cả khi nó đang dirty.
- Không sửa `Scripts/Ghost/GhostAI.cs`, không sửa IK/pose/offset/light của Slot 1 (Flashlight). Radar (Slot 2 cũ) đã gỡ khỏi thanh đồ — người dùng cho phép sửa thoải mái (2026-11-17).
- Không sửa nội dung file trong asset pack bên thứ ba: mọi thứ trong `Assets/ThirdParty/` (`Flooded_Grounds`, `Abandoned_Asylum`, `ZNS3D`, `civilian_girl`, `FpsHorrorKit`), cùng `Assets/TextMesh Pro`, `Assets/Plugins`. Cần biến thể thì tạo Prefab Variant/material trong `Assets/BlackwoodManor/`.
  - Lưu ý: gọi `HasCharacters(..., searchFallbacks: true)` hoặc dùng font LiberationSans với ký tự lạ sẽ làm Unity tự ghi vào `LiberationSans SDF - Fallback.asset`. Nếu `git status` thấy file này bị sửa thì `git checkout` lại.
- Không đổi Asset Serialization, render pipeline, phiên bản package, Input System backend khi chưa hỏi.
- Không xóa asset hiện có, không push, không merge.

## Thư mục & code
- **Cấu trúc thống nhất (từ 2026-11-17):** `Assets/` chỉ còn `BlackwoodManor/` (toàn bộ code + asset của game, kể cả script cũ `Scripts/Player|Inventory|Ghost|Audio`, công cụ cũ ở `Editor/Setup/`, scene gốc ở `Scenes/Source/`), `ThirdParty/` (asset pack), `Plugins/`, `TextMesh Pro/`, `Resources/DOTweenSettings.asset`. Tiền tố asset `BW_`, lớp/namespace `Blackwood*` (script cũ: `Blackwood.Inventory`, `Blackwood.PlayerAudio`, `Blackwood.Lighting`; `PlayerController`, `GhostAI`… vẫn ở global namespace). Khóa PlayerPrefs `kh_*` và file lưu `khoahon_save_*.json` giữ nguyên để không mất dữ liệu người chơi. Di chuyển/đổi tên asset luôn dùng `AssetDatabase.MoveAsset`/`RenameAsset` (giữ GUID) và khóa reload bằng `EditorApplication.LockReloadAssemblies()` trong lúc sửa code đi kèm.
- Mọi thứ mới nằm trong `Assets/BlackwoodManor/` (Scenes, Scripts/<Core|Interaction|Items|Notebook|Puzzles|AI|Sanity|Narrative|Sequences|Debug>, Data, Prefabs, Materials, Audio, Timelines, Fonts, Textures).
- Namespace `Blackwood.<Folder>`. Tên class/biến tiếng Anh; comment và tooltip tiếng Việt.
- Code gameplay để trong **Assembly-CSharp** (không asmdef) vì cần gọi `PlayerController` (global namespace) và `Blackwood.Inventory`. Project hiện không có asmdef nào ngoài package.
- Logic thuần (StoryFlags, LotusAltar check, SafeCode, FSM transition table) viết thành class C# không phụ thuộc MonoBehaviour để test được.
- EditMode test (đã chốt ở Phase 1): đặt trong `Assets/BlackwoodManor/Tests/Editor/` (thuộc Assembly-CSharp-Editor, tự thấy Assembly-CSharp và NUnit — **không cần asmdef**). Chạy bằng MCP `run_tests` mode `EditMode`, `group_names: ["Blackwood.Tests"]`.
- Mỗi ScriptableObject/MonoBehaviour phải nằm trong file `.cs` cùng tên class (Unity yêu cầu).
- Sau khi tạo/xóa file `.cs` từ bên ngoài Unity: gọi `AssetDatabase.ImportAsset(path, ForceUpdate)` cho từng file mới rồi `CompilationPipeline.RequestScriptCompilation()`. Nếu Console báo `CS2001 ... could not be found` (Unity còn nhớ file đã xóa) hoặc file mới không vào danh sách biên dịch: tạo lại file trống rồi xóa bằng `AssetDatabase.DeleteAsset`, hoặc `AssetDatabase.MoveAsset` file mới sang thư mục khác. Kiểm tra bằng `CompilationPipeline.GetAssemblies(...).sourceFiles`.
- **Scene chính (Hướng B):** `BW_Main` = bản sao MapKinhDi. Dựng lại toàn bộ bằng menu `Blackwood/Build/3. Convert MapKinhDi → BW_Main (Hướng B)` (`BlackwoodVillaConverter`). Lệnh này ghi đè BW_Main, nên mọi chỉnh sửa scene phải nằm trong công cụ, không sửa tay trong BW_Main.
- Greybox cũ: `BW_Greybox.unity` (chỉ để tham khảo). Dữ liệu: `Blackwood/Build/1. Data Assets`.
- Blender: `"C:/Program Files/Blender Foundation/Blender 5.2/blender.exe" --background --factory-startup --python Tools/Blender/props_common.py -- "D:/refactored-adventure/Tools/Blender/out" [TênModel...] [--preview|--icons]`. Converter tự nhập FBX từ `Tools/Blender/out`.
- Bake NavMesh trong Editor ngay sau khi vừa tạo collider: phải gọi `Physics.SyncTransforms()` trước `BuildNavMesh()`, nếu không collider mới bị bỏ qua.
- Ghi nhiều thuộc tính bằng 2 `SerializedObject` trên cùng một object: Apply cái thứ nhất trước rồi mới set mảng bằng cái thứ hai, nếu không sẽ bị ghi đè.
- Ảnh PNG nhập làm Sprite: đặt `spriteImportMode = Single` (Unity 6 mặc định Multiple, khi đó không có sub-asset Sprite).
- Khi test Play qua MCP: đặt `PlayerController.mouseSensitivity = 0` ở runtime (chuột thật của người dùng làm lệch camera). Tự đi bộ kiểm tra đường: `Blackwood.DebugTools.BlackwoodAutoWalker.Begin(points, straight)`.
- Text hiển thị cho người chơi đặt trong ScriptableObject ở `Assets/BlackwoodManor/Data/`, không hardcode.
- Dữ liệu kịch bản v10: `Data/Story/BW_StoryData.asset` (`Blackwood.Story.StoryData`), nhập từ JSON bằng `BlackwoodStoryImporter` — không sửa tay asset; sửa `Tools/Story/kb10_data.py` rồi xuất JSON + nhập lại (xem `Tools/Story/README.md`). Bộ kiểm tra `StoryChecks` + `StoryDataTests` (test fail nếu asset lệch mã băm JSON). Chạy Python của Tools/Story không dùng cờ `-I` (các lớp kb* nhập lẫn nhau).
- **Chế độ Năm Ngày (v10):** `GameFlow.PendingMode`/`GameManager.Mode` (`Classic` | `FiveDays`). `Cycle/FiveDaysDirector` (đồng hồ, ánh sáng, giường `SleepBed`, lịch `CycleCalendar`, tỉnh dậy sau khi chết — có cờ `waking` chống chạy chồng) dựng bằng `BlackwoodCycleBuilder`; ở chế độ Classic nó tự ẩn `BW_Children` + lịch. Hồn ma trẻ con: `ChildGhostAI` (dùng `HousekeeperBrain`, khung khu vực + `ChildGhostConfig` trong `Data/Configs/BW_ChildGhost_<Tên>.asset`), đạo cụ/manh mối `StoryClueSpot` (chữ lấy từ `BW_StoryData`), dựng bằng `BlackwoodChildGhostBuilder` (converter gọi sau CycleBuilder). Model trẻ: ảnh → TRELLIS.2 → `Tools/Blender/child_body.py -- <glb> <Tên>` → `BW_Child_<Tên>.fbx` (bind = tư thế tay đã khớp; Unity lấy bindpose theo FBX).
  - `GB.Box(parent, …)` đặt vị trí **theo cha** — đặt đạo cụ theo tọa độ thế giới thì dùng helper `BoxW` trong ChildGhostBuilder.
  - Đợt 4 (5 em + đêm cuối): `ChildGhostAI` dùng `ChildZone` (hộp gộp/trừ) + `ChildGhostConfig` (luật tầng, khắc chế Stun/Vanish, hóa giải AtGhost/AtSpot, `resolveDelay`, `rushOnChime`…; các luật này builder ép lại mỗi lần dựng, số cân chỉnh chỉ đặt lúc tạo asset). Annie riêng ở `AnnieFogGame` (đọc `FogBoundary.CurrentDistance`). `StoryClueSpot` có nhiều `Action`, hành động đầu tiên làm được thì thắng. Túi đồ `CycleInventory` (khóa `crowbar/lantern/oil/bottle_*/boards_open`). Đêm cuối: `SealsAndChains`, `RitualV10`, `ArtifactTarget`; chiến dịch cũ `RitualSequence` tự bỏ qua ở Năm Ngày. Nội dung chỉ của chiến dịch cũ do `BlackwoodChildGhostBuilder.ClassicOnly()` liệt kê → `FiveDaysDirector.classicOnly`.
  - Bố cục (đo trên ảnh chụp từ trên cao): cổng hàng rào dinh thự (82, z −9,4), đường ở z ≈ −36, Nhà Hale x 65..111 z −50..−92 (cửa chính phía bắc), khu ngầm sàn y ≈ 1 (cầu thang Nhà Hale đổ xuống ở x 82,7 z −77). NavMesh (`BakeNavMesh`) phủ toàn khu chơi; khu ngầm bị chia mảnh nên Toby dùng vùng liền lớn nhất.
  - Chữ kịch bản: tiếng Việt từ StoryData, tiếng Anh `BlackwoodContentStoryEn` (khóa `v10.*`) qua `StoryText`; lời kể khắc chế/giao nguyện vọng ở khóa `v10n.*` (song ngữ). Câu thoại các em đi qua `FiveDaysDirector.Say` (hàng đợi phụ đề).
  - Chơi thử tự động: menu `Blackwood/Test/Auto Playthrough - Five Days (Set Free|New Master)` (`BlackwoodPlaytestFiveDays.cs`).
  - Đạo cụ v10: `Tools/Blender/v10_props.py` → `BW10_*` (model Blender: mặt trước −Y xuất ra hướng +Z của Unity). Ảnh tham chiếu khi hết lượt ElevenLabs: `Tools/Tripo/flux_ref.py` (FLUX qua HF, tính vào hạn mức ZeroGPU chung với TRELLIS.2).
- Tham số cân chỉnh gameplay đặt trong ScriptableObject config ở `Data/Configs/` (tránh bẫy SerializedField).
- **Kịch bản v11 (thay v10 ở chế độ Năm Ngày):** hai quái, năm em là đốm sáng hiền.
  - **Bà Peake** = `BW_Housekeeper` dùng lại. `FiveDaysDirector` gọi `HousekeeperAI.EnterFiveDays(...)` với lãnh thổ (dinh thự + khu ngầm), điều kiện có mặt (đêm, chưa tới đêm cuối), hệ số tốc độ `MonsterSpeed`, và việc ghi `LastCatcher`.
    - Ban ngày bà `Dormant`: tắt agent, đưa xuống y −500.
    - Mọi lệnh `agent.isStopped` phải kiểm tra `agent.enabled && isOnNavMesh`.
    - Chiến dịch cũ (`fiveDays == false`) giữ nguyên hành vi.
  - **Con quỷ ngoài trời**: `Cycle/DemonAI` + `DemonBrain` (thuần, test `MonsterTests`), thông số `BW_DemonConfig`.
    - Khi đèn pin bật, nó thấy cả quầng sáng phía trên người chơi.
    - Né khối nhà (`indoors`) và đèn Rosie (`lamps`); trốn trong kho (`hideouts`).
    - `Ambush()` dùng khi Annie đếm xong; `LoseTrack()` dùng cho chuông bạc.
  - **Năm em**: `ChildGhostAI` giờ là đốm sáng.
    - Tên lớp và config `BW_ChildGhost_*` giữ nguyên; `counterStun` = thời gian hiện rõ, `resolveDelay` = thời gian phải ngồi cạnh.
    - Builder dựng bằng `MakeWisp`/`SpawnWisp`: lõi Lit phát sáng, hạt cộng sáng `M_WispGlow`, đèn điểm không bóng.
  - **Chữ v11**: `BlackwoodContentV11.TextV11` nạp sau `TextCycle` nên ghi đè khóa trùng; lời Bà Peake ở `StoryText.Peake`, khóa `v11.peake.*`. `demonLines[7]` là câu về Bà Peake, câu "Năm ngày…" là chỉ số 6.
- **Vòng khép kín / Ác Mộng (v11 §13)**: `Cycle/LoopMemory` (thuần, test `LoopMemoryTests`) + `LoopMemoryStore` (PlayerPrefs `kh_v11_loop`, cờ thắng `kh_v11_won` mở Ác Mộng). Thua ở chế độ Thường → `LoseRoutine` ghi nhớ rồi tải lại ván mới (không về menu). `LoopNote` ở trại Nhà Hale (builder `BuildHale`). Ác Mộng: `GameFlow.PendingNightmare` → `FiveDaysDirector.Nightmare` (dòng cuối bảng DIFFICULTY, quái ×1,15, chết = ngủ tới sáng). Chơi thử Năm Ngày tự đặt `Loops = 1` để kiểm tra ghi chú — nhớ sao lưu PlayerPrefs.
- **Model Poly Haven (CC0)**:
  - Tải: `python -I Tools/PolyHaven/ph_fetch.py <id>[:1k|2k]` → `Assets/ThirdParty/PolyHaven/<id>/`. Bản giảm lưới: `ph_optimize.py` (Blender) → `Assets/BlackwoodManor/Models/PolyHaven/<id>/`, được ưu tiên và dùng chung texture bản gốc.
  - `BlackwoodPolyHaven.ImportAll()` (menu `2c`) tạo vật liệu `Materials/PolyHaven/<id>/PH_*.mat` và mask `Textures/PolyHaven` (R kim loại, G AO, A độ nhẵn).
  - Builder đặt model bằng `PH(id, …)` / `PHOr(id, fallback, …)`: bọc trong GameObject cha, đáy vật đặt vào điểm cho trước. Không đổi scale/rotation của gốc FBX (thường có scale 100 / xoay −90°).
- Model Blender `v10_props.py`: mặt −Y của Blender xuất ra +Z Unity. Kho dụng cụ đặt `yaw + 180` để cửa nhìn về giếng; `finish()` đã đưa gốc model về gốc thế giới.
- Chụp kiểm tra không Play: `BlackwoodQuietShot.Take(new[]{ BlackwoodQuietShot.At(...)/Near(...) })` → `Temp/Blackwood/*.png`.
  - `Near` tìm theo đường dẫn; tên trùng (vd. `GrandClock`) thì dùng `At` với tọa độ.
- Unity treo vì hộp thoại (MCP báo "ping not answered", CPU đứng yên): đọc tiêu đề và nội dung hộp thoại bằng Win32 (EnumWindows + WM_GETTEXT), bấm nút bằng BM_CLICK. Không cần chụp màn hình người dùng.

- Thêm `ItemType` mới **chỉ ở cuối enum**: `Recorder, FilmCamera, Crowbar`.
- Luồng game: `GameFlow.State` (Boot → Menu → Intro → Playing ⇄ Paused). Hệ thống gameplay phải tự dừng khi `!GameFlow.IsPlaying`. Bảng Cài đặt / hộp xác nhận / menu tạm dừng nằm trên `UIKit.TopLayer` (canvas sort 95), không đặt dưới HUD (HUD bị tắt khi ở menu).
- Font Be Vietnam Pro / Noto Serif **không có** ký tự `▮ ■ █ ● → □`. Thanh/biểu tượng vẽ bằng `Image`; mũi tên viết `>`.
- Ngoại hình Mrs. Peake: lưới váy/khăn/tóc dựng bằng `Tools/Blender/housekeeper_garments.py` (chạy trong Blender đang mở qua MCP `blender_bridge run_python` hoặc chạy nền) → `Tools/Blender/out/characters/BW_HK_Garments.fbx`; `BlackwoodHousekeeperLook.Dress` gắn vào xương civilian_girl và tính lại bindpose. Xem trước nhanh không cần dựng scene: `BlackwoodHousekeeperLook.Preview(true)` → `Temp/Blackwood/hk_look_*.png`.
- Tự vệ bằng đèn pin: logic thuần ở `AI/LightExposure`, thông số ở `HousekeeperConfig` (nhóm "Chống lại bằng đèn pin"), hệ số độ khó ở `Core/Difficulty`. Chỉ đọc hướng đèn Spot của đèn pin — không sửa đèn.
- Pin: mỗi dụng cụ một loại (`Items/PowerCells`, thuần, có test): đèn pin = D, máy ghi âm = AA, điện thoại = sạc dự phòng, kính nhìn đêm = pin máy quay (`BatteryPool.CellFor`). API cũ của `BatteryPool` (`Current`, `Drain(float)`, `Add`) nghĩa là pin D. Thay pin bằng phím R (`Items/BatteryReload`); đồ nhặt pin đặt qua `Pickup.SetCell` và tự ẩn nếu nhân vật không có dụng cụ dùng loại đó. Đèn pin bật/tắt qua `FlashlightItem.SetLightStateImmediate`, chập chờn qua `SetFlicker` (không đổi trạng thái bật) — đừng gọi `SetLightStateImmediate(true)` để "khôi phục" sau chập chờn. Tốc độ hao pin ở `ToolsConfig`, được ép lại trong `BlackwoodDataBuilder`.
- Hệ thống không khí runtime (giông, bụi, hiện tượng khi ma ở gần, nhạc căng thẳng, objective) gắn trong `BlackwoodHorrorBuilder.WireSystems`; clip âm thanh stereo đăng ký trong `BlackwoodAudioSynth.StereoNames`.
- Âm thanh tổng hợp: `Write` chạy `Polish` (thông cao 24 Hz, vào 1 ms/tắt 8 ms cho âm một lần, trần độ to `LoudCap` cho stinger) rồi `Master`. Soát lại bằng script đo LUFS + ảnh phổ (`Temp/Blackwood/audio/spec_*.png`) sau khi sửa bộ tổng hợp.
- Âm thanh ElevenLabs: file gốc `.mp3` ở `Audio/EL/Raw/<tên>.mp3` (tên trùng clip tổng hợp, vd. `sfx_jumpscare`; biến thể bước chân `hk_step_01..04`). Menu `Blackwood/Build/Audio (ElevenLabs import)` (`BlackwoodAudioSynth.ImportElevenLabs`) giải mã bằng Unity → cắt lặng, nối vòng, khớp độ to BS.1770 với bản tổng hợp cũ (giữ cân bằng âm lượng) → `Audio/EL/<tên>.wav`. Mọi công cụ nạp clip qua `BlackwoodAudioSynth.Load(tên)` (ưu tiên EL). Gói miễn phí ElevenLabs giới hạn số lượt tạo mỗi phút (chạy ≤ 8 nút rồi chờ 1 phút); ngày 2026-11-18 tài khoản miễn phí bị khóa tạo mới ("Unusual activity") — cần gói trả phí để tạo tiếp. Giọng Lord: `Audio/EL/lord_<1|2|3|4|2a|3a|4a>_<vi|en>.wav` (giọng Romulus II, `eleven_v4`), gắn qua `RitualSequence.ConfigureVoice`; còn thiếu `lord_3_en`, `lord_3a_en`, `lord_3a_vi`.
- Tripo AI (model 3D): khóa API của người dùng lưu ngoài repo ở `%USERPROFILE%/.blackwood/tripo_key` — không bao giờ ghi vào file trong repo. Kiểm tra số dư: `GET https://openapi.tripo3d.ai/v3/account/balance`.
- Vùng map: `BlackwoodVillaConverter.VisibleArea` (x −45..225, z −130..100). `TrimPlayArea` xóa vật thể map gốc nằm hẳn ngoài vùng (+30 m). Sương exp² 0,017 + camera người chơi far 170 m.
  - Ranh giới (ghi chú sửa map 19/11): vòng đỏ = `FogBoundaryConfig.playArea` (`Data/Configs/FogBoundaryConfig.asset`, x 0..150, z −110..55); ra ngoài sương dày dần + trời chìm sương + far clip rút dần (`Horror/FogBoundary`, logic thuần `FogBand` có test); ra quá `caughtAt` (28 m, vòng xanh) thì `DeathScreenManager.TriggerJumpscareSequence`. Tường `Bound_*` chỉ là lưới an toàn ở +32 m.
  - **Giữ tầng hầm map cũ** `Map/MapDuoiLongDat` (khu ngầm 2 tầng ngay dưới Nhà Hale = Villa2; theo v10 là hầm Nhà Hale + Đường Hầm Thợ Xây): `RestoreUnderground` giữ 12/100 đèn (không bóng), 4/40 probe, gỡ script chập chờn của đèn bị bỏ, `Rendering/UndergroundCulling` chỉ vẽ khi người chơi ở trong/dưới Nhà Hale; 16 cửa tĩnh → `DoorInteractable` (`ConvertUndergroundDoors`, phải unpack prefab trước khi đổi cha). Lối xuống: cầu thang Villa2 qua `OpenHaleStairwell` (khoét tấm sàn, thay đoạn tường chắn bằng xà ngang từ y 12, lan can; cầu thang B_2 hạ 0,3 m + va chạm thay bằng dốc chạm sàn ở x 81,3 vì lanh tô cửa vòm khu ngầm ở y 3,1). Cửa Nhà Hale (Villa1_Door* trong khu `InHale`) cũng chuyển thành DoorInteractable.
  - Bụi `DecoBush_*` (khối hàng rào đặc, nhìn như cục rêu) được `ReplaceHedgeLumps` thay bằng cụm `TreeCreator_Bush_A` + `CobbleRock_*`/`Rock_A` thu nhỏ (theo seed vị trí).
- Chụp chuỗi ảnh theo mốc thời gian khi Play: đăng ký `EditorApplication.update` trong `execute_code` rồi gọi `ScreenCapture.CaptureScreenshot` (mỗi lệnh MCP cách nhau vài giây nên không chụp tay kịp cảnh rượt đuổi).
- Máu/xương/xác/hậu kỳ dựng trong `BlackwoodHorrorBuilder` (gọi từ converter). Không dán quad máu lên nhân vật: nhuộm vào texture (`Soak`).
- Chất liệu đạo cụ Blender: UV chiếu hộp theo mét trong `props_common.box_uv` (`UV_DENSITY`, `UV_FIT` cho màn hình); texture PBR sinh bởi `BlackwoodPropTextures` (bảng `Specs` theo tên vật liệu — vật liệu Blender mới phải thêm một dòng `Spec`). Nhập lại model không dựng scene: `Blackwood/Build/2b. Import Blender Models`; soát nhanh: `Preview Props`.
- Vật liệu URP tạo/sửa bằng script: bật phát sáng bằng `BlackwoodMaterialUtil.Emissive` (cờ `RealtimeEmissive`) và gọi `BlackwoodMaterialUtil.Validate` cuối cùng. Unity 6 tự tắt `_EMISSION` nếu cờ GI là `None`/`EmissiveIsBlack`.
- Ngoại hình thân/tay người chơi theo nhân vật: `BlackwoodPlayerLook` (texture + vật liệu `Materials/Player`) và component `Characters/PlayerLook`. Không đụng `PlayerArmIK`.
  - Tay áo/găng 3D: `BlackwoodPlayerGarments` chép tam giác của lưới `hand_left/right` theo trọng số xương rồi đẩy ra theo pháp tuyến (giữ UV/bindpose/trọng số → khớp IK, không cần Blender), lưu ở `Models/Player`. Chúng dùng chung vật liệu da của nhân vật nên ngưỡng cắt phải trùng ngưỡng vải/da 0,5 của `ClothMask`. Găng chỉ bật khi chơi Alex (`PlayerLook.alexOnly`).
  - Thân 3D riêng của Alex (áo nỉ có mũ, ba lô, jean): model ảnh → 3D bằng TRELLIS.2 (`Tools/Tripo/trellis2_gen.py` → `alex_trellis2.glb`; bản cũ `trellis_gen.py`, HF Space `trellis-community/TRELLIS`; Tripo Studio cần gói trả phí mới xuất được) → `Tools/Blender/alex_body.py` (bỏ tấm nền, nắn tay theo đường xương chữ T, cắt tay tại nách + hạ dốc vai + bịt kín, trọng số IDW + làm mượt, **tư thế T làm bind** — không tháo tư thế bằng nghịch đảo skin vì gây nếp gãy vai; tách đầu theo mép dưới vùng da trên texture) → xem trước `alex_preview.py` → `BlackwoodAlexBody.Build` (menu `Blackwood/Build/Alex Body (3D)`, converter gọi sau Garments) gắn vào xương Player theo tên, bindpose lấy từ khung xương chữ T trong FBX. Bản nâng cấp: `Tools/Tripo/trellis2_gen.py` (TRELLIS.2, Space `microsoft/TRELLIS.2`, ZeroGPU — hạn mức khách ~2 phút/ngày; token HF miễn phí đặt ngoài repo ở `%USERPROFILE%/.blackwood/hf_token`). `PlayerLook.evelynOnly` ẩn thân/đầu gốc khi chơi Alex; tay góc nhìn thứ nhất vẫn là tay gốc + tay áo/găng.
- Test nạp file lưu: chép save sang slot trống (vd. `khoahon_save_2.json`) rồi nạp slot đó. Game tự lưu đè slot đang chơi khi chết/qua checkpoint — không thử trên save thật của người dùng.
- Chơi thử tự động (phải đang Play ở menu chính): `BlackwoodPlaytest.Start(PlayerCharacter, EndingId, extraHiding)` / `StartWalk()` hoặc menu `Blackwood/Test/...` — chạy trên slot 2, kết quả `PLAYTEST ...` trong Console + `Temp/Blackwood/playtest_report.txt`, ảnh `pt_*.png`. Kết thúc game ghi thành tích vào PlayerPrefs của Editor (registry `HKCU/Software/Unity/UnityEditor/DefaultCompany/Blackwood Manor` — sao lưu trước nếu cần giữ nguyên). Quét lỗi vặt không cần Play: `BlackwoodAudit.Run()` (khóa chữ + vật lơ lửng/lún).
- Đặt vật lên sàn/bàn trong converter: model Blender có tâm ở giữa vật → thêm tên vào danh sách `Settle` trong `FixPlacement`. Đồ nhặt nhỏ dùng model thật qua `SwapModel` (hộp `PickupBox` chỉ còn làm vùng tương tác).
- Ghi file vào `Assets` từ công cụ: `BlackwoodDataBuilder.WriteBytesIfChanged` (Windows hay khóa PNG đang mở → IOException 1224 làm converter dừng giữa chừng).
- Bóng đổ của đèn điểm/đèn chiếu do `Rendering/ShadowBudget` điều phối (atlas 4096 = 16 ô 1024 px; đèn điểm chiếm 6 ô). Đèn cần luôn có bóng thì đặt làm con của Player hoặc tăng ngân sách có tính toán.

## Font tiếng Việt (đã kiểm chứng ở Phase 0)
- UI: `Assets/BlackwoodManor/Fonts/BeVietnamPro-Regular SDF.asset` / `BeVietnamPro-SemiBold SDF.asset`.
- Tài liệu, bùa, bảng đồng: `NotoSerif-Regular SDF.asset` / `NotoSerif-Bold SDF.asset`.
- Đều là Dynamic SDF, giấy phép OFL (file `OFL_*.txt` cùng thư mục). Không dùng LiberationSans cho chữ tiếng Việt (thiếu glyph).

## Git
- Nhánh làm việc hiện tại: `Minh-Huy` (trước đây `feature/khoa-hon-v2`). Commit nhỏ theo từng hệ thống, message tiếng Anh `feat(blackwood): ...`.
