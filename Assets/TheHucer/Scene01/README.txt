CẢNH 1 — PHÒNG 506 H1 — BẢN DỰNG TẠM ĐỂ DUYỆT
Cập nhật diễn biến: 10/12/2026.
Scene: Assets/Scenes/Scene01_H1_506.unity
Kịch bản: GameAsset/KICH_BAN_COT_TRUYEN_TAM_THOI.md, cảnh 1, 19h30.

Chọn Chơi mới từ menu chính để xem diễn biến từ đầu:
- Pan lớp: 26 NPC nền (13 nam, 13 nữ), An, Nam, Minh ngủ úp mặt trên bàn.
- Thầy An chính diện từ hông lên; thoại chữ hiện dần, chưa có giọng đọc.
- Chuột trái: hiện hết câu đang gõ; bấm tiếp để sang câu/phân cảnh.
- Góc nhìn Minh chớp mắt, ngồi dậy; Nam quay đầu nói chuyện; thầy gọi lên.
- Hết thoại: E đứng dậy. Nhìn bản vẽ/sổ tay trên bàn rồi E nhặt.
- Đứng dậy là đi được ngay; có thể nhặt bản vẽ và sổ tay sau. Chỉ cần đủ hai món khi trình bày.
- Cửa trước và sau: E lần đầu nghe cảnh cáo, E lần tiếp mở, bước ra kết thúc TRƯỢT MÔN!
- Cả bàn ghép phía cửa sổ và bàn bên cạnh đầu lớp: E trình bày. Fade sang góc nghiêng hai người,
  pan nhẹ rồi về góc nhìn Minh ngồi đối diện An. Sau đó vào phần hỏi đáp; nội dung thật đang chờ bổ sung.
- Ending 1 lưu lựa chọn trước khi mở cửa để xem lại từ thư viện kết thúc.
- Lưu game giữ giai đoạn cốt truyện, cảnh cáo cửa, cửa mở, đồ đã nhặt và trạng thái người chơi.
  Nếu lưu giữa đoạn thoại/lia máy, tải lại bắt đầu lại phân đoạn đó.

ĐIỀU KHIỂN VÀ MENU
WASD đi bộ 2.3m/s, chuột nhìn quanh, không nhảy. E tương tác trong 2.25m.
Giữ Ctrl cúi: mắt cao 0.52m, capsule 0.72m, tốc độ 1.2m/s; thả để đứng nếu đủ khoảng trống.
Giữ Shift chạy 4.2m/s, đầy stamina chạy 8 giây; ngừng chạy chờ 1 giây rồi hồi đầy trong 5 giây.
Thanh stamina hiện khi giữ Shift/chưa đầy, đầy 2 giây thì fade out 0.5 giây.
Cạn stamina phải nhả Shift trước khi chạy tiếp. Đứng yên/bị cản không tốn stamina.
Đèn pin bị ẩn trong cảnh 1, kể cả khi tải bản lưu cũ. Công tắc gần cửa trước điều khiển 6 đèn lớp.
Tab mở/đóng HUD balô vòng tròn; di chuột chọn vật phẩm, giao diện VI/EN.
Esc tạm dừng bằng khung hình đóng băng, mở con trỏ; tiếp tục/lưu về menu/lưu và thoát.
Menu chính có Chơi mới, Tiếp tục (3 ô lưu), thư viện 6 kết thúc, cài đặt và hướng dẫn.
Bản lưu TheHucer_Save01..03.json ở Application.persistentDataPath, ghi nguyên tử kèm .bak.
Lưu lỗi giữ game/menu đang mở. Trong Editor, thoát game chỉ dừng Play Mode.
Máy bán hàng tự động chưa triển khai.

ASSET VÀ BỐ TRÍ
Phòng/hành lang từ H1_HUCE_PS1_RETRO.blend, sàn z=0, 5 hàng/20 bộ bàn ghế.
Minh MINH_FullRig IvyFix v02, quần đen. Nam NAM_FullRig Hair v04 không mũ, quần xanh nhạt.
An AN_School_Rigged, vest và giày đen; vật liệu URP giữ riêng từng nhân vật.
Không chỉnh file Blender nguồn. Pose ngủ/quay đầu/ngồi điều khiển rig trực tiếp tại runtime.
Ba hàng đầu cụm cùng phía bàn giáo viên trống NPC; cụm bên kia vẫn đủ NPC.
Hai hàng đầu cụm đó ghép thành hai cặp đối diện, mép mặt bàn chạm nhau.
08_Minh_Gameplay chứa bộ điều khiển; 10_Scene01_Story chứa đạo cụ và điểm tương tác cốt truyện.
Scene01Story điều khiển phân đoạn; Scene01Door điều khiển cửa và kiểm tra bước ra ngoài.
WorldInteractable.available quy định khả dụng; Custom/onInteract nối hành vi; itemId lưu vật phẩm.

KIỂM TRA VÀ ẢNH DUYỆT
The Hucer > Scene 1 > Run story checks: kiểm tra Play Mode trong thư mục lưu tạm biệt lập.
Temp/Scene01StoryChecks.complete.txt ghi kết quả; .error.txt ghi lần kiểm tra lỗi nếu có.
Scene01_Review/Story_*.png: các mốc diễn biến. 06_Review_Cameras giữ camera duyệt gốc.
Không dùng Create classroom review để ghi đè scene đang chỉnh.
BẢN CHỈNH CẢNH 1: ngủ gục được kiểm tra lưới không xuyên mặt bàn; tự do đi trước khi nhặt đồ.
Bảng phụ sau Minh rộng 4.84m, cùng kiểu mặt bảng xanh/khung sáng/khay phấn của bảng chính, hướng dẫn WASD/chuột/E/Tab/Shift/thể lực.
Thoại và tên căn giữa, tiền tố chữ hiện dần tự mở rộng về hai phía, nền mờ 16% có viền tan dần và bóng chữ, không có khung đen.

HỎI ĐÁP VÀ NGỦ CUỐI CẢNH
Câu hỏi: Assets/TheHucer/Resources/Scene01/OralExam.json (5 câu tạm, chọn được A/B/C/D, mặc định A đúng; chờ thay nội dung thật).
Định dạng và nhánh câu chuyện: Docs/Scene01_Questions.md. Sai >=3/5: sau câu "..." của Minh, An nói "Thôi thì, hẹn cậu năm sau gặp lại tôi ở phòng này nhé." rồi chuyển Ending 1: TRƯỢT MÔN! Chơi lại bắt đầu lại phần thi. Sai 0-2: về chỗ trực tiếp.
E tại ghế Minh: ngồi, chớp mắt, thấy Nam cãi bằng động tác rồi mở cửa trước bỏ về, Minh ngủ hẳn rồi tự chuyển cảnh 2 lúc 01:00. Xem Docs/Scene02.md.
Bố trí cuối lớp: bỏ hàng R2 nguồn, đẩy hàng R1 lên 1.38m; đi được ngang phía sau các bàn.
Bản vẽ thầy đặt theo mặt bàn thực tế. Chữ hướng dẫn WorldText dùng ZTest LEqual, không xuyên tường.
Bảng nhiệm vụ ở góc trên bên trái cập nhật theo từng bước. Bản lưu phiên bản 5 giữ tiến độ đáp án và cảnh 2–3, hỗ trợ bản lưu 1–4. Bàn ghế luôn giữ nguyên model/vị trí. Chỗ trống chỉ đổi va chạm để đi vào khe. Xem Docs/Scene03.md về cuộc rượt đuổi và Ending 2.
