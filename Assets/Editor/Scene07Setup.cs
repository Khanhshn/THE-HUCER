using System;
using System.Linq;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;
using static FinaleFilm;

public static class Scene07Setup
{
    const string Root="Assets/TheHucer/Resources/Finale/",Path7="Assets/Scenes/Scene07.unity";
    [Serializable] class Surface {public string name,texture;public float[] color;}
    [Serializable] class Set {public Surface[] materials;}
    static T Get<T>(string path) where T:Object=>AssetDatabase.LoadAssetAtPath<T>(Root+path)??throw new FileNotFoundException(path);
    static Material Paint(string id,Color color,Texture tex=null,string shader="Universal Render Pipeline/Lit")
    {
        string file=Root+id+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(file);
        if(!m){m=new Material(Shader.Find(shader));AssetDatabase.CreateAsset(m,file);}
        m.shader=Shader.Find(shader);
        m.SetColor("_BaseColor",color);
        if(tex)m.SetTexture("_BaseMap",tex);
        if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",.13f);
        if(m.HasProperty("_Cull"))m.SetFloat("_Cull",0);
        EditorUtility.SetDirty(m);return m;
    }
    static Transform Node(string id,Transform parent=null,Vector3 pos=default)
    {
        var t=new GameObject(id).transform;t.SetParent(parent,false);t.localPosition=pos;return t;
    }
    static Transform Piece(Transform root,Material mat,Vector3 at,Vector3 size,PrimitiveType type=PrimitiveType.Cube)
    {
        var o=GameObject.CreatePrimitive(type);Object.DestroyImmediate(o.GetComponent<Collider>());
        o.transform.SetParent(root,false);o.name=mat.name;o.transform.localPosition=at;o.transform.localScale=size;
        o.GetComponent<Renderer>().sharedMaterial=mat;return o.transform;
    }
    static void Save(Transform o)
    {
        PrefabUtility.SaveAsPrefabAsset(o.gameObject,Root+o.name+".prefab");Object.DestroyImmediate(o.gameObject);
    }
    static void Props()
    {
        var specs=JsonUtility.FromJson<Set>(File.ReadAllText(Root+"Human.json")).materials;
        var ha=Node("Ha");var model=Object.Instantiate(Get<GameObject>("Human.fbx")).transform;
        model.SetParent(ha,false);
        var anim=model.GetComponent<Animator>();if(anim)Object.DestroyImmediate(anim);
        foreach(var r in model.GetComponentsInChildren<Renderer>())
        {
            if(r is not SkinnedMeshRenderer skin){Object.DestroyImmediate(r.gameObject);continue;}
            skin.updateWhenOffscreen=true;
            r.sharedMaterials=r.sharedMaterials.Select(m=>{
                var s=specs.First(a=>a.name==m.name);
                var c=s.color;var tex=string.IsNullOrEmpty(s.texture)?null:Get<Texture2D>(s.texture);
                return Paint(s.name,tex?Color.white:new Color(c[0],c[1],c[2]).gamma,tex,"TheHucer/Veil");
            }).ToArray();
        }
        var forward=Part(model,"LeftToes").position-Part(model,"LeftFoot").position;
        model.rotation=Quaternion.FromToRotation(Vector3.ProjectOnPlane(forward,Vector3.up),Vector3.forward)*model.rotation;
        Debug.Log("BUILD7 Hà "+Part(model,"Head").position+" "+Part(model,"LeftFoot").position);
        Save(ha);
        var file=Node("File");
        var cover=Paint("Kraft",new Color(.52f,.31f,.14f));
        var paper=Paint("Paper",new Color(.91f,.9f,.83f));
        Piece(file,cover,Vector3.zero,new Vector3(.237f,.005f,.32f));
        for(int i=0;i<5;i++)
            Piece(file,paper,new Vector3(.004f,i*.004f+.005f,0),new Vector3(.226f,.0037f,.305f)).localRotation=Quaternion.Euler(0,i%2==0?2:-1,0);
        Piece(file,cover,new Vector3(0,.025f,0),new Vector3(.236f,.004f,.32f));
        var face=Piece(file,Paint("Cover",Color.white,Get<Texture2D>("Folder.png")),new Vector3(0,.0272f,0),new Vector3(.236f,.32f,1),PrimitiveType.Quad);
        face.localRotation=Quaternion.Euler(90,0,0);
        Save(file);
        var sheet=Node("Sheet");Piece(sheet,Paint("Notes",Color.white,Get<Texture2D>("Chat.png")),Vector3.zero,new Vector3(.21f,.29f,1),PrimitiveType.Quad);
        Save(sheet);
    }
    // Low-poly tapered cross-sections, shared by the two officers.
    static Mesh Form(string id,params Vector3[] rings)
    {
        string path=Root+id+".asset";
        var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(existing)return existing;
        var vertices=new System.Collections.Generic.List<Vector3>();
        var triangles=new System.Collections.Generic.List<int>();
        var shape=new[]{new Vector2(.63f,1),new Vector2(1,.46f),new Vector2(1,-.58f),new Vector2(.54f,-1),
            new Vector2(-.54f,-1),new Vector2(-1,-.58f),new Vector2(-1,.46f),new Vector2(-.63f,1)};
        Vector3 Point(int i,int j)=>new Vector3(shape[j%8].x*rings[i].x*.5f,rings[i].y,shape[j%8].y*rings[i].z*.5f);
        void Face(Vector3 a,Vector3 b,Vector3 c)
        {
            int n=vertices.Count;vertices.Add(a);vertices.Add(b);vertices.Add(c);
            triangles.Add(n);triangles.Add(n+1);triangles.Add(n+2);
        }
        int last=rings.Length-1;
        for(int j=0;j<8;j++)
        {
            for(int i=0;i<last;i++)
            {
                Face(Point(i,j),Point(i,j+1),Point(i+1,j));
                Face(Point(i+1,j),Point(i,j+1),Point(i+1,j+1));
            }
            Face(Vector3.up*rings[0].y,Point(0,j+1),Point(0,j));
            Face(Vector3.up*rings[last].y,Point(last,j),Point(last,j+1));
        }
        var m=new Mesh{name=id};m.SetVertices(vertices);m.SetTriangles(triangles,0);m.RecalculateNormals();m.RecalculateBounds();
        AssetDatabase.CreateAsset(m,path);return m;
    }
    static Transform Officer(Transform parent,bool tall)
    {
        var root=Node(tall?"Công an 01":"Công an 02",parent);
        var shirt=Paint("Uniform",new Color(.32f,.46f,.26f));
        var trousers=Paint("Trousers",new Color(.16f,.25f,.17f));
        var red=Paint("Band",new Color(.75f,.085f,.045f));
        var gold=Paint("Pin",new Color(1,.74f,.19f));
        var skin=Paint("Face"+(tall?1:2),tall?new Color(.83f,.63f,.47f):new Color(.73f,.51f,.36f));
        var black=Paint("Leather",new Color(.08f,.07f,.06f));
        var limb=Form("Limb",new Vector3(.86f,-.5f,.86f),new Vector3(1,.35f,1),new Vector3(.92f,.5f,.94f));
        var torso=Form("UniformCoat",new Vector3(.91f,-.5f,.91f),new Vector3(.94f,-.18f,1.04f),new Vector3(1.09f,.38f,1),new Vector3(.95f,.5f,.86f));
        var face=Form("Jaw",new Vector3(.54f,-.5f,.73f),new Vector3(.88f,-.35f,.94f),new Vector3(1,-.08f,1),new Vector3(.96f,.39f,.97f),new Vector3(.73f,.5f,.67f));
        void Box(Transform p,Material m,float x,float y,float z,float w,float h,float d)
        {
            var part=Piece(p,m,new Vector3(x,y,z),new Vector3(w,h,d));
            if(w>.067f && h>.074f && d>.06f)
                part.GetComponent<MeshFilter>().sharedMesh=h>.5f?torso:h==.225f?face:limb;
        }
        Box(root,shirt,0,1.18f,0,.398f,.531f,.242f);
        Box(root,trousers,0,.85f,0,.396f,.172f,.23f);
        Box(root,black,0,.941f,0,.408f,.055f,.25f);
        Box(root,gold,0,.941f,.13f,.087f,.045f,.012f);
        Box(root,skin,0,1.456f,0,.14f,.145f,.14f);
        for(int i=0;i<4;i++)Box(root,gold,0,1.045f+.085f*i,.124f,.015f,.015f,.009f);
        var head=Node("Head",root,Vector3.up*1.598f);
        Box(head,skin,0,0,0,tall?.184f:.205f,.225f,.206f);
        Box(head,Paint("Nose"+tall,tall?new Color(.78f,.56f,.42f):new Color(.7f,.47f,.34f)),0,-.012f,.106f,.029f,.045f,.024f);
        Box(head,Paint("Lip",new Color(.4f,.21f,.145f)),0,-.057f,.099f,.055f,.005f,.006f);
        Box(head,black,0,.025f,-.078f,.209f,.16f,.06f);
        Piece(head,red,new Vector3(0,.104f,0),new Vector3(.268f,.027f,.256f),PrimitiveType.Cylinder);
        Piece(head,shirt,new Vector3(0,.156f,.01f),new Vector3(.323f,.035f,.291f),PrimitiveType.Cylinder);
        Box(head,black,0,.073f,.124f,.219f,.015f,.105f);
        Box(head,gold,0,.108f,.131f,.048f,.044f,.014f);
        foreach(int sign in new[]{-1,1})
        {
            string side=sign<0?"Left":"Right";
            Box(head,Paint("Eyes",new Color(.78f,.7f,.6f)),sign*.04f,.012f,.102f,.03f,.009f,.004f);
            Box(head,black,sign*.04f,.012f,.104f,.014f,.011f,.005f);
            Box(head,black,sign*.04f,.031f,.102f,.042f,.007f,.006f);
            Box(head,skin,sign*.096f,-.012f,0,.026f,.054f,.036f);
            Piece(root,trousers,new Vector3(sign*.062f,1.404f,.108f),new Vector3(.065f,.087f,.022f)).localRotation=Quaternion.Euler(0,0,sign*33);
            Box(root,red,sign*.164f,1.45f,0,.153f,.021f,.075f);
            Box(root,gold,sign*.14f,1.465f,0,.048f,.01f,.05f);
            Box(root,shirt,sign*.102f,1.202f,.125f,.117f,.107f,.012f);
            Box(root,trousers,sign*.102f,1.247f,.133f,.12f,.017f,.008f);
            var thigh=Node(side+"UpperLeg",root,new Vector3(sign*.107f,.831f,0));
            Box(thigh,trousers,0,-.18f,0,.181f,.39f,.208f);
            var knee=Node(side+"LowerLeg",thigh,Vector3.down*.374f);
            Box(knee,trousers,0,-.169f,0,.158f,.389f,.174f);
            var foot=Node(side+"Foot",knee,Vector3.down*.377f);
            Box(foot,black,0,-.028f,.037f,.152f,.104f,.266f);
            var shoulder=Node(side+"UpperArm",root,new Vector3(sign*.229f,1.395f,0));
            Box(shoulder,shirt,0,-.1f,0,.132f,.289f,.163f);
            Box(shoulder,skin,0,-.266f,0,.104f,.089f,.117f);
            var elbow=Node(side+"LowerArm",shoulder,Vector3.down*.295f);
            Box(elbow,skin,0,-.124f,0,.093f,.274f,.104f);
            var hand=Node(side+"Hand",elbow,Vector3.down*.253f);
            Box(hand,skin,0,-.056f,0,.089f,.135f,.103f);
        }
        root.localScale=tall?Vector3.one*1.058f:new Vector3(1.035f,.91f,1.03f);
        root.gameObject.SetActive(false);return root;
    }
    static void Cuffs(Scene07Story s)
    {
        var m=Paint("Steel",new Color(.61f,.64f,.68f));m.SetFloat("_Metallic",.63f);
        var root=Node("Còng",s.an);root.localScale=Vector3.one/s.an.lossyScale.x;
        for(int j=0;j<2;j++)
        {
            var ring=Node("Vòng",root);
            for(int i=0;i<12;i++)
            {
                var turn=Quaternion.Euler(0,0,30*i);
                Piece(ring,m,turn*Vector3.up*.051f,new Vector3(.031f,.012f,.03f)).localRotation=turn;
            }
        }
        Piece(root,m,Vector3.zero,new Vector3(.16f,.013f,.013f));
        s.cuffs=root.gameObject;s.cuffs.SetActive(false);
    }
    static void School(Scene07Story s)
    {
        var school=Node("Buổi sáng · H1");s.school=school.gameObject;
        var cls=EditorSceneManager.OpenScene("Assets/Scenes/Scene01_H1_506.unity",OpenSceneMode.Additive);
        var roots=cls.GetRootGameObjects();
        var a=roots.SelectMany(g=>g.GetComponentsInChildren<Scene01Story>()).Single();
        foreach(var g in roots.Where(g=>new[]{"01_","02_","03_","07_"}.Any(p=>g.name.StartsWith(p))))
        {
            SceneManager.MoveGameObjectToScene(g,s.gameObject.scene);g.transform.SetParent(school,true);
            if(g.name.StartsWith("07_"))s.crowd=g.transform;
        }
        s.an=a.anModel;s.minh=a.minhModel;s.nam=a.namModel;
        s.pivots=new[]{a.frontDoor.leftPivot,a.frontDoor.rightPivot};
        s.leaves=a.frontDoor.leftLeaf.Concat(a.frontDoor.rightLeaf).ToArray();s.leftCount=a.frontDoor.leftLeaf.Length;
        Debug.Log("BUILD7 Door "+s.pivots[0]+" "+s.pivots[1]+" cast "+s.an.lossyScale);
        EditorSceneManager.CloseScene(cls,true);
        s.tall=Officer(school,true);s.shorter=Officer(school,false);Cuffs(s);
        var night=EditorSceneManager.OpenScene("Assets/Scenes/Scene06.unity",OpenSceneMode.Additive);
        var n=night.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Scene02Story>()).Single();
        s.spirit=Object.Instantiate(n.spirit);s.spirit.gameObject.SetActive(false);
        s.steps=n.search.sounds[2];s.scare=n.scareSound;
        // The full H1 map includes the hall that was also present in the isolated classroom.
        foreach(var hall in school.GetComponentsInChildren<MeshFilter>(true).Where(m=>m.name.StartsWith("Hall_")))
            Object.DestroyImmediate(hall.gameObject);
        var building=Object.Instantiate(n.nightMap,school,true);
        s.memoryGrille=building.GetComponentsInChildren<Transform>(true).Single(x=>x.name.StartsWith("FlashbackGrille505_")).gameObject;
        foreach(var c in building.GetComponentsInChildren<Collider>(true))Object.DestroyImmediate(c);
        EditorSceneManager.CloseScene(night,true);
        var sun=Node("Nắng sớm",school).gameObject.AddComponent<Light>();
        sun.type=LightType.Directional;sun.intensity=1.25f;sun.color=new Color(1,.91f,.78f);
        sun.transform.rotation=Quaternion.Euler(38,64,0);
        foreach(var r in school.GetComponentsInChildren<SkinnedMeshRenderer>())r.updateWhenOffscreen=true;
        var art=Paint("Plan",Color.white,AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/TheHucer/Scene05/Draft.png"));
        s.drawing=Piece(school,art,Vector3.zero,new Vector3(.46f,.34f,1),PrimitiveType.Quad).gameObject;
        s.drawing.transform.rotation=Quaternion.Euler(63,90,0);s.drawing.SetActive(false);
        s.school.SetActive(false);
    }
    [MenuItem("The Hucer/Build Scene 07")]
    public static void Build()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        Props();
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/Scene05.unity");
        var r=Object.FindAnyObjectByType<Scene05Story>();
        var s=r.gameObject.AddComponent<Scene07Story>();
        s.player=r.player;s.phone=r.phone;s.door=r.door;s.slam=r.slam;s.tone=r.send;
        s.ring=Get<AudioClip>("Ring.wav");s.operatorVoice=Get<AudioClip>("Operator.wav");
        s.screen=Part(r.phone,"Screen_UI").GetComponent<Renderer>();
        var handset=s.screen.transform.parent;var scale=handset.localScale;scale.x=-Mathf.Abs(scale.x);handset.localScale=scale;
        s.dial=Enumerable.Range(0,4).Select(i=>Paint("Pad"+i,Color.white,Get<Texture2D>("Dial"+i+".png"),"Universal Render Pipeline/Unlit")).ToArray();
        r.monitor.sharedMaterial=r.dark;r.screenLight.SetActive(false);
        Object.DestroyImmediate(r.mom.gameObject);Object.DestroyImmediate(r.minh.gameObject);
        Object.DestroyImmediate(r.bed);Object.DestroyImmediate(r);
        s.window=GameObject.Find("Cua so").GetComponent<Light>();s.bulb=GameObject.Find("Den phong").GetComponent<Light>();
        s.tube=GameObject.Find("Room").GetComponentsInChildren<Renderer>().FirstOrDefault(k=>k.sharedMaterial.name.Contains("Den tuy"));
        s.room=Node("Phòng trọ của Minh").gameObject;
        foreach(var g in scene.GetRootGameObjects().Where(g=>g!=s.gameObject && g!=s.room))g.transform.SetParent(s.room.transform,true);
        s.folder=Object.Instantiate(Get<GameObject>("File.prefab"),new Vector3(2.319f,.793f,2.522f),Quaternion.Euler(0,83,0),s.room.transform);
        School(s);
        if(!EditorSceneManager.SaveScene(scene,Path7,true))throw new IOException("Writing Scene07");
        EditorBuildSettings.scenes=EditorBuildSettings.scenes.Where(x=>x.path!=Path7).Append(new EditorBuildSettingsScene(Path7,true)).ToArray();
        AssetDatabase.SaveAssets();Debug.Log("BUILD7 saved");
        Photos();
    }
    public static void Photos()
    {
        EditorSceneManager.OpenScene(Path7);
        var s=Object.FindAnyObjectByType<Scene07Story>();
        s.room.SetActive(false);s.school.SetActive(true);
        var cam=s.player.view;cam.fieldOfView=37;cam.nearClipPlane=.04f;
        RenderSettings.ambientLight=new Color(.37f,.34f,.3f);
        var ha=Object.Instantiate(Get<GameObject>("Ha.prefab")).transform;
        for(int i=0;i<2;i++)
        {
            Vector3 center=i==0?new Vector3(-6.35f,.015f,1.3f):new Vector3(-1,0,-10.72f);
            ha.SetPositionAndRotation(center+Vector3.left*.64f,Quaternion.Euler(0,90,0));
            s.an.SetPositionAndRotation(center+Vector3.right*.64f,Quaternion.Euler(0,-91,0));
            foreach(string side in new[]{"Left","Right"})
            {
                var elbow=Part(s.an,side+"LowerArm");
                Aim(Part(s.an,side+"UpperArm"),elbow,Vector3.down+Vector3.left*.13f);
                Aim(elbow,Part(s.an,side+"Hand"),Vector3.left*(i==1 && side=="Right"?1:.13f)+Vector3.down*.52f);
            }
            cam.transform.position=center+(i==0?new Vector3(1.06f,1.92f,2.68f):new Vector3(-.48f,1.67f,1.94f));
            cam.transform.LookAt(center+Vector3.up*1.24f);
            var rt=RenderTexture.GetTemporary(632,283,24);var old=RenderTexture.active;
            cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;
            var snap=new Texture2D(632,283,TextureFormat.RGB24,false);
            snap.ReadPixels(new Rect(0,0,632,283),0,0);snap.Apply();
            File.WriteAllBytes(Root+"Still"+i+".png",snap.EncodeToPNG());
            Object.DestroyImmediate(snap);cam.targetTexture=null;RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);
        }
    }
}
