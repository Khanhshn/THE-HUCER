# Bộ câu hỏi cảnh 1

File đang gắn vào cảnh: `Assets/TheHucer/Resources/Scene01/OralExam.json`.
Hiện có 5 câu tạm để chơi thử: nội dung ghi rõ sẽ bổ sung sau, bốn lựa chọn A/B/C/D đều bấm được và đáp án đúng mặc định là A. Nền chọn đáp án được làm tối hơn để dễ đọc.

Khi có nội dung thật, bộ dữ liệu cần `id` và đúng 5 phần tử trong `questions`. Mỗi phần tử có dạng:

```json
{
  "prompt": "Nội dung câu hỏi",
  "choices": ["Đáp án A", "Đáp án B", "Đáp án C", "Đáp án D"],
  "correctIndex": 0
}
```

`correctIndex`: 0 = A, 1 = B, 2 = C, 3 = D. Có thể thêm `promptEn` và `choicesEn` cho tiếng Anh.
Đổi `id` khi thay bộ câu hỏi để các lượt thi đang lưu bắt đầu lại với bộ mới.

Thầy đọc chữ hiện dần. Chữ tự hiện xong thì mở đáp án sau 1 giây; chuột trái lần đầu hiện hết, lần tiếp mở đáp án ngay.
Mỗi câu chỉ nhận một lựa chọn. Sau đủ 5 câu, sai từ 3 câu trở lên phát lời thoại phê bình đã chốt. Sau câu “...” của Minh, An nói “Thôi thì, hẹn cậu năm sau gặp lại tôi ở phòng này nhé.” rồi chuyển thẳng sang Ending 1: TRƯỢT MÔN! Chơi lại từ ending này bắt đầu lại phần thi với đáp án trống.
Nếu Minh đúng từ 3/5 câu, thầy An nói “Thôi được rồi, cậu còn một tuần để làm lại tất cả từ đầu”, sau đó là “Chúc cậu may mắn”. Khi kết thúc lời thoại, người chơi lấy lại điều khiển và thấy nhiệm vụ **Về chỗ của Minh và nhấn E để ngồi xuống**. Nam lên đối chất bằng động tác, chưa có lời thoại, rồi mở cửa trước bỏ về.
Nhánh về chỗ tự chuyển sang cảnh 2 sau khi Minh ngủ hẳn; nhánh trượt vẫn kết thúc ngay ở Ending 1.

Lưu game phiên bản 5 giữ đáp án đã chọn, phân đoạn hiện tại và tiến độ cảnh 2–3. Bản lưu cũ phiên bản 1–4 tiếp tục được hỗ trợ. Lưu giữa thoại hoặc đoạn ngủ sẽ bắt đầu lại phân đoạn đó khi tải.
Bản lưu phiên bản 2 được bổ sung tương tác ghế và sửa vị trí cũ theo bố trí bàn mới.
Bộ câu tạm đang nằm trong file trên. Các bộ dữ liệu dùng kiểm tra tự động chỉ được tạo trong Play Mode bởi script Editor; không ghi đè file này.
