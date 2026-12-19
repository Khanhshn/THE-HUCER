using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static partial class Scene02Setup
{
    const string Evening = "Assets/Scenes/Scene04.unity", Next = "Assets/Scenes/Scene05.unity";
    const string CleanerFolder = "Assets/TheHucer/Scene04/";

    // Build from the current H1 map in an isolated editor project.
    public static void BuildEvening()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        if (!EditorSceneManager.SaveScene(scene,Evening,true)) throw new IOException(Evening);
        scene = EditorSceneManager.OpenScene(Evening);
        var story = UnityEngine.Object.FindAnyObjectByType<Scene02Story>();
        UnityEngine.Object.DestroyImmediate(story.spirit.gameObject);
        UnityEngine.Object.DestroyImmediate(story.gateViewStart.parent.gameObject);
        UnityEngine.Object.DestroyImmediate(GameObject.Find("Scene02_Flashlight_UnderMinhDesk"));
        UnityEngine.Object.DestroyImmediate(GameObject.Find("Moonlight_0100"));
        story.player.flashlight.gameObject.SetActive(false);
        story.mistMaterial = null; story.scareSound = null; story.slamSound = null;
        story.exits[0].transform.parent.name = "13_H1_Exits";
        foreach (var exit in story.exits)
        {
            exit.available = false;
            exit.GetComponent<BoxCollider>().enabled = false;
        }
        BuildCleaner(story,scene);
        LightEvening(story);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new IOException(Evening);
        var scenes = EditorBuildSettings.scenes.Where(s => s.path != Evening && s.path != Next).ToList();
        scenes.Add(new EditorBuildSettingsScene(Evening,true));
        scenes.Add(new EditorBuildSettingsScene(Next,true));
        EditorBuildSettings.scenes = scenes.ToArray();
        AssetDatabase.SaveAssets();
        Debug.Log("SCENE04_BUILT "+story.cleanerMotion.length+"s "+story.cleaner.GetComponentsInChildren<SkinnedMeshRenderer>().Length+" skins");
    }

    static void BuildCleaner(Scene02Story story, Scene scene)
    {
        const string path = CleanerFolder+"Cleaner.fbx";
        var importer = (ModelImporter)AssetImporter.GetAtPath(path);
        importer.importAnimation = true;
        importer.animationType = ModelImporterAnimationType.Generic;
        importer.animationCompression = ModelImporterAnimationCompression.Off;
        importer.importBlendShapes = true;
        importer.SaveAndReimport();
        var clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview__"));
        story.cleanerMotion = clip;
        var root = new GameObject("16_Co_Lao_Cong_C04").transform;
        root.position = new Vector3(-2.16f,.012f,-.84f);
        root.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(story.player.transform.position-root.position,Vector3.up));
        var obstacle = root.gameObject.AddComponent<CapsuleCollider>();
        obstacle.radius = .265f; obstacle.height = 1.65f; obstacle.center = Vector3.up*.825f;
        story.cleaner = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path),scene);
        story.cleaner.transform.SetParent(root,false);
        var animator = story.cleaner.GetComponent<Animator>();
        if (animator) animator.enabled = false;
        var colors = JsonUtility.FromJson<Specs>(File.ReadAllText(CleanerFolder+"CleanerColors.json")).materials.ToDictionary(s=>s.name);
        foreach (var skin in story.cleaner.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            skin.updateWhenOffscreen = true;
            skin.sharedMaterials = skin.sharedMaterials.Select(m=>{
                var c = colors[m.name].color;
                var mat = EveningMaterial("C04_"+m.name);
                mat.SetColor("_BaseColor",new Color(c[0],c[1],c[2]).gamma);
                mat.SetFloat("_Smoothness",.04f);
                mat.SetFloat("_Cull",0);
                return mat;
            }).ToArray();
        }
    }
    static Material EveningMaterial(string id)
    {
        var path = CleanerFolder+id+".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!mat) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat,path); }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static void LightEvening(Scene02Story story)
    {
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(.36f,.385f,.44f);
        RenderSettings.ambientIntensity = 1;
        story.player.view.backgroundColor = new Color(.018f,.029f,.069f);
        var fixtures = EveningMaterial("C04_CeilingLight");
        fixtures.EnableKeyword("_EMISSION");
        fixtures.SetColor("_EmissionColor",new Color(1,.96f,.87f)*1.55f);
        fixtures.SetFloat("_Smoothness",0);
        foreach (var r in story.nightMap.GetComponentsInChildren<Renderer>().Concat(story.darkFixtures))
        {
            if (r.sharedMaterial && (r.sharedMaterial.name.Contains("CeilingLED") || r.sharedMaterial.name.Contains("Lamp_Glow")))
                r.sharedMaterial = fixtures;
        }
        var lights = new GameObject("02_Lighting_2200").transform;
        Light Lamp(string id,Vector3 at,float strength,float range,Color color)
        {
            var l=new GameObject(id).AddComponent<Light>();
            l.transform.SetParent(lights,false); l.transform.position=at;
            l.type=LightType.Point;l.intensity=strength;l.range=range;l.color=color;l.shadows=LightShadows.None;
            return l;
        }
        var warm = new Color(1,.94f,.84f);
        var cool = new Color(.83f,.92f,1);
        foreach(float x in new[]{-1.7f,4.3f})
            foreach(float y in new[]{2f,6f,10f}) Lamp("506_LED",new Vector3(x,3.08f,-y),3.5f,7.5f,warm);
        var key=Lamp("506_Rear",new Vector3(-3.25f,2.95f,-2.52f),3.8f,5f,warm);
        key.type=LightType.Spot; key.spotAngle=79; key.innerSpotAngle=52;
        key.transform.LookAt(story.cleaner.transform.position+Vector3.up*.8f);
        key.shadows=LightShadows.Soft; key.shadowStrength=.75f;
        for(int floor=0; floor<6; floor++)
        {
            float h=(floor-4)*3.6f;
            for(float y=2; y<140; y+=6)
                Lamp("Hall_LED",new Vector3(-6.4f,h+2.68f,81.6f-y),3.2f,6.8f,cool);
            foreach(float x in new[]{-2f,3f,8f})
                foreach(float y in new[]{52f,59f}) Lamp("Lobby_LED",new Vector3(-x,h+3,81.6f-y),4,7.3f,warm);
            if(floor<5)
            {
                Lamp("Stair_LED",new Vector3(3.65f,h+4.5f,19.2f),4,7,cool);
                Lamp("Secondary_LED",new Vector3(-11.1f,h+4.5f,-36.4f),4,7,cool);
            }
        }
    }
}
