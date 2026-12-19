using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class H1StaffRevisionSetup
{
    const string Request = "Temp/H1StaffRevision.request";
    static H1StaffRevisionSetup() { EditorApplication.update += Requested; }
    static void Requested()
    {
        if (!File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        File.Delete(Request);
        try { Apply(); }
        catch (Exception e) { File.WriteAllText("Temp/H1StaffRevision.error.txt",e.ToString()); Debug.LogException(e); }
    }
    [MenuItem("The Hucer/H1/Apply staff rooms and visual fixes")]
    public static void Apply()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        foreach (string folder in new[] {"Assets/TheHucer/Scene01/Textures", "Assets/TheHucer/Scene02/Textures"})
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D",new[]{folder}))
        {
            var importer=(TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
            if (importer.mipmapEnabled && importer.filterMode==FilterMode.Bilinear && importer.anisoLevel==2) continue;
            importer.mipmapEnabled=true;importer.filterMode=FilterMode.Bilinear;importer.anisoLevel=2;importer.SaveAndReimport();
        }
        var pipeline = QualitySettings.renderPipeline as UniversalRenderPipelineAsset ?? GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset;
        if (pipeline) { pipeline.msaaSampleCount=4; EditorUtility.SetDirty(pipeline); }
        foreach (string path in new[] {"Assets/Scenes/Scene01_H1_506.unity", Scene02Setup.ScenePath})
        {
            var scene=SceneManager.GetSceneByPath(path);
            bool opened=!scene.IsValid() || !scene.isLoaded;
            if (opened) scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            var player=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<MinhPlayerController>()).Single();
            player.view.allowMSAA=true;player.flashlight.shadowBias=.08f;player.flashlight.shadowNormalBias=.10f;
            var night=player.GetComponent<Scene02Story>();
            if (night)
            {
                var old=scene.GetRootGameObjects().Single(r=>r.name=="12_H1_AllFloors_NightRoute");
                UnityEngine.Object.DestroyImmediate(old);
                var map=Scene02Setup.CreateMap(scene);
                Scene02Setup.ConfigureHaunting(night,map);
                night.gateLookAt.position=map.GetComponentsInChildren<Transform>().Single(t=>t.name=="Night_Anchor_SecondaryGate_LookAt").position;
                night.gateViewEnd.position=new Vector3(-11f,4.8f-15.16f,-(120.2f-81.6f));
                var environment=player.GetComponent<EmptyDeskPassage>().environment;
                foreach(var mesh in environment.GetComponentsInChildren<MeshFilter>(true).Where(m=>m.name.Contains("SM_506_SharedRearWall"))) mesh.gameObject.SetActive(false);
                night.exits.Last().transform.position=new Vector3(7.49f,2.07f-15.16f,-(52.0f-81.6f));
                RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.14f,.17f,.22f);
            }
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            if (opened && !night) EditorSceneManager.CloseScene(scene,true);
        }
        AssetDatabase.SaveAssets();
        File.Delete("Temp/H1StaffRevision.error.txt");
        File.WriteAllText("Temp/H1StaffRevision.complete.txt","PASS: Replaced night H1 with floor/cell batches; moved rear exit; world mipmaps and MSAA; original chair geometry with collision-only passage; temporary A-correct questions.");
        Debug.Log("H1_STAFF_UNITY_REVISION_OK");
    }
}
