using System;
using UnityEngine;
using static HucerSettings;

public sealed partial class MinhPlayerController
{
    public string HeldItem {get; private set;}
    internal int StepCount {get;private set;}
    float stride, motion, lastStep;
    AudioSource shoes;
    AudioClip step;
    Transform grip;
    Material handSurface;
    GUIStyle handLabel;
    string itemLabel;

    void Footsteps(float distance,bool running,float dt,bool moving)
    {
        if(!moving || !motor.isGrounded || !GameplayInputEnabled || CinematicActive || distance<.001f)
        {
            if(Time.time-lastStep>.42f)stride=0;
            return;
        }
        lastStep=Time.time;
        float fraction=distance/(IsCrouched?.58f:running?1.14f:.91f);
        stride+=fraction;motion+=fraction;
        if(stride<1)return;
        stride%=1;
        if(!shoes)
        {
            var source=new GameObject("Minh · Tiếng bước chân");
            source.transform.SetParent(transform,false);
            shoes=source.AddComponent<AudioSource>();
            shoes.playOnAwake=false;shoes.spatialBlend=0;
            source.AddComponent<HucerAudioChannel>();
            step=Resources.Load<AudioClip>("PlayerStep");
        }
        shoes.pitch=(running?1.12f:IsCrouched?.89f:1f)+Mathf.Sin(++StepCount*2.43f)*.052f;
        shoes.PlayOneShot(step,IsCrouched?.21f:running?.82f:.55f);
    }

    internal bool SelectItem(string id)=>!string.IsNullOrEmpty(id) && Equip(HeldItem==id?null:id);
    internal bool Equip(string id)
    {
        if(string.IsNullOrEmpty(id))id=null;
        if(id!=null && !inventory.Contains(id))return false;
        if(id!="flashlight" && flashlight)flashlight.enabled=false;
        if(Search && Search.held)Search.held.SetActive(false);
        if(HeldItem!=id)
        {
            HeldItem=id;
            if(grip){grip.gameObject.SetActive(false);Destroy(grip.gameObject);}
            grip=null;
            itemLabel=id==null?null:Backpack.DisplayName(id)??id;
            if(id!=null && Array.IndexOf(Scene06Boundary.Bars,id)<0)BuildGrip(id);
        }
        if(Search && Search.held)Search.UpdateHand();
        return true;
    }
    void LateUpdate()
    {
        if(HeldItem==null)return;
        bool show=GameplayInputEnabled && !InventoryOpen && !CinematicActive && !HucerMainMenu.Visible && !(Search && Search.PanelOpen);
        if(!grip)
        {
            if(Search && Search.held)Search.held.SetActive(show);
            return;
        }
        grip.gameObject.SetActive(show);
        if(!show)return;
        float depth=Mathf.Max(view.nearClipPlane*2.3f,.155f);
        float unit=depth*Mathf.Tan(view.fieldOfView*Mathf.Deg2Rad*.5f);
        float swing=Mathf.Clamp01(1-(Time.time-lastStep)*5);
        float x=Mathf.Min(view.aspect*.64f,view.aspect-.43f);
        grip.localPosition=new Vector3((x+.023f*swing*Mathf.Sin(motion*Mathf.PI))*unit,(-.81f+.018f*swing*Mathf.Cos(motion*6.283f))*unit,depth);
        grip.localScale=Vector3.one*unit;
    }
    void DrawHeldName()
    {
        if(HeldItem==null)return;
        if(handLabel==null)handLabel=new GUIStyle{font=Resources.Load<Font>("BackpackHUD/BeVietnamPro-SemiBold"),alignment=TextAnchor.MiddleRight};
        float scale=Mathf.Min(Screen.width/1600f,Screen.height/900f);
        handLabel.fontSize=Mathf.Max(12,Mathf.RoundToInt(18*scale));
        string hint=HeldItem.StartsWith("key_")?Text("   ·   E  Mở cửa","   ·   E  Unlock"):
            HeldItem.StartsWith("bar")?Text("   ·   Chuột trái  Ăn","   ·   Click to eat"):
            HeldItem=="flashlight"?Text("   ·   Chuột trái","   ·   Click"):"";
        string caption=itemLabel+hint;
        float w=handLabel.CalcSize(new GUIContent(caption)).x+32*scale;
        var r=new Rect(Screen.width-w-24*scale,Screen.height-68*scale,w,42*scale);
        var old=GUI.color;GUI.color=new Color(.025f,.045f,.065f,.9f);
        GUI.DrawTexture(r,Texture2D.whiteTexture);
        GUI.color=new Color(1,.8f,.46f);GUI.DrawTexture(new Rect(r.xMax-3*scale,r.y,3*scale,r.height),Texture2D.whiteTexture);
        GUI.color=old;handLabel.normal.textColor=new Color(1,.9f,.7f);
        r.x-=16*scale;GUI.Label(r,caption,handLabel);
    }

