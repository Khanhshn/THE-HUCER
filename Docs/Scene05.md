# Cảnh 5 · Phòng trọ của Minh

Chạy trực tiếp `Assets/Scenes/Scene05.unity` trong Unity hoặc đi qua một trong năm lối ra H1 ở cảnh 4. Minh vẫn dùng mẫu FullRig mặc áo HUCE. Lời nói của Minh hiện bằng phụ đề. Chuột trái có thể chuyển nhanh qua lời thoại.

## Cách chơi

1. Khi điện thoại hiện 11:11, giữ chuột trái và kéo lên. Màn hình chính có **Facebook**, **Halo** và **Safari**. Chỉ cuộc trò chuyện trong **Halo → Mẹ Trang** cần hoàn thành để đi ngủ. Nhóm lớp và Nam chưa mở.
2. Các tin nhắn tự hiện lần lượt. Có thể bấm vào vùng tin nhắn để đọc nhanh hơn, cuộn chuột để xem lại và bấm đáp án ở bảng lựa chọn.
3. Sau tin cuối, bấm **Tắt điện thoại** ở góc trên trái. Bấm **E** đứng dậy, di chuyển bằng WASD, nhìn vào giường và bấm **E** để ngủ. Minh sẽ tỉnh lại tại phòng 506 trong [cảnh 6](Scene06.md) với số dư đã nhận.
4. Esc tạm dừng và mở menu lưu. Tải lại sẽ khôi phục ứng dụng đang đọc, vị trí cuộn, bộ lọc, cỡ chữ, đoạn chat, số dư hoặc vị trí đang đi. Đoạn phim đang dở chạy lại từ đầu nhịp máy tương ứng.

## Đọc trên điện thoại

- **Facebook** mở nhóm Sinh viên trường H. Chọn **Đồ thất lạc** để lọc 13 bài tìm đồ trong 18 bài đăng. Ảnh chụp tại H1 và bình luận giúp tìm thẻ, sáu mảnh bản vẽ, ba chìa khóa, đồng xu, bút chì và cục tẩy. Nhấn **Tất cả** để xem lại các bài vui. Có thể bấm thích bài viết.
- **Safari** mở bài “Nữ sinh trường H. mất tích bí ẩn sau buổi sửa đồ án” của trang tin hư cấu Kênh24. Bấm **A+ Phóng** hoặc **A− Thu** để đổi cỡ chữ.
- Đặt trỏ chuột trên màn hình điện thoại, lăn chuột hoặc giữ chuột trái và kéo. Bấm thanh trạng thái để trở về đầu trang. Bấm mũi tên ở trên bên trái hoặc thanh dưới cùng để về màn hình chính.
- **Halo** tạm dừng đoạn chat khi chuyển ứng dụng. Từ đoạn chat, bấm mũi tên để về danh sách hoặc thanh dưới cùng để về màn hình chính. Sau tin nhắn cuối vẫn có thể xem lại hai ứng dụng khác rồi quay về màn hình chính để tắt điện thoại.

## Các nhánh hội thoại

| Lựa chọn đầu | Trả lời tiếp | Kết quả |
| --- | --- | --- |
| con đùa | | 0 VNĐ |
| 100k | | 3.000.000 VNĐ |
| 1 triệu | | 1.000.000 VNĐ |
| 10 triệu | Con đùa | 1.000.000 VNĐ |
| 10 triệu | Con lấy làm vốn khởi nghiệp, mẹ thì biết cái gì | Ending 3 · ĂN ĐÒN |

Mục **Các ending** và nút **Quay lại lựa chọn** của Ending 3 đưa về câu hỏi thứ hai của Mẹ. Mỗi lần tải lại, game tính lại số dư từ những tin nhắn đã nhận.

## Tệp dựng

- `Assets/TheHucer/Gameplay/Scene05Story.cs` điều khiển cảnh. Các phần Messages, Phone và Actors lần lượt chứa lời thoại, giao diện và diễn hoạt rig. `Scene06Boundary.Balance` nhận số dư khi đi ngủ.
- `Scene05Reader.cs` xử lý việc đọc, cuộn và chuyển trang. `Scene05Feed.cs` và `Scene05News.cs` chứa nội dung hư cấu trong game. Ảnh nằm ở `Assets/TheHucer/Resources/PhoneReading`. Có thể tạo lại ảnh bằng Unity batchmode với `-executeMethod Scene05Snapshots.Capture -quit` trên bản sao dự án. Lệnh này mở cảnh 6 để chụp và không lưu cảnh. Chạy `node scripts/scene05_reading_art.cjs "<thư mục dự án Unity>"` từ GameAsset với `@resvg/resvg-js` để tạo lại biểu tượng và hình đại diện.
- Thư mục `Assets/TheHucer/Scene05` chứa phòng, Mẹ Trang, điện thoại, hình giao diện, âm thanh và vật liệu. Minh dùng chung FBX và vật liệu với cảnh 1. 
- Từ GameAsset, chạy Blender nền với `scripts/export_scene05.py` để xuất lại ba file Blender. Script `scripts/scene05_art.cjs` tạo đồ họa cho điện thoại và bản vẽ bằng Node.js cùng `@resvg/resvg-js`. Script `scripts/scene05_audio.py` tạo tiếng phím, tắt máy, bước chân và thông báo. `Scene05Setup.Build` dựng lại Scene05 từ các tài nguyên này và ghi đè scene. Cảnh 6 có sẵn được giữ nguyên.
- Kiểm thử bằng Unity batchmode với `-executeMethod Scene01StoryChecks.CheckRoom` trong bản sao dự án. Bài kiểm thử sử dụng thư mục lưu tạm.
