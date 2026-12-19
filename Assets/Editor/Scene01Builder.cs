using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// Creates a review scene once; subsequent edits are always manual/menu driven.
[InitializeOnLoad]
public static class Scene01Builder
{
    const string Folder = "Assets/TheHucer/Scene01";
    const string ScenePath = "Assets/Scenes/Scene01_H1_506.unity";
    const string Request = "Temp/Scene01Build.request";
    static Transform origin, axisX, axisY, axisZ;
    static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();

    [Serializable] class MaterialList { public MaterialSpec[] materials; }
    [Serializable] class MaterialSpec
    {
        public string name, texture;
        public float[] color, textureScale;
        public bool glass, emission;
    }

    static Scene01Builder() { EditorApplication.delayCall += BuildRequested; }

    static void BuildRequested()
    {
        if (File.Exists("Temp/Scene01NPCs.request"))
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorApplication.delayCall += BuildRequested;
                return;
            }
            File.Delete("Temp/Scene01NPCs.request");
            try { AddBackgroundNPCs(); }
            catch(Exception e) { File.WriteAllText("Temp/Scene01NPCs.error.txt",e.ToString());Debug.LogException(e); }
            return;
        }
        if (File.Exists("Temp/Scene01Review.request"))
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += BuildRequested;
                return;
            }
            File.Delete("Temp/Scene01Review.request");
            try { RefreshReview(); }
            catch(Exception e) { File.WriteAllText("Temp/Scene01Review.error.txt",e.ToString());Debug.LogException(e); }
            return;
        }
        if (!File.Exists(Request)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorApplication.delayCall += BuildRequested;
            return;
        }
        File.Delete(Request);
        try { Build(); }
        catch (Exception e)
        {
            File.WriteAllText("Temp/Scene01Build.error.txt", e.ToString());
            Debug.LogException(e);
        }
    }

    [MenuItem("The Hucer/Scene 1/Create classroom review")]
    public static void Build()
    {
        if (File.Exists(ScenePath)) throw new InvalidOperationException("Scene already exists. Edit it directly; do not overwrite reviewed work.");
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        Directory.CreateDirectory(Folder + "/Materials");
        CreateMaterials();
        foreach (string name in new[] { "H1_Room506", "MINH", "NAM", "AN" })
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(Folder + "/" + name + ".fbx");
            if (importer == null) throw new InvalidOperationException("Missing model: " + name);
            importer.importAnimation = false;
            importer.animationType = name == "H1_Room506" ? ModelImporterAnimationType.None : ModelImporterAnimationType.Generic;
            importer.isReadable = true;
            importer.SaveAndReimport();
        }

        // Additive creation preserves unsaved work in any already open scene.
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        SceneManager.SetActiveScene(scene);
        var environment = InstantiateModel("H1_Room506", "01_H1_Room506_ExistingModel");
        origin = Find(environment.transform, "Anchor_Origin");
        axisX = Find(environment.transform, "Anchor_X");
        axisY = Find(environment.transform, "Anchor_Y");
        axisZ = Find(environment.transform, "Anchor_Z");
        Require(Mathf.Abs(Vector3.Distance(P(0,0,0),P(1,0,0))-1) < .01f, "Room export must use metres");
        foreach (var mf in environment.GetComponentsInChildren<MeshFilter>())
        {
            if (mf.sharedMesh == null || mf.name.Contains("SIGN")) continue;
            mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
        }

        var lighting = new GameObject("02_Lighting_1930").transform;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(.28f,.30f,.36f);
        RenderSettings.ambientIntensity = .8f;
        RenderSettings.fog = false;
        RenderSettings.skybox = null;
        foreach (float x in new[] {-4.3f,1.7f})
            foreach (float y in new[] {2f,6f,10f})
                Lamp("Ceiling_LED", P(x,y,3.08f), new Color(1,.94f,.85f), 3.5f, 7.5f, lighting);
        for (int i=0;i<3;i++) Lamp("Corridor_LED",P(6.4f,2+i*4,3.05f),new Color(.78f,.86f,1),1.8f,5,lighting);
        Lamp("Night_Window_Fill", P(-7.1f,6,2.3f),new Color(.3f,.43f,.72f),1,10,lighting);

        var cast = new GameObject("03_Characters_StaticBlocking").transform;
        var minh = Character("MINH",P(3.2f,1.28f,-.36f),P(3.2f,3,0),cast);
        Sit(minh);
        var nam = Character("NAM",P(1.9f,1.28f,-.38f),P(1.9f,3,0),cast);
        Sit(nam);
        // Both students remain at the last desk; An is reviewing a drawing at the front.
        var an = Character("AN",P(-3.3f,10.85f,0),P(-2.6f,9,0),cast);
        Aim(an,"LeftUpperArm","LeftLowerArm",P(-3.12f,10.55f,1.05f));
        Aim(an,"LeftLowerArm","LeftHand",P(-3,10.15f,.88f));
        Aim(an,"RightUpperArm","RightLowerArm",P(-3.56f,10.55f,1.05f));
        Aim(an,"RightLowerArm","RightHand",P(-3.4f,10.16f,.9f));
        var props = new GameObject("04_DesignReview_Props").transform;
        var paper = Solid("Paper_Offwhite",new Color(.84f,.84f,.77f));
        var ink = Solid("Plan_Ink",new Color(.09f,.18f,.23f));
        Drawing(P(3.22f,1.85f,.806f),props,paper,ink);
        Drawing(P(1.92f,1.85f,.806f),props,paper,ink);
        Drawing(P(-4.45f,10.52f,.82f),props,paper,ink);

        var marks = new GameObject("05_Staging_Markers").transform;
        Marker("Minh_LastDesk_Seat",P(3.2f,1.28f,.46f),marks);
        Marker("Nam_LastDesk_Seat",P(1.9f,1.28f,.46f),marks);
        Marker("An_ReviewPosition",P(-3.3f,10.85f,0),marks);
        Marker("Nam_Next_ReviewPosition",P(-3.1f,9.65f,0),marks);
        Marker("Front_Door_Exit",P(5.7f,10.8f,0),marks);
        var cameras = new GameObject("06_Review_Cameras").transform;
        var main = CameraAt("Main Camera",P(-6.7f,.65f,2.1f),P(-.3f,6.1f,1.1f),67,cameras,true);
        CameraAt("Review_Minh_Nam",P(.05f,4.25f,1.65f),P(2.55f,1.55f,.98f),54,cameras,false);
        CameraAt("Review_An_Front",P(-.7f,8.2f,1.65f),P(-3.8f,10.65f,1.1f),54,cameras,false);
        CameraAt("Review_506_Entry",P(7.05f,8.8f,1.7f),P(4.85f,10.8f,1.85f),60,cameras,false);
        main.gameObject.AddComponent<AudioListener>();

        Validate(scene);
        EditorSceneManager.SaveScene(scene,ScenePath);
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = main.gameObject;
        if (SceneView.lastActiveSceneView != null) SceneView.lastActiveSceneView.AlignViewToObject(main.transform);
        // Only close clean scenes; leave any unsaved user scene untouched.
        for (int i=SceneManager.sceneCount-1;i>=0;i--)
        {
            var other=SceneManager.GetSceneAt(i);
            if(other!=scene && !other.isDirty) EditorSceneManager.CloseScene(other,true);
        }
        EditorApplication.delayCall += CaptureReview;
        File.WriteAllText("Temp/Scene01Build.complete.txt",ScenePath);
        Debug.Log("SCENE01_BUILD_OK: " + ScenePath);
    }

    static void CreateMaterials(string manifest = "materials.json")
    {
        materials.Clear();
        var specs=JsonUtility.FromJson<MaterialList>(File.ReadAllText(Folder+"/"+manifest));
        foreach(var s in specs.materials)
        {
            var mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.name=s.name;
            mat.SetColor("_BaseColor",new Color(s.color[0],s.color[1],s.color[2],s.glass ? .1f : 1));
            mat.SetFloat("_Smoothness",0);
            mat.SetFloat("_Metallic",0);
            mat.SetFloat("_SpecularHighlights",0);
            if(!string.IsNullOrEmpty(s.texture))
            {
                var importer=(TextureImporter)AssetImporter.GetAtPath(s.texture);
                importer.mipmapEnabled=true;
                importer.maxTextureSize=512;
                importer.textureCompression=TextureImporterCompression.Uncompressed;
                importer.filterMode=FilterMode.Bilinear;
                importer.wrapMode=TextureWrapMode.Repeat;
                importer.SaveAndReimport();
                mat.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(s.texture));
                mat.SetColor("_BaseColor",Color.white);
                mat.SetTextureScale("_BaseMap",new Vector2(s.textureScale[0],s.textureScale[1]));
            }
            if(s.glass)
            {
                mat.SetFloat("_Surface",1); mat.SetFloat("_ZWrite",0); mat.SetFloat("_Cull",0);
                mat.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
                mat.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.SetOverrideTag("RenderType","Transparent"); mat.renderQueue=3000;
            }
            if(s.emission)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor",new Color(1,.91f,.77f)*1.8f);
            }
            string path=Folder+"/Materials/"+s.name+".mat";
            var existing=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(existing)
            {
                EditorUtility.CopySerialized(mat,existing);
                UnityEngine.Object.DestroyImmediate(mat);
                mat=existing;
            }
            else AssetDatabase.CreateAsset(mat,path);
            materials.Add(s.name,mat);
        }
    }

    static GameObject InstantiateModel(string asset,string name)
    {
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"/"+asset+".fbx");
        if(prefab==null) throw new InvalidOperationException("Model not imported: "+asset);
        var obj=(GameObject)PrefabUtility.InstantiatePrefab(prefab);
        obj.name=name;
        foreach(var renderer in obj.GetComponentsInChildren<Renderer>())
        {
            renderer.sharedMaterials=renderer.sharedMaterials.Select(m=>
            {
                if(m==null || !materials.TryGetValue(asset+"__"+m.name,out var material))
                    throw new InvalidOperationException("Unmapped material on "+renderer.name+": "+(m?m.name:"null"));
                return material;
            }).ToArray();
            if(renderer is SkinnedMeshRenderer skin) skin.updateWhenOffscreen=true;
        }
        return obj;
    }

    static Vector3 P(float x,float y,float z) => origin.position+(axisX.position-origin.position)*x+(axisY.position-origin.position)*y+(axisZ.position-origin.position)*z;
    static Transform Find(Transform root,string name)
    {
        var found=root.GetComponentsInChildren<Transform>().FirstOrDefault(t=>t.name==name);
        if(found==null) throw new InvalidOperationException("Missing transform: "+name);
        return found;
    }
    static GameObject Character(string name,Vector3 position,Vector3 facing,Transform parent)
    {
        var obj=InstantiateModel(name,name);
        obj.transform.SetParent(parent);
        // Face by feet-to-toes direction so FBX axis conventions cannot mirror the blocking.
        var forward=Find(obj.transform,"LeftToes").position-Find(obj.transform,"LeftFoot").position;
        forward.y=0;
        var target=facing-position; target.y=0;
        obj.transform.rotation=Quaternion.FromToRotation(forward.normalized,target.normalized)*obj.transform.rotation;
        obj.transform.position=position;
        return obj;
    }
    static void Aim(GameObject obj,string bone,string child,Vector3 target)
    {
        var b=Find(obj.transform,bone); var c=Find(obj.transform,child);
        b.rotation=Quaternion.FromToRotation(c.position-b.position,target-b.position)*b.rotation;
    }
    static void Sit(GameObject obj)
    {
        var head=Find(obj.transform,"Head");
        foreach(var side in new[]{"Left","Right"})
        {
            var hip=Find(obj.transform,side+"UpperLeg");
            var knee=Find(obj.transform,side+"LowerLeg");
            var foot=Find(obj.transform,side+"Foot");
            var forward=(axisY.position-origin.position).normalized;
            Aim(obj,side+"UpperLeg",side+"LowerLeg",hip.position+forward*.4f+Vector3.down*.02f);
            Aim(obj,side+"LowerLeg",side+"Foot",knee.position+Vector3.down*.4f);
            Aim(obj,side+"Foot",side+"Toes",foot.position+forward*.15f-Vector3.up*.055f);
            var shoulder=Find(obj.transform,side+"UpperArm");
            Aim(obj,side+"UpperArm",side+"LowerArm",shoulder.position+forward*.21f+Vector3.down*.15f);
            var elbow=Find(obj.transform,side+"LowerArm");
            Aim(obj,side+"LowerArm",side+"Hand",elbow.position+forward*.26f-Vector3.up*.03f);
        }
        head.rotation=Quaternion.AngleAxis(8,(axisX.position-origin.position).normalized)*head.rotation;
    }
    static void Lamp(string name,Vector3 position,Color color,float intensity,float range,Transform parent)
    {
        var obj=new GameObject(name);obj.transform.SetParent(parent);obj.transform.position=position;
        var light=obj.AddComponent<Light>();light.type=LightType.Point;light.color=color;light.intensity=intensity;light.range=range;
        light.shadows=LightShadows.None;
    }
    static Material Solid(string name,Color color)
    {
        var mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));mat.name=name;
        mat.SetColor("_BaseColor",color);mat.SetFloat("_Smoothness",0);
        AssetDatabase.CreateAsset(mat,Folder+"/Materials/"+name+".mat");return mat;
    }
    static GameObject Box(string name,Vector3 position,Vector3 size,Material material,Transform parent)
    {
        var obj=GameObject.CreatePrimitive(PrimitiveType.Cube);obj.name=name;
        obj.transform.SetParent(parent);obj.transform.position=position;obj.transform.localScale=size;
        obj.GetComponent<Renderer>().sharedMaterial=material;return obj;
    }
    static void Drawing(Vector3 at,Transform parent,Material paper,Material ink)
    {
        var drawing=new GameObject("Housing_Design_Draft").transform;drawing.SetParent(parent);drawing.position=at;
        Box("A3_Sheet",at,new Vector3(.42f,.002f,.297f),paper,drawing);
        foreach(float x in new[]{-.16f,.03f,.16f}) Box("Plan_Wall",at+new Vector3(x,.002f,0),new Vector3(.003f,.001f,.2f),ink,drawing);
        foreach(float z in new[]{-.10f,.02f,.10f}) Box("Plan_Wall",at+new Vector3(0,.002f,z),new Vector3(.32f,.001f,.003f),ink,drawing);
    }
    static void Marker(string name,Vector3 position,Transform parent)
    {
        var obj=new GameObject(name);obj.transform.SetParent(parent);obj.transform.position=position;
    }
    static Camera CameraAt(string name,Vector3 at,Vector3 target,float fov,Transform parent,bool active)
    {
        var obj=new GameObject(name);obj.transform.SetParent(parent);obj.transform.position=at;obj.transform.LookAt(target);
        var cam=obj.AddComponent<Camera>();cam.fieldOfView=fov;cam.nearClipPlane=.04f;cam.farClipPlane=100;
        cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.025f,.038f,.075f);
        cam.enabled=active;if(active)obj.tag="MainCamera";return cam;
    }

    static void Require(bool value,string message) { if(!value) throw new InvalidOperationException(message); }

    [MenuItem("The Hucer/Scene 1/Add seated background NPCs")]
    public static void AddBackgroundNPCs()
    {
        var scene=SceneManager.GetSceneByPath(ScenePath);
        Require(scene.IsValid() && scene.isLoaded,"Open Scene01_H1_506 first");
        Require(!EditorApplication.isPlaying,"Stop Play Mode before editing the scene");
        Require(!scene.GetRootGameObjects().Any(o=>o.name=="07_Background_NPCs"),"Background NPCs already exist; edit their group directly");
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        CreateMaterials("npc_materials.json");
        foreach(var key in new[]{"NPC_MALE","NPC_FEMALE"})
        {
            var importer=AssetImporter.GetAtPath(Folder+"/"+key+".fbx") as ModelImporter;
            Require(importer!=null,"Missing NPC model: "+key);
            importer.importAnimation=false;importer.animationType=ModelImporterAnimationType.Generic;
            importer.SaveAndReimport();
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"/"+key+".fbx");
            foreach(var mat in prefab.GetComponentsInChildren<Renderer>().SelectMany(r=>r.sharedMaterials))
                Require(mat && materials.ContainsKey(key+"__"+mat.name),"Missing NPC material");
            Find(prefab.transform,"Hips");Find(prefab.transform,"LeftToes");
        }
        var environment=scene.GetRootGameObjects().Single(o=>o.name=="01_H1_Room506_ExistingModel");
        origin=Find(environment.transform,"Anchor_Origin");axisX=Find(environment.transform,"Anchor_X");
        axisY=Find(environment.transform,"Anchor_Y");axisZ=Find(environment.transform,"Anchor_Z");
        File.Copy(ScenePath,"Temp/Scene01_before_NPCs.unity",true);
        SceneManager.SetActiveScene(scene);
        var group=new GameObject("07_Background_NPCs");
        int male=0,female=0;
        try
        {
            // Source rows run from the rear (0) to the board (5); columns 0/1 share the teacher's side.
            float[] columns={-5.4f,-3f,.4f,2.8f};
            for(int row=0;row<6;row++) for(int col=0;col<4;col++)
            {
                if((col<2 && row>=3) || (row==0 && col==3)) continue;
                for(int seat=0;seat<2;seat++)
                {
                    bool isMale=(row+col+seat)%2==0;
                    string key=isMale?"NPC_MALE":"NPC_FEMALE";
                    float x=columns[col]+(seat==0?-.55f:.55f),y=1.28f+row*1.38f;
                    var npc=Character(key,P(x,y,0),P(x,y+1,0),group.transform);
                    npc.name=key+"_Row"+(6-row)+"_Desk"+(col+1)+"_Seat"+(seat+1);
                    npc.transform.position+=Vector3.up*(.48f-Find(npc.transform,"Hips").position.y);
                    Sit(npc);
                    Require(!(col<2 && row>=3),"Teacher-side front three rows must remain empty");
                    if(isMale)male++;else female++;
                }
            }
            Require(male==17 && female==17 && group.transform.childCount==34,"Expected 17 male and 17 female NPCs");
            var seats=group.GetComponentsInChildren<SkinnedMeshRenderer>();
            Require(seats.Length==34,"Each NPC must have one skinned mesh");
            foreach(var npc in group.transform.Cast<Transform>())
            {
                var localY=Vector3.Dot(npc.position-origin.position,(axisY.position-origin.position).normalized);
                var localX=Vector3.Dot(npc.position-origin.position,(axisX.position-origin.position).normalized);
                Require(localX> -1.3f || localY<5.42f,"NPC entered the reserved teacher-side rows");
                Require(Vector3.Distance(Find(npc,"Hips").position,npc.position)<1.1f,"Invalid NPC scale");
            }
            Validate(scene);
            Undo.RegisterCreatedObjectUndo(group,"Add classroom background NPCs");
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            File.WriteAllText("Temp/Scene01NPCs.complete.txt","34 NPCs: 17 male / 17 female. Two per available desk. Teacher-side front three rows empty. Minh/Nam desk unchanged.");
            EditorApplication.delayCall+=CaptureReview;
            Debug.Log("SCENE01_NPCS_OK: 34 seated NPCs; teacher-side front three rows empty");
        }
        catch { UnityEngine.Object.DestroyImmediate(group);throw; }
    }

    [MenuItem("The Hucer/Scene 1/Update materials and capture review")]
    public static void RefreshReview()
    {
        var scene=SceneManager.GetSceneByPath(ScenePath);
        Require(scene.IsValid() && scene.isLoaded,"Open Scene01_H1_506 first");
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        CreateMaterials();
        var environment=scene.GetRootGameObjects().First(o=>o.name=="01_H1_Room506_ExistingModel");
        origin=Find(environment.transform,"Anchor_Origin");axisX=Find(environment.transform,"Anchor_X");
        axisY=Find(environment.transform,"Anchor_Y");axisZ=Find(environment.transform,"Anchor_Z");
        foreach(var root in new[]{environment,GameObject.Find("MINH"),GameObject.Find("NAM"),GameObject.Find("AN")})
        {
            string asset=root==environment?"H1_Room506":root.name;
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"/"+asset+".fbx");
            if(asset=="MINH" || asset=="NAM")
            {
                root.transform.position=asset=="MINH"?P(3.2f,1.28f,-.36f):P(1.9f,1.28f,-.38f);
                Find(root.transform,"Head").localRotation=Find(prefab.transform,"Head").localRotation;
                Sit(root);
            }
            foreach(var renderer in root.GetComponentsInChildren<Renderer>())
            {
                var source=prefab.GetComponentsInChildren<Renderer>().Single(r=>r.name==renderer.name);
                renderer.sharedMaterials=source.sharedMaterials.Select(m=>materials[asset+"__"+m.name]).ToArray();
                if(renderer is SkinnedMeshRenderer skin)
                {
                    skin.localBounds=((SkinnedMeshRenderer)source).localBounds;
                    skin.updateWhenOffscreen=true;
                }
            }
        }
        RenderSettings.ambientLight=new Color(.28f,.30f,.36f);
        var main=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Camera>()).Single(c=>c.name=="Main Camera");
        main.transform.position=P(-6.7f,.65f,2.1f);main.transform.LookAt(P(-.3f,6.1f,1.1f));
        foreach(var light in scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Light>()).Where(l=>l.name=="Ceiling_LED"))
        {
            light.intensity=3.5f;light.color=new Color(1,.94f,.85f);
        }
        Validate(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        EditorApplication.delayCall+=CaptureReview;
    }
    static void Validate(Scene scene)
    {
        var renderers=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Renderer>()).ToArray();
        Require(renderers.Length>100,"Missing environment meshes");
        var cast=scene.GetRootGameObjects().Single(o=>o.name=="03_Characters_StaticBlocking");
        Require(cast.GetComponentsInChildren<SkinnedMeshRenderer>().Length==3,"Expected three story characters");
        Require(AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Materials/NAM__Trousers_Flat.mat")!=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Materials/MINH__Trousers_Flat.mat"),"Character materials must stay separate");
        foreach(var r in renderers) foreach(var mat in r.sharedMaterials)
            Require(mat && mat.shader && (mat.shader.name=="Universal Render Pipeline/Lit" ||
                (r.GetComponent<TextMesh>() && mat.shader.name=="TheHucer/WorldText")),"Missing/unsupported material: "+r.name);
        Require(scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Camera>()).Count(c=>c.enabled)==1,"Expected one active camera");
        var desks=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<MeshFilter>())
            .Select(m=>System.Text.RegularExpressions.Regex.Match(m.name,@"_Desk_R\d+_C\d+_").Value).Where(n=>n.Length>0).Distinct().ToArray();
        var report=new System.Text.StringBuilder("SCENE01_VALIDATION_OK\nRoom 506, 19:30; "+desks.Length/4+" rows / "+desks.Length+" desk units.\n");
        report.AppendLine("Renderer count: "+renderers.Length);
        foreach(var r in renderers.OfType<SkinnedMeshRenderer>())
        {
            report.AppendLine(r.name+" bones="+r.bones.Length+" bounds="+r.bounds);
            foreach(var bone in r.bones.Where(b=>b.name=="LeftFoot" || b.name=="Hips"))
                report.AppendLine("  "+bone.name+" position="+bone.position);
        }
        report.AppendLine("Room axes: "+(axisX.position-origin.position)+", "+(axisY.position-origin.position)+", "+(axisZ.position-origin.position));
        File.WriteAllText("Temp/Scene01Validation.txt",report.ToString());
    }

    [MenuItem("The Hucer/Scene 1/Capture review cameras")]
    public static void CaptureReview()
    {
        var scene=SceneManager.GetSceneByPath(ScenePath);
        if(!scene.IsValid() || !scene.isLoaded) throw new InvalidOperationException("Open Scene01_H1_506 first");
        string output=Path.GetFullPath("Scene01_Review");Directory.CreateDirectory(output);
        foreach(var cam in scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Camera>()))
        {
            var previous=RenderTexture.active;
            var target=new RenderTexture(1280,720,24);
            var texture=new Texture2D(1280,720,TextureFormat.RGB24,false);
            var oldTarget=cam.targetTexture;
            try
            {
                cam.targetTexture=target;cam.Render();cam.Render();RenderTexture.active=target;
                texture.ReadPixels(new Rect(0,0,1280,720),0,0);texture.Apply();
                File.WriteAllBytes(Path.Combine(output,cam.name.Replace(' ','_')+".png"),texture.EncodeToPNG());
            }
            finally { cam.targetTexture=oldTarget;RenderTexture.active=previous;target.Release();UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(texture); }
        }
        Debug.Log("SCENE01_REVIEW_OK: "+output);
    }
}