    // Camera-space low-poly props. No colliders, shadows or extra lights on gameplay geometry.
    void BuildGrip(string id)
    {
        if(!handSurface)handSurface=new Material(Resources.Load<Shader>("Finale/Veil"));
        grip=new GameObject("Minh · "+id).transform;
        grip.SetParent(view.transform,false);
        grip.localRotation=Quaternion.Euler(-7,-12,-13);
        var block=new MaterialPropertyBlock();
        void Part(uint rgb,float x,float y,float z,float w,float h,float d,float angle=0,PrimitiveType type=PrimitiveType.Cube)
        {
            var o=GameObject.CreatePrimitive(type);
            var c=o.GetComponent<Collider>();c.enabled=false;Destroy(c);
            o.layer=LayerMask.NameToLayer("Ignore Raycast");
            o.transform.SetParent(grip,false);
            o.transform.localPosition=new Vector3(x,y,z);
            o.transform.localScale=new Vector3(w,h,d);
            o.transform.localRotation=Quaternion.Euler(0,0,angle);
            var r=o.GetComponent<Renderer>();r.sharedMaterial=handSurface;
            r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            Color tint=new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
            block.SetColor("_BaseColor",QualitySettings.activeColorSpace==ColorSpace.Linear?tint.linear:tint);
            r.SetPropertyBlock(block);
        }
        const uint skin=0xd8a17b,gold=0xf7b73e,ink=0x214360,paper=0xfff2d2;
        Part(0x19334d,.14f,-.35f,.02f,.26f,.44f,.21f,24);
        Part(0xba8062,.055f,-.094f,.053f,.234f,.28f,.132f,12);
        if(id.StartsWith("key_"))
        {
            Part(gold,0,.255f,0,.053f,.42f,.035f);
            Part(0xffe4a1,-.017f,.28f,-.019f,.011f,.36f,.005f);
            for(int i=0;i<3;i++)Part(gold,.043f,.435f-i*.063f,0,i==1?.069f:.119f,.036f,.036f);
            for(int i=0;i<12;i++)
            {
                float a=i*Mathf.PI/6;
                Part(gold,.08f*Mathf.Sin(a),.018f+.08f*Mathf.Cos(a),0,.053f,.036f,.04f,-30*i);
            }
        }
        else if(id=="flashlight")
        {
            Part(0x232932,0,.105f,0,.152f,.46f,.151f);
            for(int i=0;i<4;i++)Part(0x4c5660,0,.09f+i*.039f,0,.16f,.013f,.159f);
            Part(0x343e44,0,.315f,0,.216f,.148f,.202f);
            Part(0xb7b4a5,0,.39f,0,.22f,.027f,.21f);
            Part(0xe89838,0,.252f,-.104f,.064f,.043f,.012f);
        }
        else if(id=="coin")
        {
            for(int i=0;i<12;i++)Part(gold,0,.117f,0,.215f,.055f,.041f,15*i);
            Part(0xffe1a0,0,.117f,-.026f,.105f,.105f,.012f,45);
        }
        else if(id=="pencil")
        {
            Part(0xf59c32,0,.203f,0,.049f,.61f,.046f);
            Part(0xffdaad,0,.531f,0,.036f,.046f,.033f);
            Part(0x292a2a,0,.56f,0,.018f,.022f,.019f);
        }
        else if(id=="eraser")
        {
            Part(paper,0,.14f,0,.164f,.33f,.09f);
            Part(0x2861ba,0,.109f,0,.169f,.185f,.098f);
            Part(0xe05032,0,.179f,-.05f,.17f,.026f,.006f);
        }
        else if(id=="student_card")
        {
            Part(paper,-.08f,.124f,0,.45f,.282f,.016f);
            Part(0x245db8,-.08f,.23f,-.01f,.45f,.066f,.01f);
            Part(ink,-.218f,.105f,-.012f,.095f,.126f,.01f);
            for(int i=0;i<3;i++)Part(ink,-.005f,.151f-i*.046f,-.012f,.21f,.011f,.009f);
        }
        else if(id=="notebook")
        {
            Part(ink,-.096f,.165f,0,.376f,.494f,.067f);
            Part(0x122338,-.25f,.165f,-.036f,.029f,.496f,.015f);
            Part(paper,-.066f,.285f,-.036f,.205f,.066f,.011f);
        }
        else
        {
            Part(paper,-.138f,.134f,0,.55f,.39f,.014f);
            for(int i=0;i<4;i++)Part(ink,-.347f+i*.14f,.134f,-.01f,.008f,.296f,.006f);
            for(int i=0;i<3;i++)Part(ink,-.137f,.012f+i*.13f,-.011f,.463f,.009f,.005f);
            if(id.StartsWith("drawing_"))for(int i=0;i<id[id.Length-1]-'0';i++)Part(0xba402a,-.32f+.029f*i,.298f,-.011f,.019f,.02f,.004f);
        }
        for(int i=0;i<3;i++)Part(skin,-.062f,-.043f-i*.054f,-.067f,.11f,.053f,.091f,3);
        Part(skin,.046f,-.024f,-.108f,.173f,.078f,.066f,-23);
    }
    void OnDestroy(){if(handSurface)Destroy(handSurface);}
}
