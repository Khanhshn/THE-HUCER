using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.TextAnchor;

public sealed partial class Scene05Story
{
    const float WindowHeight=743;
    RectTransform readerViewport,readerBody,scrollThumb;
    float previousOffset,scrollSpeed,lastFinger,pressAt;
    bool readerDirty,tracking,swiped;
    readonly Dictionary<string,Texture2D> phoneArt=new Dictionary<string,Texture2D>();
    internal float ScrollLimit {get;private set;}
    internal float ReaderOffset
    {
        get=>Reading==Reader.Safari?state.newsY:state.feedY;
        private set
        {
            float clamped=Mathf.Clamp(value,0,ScrollLimit);
            if(Reading==Reader.Safari)state.newsY=clamped;
            else state.feedY=clamped;
        }
    }

    Texture2D Picture(string id)
    {
        if(!phoneArt.TryGetValue(id,out var tex))
            phoneArt[id]=tex=Resources.Load<Texture2D>("PhoneReading/"+id);
        return tex;
    }
    static Color32 Rgb(uint n)=>new Color32((byte)(n>>16),(byte)(n>>8),(byte)n,255);
    void ResetReaderInput(){tracking=swiped=false;scrollSpeed=0;}
    void OpenReader(Reader app)
    {
        ResetReaderInput();
        state.reader=app;readerDirty=true;
        if(app!=Reader.None)Play(send,.3f);
    }
    void ScrollReader(Mouse mouse,Vector2 p,bool inside,bool click)
    {
        if(mouse==null)return;
        if(click && inside)
        {
            ResetReaderInput();
            if((p.y>=46 && p.y<104 && p.x<59) || p.y>=847)
            {
                OpenReader(Reader.None);return;
            }
            if(p.y>=46 && p.y<104 && p.x>293)
            {
                if(Reading==Reader.Safari)state.largePrint=!state.largePrint;
                else {state.lostOnly=!state.lostOnly;state.feedY=0;}
                readerDirty=true;return;
            }
            if(p.y<104){ReaderOffset=0;return;}
            tracking=true;lastFinger=pressAt=p.y;
        }
        if(tracking)
        {
            if(mouse.leftButton.isPressed)
            {
                float delta=lastFinger-p.y;
                swiped|=Mathf.Abs(pressAt-p.y)>5;
                if(swiped)
                {
                    ReaderOffset+=delta;
                    scrollSpeed=Mathf.Clamp(delta/Mathf.Max(Time.unscaledDeltaTime,.008f),-1950,1950);
                }
                lastFinger=p.y;
            }
            else
            {
                tracking=false;
                if(!swiped && inside && p.x<103 && Reading==Reader.Facebook)TapPost(p.y-104+ReaderOffset);
            }
            return;
        }
        float wheel=inside?mouse.scroll.ReadValue().y:0;
        if(Mathf.Abs(wheel)>.001f)
        {
            float ticks=Mathf.Abs(wheel)>=10?wheel/120:wheel;
            ReaderOffset-=Mathf.Clamp(ticks,-5,5)*95;
            scrollSpeed=0;
        }
        else if(Mathf.Abs(scrollSpeed)>9)
        {
            ReaderOffset+=scrollSpeed*Time.unscaledDeltaTime;
            scrollSpeed*=Mathf.Exp(-7.8f*Time.unscaledDeltaTime);
        }
    }
    void PositionReader()
    {
        previousOffset=ReaderOffset;
        readerBody.anchoredPosition=new Vector2(0,ReaderOffset);
        float h=Mathf.Max(38,WindowHeight*WindowHeight/(ScrollLimit+WindowHeight));
        Place(scrollThumb,new Rect(414,107+ReaderOffset/Mathf.Max(ScrollLimit,1)*(WindowHeight-h-6),3,h));
    }
    // The viewport clips both text and photos on the phone. Only its content moves on scroll.
    void RenderReader()
    {
        bool news=Reading==Reader.Safari;
        Tile(new Rect(0,0,420,906),news?Color.white:Rgb(0x161718));
        readerViewport.SetAsLastSibling();
        container=readerBody;
        float length=news?NewsPage():FeedPage();
        Place(readerBody,new Rect(0,0,420,length));
        ScrollLimit=Mathf.Max(0,length-WindowHeight);
        ReaderOffset=ReaderOffset;
        container=canvas;
        Tile(new Rect(0,0,420,104),news?Rgb(0xeda129):Rgb(0xe62646));
        Art(0,0,420,46,status);
        Art(8,52,37,37,Picture("back"));
        if(news)
        {
            Tile(new Rect(55,49,46,46),Rgb(0xb31a25),23);
            Caption(new Rect(55,47,46,46),"24",23,Color.white,true);
            Caption(new Rect(110,46,180,50),"kênh24",25,Color.white,true,MiddleLeft);
            Tile(new Rect(310,55,91,34),new Color(0,0,0,.15f),17);
            Caption(new Rect(310,53,91,36),state.largePrint?"A−  Thu":"A+  Phóng",15,Color.white,true);
        }
        else
        {
            Art(53,51,49,41,Picture("hall"),8);
            Caption(new Rect(111,46,185,49),"Sinh viên trường H.",18,Color.white,true,MiddleLeft);
            Tile(new Rect(305,54,102,35),new Color(0,0,0,.2f),18);
            Caption(new Rect(305,53,102,36),state.lostOnly?"Tất cả":"Đồ thất lạc",15,Color.white,true);
        }
        Tile(new Rect(0,846,420,60),news?Rgb(0xf1f2f5):Rgb(0x202123));
        Tile(new Rect(0,846,420,1),news?Rgb(0xd9dfe6):Rgb(0x454648));
        if(news)Art(40,856,18,18,Picture("lock"));
        else Art(31,854,23,23,Picture("home"));
        Caption(new Rect(64,847,329,35),news?"kenh24.vn    ·    Về màn hình chính":"Facebook    ·    Về màn hình chính",
                15,news?Rgb(0x424b56):Rgb(0xd3e6ff),true,MiddleLeft);
        Tile(new Rect(142,886,136,5),news?ink:Color.white,3);
        Tile(new Rect(414,107,3,45),new Color(.55f,.57f,.61f,.76f),1.5f);
        scrollThumb=shapes[usedShapes-1].rectTransform;
        PositionReader();
    }
    float Paragraph(float x,float y,float width,string text,int size,Color color,bool heavy=false)
    {
        measure.font=heavy?strongFont:normalFont;
        measure.fontSize=size;
        measure.rectTransform.sizeDelta=new Vector2(width,0);measure.text=text;
        float height=Mathf.Ceil(measure.preferredHeight)+3;
        Caption(new Rect(x,y,width,height),text,size,color,heavy,UpperLeft,true);
        return y+height;
    }
}
