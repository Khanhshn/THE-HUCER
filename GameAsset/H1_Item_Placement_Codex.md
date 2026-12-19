# H1 Horror Puzzle — Item Placement

## 1. Bối cảnh và quy tắc
- Game kinh dị giải đố lấy bối cảnh mô phỏng tòa H1, Đại học Xây dựng Hà Nội.
- Tòa nhà có 6 tầng, mỗi tầng 9 phòng (101–609).
- Tầng 1 (101–109): không cho phép người chơi tương tác, không đặt vật phẩm.
- Tầng 2–6: khu vực khám phá; có cầu thang chính và cầu thang phụ.
- Mỗi tầng có phòng nghỉ giáo viên đối diện sảnh hành lang chính và thùng rác ở sảnh cầu thang phụ.
- Máy bán hàng tự động ở cạnh phòng giáo viên tầng 1, 3, 5; cần tiền để tương tác. Máy tầng 1 không sử dụng.
- Mỗi lớp có 5–10 dãy bàn, đánh số từ bảng giáo viên đến cuối lớp; mỗi dãy có mặt bàn và ngăn bàn.
- Phòng 506: điểm xuất phát, chỉ đặt manh mối, không đặt vật phẩm thu thập.
- Phòng 505: nơi thực hiện nghi thức giải thoát, không giấu vật phẩm; phải tiếp cận được khi hoàn thành nhiệm vụ.

## 2. Danh sách vật phẩm chính (9)

| ID đề xuất | Vật phẩm | Vị trí | Điểm tương tác | Điều kiện |
|---|---|---|---|---|
| drawing_01 | Mảnh bản vẽ 1 | 508 | Mặt bàn dãy 2 | Không khóa |
| drawing_02 | Mảnh bản vẽ 2 | 404 | Ngăn bàn dãy 4 | Chìa khóa 404 |
| drawing_03 | Mảnh bản vẽ 3 | 207 | Ngăn bàn dãy 5 | Chìa khóa 207 |
| drawing_04 | Mảnh bản vẽ 4 | 309 | Mặt bàn dãy 3 | Không khóa |
| drawing_05 | Mảnh bản vẽ 5 | 603 | Ngăn bàn dãy 2 | Chìa khóa 603 |
| drawing_06 | Mảnh bản vẽ 6 | 609 | Ngăn bàn dãy 5 | Không khóa |
| student_card | Thẻ sinh viên | 402 | Mặt bàn dãy 1 | Không khóa |
| pencil | Bút chì | Tầng 3 | Khay nhận hàng máy bán hàng | 1 đồng tiền |
| eraser | Tẩy | Tầng 6 | Thùng rác sảnh cầu thang phụ | Tương tác tự do |

## 3. Vật phẩm hỗ trợ (4)

| ID đề xuất | Vật phẩm | Vị trí | Công dụng |
|---|---|---|---|
| key_404 | Chìa khóa 404 | Phòng nghỉ giáo viên tầng 5 | Mở phòng 404 |
| key_207 | Chìa khóa 207 | Phòng nghỉ giáo viên tầng 4 | Mở phòng 207 |
| key_603 | Chìa khóa 603 | Phòng nghỉ giáo viên tầng 3 | Mở phòng 603 |
| coin | Đồng tiền | Thùng rác sảnh cầu thang phụ tầng 2 | Mua bút chì tại tầng 3 |

Ba phòng nghỉ giáo viên chứa chìa khóa phải có thể tiếp cận ngay từ đầu. Vị trí cụ thể bên trong các phòng này tùy theo bố cục scene hiện có.

## 4. Luồng gameplay tham chiếu

```text
506 (Spawn)
  -> T5: 508 (mảnh 1), phòng GV (key_404)
  -> T4: 402 (thẻ SV), 404 (mảnh 2), phòng GV (key_207)
  -> T2: 207 (mảnh 3), thùng rác (coin)
  -> T3: 309 (mảnh 4), máy bán hàng (pencil), phòng GV (key_603)
  -> T6: 603 (mảnh 5), 609 (mảnh 6), thùng rác (eraser)
  -> 505 (nghi thức)
```

