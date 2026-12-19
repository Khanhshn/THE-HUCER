# Cảnh 3 — Oan hồn H.

Cảnh 3 chạy tiếp trên bản đồ `Scene02_H1_Night`. Có thể vào từ Chơi mới hoặc bấm Play ở scene đêm, rời 506 và đi xuống tầng 1. Sau đoạn nhìn cửa sắt tầng 2, thử ba cửa trước theo thứ tự bất kỳ, rồi nhấn E ở cửa sau.

Bảng nhiệm vụ góc trên bên trái cập nhật theo tiến độ trong cảnh 1, 2 và 3. Khi Minh thấy thông báo cửa sau bị khóa, camera lia từ tay nắm cửa về phòng nghỉ giáo viên. Sương đen tụ trước cửa, H. xuất hiện và cửa bật mở. Sau đoạn này Minh lấy lại điều khiển và bảng hiện **CHẠY !!!**.

H. bám theo quãng đường Minh đã chạy qua sảnh, cầu thang và hành lang. Tốc độ cố định bằng 1,3 lần tốc độ đi bộ ban đầu của Minh, hiện là 2,99 m/s. Giữ Shift chỉ tăng tốc Minh. Khi H. chạm Minh, tóc bung ra và màn hình chuyển sang **Ending 2 — OAN HỒN GIẬN DỮ**. Chọn “Quay lại lựa chọn” hoặc chọn Ending 2 trong menu để chơi lại từ đầu cuộc rượt đuổi.

H. dừng ngay tại vị trí của mình khi tới cửa đầu tiên của phòng 505 từ phía sảnh tầng 5 hoặc khi đã đuổi đủ 120,67 m. Minh chạy qua cửa trước vẫn phải tiếp tục né H. Quãng đường tính theo chuyển động của H. từ lúc hiện **CHẠY !!!**. Mốc này lấy theo tuyến từ cửa phòng nghỉ giáo viên tầng 1 tới chân cầu thang chính (12,67 m), bốn lần lên tầng và ba đoạn nối (78,95 m), rồi qua hành lang tới cửa 505 (29,05 m).

Khi H. dừng, các cửa sảnh và cửa xếp mở, bảng hiện **Rời khỏi H1**. Nếu H. dừng tại cửa 505, H. vẫn có thể bắt Minh trong 5 giây đầu. Chạm H. lúc đó sẽ dẫn tới jumpscare và Ending 2. Từ giây thứ 5, H. không còn gây nguy hiểm và mờ dần trong 1,45 giây. Tạm dừng và lưu trò chơi giữ nguyên thời gian còn lại. Bước qua một trong ba lối trước, cửa sau hoặc xuống hết ba bậc cạnh cầu thang phụ để vào `Scene04`. Minh tỉnh lại trong phòng 506 lúc 22h, mở đầu [cảnh 4](Scene04.md).

Bản lưu v5 giữ vị trí H., đường đi còn lại, quãng đường đã đuổi và trạng thái thoát. Tải giữa đoạn máy sẽ phát lại đoạn đó. Vị trí chơi lại Ending 2 được lưu riêng với ba ô lưu của người chơi.

## Nguồn dựng

- `scripts/export_scene2_unity.py` xuất H1 với các cánh cửa và bản lề riêng.
- `scripts/export_scene3_ha.py` xuất Hà từ model v05 có sẵn, thêm biến dạng tóc HairSpread trên bản dùng trong game. File Blender nguồn giữ nguyên.
- `scripts/scene3_audio.py` tạo tiếng cửa bật và âm thanh jumpscare trên kênh hiệu ứng.
- Trong Unity, công cụ H1 tích hợp mô hình, vật liệu và scene 4. Bản sao trước cập nhật ở `Docs/Backups/2026-12-14-Scene03`.
