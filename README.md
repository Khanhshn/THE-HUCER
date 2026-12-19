# THE HUCER

Minh ngủ quên trong phòng 506 sau buổi chữa đồ án. Khi cậu tỉnh dậy, đồng hồ đã chỉ một giờ sáng. Tất cả các cửa ra khỏi tòa H1 đều khóa.

**THE HUCER** là game kinh dị tâm lý góc nhìn thứ nhất lấy cảm hứng từ đời sống sinh viên Trường Đại học Xây dựng Hà Nội. Khám phá các tầng của H1, tìm manh mối và giải câu đố để đưa Minh ra ngoài. Nhân vật và tình tiết trong game là hư cấu.

[Tải game cho Windows x64](https://github.com/Khanhshn/THE-HUCER/releases/latest) · [Xem mã gameplay](Assets/TheHucer/Gameplay) · [Tài liệu từng cảnh](Docs)

![Tòa H1 trong THE HUCER](Assets/TheHucer/Resources/MainMenu/01_facade.png)

## Chơi trên Windows

1. Tải tệp ZIP có tên bắt đầu bằng `THE-HUCER-Windows-x64` trong phần **Assets** của bản phát hành.
2. Giải nén toàn bộ. Giữ `TheHucer.exe`, các tệp DLL, `MonoBleedingEdge` và `TheHucer_Data` trong cùng thư mục.
3. Chạy `TheHucer.exe` và chọn **Chơi mới**. Có thể đổi giữa tiếng Việt và tiếng Anh trong menu.

| Phím | Thao tác |
| --- | --- |
| WASD và chuột | Di chuyển và nhìn quanh |
| Shift / Ctrl | Giữ để chạy / cúi |
| E | Đứng dậy, nhặt đồ hoặc tương tác |
| Chuột trái | Chuyển lời thoại hoặc bật tắt đèn pin khi đã nhặt |
| Tab | Mở ba lô |
| Esc | Tạm dừng và mở tùy chọn lưu |

Bản 0.1.0 còn dùng [năm câu hỏi mẫu](Assets/TheHucer/Resources/Scene01/OralExam.json) trong phần vấn đáp đầu game.

## Mở dự án trong Unity

Cài Unity **6000.4.7f1** và hỗ trợ Windows Standalone (Mono). Thêm thư mục gốc của repo vào Unity Hub. Đợi Unity tải các gói và nhập tài nguyên, sau đó mở [MainMenu.unity](Assets/Scenes/MainMenu.unity) và bấm **Play**.

Để xuất bản Windows, vào **File → Build Profiles**, chọn Windows x86-64, giữ danh sách cảnh trong [EditorBuildSettings](ProjectSettings/EditorBuildSettings.asset) với MainMenu đứng đầu. Chọn **Build** và lưu vào `Builds/Windows`. Khi đóng gói, kèm hai tệp ghi công bên dưới trong thư mục `Credits`.

## Tài nguyên

- [Assets/TheHucer](Assets/TheHucer) chứa mã chạy trong game, FBX, âm thanh, giao diện và vật liệu. [Assets/Editor](Assets/Editor) chứa công cụ dựng và kiểm tra cảnh.
- [GameAsset](GameAsset) chứa các bản Blender dùng cho dự án, logo SVG, kịch bản và công cụ xuất tài nguyên. Các bản Blender đã lược bỏ ảnh tham chiếu riêng và ghi chú nội bộ. Unity dùng trực tiếp các tài nguyên đã xuất trong `Assets`.
- [GameAsset/scripts](GameAsset/scripts) có các công cụ xuất theo từng cảnh. Chạy trong bản sao nếu muốn thử, vì một số script ghi đè tệp trong `Assets`. Các script đồ họa `.cjs` dùng Node.js và `@resvg/resvg-js`.

## Ghi công

- Nhạc menu **A Turn for the Worse** của Kevin MacLeod (incompetech.com), giữ nguyên bản gốc theo [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). [Thông tin bản nhạc](Assets/TheHucer/Resources/MainMenu/MusicCredit.txt).
- Phông chữ **Be Vietnam Pro** của The Be Vietnam Pro Project Authors, theo [SIL Open Font License 1.1](Assets/TheHucer/Resources/BackpackHUD/OFL.txt).
