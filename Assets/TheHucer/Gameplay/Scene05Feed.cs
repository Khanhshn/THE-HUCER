using UnityEngine;
using static UnityEngine.TextAnchor;

public sealed partial class Scene05Story
{
    internal sealed class Post
    {
        public readonly string author,age,photo,body,reply,commenter;
        public readonly int reactions;
        public readonly bool clue;
        public Post(string who,string when,string image,string caption,string friend,string response,int likes,bool lost=true)
        {author=who;age=when;photo=image;body=caption;commenter=friend;reply=response;reactions=likes;clue=lost;}
    }

    // The photos use the same identifiers as the actual Scene06 pickups.
    internal static readonly Post[] Posts={
        new Post("Lê Trà My","9 phút","student_card","Đoán số nhận thẻ :)) Ai học 402 H1 chiều nay xem lại ví nhé. Mình che thông tin rồi, chính chủ nhắn riêng nha.","Bắp Rang","Bàn đầu sát lối đi giữa đúng không? Lúc dọn lớp tớ vẫn thấy nó nằm trên mặt bàn.",23),
        new Post("Mèo Thức Đêm","23 phút","gradient","Ai có tài liệu Vật lý đại cương 1 cho em xin với ạ","Đăng Khoa","Có đề năm ngoái đây. Đáp án thì hai đứa mình cùng tìm nha.",47,false),
        new Post("Phạm Khánh Linh","38 phút","drawing_01","508 H1 có ai làm rơi một góc bản vẽ không? Có đúng một chấm đỏ, tưởng giấy nháp suýt gấp máy bay.","Tuấn Minh","Mình thấy trên bàn ngay sau dãy đầu, phía lối đi giữa ấy. Để nguyên chỗ đó nhé!",16),
        new Post("Bơ Không Hạt","1 giờ","key_404","Của ai liên hệ phòng nghỉ GV tầng 5 nha. Chìa 404 nhé. Sáng nay mình tìm cả buổi, đúng là 404 Not Found.","Bình An","Để trên bàn riêng trong phòng rồi, đừng tìm ngoài hành lang như mình.",34),
        new Post("Hoàng Long","2 giờ","drawing_02","Ai vừa học 404 H1 thì check túi đựng bài đi. Tờ này có hai dấu đỏ. Lấy lại nhớ trả công mình một cốc trà đá :v","Lan Chi","Đếm từ bảng xuống dãy thứ tư. Cúi thấp nhìn vào ngăn bàn phía lối giữa mới thấy.",27),
        new Post("Gấu Ngủ Gật","3 giờ","classroom","Nhóm hẹn 7 giờ có mặt. 7 giờ 15 rồi, lớp có mình, cái quạt với lời hứa của 5 bạn còn lại.","Huy Đỗ","Tính cả cái máy chiếu là đủ nhóm thuyết trình rồi bạn.",321,false),
        new Post("Nguyễn Ngọc Anh","4 giờ","key_207","Nhặt được chìa 207. Của ai lên phòng nghỉ giáo viên tầng 4 nhận giúp mình. Không có dịch vụ ship xuống tầng 2 đâu ạ.","Quân Còi","Đã gửi ở cái bàn kê riêng. Chủ nhân lấy xong nhớ cầm trên tay, đừng đứng trước cửa nhìn nó trong ba lô =)))",19),
        new Post("Mận Hậu","5 giờ","coin","Có ai đánh rơi đồng xu vàng ở sảnh cầu thang phụ tầng 2 H1 không? Nãy nghe tiếng keng mà quay mãi mới thấy.","Nguyễn Phúc","Ngay miệng thùng rác đen ấy. Nhìn giống đồng dùng được ở máy bán hàng tầng 3 ghê.",51),
        new Post("Trung Kiên","6 giờ","drawing_03","207 H1, ai để quên mảnh giấy có ba vạch đỏ không? Em không dám mang về, đồ án của người ta quý hơn vàng.","Thảo Mai","Dãy năm từ bảng xuống, trong ngăn chứ không phải trên bàn. Vừa cúi nhặt bút nên thấy.",12),
        new Post("Cá Viên Chiên","7 giờ","machine","Máy tầng 3 bán đồ ăn 250 nghìn một thanh. Ăn xong có được cộng điểm chuyên cần không ạ?","Đức Hòa","Không, nhưng ví nhẹ đi nên chạy nhanh hơn.",604,false),
        new Post("Mai Phương","8 giờ","pencil","Máy bán hàng tầng 3 H1 trả ra bút chì thật này. Bạn nào mua xong chưa lấy thì quay lại chứ đừng bấm lần nữa.","Hà My","Máy có ô mua bút riêng. Một đồng vàng hoặc một triệu, trả xong nhìn xuống khay có chữ PUSH nhé.",112),
        new Post("Quang Duy","9 giờ","drawing_04","Gửi bạn ôm ống bản vẽ chạy khỏi 309 H1, bạn bỏ lại một phần công trình rồi này. Bốn chấm đỏ ở góc.","Dâu Tây","Mặt bàn dãy ba tính từ bảng. Tớ kê lại vào trong một tí cho khỏi bay.",29),
        new Post("Đào Hải Yến","10 giờ","key_603","Chìa 603 ai gửi quên đấy? Qua phòng nghỉ GV tầng 3 nhận nha. Mật khẩu nhận đồ là đọc đúng số phòng :))","Tú Anh","Ở bàn riêng nhé. Tầng 3, nhắc lại là tầng 3. Mình vừa leo lên tận tầng 6 xong.",48),
        new Post("Cú Đêm 97","11 giờ","gradient","Vừa mở đăng ký học phần, lớp đã khóa. Các bạn đăng ký bằng gì, bằng niềm tin à?","Bánh Bao","Bằng nút F5. Hiện tại mình cũng đang chờ phép màu.",218,false),
        new Post("Hải Đăng","12 giờ","drawing_05","Ai vẽ đến mảnh thứ năm rồi bỏ quên ở 603 H1 vậy? Em xin phép giữ nguyên hiện trường.","Khánh Ly","Ngăn bàn dãy hai, đếm từ bảng. Nhìn từ lối đi giữa thấy một mép đỏ thò ra.",14),
        new Post("Bánh Mì Pate","Hôm qua","eraser","Sảnh thang phụ tầng 6 H1. Cục tẩy xanh vàng của bạn nào đang nằm ở một vị trí rất khó hiểu.","Nam Phong","Mắc ngay khe thùng rác đen, chưa rơi hẳn vào đâu. Tẩy sạch nét chì được chứ tẩy được deadline không?",39),
        new Post("Linh Chi","Hôm qua","drawing_06","609 H1 có tờ bản vẽ bị xé, góc giấy đủ sáu chấm. Bạn nào đăng tìm mấy mảnh còn lại vào nhận hàng ạ.","Vũ Dũng","Dãy thứ năm ấy. Cúi xuống nhìn trong ngăn bàn sát lối giữa, đứng thẳng là đi qua luôn.",67),
        new Post("Kiến Con","Hôm qua","hall","Mấy đứa bảo gặp nhau ngay sảnh H1. Một đứa ở cửa trước, một đứa ở cửa sau, mình thì đang ở tầng năm. Nhóm mình rất giỏi chia việc.","Minh Châu","Đề nghị lần sau hẹn luôn tọa độ và cao độ.",152,false)
    };
    readonly float[] reactionTop=new float[Posts.Length];
    readonly bool[] liked=new bool[Posts.Length];