Đây là lộ trình gợi ý, không ép thứ tự nhặt vật phẩm. Chỉ ràng buộc chìa khóa trước khi mở phòng và tiền trước khi mua bút chì.

## 5. Manh mối và sự kiện kinh dị

| Nơi/vật phẩm | Manh mối dẫn dắt | Sự kiện khi thu thập |
|---|---|---|
| 506 | Gợi ý bản vẽ ở phòng 508 | — |
| 508 / mảnh 1 | Gợi ý chìa khóa 404 ở phòng GV tầng 5 | Đèn hành lang nhấp nháy |
| 404 / mảnh 2 | Gợi ý thẻ sinh viên ở 402 | Tiếng kéo bàn ghế |
| 402 / thẻ SV | Gợi ý phòng 207 và chìa khóa ở phòng GV tầng 4 | Tiếng điểm danh bí ẩn |
| 207 / mảnh 3 | Gợi ý tiền trong thùng rác cầu thang phụ tầng 2 | Tiếng bước chân |
| Máy bán hàng T3 | Gợi ý dùng tiền mua bút chì | Âm thanh máy méo mó |
| 309 / mảnh 4 | Gợi ý hai mảnh cuối ở tầng 6 và chìa khóa 603 ở phòng GV tầng 3 | Bóng người thoáng qua |
| 603 / mảnh 5 | Gợi ý tẩy trong thùng rác tầng 6 | Đèn phòng vụt tắt rồi sáng lại |
| 609 / mảnh 6 | Gợi ý trở về phòng 505 | Tiếng chuông hết tiết |
| Tẩy | — | Tiếng tẩy giấy từ lớp học gần đó |

Mỗi sự kiện kinh dị chỉ kích hoạt một lần. Manh mối có thể triển khai bằng note, chữ viết hoặc UI tương tác tùy hệ thống hiện có.

## 6. Nghi thức tại phòng 505
- Điều kiện: thu thập đủ 6 mảnh bản vẽ + thẻ sinh viên + bút chì + tẩy.
- Ghép 6 mảnh thành bản vẽ hoàn chỉnh.
- Dùng thẻ sinh viên để xác định danh tính linh hồn.
- Dùng tẩy xóa chi tiết hoặc ký hiệu sai trên bản vẽ.
- Dùng bút chì hoàn thiện phần còn thiếu.
- Hoàn thành nghi thức → kích hoạt phân cảnh kết thúc.

## 7. Yêu cầu triển khai cho Codex
- Kiểm tra cấu trúc project, scene, prefab, inventory và interaction hiện có trước khi sửa. Tái sử dụng hệ thống sẵn có; không viết lại các hệ thống không liên quan.
- Bản đầu tiên dùng vị trí spawn cố định theo bảng; ID phía trên chỉ là gợi ý, ưu tiên quy ước hiện có của project.
- Thiết lập đúng trạng thái khóa phòng 404, 207, 603; các phòng chứa vật phẩm không khóa phải tiếp cận được.
- Không cho phép thu thập trùng vật phẩm; kiểm tra đúng chìa khóa và chỉ trừ tiền khi giao dịch thành công.
- Không phát sinh softlock: chìa khóa không nằm sau chính cửa mà nó mở; người chơi phải có thể thu thập đủ 9 vật phẩm chính và quay về 505.
- Giữ nguyên bố cục scene, đồ họa và gameplay ngoài phạm vi yêu cầu nếu không cần thay đổi.
- Kiểm thử luồng tham chiếu, thu thập khác thứ tự, thử mở cửa khi thiếu chìa, mua khi thiếu tiền, tương tác lặp, và điều kiện nghi thức khi thiếu/đủ đồ.
- Báo cáo các file đã sửa, thiết lập scene/Inspector còn cần làm thủ công và các lỗi hoặc giả định chưa xác minh.

**Phạm vi:** 9 vật phẩm chính + 4 vật phẩm hỗ trợ = 13 vật phẩm. Thời lượng mục tiêu 25–40 phút (cần playtest). Random Item Spawn để dành cho phiên bản sau.
