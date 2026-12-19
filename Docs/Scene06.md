# Cảnh 6 · Đồ án thất lạc

Bấm E vào giường trong cảnh 5 để trở về 506, hoặc mở trực tiếp `Assets/Scenes/Scene06.unity` rồi Play. Khi mở trực tiếp, số dư mặc định là 0 VNĐ. Không cần gán thêm trong Inspector.

## Chơi

- Bấm E đứng dậy, nhìn vào tờ giấy trên bàn. Bấm chuột trái để bật hoặc tắt đèn pin. Bấm E vào cửa, đồ vật, máy bán hàng và bàn nghi thức. Giữ Ctrl để xem ngăn bàn từ phía lối đi giữa lớp. Shift để chạy.
- Bấm Tab, di chuột và nhấp trái để cầm một vật phẩm. Chọn lại để cất. Vật đang cầm xuất hiện ở góc dưới bên phải. Chuột trái khi cầm thanh sẽ ăn, khi cầm đèn pin sẽ bật hoặc tắt đèn. Mỗi thanh vừa mua sẽ được cầm ngay.
- Số dư từ cảnh 5 dùng được ở máy tầng 3 và 5. Mỗi lần mua một thanh giá 250.000 VNĐ. Loại hồi 30%, 50%, 100% có tỉ lệ tương ứng 60%, 30%, 10%. Mỗi lần ăn bỏ đúng một thanh, thể lực không vượt quá mức đầy. Nếu ba lô đầy, dùng bớt thanh trước khi mua hay nhặt thêm.
- Bút chì chỉ bán ở máy tầng 3, giá một đồng vàng hoặc 1.000.000 VNĐ. Mua xong nhìn xuống và nhấn E ở khay. Máy tầng 1 không hoạt động.
- H. xuất phát trong phòng giáo viên tầng 1. Khi cùng tầng và cách Minh tối đa 10 m, H. nhận tag **Phát hiện người chơi**, đi theo đường tới Minh, kể cả vào lớp. Khi mất điều kiện, H. quay lại tuyến tuần tra. Ở mỗi cầu thang, 40% đi lên, 40% đi xuống và 20% quay đầu. Ở tầng 1 và 6, 80% đi theo hướng cầu thang hợp lệ, 20% quay đầu.
- Khi bị bắt, Ending 2 cho phép quay lại với tiến độ thu thập đang có. H. trở về phòng giáo viên tầng 1. Tạm dừng bằng Esc để lưu và về menu.

## Vị trí cố định

Đếm từ bảng xuống cuối lớp. Mảnh giấy và thẻ nằm gần lối đi giữa, ở bộ bàn thứ ba trong dãy.

| Vật phẩm | Vị trí |
| --- | --- |
| Mảnh 1 | 508 · mặt bàn dãy 2 |
| Mảnh 2 | 404 · ngăn bàn dãy 4 |
| Mảnh 3 | 207 · ngăn bàn dãy 5 |
| Mảnh 4 | 309 · mặt bàn dãy 3 |
| Mảnh 5 | 603 · ngăn bàn dãy 2 |
| Mảnh 6 | 609 · ngăn bàn dãy 5 |
| Thẻ sinh viên | 402 · mặt bàn dãy 1 |
| Bút chì | Khay máy tầng 3 sau khi thanh toán |
| Tẩy | Thùng rác đen sảnh cầu thang phụ tầng 6 |
| Chìa 404 | Bàn riêng phòng giáo viên tầng 5 |
| Chìa 207 | Bàn riêng phòng giáo viên tầng 4 |
| Chìa 603 | Bàn riêng phòng giáo viên tầng 3 |
| Đồng vàng | Thùng rác đen sảnh cầu thang phụ tầng 2 |

Phải cầm đúng chìa phòng 207, 404 hoặc 603 rồi nhấn E tại một trong hai cửa. Cả hai lối sẽ mở và chìa biến mất. Để chìa trong ba lô hoặc cầm nhầm chìa sẽ không mở được cửa và không mất chìa. Đủ sáu mảnh, thẻ, tẩy, bút chì thì đến cặp bàn ghép ở giữa phòng 505. Nhấn E để đặt chín vật phẩm lên mặt bàn, sau đó ghép bản vẽ, đối chiếu thẻ, tẩy dấu sai và hoàn thiện bằng bút chì. Sau khi Hà trao hồ sơ, nhấp chuột hoặc nhấn Space để nhận. Rời H1 qua sảnh trước, cửa sau hoặc cổng phụ để vào cảnh 7. Xem Scene07.md.

## Phòng 505

Bàn giảng viên ở giữa bảng. Năm bàn ghế gỗ tạo thành vòng cung quanh hai bàn quay mặt vào nhau. Khoảng trống từ cửa vào phía trên bên phải dẫn đến điểm H. dừng giữa bàn giảng viên và cặp bàn nghi lễ. [Ảnh nhìn từ trên xuống](../Scene06_Review/Room505.png).

## Dựng và kiểm thử

- Nguồn bố trí là `GameAsset/H1_Item_Placement_Codex.md`. Bản đồ được xuất từ file Blender H1 bằng `scripts/export_scene2_unity.py -- --scene06`. Tùy chọn này tạo H1_Search.fbx riêng, giữ bản đồ đêm cũ cho các cảnh trước.
- `Assets/Editor/Scene06Map.cs` và `Scene06Setup.cs` tạo cảnh. Nếu sửa bản đồ, chạy `Scene06Setup.Bake` trong bản sao Unity trước khi chạy `Scene06Setup.Build`. Build ghi đè file Scene06.
- `Scene06Boundary.cs`, `Scene06Patrol.cs`, `Scene06Interface.cs` phụ trách vật phẩm, AI và giao diện. Giá thanh ở trường snackPrice của Scene06Boundary. Bản lưu phiên bản 8 đọc được tiến độ cảnh 6 từ phiên bản 7.
- Kiểm tra Play Mode tự động bằng Unity batchmode với `-executeMethod Scene01StoryChecks.Check6` trong bản sao dự án. Bài thử dùng lưu tạm và di chuyển nhanh tới các điểm kiểm tra. Chưa đo thời lượng chơi thủ công 25–40 phút.