    void TapPost(float y)
    {
        for(int i=0;i<Posts.Length;i++)
            if(reactionTop[i]>=0 && y>=reactionTop[i] && y<reactionTop[i]+42)
            {liked[i]=!liked[i];readerDirty=true;return;}
    }
    float FeedPage()
    {
        var dark=Rgb(0x242526);var light=Rgb(0xe9ebef);var soft=Rgb(0xb8bdc4);
        var chip=Rgb(0x393b3e);var blue=Rgb(0x73b6ff);
        Art(0,0,420,166,Picture("cover"));
        Tile(new Rect(0,166,420,174),dark);
        Caption(new Rect(15,173,392,44),"Sinh viên trường H.",29,light,true,MiddleLeft);
        Art(14,222,20,20,Picture("world"));
        Caption(new Rect(40,215,361,34),"Công khai  ·  51,9K thành viên",17,soft,false,MiddleLeft);
        Tile(new Rect(15,254,390,1),Rgb(0x45474a));
        Caption(new Rect(16,264,357,34),state.lostOnly?"Đồ thất lạc":"Phù hợp nhất",21,light,true,MiddleLeft);
        Caption(new Rect(16,299,392,30),state.lostOnly?"13 bài có ảnh  ·  Tòa H1":"Bài đăng gần đây  ·  Kéo lên để xem thêm",15,soft,false,MiddleLeft);
        float y=340;
        for(int i=0;i<Posts.Length;i++)
        {
            reactionTop[i]=-1;
            var post=Posts[i];
            if(state.lostOnly && !post.clue)continue;
            float top=y;
            var bg=Take(shapes,ref usedShapes,new Rect(0,y,420,1));
            bg.Show(null,dark,0);
            Art(14,y+12,45,45,Picture("avatar"+i%9),23);
            Caption(new Rect(71,y+7,320,30),post.author,18,light,true,MiddleLeft);
            Caption(new Rect(71,y+33,110,23),post.age,14,soft,false,MiddleLeft);
            Art(post.age=="Hôm qua"?141:130,y+37,15,15,Picture("world"));
            for(int j=0;j<3;j++)Tile(new Rect(371+j*10,y+24,5,5),soft,3);
            y+=68;
            if(post.photo=="gradient")
            {
                Art(0,y,420,220,Picture(post.photo));
                Caption(new Rect(24,y,372,220),post.body,24,Color.white,true,MiddleCenter,true);
                y+=220;
            }
            else
            {
                y=Paragraph(14,y,389,post.body,18,light)+12;
                Art(0,y,420,258,Picture(post.photo));y+=258;
            }
            reactionTop[i]=y;
            Art(15,y+8,25,25,Picture(liked[i]?"liked":"thumb"));
            Caption(new Rect(48,y+3,85,35),(post.reactions+(liked[i]?1:0)).ToString(),16,liked[i]?blue:soft,true,MiddleLeft);
            Art(112,y+8,25,25,Picture("comment"));
            Caption(new Rect(143,y+3,120,35),"1 bình luận",15,soft,false,MiddleLeft);
            Art(358,y+10,23,23,Picture("love"));Art(377,y+10,23,23,Picture("liked"));
            y+=45;
            Tile(new Rect(14,y,389,1),Rgb(0x414346));y+=12;
            Art(14,y,34,34,Picture("avatar"+(i+4)%9),17);
            var bubble=Take(shapes,ref usedShapes,new Rect(58,y,345,1));
            bubble.Show(null,chip,16);
            Caption(new Rect(71,y+5,316,27),post.commenter,16,light,true,MiddleLeft);
            float end=Paragraph(71,y+33,317,post.reply,16,light)+10;
            Place(bubble.rectTransform,new Rect(58,y,345,end-y));
            y=end+16;
            Place(bg.rectTransform,new Rect(0,top,420,y-top));
            y+=8;
        }
        Caption(new Rect(10,y+8,400,44),"Bạn đã xem hết bài đăng",16,soft);
        return y+67;
    }
}
