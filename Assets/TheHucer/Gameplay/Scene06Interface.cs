using System;
using System.Linq;
using System.Collections;
using UnityEngine;
using static HucerSettings;

public sealed partial class Scene06Boundary
{
    public Texture2D plan;
    GUIStyle words,heading,button;
    static readonly Color ivory=new Color32(241,237,216,255),accent=new Color32(246,201,124,255),
        panel=new Color32(11,18,25,244), dim=new Color32(148,174,181,255);
    internal static string Name(string id)
    {
        if(id.StartsWith("drawing_"))return "Mảnh bản vẽ "+id.Substring(9);
        if(id.StartsWith("key_"))return "Chìa khóa "+id.Substring(4);
        int i=Array.IndexOf(Bars,id);
        if(i>=0)return "Thanh năng lượng "+Recovery[i]+"%";
        return id=="coin"?"Đồng vàng":id=="eraser"?"Tẩy":id=="student_card"?"Thẻ sinh viên":"Bút chì";
    }
    string Hint(string id)
    {
        switch(id)
        {
            case "start":return "508 · Mảnh giấy trên bàn dãy 2, tính từ bảng.";
            case "drawing_01":return "Chìa 404 nằm trong phòng nghỉ giáo viên tầng 5.";
            case "drawing_02":return "Tìm thẻ sinh viên trên bàn đầu phòng 402.";
            case "student_card":return "Phòng 207 · Chìa ở phòng giáo viên tầng 4.";
            case "drawing_03":return "Thùng rác ở sảnh cầu thang phụ tầng 2 có một đồng vàng.";
            case "coin":return "Đổi đồng vàng lấy bút chì ở máy bán hàng tầng 3.";
            case "tray":return "Lấy bút chì trong khay máy tầng 3.";
            case "pencil":return "Phòng 309 · Xem mặt bàn dãy 3.";
            case "drawing_04":return "Hai mảnh ở 603 và 609. Chìa 603 ở phòng giáo viên tầng 3.";
            case "drawing_05":return "Kiểm tra thùng rác ở sảnh cầu thang phụ tầng 6.";
            case "drawing_06":return "Khi đủ vật phẩm, hãy trở về phòng 505.";
            case "eraser":return "Phòng 609 · Ngăn bàn dãy 5.";
            case "key_404":return "404 · Giữ Ctrl, nhìn vào ngăn bàn dãy 4.";
            case "key_207":return "207 · Giữ Ctrl, nhìn vào ngăn bàn dãy 5.";
            case "key_603":return "603 · Giữ Ctrl, nhìn vào ngăn bàn dãy 2.";
            default:return "";
        }
    }
    public string Objective
    {
        get
        {
            if(Finished)return "Đã nhận hồ sơ của Hà · Rời khỏi H1 qua sảnh tầng 1 hoặc cổng phụ.";
            if(Player.Seated)return "Nhấn E để đứng lên · Đọc mẩu giấy trên bàn.";
            if(Detected)return "H. đã phát hiện bạn! Giữ Shift để chạy.";
            if(Complete)return "Đủ 9 vật phẩm · Đến hai bàn ghép giữa phòng 505.";
            if(data.paid && !Has("pencil"))return Hint("tray");
            return Collected+" / 9  ·  "+Hint(data.hint);
        }
    }
    void Styles()
    {
        if(words!=null)return;
        words=new GUIStyle{font=Resources.Load<Font>("BackpackHUD/BeVietnamPro-Regular"),wordWrap=true};
        heading=new GUIStyle(words){font=Resources.Load<Font>("BackpackHUD/BeVietnamPro-SemiBold")};
        button=new GUIStyle(heading){alignment=TextAnchor.MiddleCenter,fontSize=19};
        button.normal.textColor=ivory;
    }
    void Fill(Rect rect,Color c)
    {
        var old=GUI.color;GUI.color=c;GUI.DrawTexture(rect,Texture2D.whiteTexture);GUI.color=old;
    }
    void Write(float x,float y,float w,float h,string s,Color c,int size=19,bool bold=false,TextAnchor align=TextAnchor.MiddleLeft)
    {
        var style=bold?heading:words;style.fontSize=size;style.normal.textColor=c;style.alignment=align;
        GUI.Label(new Rect(x,y,w,h),s,style);
    }
    bool Action(float y,string label,bool enabled=true)
    {
        var r=new Rect(535,y,530,56);
        bool over=enabled && r.Contains(Event.current.mousePosition);
        Fill(r,over?new Color(.32f,.27f,.18f):new Color(.12f,.17f,.2f));
        Fill(new Rect(535,y,4,56),enabled?accent:dim);
        button.normal.textColor=enabled?ivory:dim;
        return GUI.Button(r,label,button) && enabled;
    }
    void Wallet()
    {
        Fill(new Rect(1306,26,267,60),panel);
        Fill(new Rect(1569,26,4,60),accent);
        Write(1312,26,251,60,Scene05Story.Currency(Money),accent,23,true,TextAnchor.MiddleCenter);
        Write(1306,89,267,32,"TẦNG "+Floor(transform.position)+(Has("coin")?"    /    1 ĐỒNG VÀNG":""),ivory,16,true,TextAnchor.MiddleRight);
    }
    void Store()
    {
        Fill(new Rect(0,0,1600,900),new Color(0,0,0,.58f));
        Fill(new Rect(492,147,616,604),panel);
        Write(535,174,530,40,"H1     /     MÁY BÁN HÀNG     /     TẦNG "+shop,accent,17,true);
        Write(535,238,530,46,"Thanh năng lượng",ivory,29,true);
        Write(535,287,530,56,"Mỗi thanh hồi 30%, 50% hoặc 100% thể lực.\nTỉ lệ tương ứng 60%  ·  30%  ·  10%.",dim,18);
        if(Action(358,"Mua một thanh    ·    "+Scene05Story.Currency(snackPrice))){Buy(false);return;}
        if(shop==3)
        {
            Write(535,429,530,52,data.paid?"Bút chì đã bán":"Bút chì    /    Chọn cách thanh toán",ivory,21,true);
            if(Action(491,"Dùng 1 đồng vàng",!data.paid)){Buy(true,true);return;}
            if(Action(561,"Trả 1.000.000 VNĐ",!data.paid)){Buy(true);return;}
        }
        else Write(535,449,528,104,"Máy tầng 3 có bút chì. Có thể dùng đồng vàng ở cầu thang phụ tầng 2 để mua.",ivory);
        if(Action(665,"Rời máy    ·    Esc"))ClosePanel();
    }
    internal void RitualStep()
    {
        if(!InRitual || !Complete || Player.IsPaused || HucerMainMenu.BlocksInput || data.ritual>=5)return;
        data.ritual++;Sound(data.ritual==4?5:6);
        if(data.ritual==5)StartCoroutine(Release());
    }
    void Ritual()
    {
        if(data.ritual==1 && Time.time<showTableUntil)return;
        Fill(new Rect(0,0,1600,900),new Color(.013f,.027f,.038f,.91f));
        Write(0,94,1600,54,"505    /    NGHI THỨC GIẢI THOÁT",accent,22,true,TextAnchor.MiddleCenter);
        Write(0,151,1600,72,data.ritual>=3?"Chủ nhân bản vẽ  ·  Hà":"Bản vẽ chưa hoàn thành",ivory,34,true,TextAnchor.MiddleCenter);
        if(data.ritual>=3)Write(0,222,1600,36,"THẺ SINH VIÊN    /    HUCE    ·    HÀ",accent,17,true,TextAnchor.MiddleCenter);
        bool split=data.ritual==1;
        for(int i=0;i<6;i++)
        {
            float x=800+(i%3-1)*(split?246:228)-114;
            float y=280+(i/3)*(split?166:150);
            var r=new Rect(x,y,228,150);
            Fill(new Rect(x-1,y-1,230,152),split?accent:panel);
            GUI.DrawTextureWithTexCoords(r,plan,new Rect(.077f+(i%3)*.24f,.075f+(1-i/3)*.394f,.24f,.394f));
            if(i==4)
            {
                if(data.ritual<5)Fill(new Rect(x+77,y+18,81,31),new Color(.09f,.15f,.21f));
                if(data.ritual<4)Write(x+100,y+3,55,57,"×",new Color(1,.24f,.19f),48,true);
            }
            if(split)
            {
                Fill(new Rect(x+8,y+110,36,32),panel);
                Write(x+14,y+111,39,29,"0"+(i+1),accent,16,true);
            }
        }
        string[] actions={"","Ghép sáu mảnh bản vẽ","Đối chiếu thẻ sinh viên","Tẩy ký hiệu sai","Dùng bút chì hoàn thiện bản vẽ"};
        if(Action(675,actions[data.ritual])) RitualStep();
    }
    void OnGUI()
    {
        if(data==null || Player.IsPaused || HucerMainMenu.Visible || Player.InventoryOpen ||
            night.CurrentPhase!=Scene02Story.Phase.Explore)return;
        if(film!=null){film.Draw();return;}
        Styles();
        float s=Mathf.Min(Screen.width/1600f,Screen.height/900f);
        var old=GUI.matrix;
        GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1600*s)/2,(Screen.height-900*s)/2),Quaternion.identity,Vector3.one*s);
        if(InRitual)Ritual();
        else
        {
            if(shop!=0)Store();
            Wallet();
            if(Time.time<until)
            {
                Fill(new Rect(359,754,882,80),panel);
                Write(380,754,840,80,toast,ivory,19,true,TextAnchor.MiddleCenter);
            }
        }
        GUI.matrix=old;
    }
}
