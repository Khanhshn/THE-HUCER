using UnityEngine;
using static UnityEngine.TextAnchor;

public sealed partial class Scene05Story
{
    float NewsPage()
    {
        int size=state.largePrint?22:18;
        var wine=Rgb(0xa40f1e);var muted=Rgb(0x69717c);
        Tile(new Rect(0,0,420,38),wine);
        Caption(new Rect(18,0,384,37),"HỌC ĐƯỜNG     /     ĐỜI SỐNG SINH VIÊN",14,Color.white,true,MiddleLeft);
        float y=Paragraph(20,57,380,"Nữ sinh trường H. mất tích bí ẩn sau buổi sửa đồ án",state.largePrint?32:29,Rgb(0x1d2025),true)+8;
        Caption(new Rect(20,y,195,25),"BAN HỌC ĐƯỜNG",14,Rgb(0xd34a1c),true,MiddleLeft);
        Caption(new Rect(210,y,190,25),"08:42  ·  12 tháng 12",14,muted,false,MiddleRight);
        Tile(new Rect(20,y+36,380,1),Rgb(0xe0e3e8));
        y=Paragraph(20,y+54,380,"Chiếc ống đựng bản vẽ vẫn còn trên bàn. Bên trong là một tờ giấy can trắng, dù chỉ vài tiếng trước, bạn cùng nhóm đã nhìn thấy cô gần hoàn thành bài.",size,ink,true)+18;
        Art(0,y,420,258,Picture("report"));y+=268;
        y=Paragraph(20,y,380,"Hành lang khu giảng đường, nơi bạn học nhìn thấy nữ sinh lần cuối.",15,muted)+23;
        void Body(string s){y=Paragraph(20,y,380,s,size,Rgb(0x242931))+18;}
        void Section(string s){y=Paragraph(20,y+5,380,s,size+3,ink,true)+12;}
        Body("Đã ba ngày kể từ khi một nữ sinh năm ba của trường H. mất liên lạc với gia đình. Tối hôm đó, cô ở lại giảng đường để sửa bản vẽ trước buổi nộp đồ án sáng hôm sau.");
        Section("Tin nhắn gửi lúc 23 giờ 11 phút");
        Body("Theo một bạn cùng nhóm, cả hai đã hẹn in bài ở tiệm đối diện cổng trường. Trước khi về, người bạn còn cho cô mượn một cây bút chì vì ngòi bút của cô vừa gãy.");
        Tile(new Rect(20,y,380,111),Rgb(0xfff6e7),8);
        Tile(new Rect(20,y,4,111),Rgb(0xf1a026));
        Caption(new Rect(38,y+3,340,103),"“Cậu cứ in trước đi. Tớ còn một chỗ phải tẩy đi vẽ lại.”",size+1,wine,true,MiddleLeft,true);y+=131;
        Body("Đó là tin nhắn cuối cùng người bạn nhận được. Hơn nửa giờ sau, khi tiệm in sắp đóng cửa, cô gọi lại nhiều lần nhưng không có ai nghe máy.");
        Body("Ở phòng trọ, chiếc xe đạp của nữ sinh vẫn khóa dưới sân. Bạn cùng phòng cho biết cô thường đi bộ đến trường và luôn nhắn trước nếu định thức đêm làm bài ở nhà bạn.");
        Section("Bản vẽ đã đi đâu?");
        Body("Sáng hôm sau, nhóm sinh viên đến lớp sớm tìm thấy ống đựng bản vẽ. Một bạn nhận ra ngay miếng băng dính xanh quấn quanh nắp ống. Chính bạn này đã dán giúp cô sau lần nắp bị nứt.");
        Body("“Mình cứ nghĩ bạn ấy quên đồ. Mở ra thấy tờ giấy trắng, mình còn lật đi lật lại xem có phải cầm ngược không”, người bạn kể.");
        Body("Trong những ngày tiếp theo, một số sinh viên đăng ảnh các mảnh giấy có nét vẽ kỹ thuật lên nhóm tìm đồ thất lạc của trường. Hiện chưa có căn cứ xác định chúng thuộc cùng một bản vẽ.");
        Section("Gia đình mong nhận được tin");
        Body("Gia đình đã trình báo vụ việc. Đại diện nhà trường cho biết đang phối hợp rà soát những khu vực nữ sinh có thể đã đi qua trong tối hôm ấy.");
        Body("Nếu từng gặp cô tại khu giảng đường hoặc tiệm in tối hôm đó, sinh viên có thể cung cấp thông tin trực tiếp cho phòng công tác sinh viên. Gia đình đề nghị mọi người không chia sẻ hình ảnh cá nhân và những suy đoán chưa được kiểm chứng.");
        Tile(new Rect(20,y+4,380,1),Rgb(0xe0e3e8));
        Caption(new Rect(20,y+17,380,28),"HẾT BÀI     /     HỌC ĐƯỜNG",14,muted,true,MiddleLeft);
        return y+75;
    }
}
