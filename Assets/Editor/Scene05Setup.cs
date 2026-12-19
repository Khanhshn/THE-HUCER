using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

public static class Scene05Setup
{
    const string Dir="Assets/TheHucer/Scene05/", Path5="Assets/Scenes/Scene05.unity", Path6="Assets/Scenes/Scene06.unity";
    [Serializable] class Surface { public string name,texture; public float[] color; }
    [Serializable] class Set { public Surface[] materials; }
    static readonly Dictionary<string,Material> surfaces=new Dictionary<string,Material>();
    static T Load<T>(string path) where T:Object => AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new FileNotFoundException(path);
    static Texture2D Image(string id)=>Load<Texture2D>(Dir+id+".png");
    static Transform Node(string name, Transform parent=null)
    {
        var t=new GameObject(name).transform; t.SetParent(parent,false);return t;
    }
    static Transform Part(Transform root,string name)=>root.GetComponentsInChildren<Transform>(true).First(t=>t.name==name);
    static Material MaterialFor(string id,Color color,Texture2D texture=null,string shader="Universal Render Pipeline/Lit")
    {
        string path=Dir+"Materials/"+id.Replace('|','_')+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m){m=new Material(Shader.Find(shader));AssetDatabase.CreateAsset(m,path);}
        m.shader=Shader.Find(shader);
        if(m.HasProperty("_BaseColor")) m.SetColor("_BaseColor",color);
        if(m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness",.06f);
        if(m.HasProperty("_Cull")) m.SetFloat("_Cull",0);
        if(texture)m.SetTexture("_BaseMap",texture);
        EditorUtility.SetDirty(m);return m;
    }
    static void Surfaces()
    {
        if(!AssetDatabase.IsValidFolder(Dir+"Materials")) AssetDatabase.CreateFolder(Dir.TrimEnd('/'),"Materials");
        surfaces.Clear();
        foreach(var spec in JsonUtility.FromJson<Set>(File.ReadAllText(Dir+"Surfaces.json")).materials)
        {
            var c=spec.color;
            var col=new Color(c[0],c[1],c[2],1).gamma;
            var tex=string.IsNullOrEmpty(spec.texture)?null:Load<Texture2D>(Dir+spec.texture);
            var mat=MaterialFor(spec.name,col,tex,spec.name=="Trang_Face"?"TheHucer/TrangAngry":"Universal Render Pipeline/Lit");
            if(spec.name=="Den tuy p") {mat.EnableKeyword("_EMISSION");mat.SetColor("_EmissionColor",new Color(1,.9f,.7f)*1.8f);}
            surfaces[spec.name.Replace('|','_')]=mat;
        }
    }
    static Transform Model(string name)
    {
        bool minh=name=="MINH";
        var obj=Object.Instantiate(Load<GameObject>((minh?"Assets/TheHucer/Scene01/":Dir)+name+".fbx"));
        obj.name=name;
        var animator=obj.GetComponent<Animator>();
        if(animator) Object.DestroyImmediate(animator);
        foreach(var r in obj.GetComponentsInChildren<Renderer>())
        {
            if(r is SkinnedMeshRenderer skin)skin.updateWhenOffscreen=true;
            r.sharedMaterials=r.sharedMaterials.Select(m=>minh ? Load<Material>("Assets/TheHucer/Scene01/Materials/MINH__"+m.name+".mat") : surfaces[m.name]).ToArray();
        }
        return obj.transform;
    }
    static Transform Actor(string name)
    {
        var root=Node(name+"_Rig");
        var mesh=Model(name);
        mesh.SetParent(root,true);
        var forward=Part(mesh,"LeftToes").position-Part(mesh,"LeftFoot").position;
        mesh.rotation=Quaternion.FromToRotation(Vector3.ProjectOnPlane(forward,Vector3.up),Vector3.forward)*mesh.rotation;
        return root;
    }

