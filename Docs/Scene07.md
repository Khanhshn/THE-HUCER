# Cảnh 7 · Hồ sơ của Hà

## Chơi từ cảnh 6

Khi hoàn tất nghi thức ở phòng 505, H. vào lớp và hóa lại thành Hà. Sau ba câu thoại, màn hình dừng ở hai trang hồ sơ. Nhấp chuột trái hoặc nhấn Space để nhận. Bảng nhiệm vụ hướng dẫn Minh rời H1. Có thể đi qua một trong ba cửa trước, cửa sau hoặc lối cầu thang phụ. Trạng thái đã nhận hồ sơ được lưu riêng trong tiến độ nghi thức, không chiếm ô ba lô.

Mở trực tiếp `Assets/Scenes/Scene07.unity` rồi Play để xem từ đoạn tỉnh dậy. Các câu thoại chạy tự động. Nhấp chuột trái hoặc Space để qua câu. Dùng Esc để tạm dừng.

- **Báo cảnh sát**. Minh bấm 113 trên điện thoại trong game. Cuộc gọi là hoạt cảnh dùng âm thanh cục bộ. Sau cảnh bắt giữ, Nam kể lời đồn về Hà. Hồi tưởng dùng tông nâu, hành lang tầng 5 và giấy rơi. Chỉ đoạn hồi tưởng ẩn khung sắt phía trên lan can dọc hành lang tầng 5. Phần tường thấp và nắp lan can vẫn còn. Các thanh chắn hiện lại khi máy quay trở về lớp. Máy quay chuyển ra sau lớp rồi lùi xa khỏi mặt tiền H1.
- **Không báo cảnh sát**. Minh bỏ lại hồ sơ, đến lớp và bị thầy A. đuổi ra. Đêm đó, đèn phòng trọ chớp tắt và H. trở lại.

Hai kết thúc nằm ở ô 05 và 06 của menu Các ending. Ô 04 giữ nguyên. Chọn chơi lại để trở về bàn có hồ sơ, có thể đổi nhánh. Bản lưu phiên bản 8 giữ mốc tỉnh dậy, lựa chọn hoặc đầu nhánh đã chọn. Nếu lưu trong lúc Hà trao hồ sơ, tải lại sẽ xem từ đầu đoạn biến hình. Bản lưu sau khi nhận hồ sơ khôi phục nhiệm vụ ra khỏi H1.

## Tài nguyên và kiểm tra

- Lời thoại là phụ đề tiếng Việt. Lời tổng đài dùng giọng máy Microsoft An. Hai cán bộ dựng riêng trong Unity. Phòng học, lớp sinh viên, Minh, Nam và thầy A. lấy từ cảnh 1. Phòng trọ và điện thoại lấy từ cảnh 5. H1 và H. lấy từ cảnh 6.
- Cảnh dùng `Scene06Release.cs`, `FinaleFilm.cs`, `Scene07Story.cs`, `Scene07School.cs`. Dữ liệu trong `Assets/TheHucer/Resources/Finale`. Bìa hồ sơ là cùng một prefab ở cả hai cảnh.
- Nếu cần dựng lại, dùng bản sao dự án. Script Blender `GameAsset/scripts/export_scene7_ha.py` nhận đường dẫn dự án Unity sau `--`. `Scene07Setup.Build` dựng lại prefab, cảnh và ảnh gốc Still0/Still1. Script `GameAsset/scripts/scene7_papers.cjs` nhận thư mục dự án làm tham số, dùng `@resvg/resvg-js` để tạo các trang giấy, giao diện quay số và âm chuông. Tài nguyên hoàn chỉnh đã kèm sẵn.
- Bài kiểm tra Play Mode `Scene01StoryChecks.Check6` chạy từ cảnh 5 qua cả hai ending trong thư mục lưu tạm. Bài thử dùng dịch chuyển đến các mốc, tăng tốc một số đoạn và gọi trực tiếp hàm chọn nhánh. Xem `Docs/Validation/Scene07Checks.latest.txt` và `Scene07_Review`.
