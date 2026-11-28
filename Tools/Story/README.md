# Tools/Story — nguồn dữ liệu và bộ kiểm tra kịch bản

Toàn bộ số liệu và nội dung chữ của kịch bản *Blackwood Manor — Năm Ngày ở Blackwood* nằm ở đây: 5 em, khu vực, manh mối, kỷ vật, món khắc chế, nguyện vọng, lộ trình 5 ngày, chế độ chơi, AI, nền tảng, mức đồ họa, vòng khép kín, lời thoại, asset, âm thanh, giao diện, hệ thống, dữ liệu lưu, thành tựu, trợ năng, mốc sản xuất. File Word và file JSON cho Unity đều sinh từ cùng nguồn này, nên không thể lệch nhau.

Cần Python 3.10+ và `python-docx` (`pip install python-docx`). Chạy từ thư mục này.

| Việc | Lệnh |
|---|---|
| Kiểm tra logic kịch bản | `python kb10_checks.py` |
| Kiểm thử ngược (cố tình làm sai, bộ kiểm tra phải bắt được) | `python kb10_mutation.py` |
| Xuất dữ liệu cho Unity | `python kb10_export.py ../../Docs/Blackwood/story_data_v10.json` |
| Sinh file Word | `python make_kichban_v10.py ../../Kich_Ban_Game_v10.docx` |
| Xem trước PDF thành ảnh (Windows) | `powershell -File pdf2png.ps1 -Pdf <file.pdf> -OutDir <thư mục>` |

Cấu trúc theo lớp: `kb7_*` (cốt truyện 5 em) → `kb8_*` (chế độ chơi, AI, nền tảng, đóng gói) → `kb9_*` (vòng khép kín) → `kb10_*` (5 ngày, nội dung chữ, dữ liệu sản xuất). Mỗi lớp nhập lớp trước và chạy lại toàn bộ kiểm tra của lớp trước. Bản hiện hành là **v10**; các file v7–v9 giữ lại để lớp sau dùng.

Sửa kịch bản: đổi dữ liệu trong `kb10_data.py` (hoặc lớp gốc của trường đó), chạy `kb10_checks.py` và `kb10_mutation.py` cho tới khi đạt hết, rồi mới sinh lại file Word và JSON.

Đã làm (mốc M0b, 20/11/2026): Unity đọc `Docs/Blackwood/story_data_v10.json` thành `Assets/BlackwoodManor/Data/Story/BW_StoryData.asset`.
- Menu: `Blackwood/Build/Story Data (kịch bản v10)` (`BlackwoodStoryImporter`); bước `1. Data Assets` cũng tự nhập.
- Bộ kiểm tra C#: `Scripts/Story/StoryChecks.cs` (106 kiểm tra: toàn bộ kb7 + phần có dữ liệu trong game của kb8–kb10).
- Test: `Tests/Editor/StoryDataTests.cs`, gồm 20 kiểm thử ngược và kiểm tra asset khớp mã băm file JSON.
- Kiểm tra thuần tài liệu (nền tảng, AI, đóng gói, asset, mốc) vẫn chạy bằng Python.

Quy trình sửa kịch bản: sửa `kb10_data.py` → `python kb10_checks.py` + `python kb10_mutation.py` → `python kb10_export.py ../../Docs/Blackwood/story_data_v10.json` → menu nhập trong Unity → chạy EditMode test.
