using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEditor;
using UnityEditor.SceneManagement;
using Object=UnityEngine.Object;

public static partial class Scene06Setup
{
    static Transform group;
    static Material paper,ink,gold,red,blue,black;
    static float Y(int floor)=>(floor-5)*3.6f;
    static Material Paint(string name,Color color,float glow=.35f)
    {
        var file=Root+name+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(file);
        if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,file);}
        m.SetColor("_BaseColor",color);m.SetFloat("_Smoothness",.18f);
        m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",color.linear*glow);
        EditorUtility.SetDirty(m);return m;
    }
    static Transform Node(string name,Vector3 position)
    {
        var t=new GameObject(name).transform;t.SetParent(group,false);t.position=position;return t;
    }
    static Transform Box(Transform parent,Material m,Vector3 p,Vector3 size,float turn=0,PrimitiveType type=PrimitiveType.Cube)
    {
        var obj=GameObject.CreatePrimitive(type);
        Object.DestroyImmediate(obj.GetComponent<Collider>());
        obj.name=m.name;obj.transform.SetParent(parent,false);obj.transform.localPosition=p;
        obj.transform.localScale=size;obj.transform.localRotation=Quaternion.Euler(0,turn,0);
        obj.GetComponent<Renderer>().sharedMaterial=m;return obj.transform;
    }
    static WorldInteractable Item(string id,Vector3 p,Vector3 size,string label,bool pickup=false)
    {
        var t=Node(id,p);
        t.gameObject.AddComponent<BoxCollider>().size=size;
        var w=t.gameObject.AddComponent<WorldInteractable>();w.itemId=id;
        w.action=pickup?WorldInteractable.Interaction.Pickup:WorldInteractable.Interaction.Custom;
        w.displayName=label;w.displayNameEn=label;return w;
    }
    static void Sheet(Transform t,int index)
    {
        Box(t,paper,Vector3.zero,new Vector3(.255f,.005f,.179f));
        for(int i=0;i<4;i++) Box(t,ink,new Vector3((i-1.5f)*.05f,.003f,0),new Vector3(.002f,.001f,.13f));
        for(int i=0;i<3;i++) Box(t,ink,new Vector3(0,.0031f,(i-1)*.06f),new Vector3(.192f,.001f,.002f));
        for(int i=0;i<index;i++)Box(t,red,new Vector3(-.1f+.016f*i,.004f,-.075f),new Vector3(.012f,.001f,.009f));
        t.localRotation=Quaternion.Euler(0,index*4-10,0);
    }
    static Light Lamp(Vector3 p,Color color,float strength,float range)
    {
        var l=Node("Đèn H1",p).gameObject.AddComponent<Light>();
        l.type=LightType.Point;l.color=color;l.range=range;l.intensity=strength;return l;
    }
    static void Pickups(Scene06Boundary q)
    {
        var all=new List<WorldInteractable>();
        // Blender's row 2 was removed. Count the surviving desks from the teacher's board at +Y.
        void Desk(int room,int row,float origin,int rows,int fragment,bool shelf)
        {
            string id=fragment==0?"student_card":"drawing_0"+fragment;
            var p=new Vector3(shelf?.658f:.565f,Y(room/100)+(shelf?.617f:.789f),81.6f-origin-3.23f-1.38f*(rows-row)+(shelf?.086f:0));
            var w=Item(id,p,new Vector3(.32f,shelf?.098f:.12f,.23f),fragment==0?"Nhặt thẻ sinh viên":"Nhặt mảnh bản vẽ "+fragment,true);
            w.name=room+"_Day_"+row+"_"+id;
            // Extend the focus area just beyond the shelf lip; keep the paper inside.
            if(shelf)w.GetComponent<BoxCollider>().center=new Vector3(.104f,.008f,0);
            all.Add(w);
            if(fragment>0)
            {
                Sheet(w.transform,fragment);
                if(shelf)
                {
                    w.transform.rotation=Quaternion.Euler(0,0,-11);
                    Box(w.transform,red,new Vector3(.123f,-.021f,0),new Vector3(.008f,.05f,.071f));
                    Box(w.transform,paper,new Vector3(.124f,-.012f,0),new Vector3(.009f,.018f,.04f));
                }
            }
            else
            {
                Box(w.transform,paper,Vector3.zero,new Vector3(.153f,.006f,.105f));
                Box(w.transform,blue,new Vector3(0,.004f,.037f),new Vector3(.15f,.002f,.024f));
                Box(w.transform,ink,new Vector3(-.05f,.004f,-.01f),new Vector3(.036f,.002f,.05f));
                for(int i=0;i<3;i++)Box(w.transform,ink,new Vector3(.024f,.004f,-i*.012f),new Vector3(.073f,.002f,.003f));
            }
            Lamp(p+(shelf?new Vector3(.29f,.02f,0):Vector3.up*.25f),new Color(1,.79f,.41f),.053f,.74f).transform.SetParent(w.transform,true);
        }
        Desk(508,2,111.2f,5,1,false);Desk(404,4,30,5,2,true);Desk(207,5,93.6f,9,3,true);
        Desk(309,3,123.2f,9,4,false);Desk(603,2,18,5,5,true);Desk(609,5,123.2f,9,6,true);Desk(402,1,6,5,0,false);
        for(int i=0;i<3;i++)
        {
            var key=Item("key_"+Scene06Boundary.Locked[i],new Vector3(4.94f,Y(5-i)+.803f,35.86f),new Vector3(.34f,.145f,.25f),"Nhặt chìa "+Scene06Boundary.Locked[i],true);
            all.Add(key);
            Box(key.transform,gold,new Vector3(-.047f,0,0),new Vector3(.075f,.008f,.075f),0,PrimitiveType.Cylinder);
            Box(key.transform,gold,new Vector3(.026f,0,0),new Vector3(.137f,.013f,.018f));
            foreach(float x in new[]{.055f,.083f})Box(key.transform,gold,new Vector3(x,0,.014f),new Vector3(.014f,.014f,.034f));
            Lamp(key.transform.position+Vector3.up*.28f,new Color(1,.66f,.3f),.21f,.95f);
        }
        foreach(int floor in new[]{2,6})
        {
            bool coin=floor==2;
            var bin=Item(coin?"coin":"eraser",new Vector3(-13.559f,Y(floor)+.853f,-34.38f),new Vector3(.26f,.42f,.47f),"Tìm trong thùng rác",true);
            all.Add(bin);
            if(coin)Box(bin.transform,gold,Vector3.zero,new Vector3(.079f,.006f,.079f),0,PrimitiveType.Cylinder).localRotation=Quaternion.Euler(0,0,90);
            else
            {
                Box(bin.transform,paper,Vector3.zero,new Vector3(.047f,.046f,.1f));
                Box(bin.transform,blue,Vector3.zero,new Vector3(.049f,.048f,.061f));
            }
            Lamp(bin.transform.position+Vector3.right*.38f,new Color(1,.66f,.32f),.16f,1.1f);
        }
        var banner=Paint("H1_Sign",Color.white,.45f);
        var graphic=Load<Texture2D>(Root+"Sign.png");
        banner.SetTexture("_BaseMap",graphic);banner.SetTexture("_EmissionMap",graphic);
        foreach(int floor in new[]{3,5})
        {
            var sign=Node("Máy T"+floor,new Vector3(2.285f,Y(floor)+1.921f,32.708f));
            Box(sign,banner,Vector3.zero,new Vector3(.665f,.068f,1),0,PrimitiveType.Quad);
            for(int row=0;row<3;row++)
            for(int col=0;col<4;col++)
            {
                var offset=new Vector3((col-1.5f)*.143f,-1.021f+row*.271f,.032f);
                Box(sign,new[]{blue,red,gold}[row],offset,new Vector3(.11f,.193f,.021f));
                Box(sign,paper,offset+new Vector3(0,.035f,-.012f),new Vector3(.11f,.042f,.003f));
                for(int j=0;j<3;j++)Box(sign,ink,offset+new Vector3((j-1)*.018f,.035f,-.015f),new Vector3(.01f,.028f,.002f));
            }
            Box(sign,black,new Vector3(0,-1.731f,-.063f),new Vector3(.46f,.02f,.171f));
            Item("c6_vm"+floor,new Vector3(2.43f,Y(floor)+1.16f,32.605f),new Vector3(1.1f,1.51f,.18f),"Máy bán hàng · T"+floor);
            Lamp(new Vector3(2.35f,Y(floor)+1.74f,31.95f),new Color(1,.68f,.36f),.94f,2.75f);
        }
        q.tray=Item("pencil",new Vector3(2.285f,Y(3)+.212f,32.592f),new Vector3(.47f,.345f,.27f),"Lấy bút chì",true);
        all.Add(q.tray);
        Box(q.tray.transform,gold,Vector3.zero,new Vector3(.24f,.023f,.023f));
        Box(q.tray.transform,ink,new Vector3(.126f,0,0),Vector3.one*.017f);
        Box(q.tray.transform,red,new Vector3(-.11f,0,0),Vector3.one*.025f);
        q.tray.available=false;q.tray.gameObject.SetActive(false);
        q.finds=all.ToArray();
        var note=Item("c6_clue",new Vector3(-3.22f,.793f,-3.24f),new Vector3(.35f,.12f,.32f),"Đọc mẩu giấy");
        Sheet(note.transform,0);
        var altar=Item("c6_ritual",new Vector3(1.30f,.812f,7.70f),new Vector3(2.34f,.31f,.94f),"Đặt vật phẩm và làm nghi thức");
        Box(altar.transform,ink,Vector3.zero,new Vector3(1.93f,.009f,.82f));
        // Six empty paper outlines mark the place for the torn drawing.
        for(int i=0;i<6;i++){
            var c=new Vector3((i%3-1)*.33f,.006f,(.5f-i/3)*.246f);
            foreach(int side in new[]{-1,1}){
                Box(altar.transform,gold,c+Vector3.right*(side*.157f),new Vector3(.005f,.002f,.233f));
                Box(altar.transform,gold,c+Vector3.forward*(side*.115f),new Vector3(.318f,.002f,.005f));
            }
        }
        var objects=Node("Vật phẩm nghi thức",altar.transform.position);
        objects.SetParent(altar.transform,true);q.offerings=objects.gameObject;
        for(int i=0;i<6;i++)
        {
            var piece=Node("Mảnh "+(i+1),objects.position);
            piece.SetParent(objects,false);piece.localPosition=new Vector3((i%3-1)*.33f,.012f,(.5f-i/3)*.246f);
            Sheet(piece,i+1);
        }
        Box(objects,paper,new Vector3(-.71f,.012f,.08f),new Vector3(.24f,.007f,.154f));
        Box(objects,blue,new Vector3(-.71f,.017f,.126f),new Vector3(.24f,.003f,.041f));
        Box(objects,ink,new Vector3(-.78f,.017f,.051f),new Vector3(.046f,.003f,.059f));
        Box(objects,paper,new Vector3(.68f,.034f,.136f),new Vector3(.132f,.054f,.078f));
        Box(objects,blue,new Vector3(.68f,.035f,.136f),new Vector3(.085f,.057f,.082f));
        Box(objects,gold,new Vector3(.69f,.019f,-.11f),new Vector3(.34f,.023f,.021f),-14);
        Box(objects,ink,new Vector3(.51f,.019f,-.155f),new Vector3(.036f,.013f,.014f),-14);
        q.offerings.SetActive(false);
        Lamp(altar.transform.position+Vector3.up*1.74f,new Color(1,.72f,.37f),3.8f,6.2f);
        Lamp(new Vector3(1.3f,2.83f,3.85f),new Color(.58f,.71f,1),2.32f,6);
        Lamp(new Vector3(1.3f,2.84f,11.4f),new Color(.51f,.65f,1),1.15f,7);
    }
    static void Doors(Scene06Boundary q)
    {
        var parts=q.night.nightMap.GetComponentsInChildren<Transform>();
        var hinges=new List<Transform>();
        var controls=new List<WorldInteractable>();
        foreach(int room in Scene06Boundary.Locked)
        foreach(var side in new[]{"FRONT","REAR"})
        {
            var center=Vector3.zero;
            foreach(string letter in new[]{"L","R"})
            {
                string id=room+"_"+side+"_"+letter;
                var pivot=parts.Single(t=>t.name=="Pivot_"+id);
                var t=Node("BanLe_"+id,pivot.position);
                foreach(var part in parts.Where(p=>p.name.StartsWith("Leaf_"+id+"__")))part.SetParent(t,true);
                pivot.name="Origin_"+id;
                if(t.childCount==0)throw new InvalidOperationException(id);
                center+=t.position*.5f;hinges.Add(t);
            }
            controls.Add(Item("c6_"+room+"_"+side,center+Vector3.up*1.11f,new Vector3(.32f,2.22f,1.6f),"Mở khóa phòng "+room));
        }
        q.locks=controls.ToArray();q.lockHinges=hinges.ToArray();
        var edge=Node("Giới hạn sân",new Vector3(-15.42f,-13.12f,-35.35f));
        edge.gameObject.AddComponent<BoxCollider>().size=new Vector3(.15f,3.4f,3.2f);
    }
    static void Effects(Scene06Boundary q)
    {
        var cool=new Color(.53f,.68f,.95f);
        q.hallLights=Enumerable.Range(0,5).Select(i=>Lamp(new Vector3(-6.4f,2.85f,-28-i*4),cool,2.3f,6.3f)).ToArray();
        q.roomLights=new[]{Lamp(new Vector3(-.5f,6.35f,57.2f),cool,3.8f,8),Lamp(new Vector3(2,6.35f,61.3f),cool,3.8f,8)};
        for(int i=1;i<=6;i++)
        {
            Lamp(new Vector3(3.9f,Y(i)+2.7f,34.3f),cool,2.15f,6);
            Lamp(new Vector3(-11,Y(i)+2.6f,-35),cool,1.8f,5);
            Lamp(new Vector3(2.5f,Y(i)+2.6f,28),cool,2.5f,7);
        }
        Lamp(new Vector3(-2,2.4f,-3.8f),cool,1.85f,6);
        q.shadow=Node("Bóng người",Vector3.zero).gameObject;
        Box(q.shadow.transform,black,Vector3.up*.85f,new Vector3(.43f,1.4f,.33f),0,PrimitiveType.Capsule);
        Box(q.shadow.transform,black,Vector3.up*1.59f,new Vector3(.235f,.29f,.24f),0,PrimitiveType.Sphere);
        q.shadow.SetActive(false);
        q.wrappers=new[]{blue,red,gold};
        q.held=Node("Thanh năng lượng",Vector3.zero).gameObject;
        var t=q.held.transform;t.SetParent(q.night.player.view.transform,false);
        t.localPosition=new Vector3(.225f,-.148f,.38f);t.localRotation=Quaternion.Euler(-16,0,-19);
        Box(t,blue,Vector3.zero,new Vector3(.065f,.187f,.028f));
        Box(t,paper,new Vector3(0,.045f,-.015f),new Vector3(.066f,.043f,.002f));
        for(int i=0;i<3;i++)Box(t,red,new Vector3((i-1)*.013f,.045f,-.017f),new Vector3(.009f,.022f,.002f));
        var hand=Paint("Palm",new Color(.7f,.47f,.34f),.18f);
        Box(t,hand,new Vector3(.022f,-.083f,.015f),new Vector3(.092f,.117f,.07f));
        Box(t,hand,new Vector3(.019f,-.039f,-.019f),new Vector3(.064f,.022f,.022f));
        q.held.SetActive(false);
        q.gameObject.AddComponent<AudioSource>().playOnAwake=false;
        q.sounds=new[]{"Drag","RollCall","Steps","Motor","Bell","Rub","Metal","Pulse","Crunch"}.Select(s=>Load<AudioClip>(Root+s+".wav")).ToArray();
    }
    public static void Build()
    {
        var n=OpenMap();
        var q=n.gameObject.AddComponent<Scene06Boundary>();n.search=q;q.night=n;q.walkable=Load<NavMeshData>(Baked);
        q.plan=Load<Texture2D>("Assets/TheHucer/Scene05/Draft.png");
        group=new GameObject("Cảnh 6 · Đồ án thất lạc").transform;
        paper=Paint("Paper",new Color(.98f,.92f,.72f),.73f);ink=Paint("Ink",new Color(.1f,.19f,.24f));
        red=Paint("Seal",new Color(.9f,.23f,.12f));blue=Paint("Card",new Color(.05f,.43f,.83f));
        black=Paint("Shadow",new Color(.006f,.006f,.011f),0);gold=Paint("Gold",new Color(1,.72f,.17f),1.3f);
        Doors(q);Pickups(q);Effects(q);
        if(!EditorSceneManager.SaveScene(n.gameObject.scene,"Assets/Scenes/Scene06.unity"))throw new InvalidOperationException("Scene06");
        AssetDatabase.SaveAssets();
        Debug.Log("BUILT6 "+q.finds.Length+" items, "+q.locks.Length+" keyed doors");
    }
}
