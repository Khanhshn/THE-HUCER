# Cảnh 4 · 22h00 ở phòng 506

Mở `Assets/Scenes/Scene04.unity` và bấm Play để thử độc lập, hoặc đi qua một trong năm lối thoát khi H. ngừng đuổi ở cảnh 3.

Minh tỉnh ở chỗ ngồi trong lớp trống. Đèn lớp và hành lang sáng. Balô có bản vẽ và sổ tay. Cô lao công gọi từ cuối lớp. Minh quay sang, cô đổi dáng chỉ tay cho câu cuối rồi trở lại tư thế đứng.

- Bấm chuột trái khi chữ đang chạy để hiện hết câu. Bấm lại để chuyển câu.
- Khi nhiệm vụ **Đi về** hiện lên, dùng E để đứng lên, rồi E để mở một trong hai cửa lớp.
- Xuống tầng 1, qua một trong ba cửa trước, cửa sau hoặc xuống hết bậc thang bên cầu thang phụ. Cả năm lối dẫn tới [cảnh 5 trong phòng trọ của Minh](Scene05.md).
- Có thể lưu khi đang trò chuyện. Khi tải lại, câu hiện tại sẽ chạy từ đầu.

## Nguồn

Bản đồ và vị trí ngồi lấy từ `Scene02_H1_Night`. Tệp `Scene04.unity` có ánh sáng riêng và dùng chung bộ điều khiển phòng, cửa và lối ra với cảnh 2–3. Cảnh này không tạo H. và không phát đoạn phim cửa sắt tầng 2.

Mẫu cô lao công nằm trong `Characters3D/LAO_CONG_C04` ở GameAsset. Script `scripts/export_scene04_cleaner.py` xuất dáng đầu và dáng chỉ tay từ `C04_Hai_Dang_Thoai_v03.blend`, rồi đưa bộ xương về dáng đứng trong `Co_Lao_Cong_C04.blend`. Hình gốc và rig gốc được giữ nguyên.

Hàm Editor `Scene02Setup.BuildEvening` dựng lại toàn bộ Scene04 từ bản đồ H1 và FBX. Chạy trong bản sao nếu muốn giữ các chỉnh sửa thủ công trên scene hiện tại.