    static Light Lamp(string name,Vector3 p,float power,float range,Color color)
    {
        var l=Node(name).gameObject.AddComponent<Light>();
        l.transform.position=p; l.type=LightType.Point; l.range=range; l.color=color; l.intensity=power;return l;
    }
    static void Room(Scene05Story story)
    {
        var room=Model("Room"); room.rotation=Quaternion.Euler(0,180,0);
        if(Vector3.Distance(Part(room,"AxisX").position,Vector3.right)>.001f) throw new InvalidDataException("Room axes");
        story.door=Node("Cua phong",room);
        story.door.position=new Vector3(.844f,0,-.111f);
        story.door.rotation=Quaternion.identity;
        foreach(var r in room.GetComponentsInChildren<MeshRenderer>())
        {
            if(r.name.StartsWith("Entry_")) r.transform.SetParent(story.door,true);
            if(r.name.StartsWith("Monitor_")) story.monitor=r;
            if(r.name.StartsWith("PowerLED_")) r.gameObject.SetActive(false);
            if(r.sharedMaterial==surfaces["Kinh trong"]) r.enabled=false;
        }
        // Keep the hinge in world axes for the kick.
        story.door.SetParent(null,true);
        story.dark=story.monitor.sharedMaterial;
        story.drawing=MaterialFor("Do_an",Color.white,Image("Draft"),"Universal Render Pipeline/Unlit");
        story.monitor.sharedMaterial=story.drawing;
        var colliders=Node("Va cham");
        GameObject Box(string id,float x,float y,float z,float w,float h,float d)
        {
            var t=Node(id,colliders);
            t.position=new Vector3(x,y,z);
            t.gameObject.AddComponent<BoxCollider>().size=new Vector3(w,h,d);
            return t.gameObject;
        }
        Box("Nen",1.4f,-.06f,1.43f,2.8f,.12f,2.86f);
        Box("Truoc",1.4f,1.4f,-.06f,2.84f,2.8f,.12f);
        Box("Sau",1.4f,1.4f,2.92f,2.84f,2.8f,.12f);
        Box("Trai",-.06f,1.4f,1.43f,.12f,2.8f,2.86f);
        Box("Phai",2.86f,1.4f,1.43f,.12f,2.8f,2.86f);
        Box("Tu",.31f,1,.42f,.62f,2,.84f);
        Box("Ban",2.47f,.39f,2.02f,.65f,.78f,1.53f);
        Box("Ghe",1.82f,.446f,2.19f,.49f,.892f,.45f);
        story.bed=Box("Giuong",.555f,.305f,1.83f,1.05f,.61f,2.01f).AddComponent<WorldInteractable>();
        story.bed.itemId="bed"; story.bed.action=WorldInteractable.Interaction.Custom;
        story.bed.displayName="Đi ngủ";story.bed.displayNameEn="Go to sleep";
        RenderSettings.ambientMode=AmbientMode.Flat;
        RenderSettings.ambientLight=new Color(.22f,.27f,.4f);
        RenderSettings.skybox=null;
        var key=Lamp("Den phong",new Vector3(1.44f,2.59f,1.48f),3.12f,4.2f,new Color(1,.852f,.66f));
        key.shadows=LightShadows.Soft;key.shadowStrength=.72f;key.shadowBias=.018f;key.shadowNormalBias=.14f;
        Lamp("Cua so",new Vector3(1.47f,1.76f,2.72f),.7f,2.75f,new Color(.36f,.64f,1));
        Lamp("Hanh lang",new Vector3(1.32f,2.34f,-.97f),2.55f,2.7f,new Color(.64f,.78f,1));
        story.screenLight=Lamp("LCD",new Vector3(2.39f,1.08f,2.166f),.32f,1.08f,new Color(.27f,.67f,1)).gameObject;
    }
    static void Cast(Scene05Story story)
    {
        story.minh=Actor("MINH");
        story.minh.SetPositionAndRotation(new Vector3(1.857f,-.318f,2.19f),Quaternion.Euler(0,90,0));
        var head=Part(story.minh,"Head");
        head.rotation=Quaternion.AngleAxis(12,Vector3.back)*head.rotation;
        story.mom=Actor("Trang");
        var wrist=Part(story.mom,"RightHand");
        story.broom=Node("Choi",wrist);
        story.broom.position=Vector3.Lerp(wrist.position,Part(story.mom,"RightFingers").position,.87f);
        story.broom.rotation=Quaternion.identity;
        // Compensate for FBX unit scaling on the hand.
        story.broom.localScale=Vector3.one/wrist.lossyScale.x;
        var straw=MaterialFor("Rom",new Color(.83f,.58f,.22f));
        var band=MaterialFor("Buoc",new Color(.72f,.16f,.08f));
        void Piece(float x,float y,float angle,float w,float length,Material mat)
        {
            var o=GameObject.CreatePrimitive(PrimitiveType.Cylinder);o.name="Choi";
            Object.DestroyImmediate(o.GetComponent<Collider>());
            o.transform.SetParent(story.broom,false);
            o.transform.localPosition=new Vector3(x,y,0);o.transform.localRotation=Quaternion.Euler(0,0,angle);
            o.transform.localScale=new Vector3(w,length*.5f,w);
            o.GetComponent<Renderer>().sharedMaterial=mat;
        }
        Piece(0,.02f,0,.029f,.78f,surfaces["Go canh tu _ H1"]);
        for(int i=-5;i<=5;i++) Piece(i*.014f,.496f-Mathf.Abs(i)*.003f,-i*5.1f,.043f,.315f,straw);
        Piece(0,.382f,0,.10f,.045f,band);
        story.mom.position=new Vector3(1.27f,0,-.55f);
        story.mom.gameObject.SetActive(false);
        story.phone=Node("Dien thoai",story.player.view.transform);
        var model=Model("Phone");
        model.SetParent(story.phone,false);
        model.localRotation=Quaternion.Inverse(Quaternion.LookRotation(-Part(model,"Face").position+model.position,Part(model,"Top").position-model.position))*model.localRotation;
        story.phone.localScale=new Vector3(-1,1,1);
        story.phone.gameObject.SetActive(false);
    }
    static void Interface(Scene05Story s)
    {
        s.wallpaper=Image("Wallpaper"); s.apps=Image("Apps"); s.status=Image("Status");
        s.contact=Image("Contact"); s.tools=Image("Tools"); s.tabs=Image("Tabs");
        s.compose=Image("Compose"); s.padlock=Image("Lock"); s.group=Image("Class");
        s.trang=surfaces["Trang_Face"].GetTexture("_BaseMap") as Texture2D;
        AudioClip Clip(string id)=>Load<AudioClip>(Dir+id+".wav");
        s.typing=Clip("Key"); s.power=Clip("Off"); s.send=Clip("Send"); s.receive=Clip("Receive");
        s.step=Clip("Step");s.slam=Load<AudioClip>("Assets/TheHucer/Scene03/Burst.wav");
    }
    public static void Build()
    {
        Surfaces();
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var player=Node("Minh").gameObject.AddComponent<MinhPlayerController>();
        player.transform.position=new Vector3(1.87f,.005f,2.19f);
        player.hiddenBody=Array.Empty<Renderer>();
        player.standPoint=Node("Ben ghe");
        player.standPoint.position=new Vector3(1.69f,.015f,1.575f);
        var motor=player.GetComponent<CharacterController>();
        motor.height=1.78f;motor.center=Vector3.up*.89f;motor.radius=.19f;motor.skinWidth=.022f;motor.stepOffset=.12f;motor.enabled=false;
        player.view=Node("Mat Minh",player.transform).gameObject.AddComponent<Camera>();
        player.view.gameObject.AddComponent<AudioListener>();
        player.view.nearClipPlane=.015f;player.view.farClipPlane=40;
        player.view.clearFlags=CameraClearFlags.SolidColor;player.view.backgroundColor=new Color(.015f,.026f,.08f);
        player.view.transform.localPosition=Vector3.up*1.29f;
        player.gameObject.AddComponent<AudioSource>().playOnAwake=false;
        var story=player.gameObject.AddComponent<Scene05Story>();story.player=player;
        Room(story);Cast(story);Interface(story);
        if(!EditorSceneManager.SaveScene(scene,Path5)) throw new IOException(Path5);
        if(!File.Exists(Path6))
        {
            scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var camera=Node("Scene06").gameObject.AddComponent<Camera>();
            camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.black;
            camera.gameObject.AddComponent<AudioListener>();
            camera.gameObject.AddComponent<Scene06Boundary>();
            if(!EditorSceneManager.SaveScene(scene,Path6)) throw new IOException(Path6);
        }
        var scenes=EditorBuildSettings.scenes.ToList();
        if(!scenes.Any(s=>s.path==Path6))scenes.Add(new EditorBuildSettingsScene(Path6,true));
        EditorBuildSettings.scenes=scenes.ToArray();
        AssetDatabase.SaveAssets();
        Debug.Log("C05_BUILT");
    }
}
