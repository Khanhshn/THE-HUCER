using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

// Shared camera, dialogue and matte for the two halves of the finale.
internal sealed class FinaleFilm
{
    readonly MinhPlayerController player;
    readonly Camera lens;
    GUIStyle font,bold;
    public float black,white,blink,sepia;
    public string speaker,line,shot;
    public bool papers;
    public bool Blocked=>player.IsPaused || HucerMainMenu.Visible;
    public FinaleFilm(MinhPlayerController p){player=p;lens=p.view;}
    public void Frame(Vector3 eye,Vector3 at,float angle=54,float roll=0)
    {
        lens.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(at-eye)*Quaternion.Euler(0,0,roll));
        lens.fieldOfView=angle;
    }
    public IEnumerator Move(float seconds,Action<float> update)
    {
        float t=0;
        while(t<seconds)
        {
            if(!Blocked){update(t/seconds);t+=Time.deltaTime;}
            yield return null;
        }
        while(Blocked)yield return null;
        update(1);
    }
    public IEnumerator Say(string who,string text,Action<float> animate=null,float duration=0)
    {
        speaker=who;line=text;
        float length=duration>0?duration:Mathf.Clamp(1.35f+text.Length*.052f,2.15f,6.4f);
        for(float t=0;t<length;)
        {
            if(!Blocked)
            {
                animate?.Invoke(t/length);
                if(t>.45f && (Mouse.current?.leftButton.wasPressedThisFrame==true || Keyboard.current?.spaceKey.wasPressedThisFrame==true))break;
                t+=Time.deltaTime;
            }
            yield return null;
        }
        animate?.Invoke(1);line=speaker=null;
    }
    public static Material[] VeilMaterials(Material[] originals)
    {
        var shader=Resources.Load<Shader>("Finale/Veil");
        return originals.Select(m=>{
            var glow=new Material(shader);
            if(m.HasProperty("_BaseMap"))glow.SetTexture("_BaseMap",m.GetTexture("_BaseMap"));
            if(m.HasProperty("_BaseColor"))glow.SetColor("_BaseColor",m.GetColor("_BaseColor"));
            return glow;
        }).ToArray();
    }
    public static float Ease(float t)=>Mathf.SmoothStep(0,1,t);
    public static Transform Part(Transform root,string name)=>root.GetComponentsInChildren<Transform>(true).First(b=>b.name==name);
    public static void Aim(Transform a,Transform b,Vector3 direction)
    {
        a.rotation=Quaternion.FromToRotation(b.position-a.position,direction)*a.rotation;
    }
    static readonly Color gold=new Color32(249,205,132,255),paper=new Color32(255,248,228,255);
    static readonly Color ink=new Color(.028f,.05f,.065f,.92f);
    static void Paint(Rect rect,Color c)
    {
        var old=GUI.color;GUI.color=c;GUI.DrawTexture(rect,Texture2D.whiteTexture);GUI.color=old;
    }
    public void Caption(float y,string text,int size,bool accent=false,float x=0,float w=1600)
    {
        var style=accent?bold:font;style.fontSize=size;style.normal.textColor=accent?gold:paper;
        GUI.Label(new Rect(x,y,w,size*2.6f),text,style);
    }
    public bool Button(int y,string label)
    {
        Rect r=new Rect(513,y,574,67);
        bool hot=r.Contains(Event.current.mousePosition);
        Paint(r,hot?new Color(.36f,.26f,.14f,.98f):ink);
        Paint(new Rect(r.x,r.y,5,r.height),gold);
        bold.fontSize=24;bold.normal.textColor=hot?gold:paper;
        return GUI.Button(r,label,bold);
    }
    public void Draw(Action extra=null)
    {
        if(Blocked)return;
        if(font==null)
        {
            font=new GUIStyle{font=Resources.Load<Font>("BackpackHUD/BeVietnamPro-Regular"),alignment=TextAnchor.MiddleCenter,wordWrap=true};
            bold=new GUIStyle(font){font=Resources.Load<Font>("BackpackHUD/BeVietnamPro-SemiBold")};
        }
        var old=GUI.matrix;float s=Mathf.Min(Screen.width/1600f,Screen.height/900f);
        GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1600*s)*.5f,(Screen.height-900*s)*.5f),Quaternion.identity,Vector3.one*s);
        var full=new Rect(-Screen.width/s,-Screen.height/s,3*Screen.width/s,3*Screen.height/s);
        if(sepia>0)
        {
            Paint(full,new Color(.62f,.39f,.14f,.23f*sepia));
            for(int j=0;j<7;j++)Paint(new Rect(Mathf.Repeat(j*431+Mathf.Floor(Time.time*12)*37,1600),0,1,900),new Color(1,.88f,.64f,.09f));
        }
        if(white>0)Paint(full,new Color(1,1,1,white));
        if(black>0)Paint(full,new Color(0,0,0,black));
        float bar=Mathf.Lerp(44,Screen.height/s*.52f,blink);
        Paint(new Rect(full.x,450-Screen.height/s*.5f,full.width,bar),Color.black);
        Paint(new Rect(full.x,450+Screen.height/s*.5f-bar,full.width,bar),Color.black);
        if(papers)
        {
            Paint(full,new Color(.015f,.02f,.026f,.76f));
            GUI.DrawTexture(new Rect(234,53,555,768),Resources.Load<Texture2D>("Finale/Chat"));
            GUI.DrawTexture(new Rect(812,53,555,768),Resources.Load<Texture2D>("Finale/Images"));
            Caption(824,"Nhấp chuột hoặc nhấn Space để nhận hồ sơ",19,true);
        }
        if(line!=null)
        {
            Paint(new Rect(160,686,1280,150),ink);
            Paint(new Rect(774,686,52,3),gold);
            Caption(685,speaker,21,true);
            Caption(728,line,28,false,196,1208);
        }
        extra?.Invoke();GUI.matrix=old;
    }
}
