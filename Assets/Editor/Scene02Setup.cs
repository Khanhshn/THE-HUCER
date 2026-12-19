using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static partial class Scene02Setup
{
    const string Request = "Temp/Scene02Setup.request", Folder = "Assets/TheHucer/Scene02";
    public const string ScenePath = "Assets/Scenes/Scene02_H1_Night.unity";
    [Serializable] sealed class Specs { public Spec[] materials; }
    [Serializable] sealed class Spec { public string name, texture; public float[] color; public bool glass; }
    static Scene02Setup() { EditorApplication.update += Requested; }
    static void Requested()
    {
        if (!File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        File.Delete(Request);
        try { Build(); }
        catch (Exception e) { File.WriteAllText("Temp/Scene02Setup.error.txt", e.ToString()); Debug.LogException(e); }
    }
    [MenuItem("The Hucer/Scene 2/Build night chapter")]
    public static void Build()
    {
        if (File.Exists(ScenePath)) throw new InvalidOperationException("Scene 2 already exists; edit it instead of replacing it.");
        var source = SceneManager.GetSceneByPath("Assets/Scenes/Scene01_H1_506.unity");
        if (!source.IsValid() || !source.isLoaded) source = EditorSceneManager.OpenScene("Assets/Scenes/Scene01_H1_506.unity", OpenSceneMode.Additive);
        var original = source.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Scene01Story>()).Single();
        AddPassage(original.player, original.mapOrigin, original.mapY, source);
        EditorSceneManager.MarkSceneDirty(source); EditorSceneManager.SaveScene(source);
        EditorSceneManager.SaveScene(source, ScenePath, true);
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive); SceneManager.SetActiveScene(scene);
        var roots = scene.GetRootGameObjects(); var story = roots.SelectMany(r => r.GetComponentsInChildren<Scene01Story>()).Single();
        var player = story.player; var origin = story.mapOrigin; var mapY = story.mapY;
        Vector3 P(float x, float y, float z) => story.P(x, y, z);
        Vector3 G(float x, float y, float z) => P(x, y - 81.6f, z - 15.16f);
        var night = player.gameObject.AddComponent<Scene02Story>(); night.player = player; night.standPoint = player.standPoint;
        night.frontDoor = story.frontDoor; night.rearDoor = story.rearDoor;
        foreach (var door in new[] {night.frontDoor, night.rearDoor}) { door.story = null; door.nightStory = night; }
        var pickup = story.sceneFlashlight; pickup.name = "Scene02_Flashlight_UnderMinhDesk"; pickup.SetActive(true);
        // Shelf top at 0.5875 m plus half the lens height. Face the lens towards the aisle.
        pickup.transform.position = P(3.28f, 3.105f, .615f); pickup.transform.rotation = Quaternion.Euler(0, 90, 0);
        var item = pickup.GetComponent<WorldInteractable>(); item.available = true; item.itemId = "flashlight";
        item.displayName = "Nhặt đèn pin"; item.displayNameEn = "Pick up flashlight";
        player.flashlight.gameObject.SetActive(true); player.flashlight.enabled = false;
        player.flashlight.range = 22; player.flashlight.intensity = 7; player.flashlight.shadows = LightShadows.Soft;
        player.view.farClipPlane = 220; player.view.backgroundColor = new Color(.003f, .005f, .012f);
        player.GetComponent<CharacterController>().stepOffset = .22f;
        foreach (var root in roots.Where(r => new[] {"02_Lighting_1930", "07_Background_NPCs", "04_DesignReview_Props", "05_Staging_Markers", "06_Review_Cameras"}.Contains(r.name))) UnityEngine.Object.DestroyImmediate(root);
        var cast = roots.Single(r => r && r.name == "03_Characters_StaticBlocking").transform;
        foreach (Transform child in cast.Cast<Transform>().ToArray()) if (child != story.minhModel) UnityEngine.Object.DestroyImmediate(child.gameObject);
        foreach (string name in new[] {"NPC_Collisions", "Corridor_Boundaries", "Classroom_LightSwitch"})
        {
            var obj = player.transform.parent.Find(name); if (obj) UnityEngine.Object.DestroyImmediate(obj.gameObject);
        }
        var storyRoot = roots.Single(r => r && r.name == "10_Scene01_Story").transform;
        foreach (Transform child in storyRoot.Cast<Transform>().ToArray())
            if (child != night.frontDoor.transform && child != night.rearDoor.transform) UnityEngine.Object.DestroyImmediate(child.gameObject);
        var environment = roots.Single(r => r && r.name == "01_H1_Room506_ExistingModel").transform;
        foreach (var mesh in environment.GetComponentsInChildren<MeshFilter>(true).Where(m => m.name.StartsWith("Hall_"))) UnityEngine.Object.DestroyImmediate(mesh.gameObject);
        foreach (var renderer in environment.GetComponentsInChildren<Renderer>())
            if (renderer.sharedMaterial && renderer.sharedMaterial.IsKeywordEnabled("_EMISSION"))
            { var block = new MaterialPropertyBlock(); block.SetColor("_EmissionColor", Color.black); renderer.SetPropertyBlock(block); }
        night.darkFixtures = environment.GetComponentsInChildren<Renderer>().Where(r => r.sharedMaterial && r.sharedMaterial.IsKeywordEnabled("_EMISSION")).ToArray();
        var passage = player.GetComponent<EmptyDeskPassage>(); passage.people = new CapsuleCollider[0];
        var map = CreateMap(scene);
        ConfigureHaunting(night,map);
        var mapOrigin = map.GetComponentsInChildren<Transform>().Single(t => t.name == "Night_Anchor_Origin");
        if (Vector3.Distance(mapOrigin.position, origin.position) > .01f) throw new InvalidOperationException("H1 route is misaligned with room 506");
        var exits = new GameObject("13_Scene02_LockedExits").transform;
        var list = new System.Collections.Generic.List<WorldInteractable>();
        for (int i = 0; i < 3; i++) list.Add(Exit(exits, "front_" + (i+1), G(11.67f, 55.59f + i * 3.3f, 2.10f), new Vector3(.12f, 2.68f, 3.02f), "Cửa sảnh chính " + (i+1)));
        list.Add(Exit(exits, "rear", G(-7.49f, 52.0f, 2.07f), new Vector3(.12f, 2.62f, 2.28f), "Cửa ra phía sau sảnh"));
        night.exits = list.ToArray();
        var cinematic = new GameObject("14_Scene02_SecondaryGate_View").transform;
        night.gateViewStart = Marker(cinematic, "Railing_View_Start", G(11.15f, 117.45f, 5.96f));
        night.gateViewEnd = Marker(cinematic, "Railing_Lean_End", G(11f, 120.2f, 4.8f));
        night.gateLookAt = Marker(cinematic, "Closed_Secondary_Gate", map.GetComponentsInChildren<Transform>().Single(t=>t.name=="Night_Anchor_SecondaryGate_LookAt").position);
        night.floorTwoHeight = G(0, 0, 4.36f).y;
        var light = new GameObject("Moonlight_0100").AddComponent<Light>(); light.type = LightType.Directional;
        light.color = new Color(.30f, .43f, .69f); light.intensity = .07f; light.shadows = LightShadows.Hard; light.transform.rotation = Quaternion.Euler(48, -35, 0);
        RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(.14f, .17f, .22f); RenderSettings.ambientIntensity = 1;
        RenderSettings.skybox = null; RenderSettings.fog = false; RenderSettings.reflectionIntensity = 0;
        UnityEngine.Object.DestroyImmediate(player.GetComponent<Scene01OralExam>()); UnityEngine.Object.DestroyImmediate(story);
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
        var buildScenes = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList(); buildScenes.Add(new EditorBuildSettingsScene(ScenePath, true)); EditorBuildSettings.scenes = buildScenes.ToArray();
        EditorSceneManager.CloseScene(scene, true); SceneManager.SetActiveScene(source);
        File.WriteAllText("Temp/Scene02Setup.complete.txt", "PASS: Night scene; empty classroom; under-desk flashlight; H1 route; four main exterior exit groups; save/load and scene-1 transition wired.");
        File.Delete("Temp/Scene02Setup.error.txt");
        Debug.Log("SCENE02_SETUP_OK");
    }
    internal static GameObject CreateMap(Scene scene)
    {
        var importer = (ModelImporter)AssetImporter.GetAtPath(Folder + "/H1_NightRoute.fbx");
        if (importer == null) throw new InvalidOperationException("Missing exported H1 night route");
        importer.importAnimation = false; importer.isReadable = true; importer.SaveAndReimport();
        Directory.CreateDirectory(Folder + "/Materials");
        var specs = JsonUtility.FromJson<Specs>(File.ReadAllText(Folder + "/materials.json"));
        var materials = specs.materials.ToDictionary(s => s.name, s => Material(s));
        var map = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "/H1_NightRoute.fbx"), scene);
        map.name = "12_H1_AllFloors_NightRoute";
        foreach (var renderer in map.GetComponentsInChildren<Renderer>()) renderer.sharedMaterials = renderer.sharedMaterials.Select(m => materials[m.name]).ToArray();
        foreach (var filter in map.GetComponentsInChildren<MeshFilter>()) if (filter.sharedMesh) filter.gameObject.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
        return map;
    }
    static void AddPassage(MinhPlayerController player, Transform origin, Transform y, Scene scene)
    {
        var passage = player.GetComponent<EmptyDeskPassage>(); if (!passage) passage = player.gameObject.AddComponent<EmptyDeskPassage>();
        passage.player = player; passage.mapOrigin = origin; passage.mapY = y;
        passage.environment = scene.GetRootGameObjects().Single(r => r.name == "01_H1_Room506_ExistingModel").transform;
        passage.people = player.transform.parent.Find("NPC_Collisions").GetComponentsInChildren<CapsuleCollider>(true);
    }
    static Material Material(Spec spec)
    {
        string path = Folder + "/Materials/" + spec.name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path); if (!material) { material = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(material, path); }
        var color = new Color(spec.color[0], spec.color[1], spec.color[2], spec.glass ? Mathf.Min(.22f, spec.color[3]) : 1);
        material.SetColor("_BaseColor", color); material.SetFloat("_Smoothness", .08f); material.SetFloat("_Cull", spec.glass || spec.name.Contains("SignLetter") ? 0 : 2);
        material.DisableKeyword("_EMISSION"); material.SetColor("_EmissionColor", Color.black);
        if (!string.IsNullOrEmpty(spec.texture)) { var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(spec.texture); material.SetTexture("_BaseMap", texture); }
        if (spec.glass)
        {
            material.SetFloat("_Surface", 1); material.SetFloat("_ZWrite", 0); material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); material.SetOverrideTag("RenderType", "Transparent"); material.renderQueue = 3000;
        }
        EditorUtility.SetDirty(material); return material;
    }
    static WorldInteractable Exit(Transform parent, string id, Vector3 position, Vector3 size, string name)
    {
        var obj = new GameObject("Exit_"+id); obj.transform.SetParent(parent); obj.transform.position = position;
        obj.AddComponent<BoxCollider>().size = size;
        var item = obj.AddComponent<WorldInteractable>(); item.action = WorldInteractable.Interaction.Custom; item.itemId = "scene02_exit_"+id;
        item.displayName = "Thử mở " + name.ToLowerInvariant(); item.displayNameEn = "Try locked exit"; return item;
    }
    static Transform Marker(Transform parent, string name, Vector3 position)
    { var marker = new GameObject(name).transform; marker.SetParent(parent); marker.position = position; return marker; }
}
