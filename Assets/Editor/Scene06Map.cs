using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object=UnityEngine.Object;

public static partial class Scene06Setup
{
    const string Root="Assets/TheHucer/Scene06/", Route=Root+"H1_Search.fbx", Baked=Root+"HaWalk.asset";
    [Serializable] class Spec { public string name,texture; public float[] color; }
    [Serializable] class Specs {public Spec[] materials;}
    static T Load<T>(string file) where T:Object => AssetDatabase.LoadAssetAtPath<T>(file) ?? throw new FileNotFoundException(file);
    static Scene02Story OpenMap()
    {
        EditorSceneManager.OpenScene(Scene02Setup.ScenePath);
        var n=Object.FindAnyObjectByType<Scene02Story>();
        Object.DestroyImmediate(n.nightMap.gameObject);
        Object.DestroyImmediate(GameObject.Find("Scene02_Flashlight_UnderMinhDesk"));
        Object.DestroyImmediate(n.exits[0].transform.parent.gameObject);
        Object.DestroyImmediate(n.gateViewStart.parent.gameObject);
        n.exits=Array.Empty<WorldInteractable>();
        var importer=(ModelImporter)AssetImporter.GetAtPath(Route);
        if(!importer.isReadable || importer.importAnimation) {importer.importAnimation=false;importer.isReadable=true;importer.SaveAndReimport();}
        var map=Object.Instantiate(Load<GameObject>(Route));
        map.name="H1 · 6 tầng"; n.nightMap=map.transform;
        var spec=JsonUtility.FromJson<Specs>(File.ReadAllText(Root+"materials.json")).materials.ToDictionary(m=>m.name);
        var mats=new Dictionary<string,Material>();
        Material Resolve(Material m)
        {
            if(mats.TryGetValue(m.name,out var mat))return mat;
            if(!m.name.StartsWith("VM_"))mat=Load<Material>("Assets/TheHucer/Scene02/Materials/"+m.name+".mat");
            else
            {
                var data=spec[m.name];
                string file=Root+m.name+".mat";
                mat=AssetDatabase.LoadAssetAtPath<Material>(file);
                if(!mat)
                {
                    mat=m.name=="VM_Kinh"?new Material(Load<Material>("Assets/TheHucer/Scene02/Materials/M_F6_ClearGlass.mat")):new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    AssetDatabase.CreateAsset(mat,file);
                }
                var c=data.color;
                var tint=new Color(c[0],c[1],c[2]).gamma;
                mat.SetColor("_BaseColor",m.name=="VM_Kinh"?new Color(.64f,.79f,.85f,.09f):tint);
                mat.SetFloat("_Smoothness",.08f); mat.SetFloat("_Cull",0);
                if(!string.IsNullOrEmpty(data.texture)){mat.SetTexture("_BaseMap",Load<Texture2D>(data.texture));mat.SetColor("_BaseColor",Color.white);}
                EditorUtility.SetDirty(mat);
            }
            return mats[m.name]=mat;
        }
        foreach(var renderer in map.GetComponentsInChildren<MeshRenderer>())
        {
            renderer.sharedMaterials=renderer.sharedMaterials.Select(Resolve).ToArray();
            renderer.gameObject.AddComponent<MeshCollider>().sharedMesh=renderer.GetComponent<MeshFilter>().sharedMesh;
        }
        n.player.GetComponent<CharacterController>().radius=.225f;
        n.player.GetComponent<CharacterController>().skinWidth=.026f;
        n.player.flashlight.gameObject.SetActive(true);
        n.player.flashlight.enabled=false;
        return n;
    }
    // Bake once from the actual school meshes. Door leaves which move at runtime are not static walls.
    public static void Bake()
    {
        var n=OpenMap();
        var sources=new List<NavMeshBuildSource>();
        var leaves=new HashSet<Transform>(new[]{n.frontDoor,n.rearDoor}.SelectMany(d=>d.leftLeaf.Concat(d.rightLeaf)));
        foreach(var filter in Object.FindObjectsByType<MeshFilter>())
        {
            if(!filter.sharedMesh || filter.name.StartsWith("Leaf_") || leaves.Contains(filter.transform) ||
                filter.GetComponent<Renderer>().sharedMaterials.Any(m=>m.name.Contains("DoorLeaf")) ||
                (!filter.transform.IsChildOf(n.nightMap) && !filter.transform.IsChildOf(n.player.GetComponent<EmptyDeskPassage>().environment)))continue;
            sources.Add(new NavMeshBuildSource{shape=NavMeshBuildSourceShape.Mesh,sourceObject=filter.sharedMesh,transform=filter.transform.localToWorldMatrix,area=0});
        }
        var settings=NavMesh.GetSettingsByIndex(0);
        settings.agentRadius=.185f;settings.agentHeight=1.64f;settings.agentClimb=.245f;
        settings.agentSlope=48;settings.minRegionArea=.55f;
        settings.overrideVoxelSize=true;settings.voxelSize=.055f;settings.overrideTileSize=true;settings.tileSize=192;
        var data=NavMeshBuilder.BuildNavMeshData(settings,sources,new Bounds(new Vector3(-4,-5,14),new Vector3(25,25,148)),Vector3.zero,Quaternion.identity);
        if(!data)throw new Exception("NavMesh bake failed");
        var old=AssetDatabase.LoadAssetAtPath<NavMeshData>(Baked);
        if(old) {EditorUtility.CopySerialized(data,old);EditorUtility.SetDirty(old);data=old;}
        else AssetDatabase.CreateAsset(data,Baked);
        AssetDatabase.SaveAssets();
        var handle=NavMesh.AddNavMeshData(data);
        var path=new NavMeshPath();
        Vector3 Snap(Vector3 v)
        {
            if(NavMesh.SamplePosition(v,out var h,1.4f,-1))return h.position;
            Debug.Log("NO_SAMPLE "+v);return v;
        }
        void Probe(Vector3 a,Vector3 b)
        {
            bool ok=NavMesh.CalculatePath(Snap(a),Snap(b),-1,path);
            Debug.Log("ROUTE "+a+" -> "+b+" "+ok+" "+path.status+" "+string.Join(" ",path.corners.Select(p=>p.ToString("F1"))));
        }
        for(int f=1;f<=6;f++)
        {
            float y=(f-5)*3.6f;
            Vector3 P(float x,float z)=>new Vector3(x,y+.03f,z);
            Probe(P(-6.4f,79),P(-6.4f,-56));
            if(f<6){Probe(P(-6.4f,28),P(-6.4f,28)+Vector3.up*3.6f); Probe(P(-6.4f,-35),P(-6.4f,-35)+Vector3.up*3.6f);}
            if(f==1 || (f>=3 && f<=5))Probe(P(-6.4f,28),P(4.15f,35.1f));
            if(f==5)Probe(P(-6.4f,-1.2f),P(1.28f,-4));
            if(f==2 || f==6)Probe(P(-6.4f,-35),P(-12.8f,-34.4f));
        }
        handle.Remove();
        Debug.Log("BAKED6 "+sources.Count);
    }
}
