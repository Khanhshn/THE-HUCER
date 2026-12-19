# Cảnh 2 — H1 lúc 01:00

Scene Unity: `Assets/Scenes/Scene02_H1_Night.unity`.

Nhánh đúng tiến độ của cảnh 1 tự chuyển sang cảnh này khi Minh ngủ hẳn. Nhánh sai từ 3/5 câu vẫn kết thúc tại Ending 1. Khi chưa có câu hỏi thật, phần thi dùng 5 câu tạm với A đúng theo yêu cầu; cũng có thể mở scene 2 và bấm Play để duyệt riêng.

Minh tỉnh tại bàn, chớp mắt và lấy lại quyền nhìn. Nhấn E để đứng lên, WASD để đi và giữ Shift để chạy. Đèn pin nằm trong ngăn bàn Minh, sát mép phía ghế. Giữ Ctrl để cúi, nhìn vào đèn và bấm E để nhặt, sau đó bấm chuột trái để bật hoặc tắt. Lớp trống, đã gỡ bảng hướng dẫn cảnh 1. Đèn điện tắt, ánh sáng nền xanh xám đủ phân biệt bàn ghế và chi tiết ngay cả khi chưa bật đèn pin.

Trong menu Esc, chọn **Rời khỏi và không lưu** rồi xác nhận để thoát game và giữ nguyên các ô lưu. Chọn **Hủy** hoặc bấm Esc để quay lại menu tạm dừng.

Bàn và ghế luôn giữ nguyên hình dáng, kích thước và vị trí như model gốc. Chỉ đổi va chạm: khi không có người ngồi, phần ghế không chặn Minh đi vào khe bàn–ghế; mặt bàn và chân bàn vẫn có va chạm. Có người ngồi thì giữ đầy đủ va chạm chỗ ngồi đó. Quy tắc áp dụng trong cả cảnh 1 và 2; không đẩy ghế lùi hoặc kéo giãn mesh.

H1 gồm các hành lang và cầu thang nối đến sảnh tầng 1. Khi Minh xuống ngang tầng 2, đoạn máy ngắn thiết lập góc tại lan can cầu thang phụ rồi vươn ra nhìn nghiêng xuống cửa sắt đã đóng, sau đó trở lại góc nhìn Minh. Đoạn này chỉ phát một lần và có lưu tiến độ.

Sảnh chính có ba nhóm cửa phía trước và một cửa phụ phía sau. Mỗi nhóm tính một lần thử. Khi thử cửa sau sau cả ba cửa chính, Minh thấy thông báo cửa khóa rồi cảnh 3 bắt đầu ngay trong cùng bản đồ đêm. Xem `Docs/Scene03.md`.

Bản lưu phiên bản 5 giữ vị trí, balô, trạng thái đèn pin và cửa lớp, đoạn máy đã xem, các cửa ra đã thử và tiến độ rượt đuổi. Bản lưu cũ 1–4 vẫn dùng được. Bản lưu cũ ở cuối cảnh 2 bắt đầu đoạn xuất hiện của H. khi tải lại.

H1 nguồn `H1_Floor6/H1_HUCE_PS1_RETRO.blend` đã được cập nhật: cả cụm phòng x01–x04 trên sáu tầng dịch xa sảnh 6 m, chèn phòng nghỉ sâu 6 m giữa x04 và sảnh. Mỗi phòng nghỉ chỉ có cửa ra sảnh, một bàn họp với tám ghế, bàn chính/ghế đối diện, cửa thang máy không biển tên và tủ sắt tám ô có cửa riêng. Lối cửa hành lang cũ ở vị trí x04 được bịt kín.

Cảnh 2 đóng cửa phòng nghỉ và mọi phòng học khác 506. Cửa xếp sảnh chính đóng bằng cấu trúc cửa sắt cầu thang phụ; cửa kính hành lang sảnh cũng đóng. Cửa phụ sau sảnh dịch trái hai khoang kính (2,6 m), giữ nguyên kích thước và tương tác thử cửa.

Cầu thang được thay các lớp hình học chồng nhau bằng khối bậc kín, sửa hướng mặt; tường sau 506 trùng với 505 được tắt. Texture thế giới dùng mipmap, lọc bilinear/aniso 2, camera dùng MSAA 4x. Bản xuất chia mesh theo tầng và đoạn hành lang để culling được các phần ngoài góc nhìn.

Script nguồn: `scripts/update_h1_staff_rooms.py`, sau đó `scripts/export_scene2_unity.py`. Unity: `The Hucer > H1 > Apply staff rooms and visual fixes` cập nhật map hiện có. Play Mode kiểm tra phần thi, hình học ghế, chuyển cảnh, đường đi xuống tất cả nhịp thang, đèn pin, 106 nhóm cửa lớp khác, cửa phòng nghỉ và thứ tự bốn lối ra. Bản sao trước cập nhật được giữ trong `Docs/Backups/2026-12-10-H1StaffRevision` và thư mục Backups của H1 nguồn.

Đồng bộ bản Blender lưu lúc 10:00 ngày 11/12/2026: các chiếu nghỉ/sảnh cầu thang phụ sâu 3,5 m, cửa xếp chuyển về chân thang, tường kính/tường đặc và ba bậc vào đã sửa, tổng cộng 24 thùng rác tại sảnh chính/phụ trên sáu tầng. Điểm nhìn cửa xếp của đoạn máy tầng 2 lấy từ tâm cửa trong bản xuất mới; điểm vươn máy được chỉnh để nhìn dưới sàn chiếu nghỉ, không bị sàn che cửa. Bàn ghế tiếp tục giữ nguyên model; chỗ trống chỉ đổi va chạm. Bản sao Unity trước đồng bộ: `Docs/Backups/2026-12-11-H1LatestSync`. File `Assets/TheHucer/Scene02/source_export_validation.json` ghi SHA-256 nguồn dùng xuất để đối chiếu đúng phiên bản.
