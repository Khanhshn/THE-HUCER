using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static partial class Scene02Setup
{
    const string HaFolder="Assets/TheHucer/Scene03/";
    static Material HaMaterial(string name,string shader)
    {
        string path=HaFolder+"Materials/"+name+".mat";
        var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!mat) {mat=new Material(Shader.Find(shader));AssetDatabase.CreateAsset(mat,path);}
        EditorUtility.SetDirty(mat);
        return mat;
    }
    internal static void ConfigureHaunting(Scene02Story night,GameObject map)
    {
        var pieces=map.GetComponentsInChildren<Transform>();
        var pivots=pieces.Where(t=>t.name.StartsWith("Pivot_")).ToArray();
        if(pivots.Length!=21 || pivots.Any(p=>!pieces.Any(t=>t.name.StartsWith("Leaf_"+p.name.Substring(6)+"__"))))
            throw new InvalidOperationException("Expected 21 separate H1 door assemblies: "+string.Join(",",pivots.Select(p=>p.name)));
        night.nightMap=map.transform;
        Directory.CreateDirectory(HaFolder+"Materials");
        var specs=JsonUtility.FromJson<Specs>(File.ReadAllText(HaFolder+"HaMaterials.json")).materials.ToDictionary(s=>s.name);
        var importer=(ModelImporter)AssetImporter.GetAtPath(HaFolder+"Ha.fbx");
        importer.importBlendShapes=true; importer.importAnimation=false; importer.optimizeGameObjects=false; importer.SaveAndReimport();
        var model=AssetDatabase.LoadAssetAtPath<GameObject>(HaFolder+"Ha.fbx");
        if(night.spirit) UnityEngine.Object.DestroyImmediate(night.spirit.gameObject);
        night.spirit=new GameObject("15_Ha_Ghost").transform;
        var ha=(GameObject)PrefabUtility.InstantiatePrefab(model,night.gameObject.scene);
        ha.transform.SetParent(night.spirit,false);
        var skin=ha.GetComponentInChildren<SkinnedMeshRenderer>();
        skin.sharedMaterials=skin.sharedMaterials.Select(m=>{
            var spec=specs[m.name];
            bool face=m.name=="HA_Concept_Face_Front";
            var mat=HaMaterial(m.name,face ? "TheHucer/HaFace" : "Universal Render Pipeline/Lit");
            if(!face)
            {
                var c=spec.color;
                mat.SetColor("_BaseColor",string.IsNullOrEmpty(spec.texture) ? new Color(c[0],c[1],c[2]).gamma : Color.white);
                mat.SetFloat("_Smoothness",.03f); mat.SetFloat("_Cull",0);
            }
            if(!string.IsNullOrEmpty(spec.texture)) mat.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(spec.texture));
            return mat;
        }).ToArray();
        skin.updateWhenOffscreen=true;
        if(skin.sharedMesh.GetBlendShapeIndex("HairSpread")<0 || !skin.sharedMaterials.Any(m=>m.shader.name=="TheHucer/HaFace"))
            throw new InvalidOperationException("Missing hair reveal or face: "+string.Join(",",Enumerable.Range(0,skin.sharedMesh.blendShapeCount).Select(skin.sharedMesh.GetBlendShapeName)));
        night.spirit.gameObject.SetActive(false);
        night.mistMaterial=HaMaterial("HaMist","TheHucer/HaMist");
        night.slamSound=AssetDatabase.LoadAssetAtPath<AudioClip>(HaFolder+"Burst.wav");
        night.scareSound=AssetDatabase.LoadAssetAtPath<AudioClip>(HaFolder+"Fright.wav");
        if(!night.slamSound || !night.scareSound) throw new InvalidOperationException("Missing chapter 3 sounds");
    }
}
