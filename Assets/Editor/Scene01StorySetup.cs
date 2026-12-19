using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class Scene01StorySetup
{
    const string Request = "Temp/Scene01StorySetup.request";
    static Scene01StorySetup() { EditorApplication.update += Requested; }
    static void Requested()
    {
        if (!File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        File.Delete(Request);
        try { Configure(); }
        catch (Exception e) { File.WriteAllText("Temp/Scene01StorySetup.error.txt", e.ToString()); Debug.LogException(e); }
    }
    static Transform Find(Transform root, string name) => root.GetComponentsInChildren<Transform>(true).Single(t => t.name == name);
    static void Check(bool ok, string message) { if (!ok) throw new InvalidOperationException(message); }

    [MenuItem("The Hucer/Scene 1/Configure story")]
    public static void Configure()
    {
        var scene = SceneManager.GetSceneByPath("Assets/Scenes/Scene01_H1_506.unity");
        if (!scene.IsValid() || !scene.isLoaded) scene = EditorSceneManager.OpenScene("Assets/Scenes/Scene01_H1_506.unity", OpenSceneMode.Additive);
        SceneManager.SetActiveScene(scene);
        var player = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MinhPlayerController>()).Single();
        if (player.GetComponent<Scene01Story>()) { Scene01RevisionSetup.Apply(scene); File.WriteAllText("Temp/Scene01StorySetup.complete.txt", "Already configured; revision applied"); return; }
        var environment = scene.GetRootGameObjects().Single(r => r.name == "01_H1_Room506_ExistingModel").transform;
        var cast = scene.GetRootGameObjects().Single(r => r.name == "03_Characters_StaticBlocking").transform;
        var story = player.gameObject.AddComponent<Scene01Story>();
        story.player = player; story.minhModel = Find(cast, "MINH"); story.namModel = Find(cast, "NAM"); story.anModel = Find(cast, "AN");
        story.mapOrigin = Find(environment, "Anchor_Origin"); story.mapX = Find(environment, "Anchor_X");
        story.mapY = Find(environment, "Anchor_Y"); story.mapZ = Find(environment, "Anchor_Z");
        var root = new GameObject("10_Scene01_Story").transform;
        Vector3 P(float x, float y, float z) => story.P(x, y, z);
        var papers = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>()).Where(t => t.name == "Housing_Design_Draft").ToArray();
        var paper = papers.OrderBy(t => Vector3.Distance(t.position, P(3.22f, 1.85f, .806f))).First();
        Check(Vector3.Distance(paper.position, P(3.22f, 1.85f, .806f)) < .1f, "Minh drawing not found");
        paper.name = "Minh_Drawing";
        story.drawing = Item(paper.gameObject, "drawing", "Nhặt bản vẽ", "Pick up drawing");
        var paperMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/TheHucer/Scene01/Materials/Paper_Offwhite.mat");
        var inkMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/TheHucer/Scene01/Materials/Plan_Ink.mat");
        var dark = AssetDatabase.LoadAssetAtPath<Material>("Assets/TheHucer/Scene01/Materials/H1_Room506__M_F6_DarkSteel.mat");
        var book = new GameObject("Minh_Notebook"); book.transform.SetParent(root); book.transform.position = P(2.65f, 1.85f, .803f);
        Part("Pages", book.transform, Vector3.up * .014f, new Vector3(.21f, .027f, .28f), paperMat, true);
        Part("Cover", book.transform, Vector3.up * .03f, new Vector3(.23f, .006f, .30f), dark, false);
        Part("Spine", book.transform, new Vector3(-.11f, .014f, 0), new Vector3(.014f, .035f, .30f), dark, false);
        story.notebook = Item(book, "notebook", "Nhặt sổ tay", "Pick up notebook");
        var present = new GameObject("Present_Drawing"); present.transform.SetParent(root); present.transform.position = P(-5.4f, 8.525f, .85f);
        present.AddComponent<BoxCollider>().size = new Vector3(2.38f, .14f, .9f);
        story.presentation = present.AddComponent<WorldInteractable>(); story.presentation.action = WorldInteractable.Interaction.Custom;
        story.presentation.displayName = "Trình bày bản vẽ"; story.presentation.displayNameEn = "Present your drawing";
        var visual = new GameObject("Presented_Drawing"); visual.transform.SetParent(root); visual.transform.position = P(-5.4f, 8.525f, .785f);
        Part("A3_Sheet", visual.transform, Vector3.zero, new Vector3(.42f, .003f, .30f), paperMat, false);
        for (int i = 0; i < 4; i++) Part("Plan_Line_" + i, visual.transform, new Vector3(-.15f + i * .1f, .002f, 0), new Vector3(.003f, .001f, .23f), inkMat, false);
        for (int i = 0; i < 3; i++) Part("Plan_Cross_" + i, visual.transform, new Vector3(0, .002f, -.1f + i * .1f), new Vector3(.34f, .001f, .003f), inkMat, false);
        story.presentedDrawing = visual; visual.SetActive(false);
        story.teacherCollision = player.transform.parent.GetComponentsInChildren<CapsuleCollider>()
            .OrderBy(c => Vector3.ProjectOnPlane(c.transform.position - story.anModel.position, Vector3.up).sqrMagnitude).First();
        Check(Vector3.ProjectOnPlane(story.teacherCollision.transform.position - story.anModel.position, Vector3.up).magnitude < .1f, "An collision not found");
        story.frontDoor = Door("FRONT", 10.8f, story, root, environment);
        story.rearDoor = Door("REAR", 1.2f, story, root, environment);
        Check(scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<SkinnedMeshRenderer>()).Count() == 37, "Expected Minh, Nam, An and 34 NPCs");
        Check(scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<WorldInteractable>(true)).Count() == 7, "Expected seven interactables");
        Scene01RevisionSetup.Apply(scene);
        File.WriteAllText("Temp/Scene01StorySetup.complete.txt", "PASS: 37 character meshes preserved; drawing + notebook; two closed double doors; paired-desk presentation; story references assigned.");
        Debug.Log("SCENE01_STORY_SETUP_OK");
    }
    static WorldInteractable Item(GameObject obj, string id, string vi, string en)
    {
        var item = obj.AddComponent<WorldInteractable>(); item.action = WorldInteractable.Interaction.Pickup;
        item.itemId = id; item.displayName = vi; item.displayNameEn = en; return item;
    }
    static void Part(string name, Transform parent, Vector3 position, Vector3 size, Material material, bool collision)
    {
        var part = GameObject.CreatePrimitive(PrimitiveType.Cube); part.name = name; part.transform.SetParent(parent);
        part.transform.localPosition = position; part.transform.localScale = size; part.GetComponent<Renderer>().sharedMaterial = material;
        if (!collision) UnityEngine.Object.DestroyImmediate(part.GetComponent<Collider>());
    }
    static Scene01Door Door(string id, float center, Scene01Story story, Transform root, Transform environment)
    {
        var obj = new GameObject(id == "FRONT" ? "Front_Door" : "Rear_Door"); obj.transform.SetParent(root);
        obj.transform.position = story.P(4.92f, center, 1.1f);
        obj.AddComponent<BoxCollider>().size = new Vector3(.16f, 2.2f, 1.7f);
        var interaction = obj.AddComponent<WorldInteractable>(); interaction.action = WorldInteractable.Interaction.Custom;
        interaction.displayName = id == "FRONT" ? "Mở cửa trước" : "Mở cửa sau";
        interaction.displayNameEn = id == "FRONT" ? "Open front door" : "Open rear door";
        var door = obj.AddComponent<Scene01Door>(); door.story = story; door.doorId = id; door.interaction = interaction;
        door.outward = (story.mapX.position - story.mapOrigin.position).normalized;
        door.alongWall = (story.mapY.position - story.mapOrigin.position).normalized;
        door.leftPivot = story.P(4.92f, center - .8f, 0); door.rightPivot = story.P(4.92f, center + .8f, 0);
        var meshes = environment.GetComponentsInChildren<MeshFilter>();
        door.leftLeaf = meshes.Where(m => m.name.Contains("HINGE_506_" + id + "_L_")).Select(m => m.transform).ToArray();
        door.rightLeaf = meshes.Where(m => m.name.Contains("HINGE_506_" + id + "_R_")).Select(m => m.transform).ToArray();
        CloseLeaf(door.leftLeaf, door.leftPivot, door.alongWall);
        CloseLeaf(door.rightLeaf, door.rightPivot, -door.alongWall);
        return door;
    }
    static void CloseLeaf(Transform[] parts, Vector3 pivot, Vector3 direction)
    {
        Check(parts.Length > 0, "Door leaf meshes not found");
        var points = parts.SelectMany(t => t.GetComponent<MeshFilter>().sharedMesh.vertices.Select(v => t.TransformPoint(v))).ToArray();
        Vector3 mean = points.Aggregate(Vector3.zero, (a, b) => a + b) / points.Length;
        float xx = 0, zz = 0, xz = 0;
        foreach (var point in points) { var d = point - mean; xx += d.x * d.x; zz += d.z * d.z; xz += d.x * d.z; }
        float angle = .5f * Mathf.Atan2(2 * xz, xx - zz);
        Vector3 axis = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
        if (Vector3.Dot(axis, mean - pivot) < 0) axis = -axis;
        var rotation = Quaternion.FromToRotation(axis, direction);
        foreach (var part in parts) part.SetPositionAndRotation(pivot + rotation * (part.position - pivot), rotation * part.rotation);
        Check(Vector3.Angle(rotation * axis, direction) < .01f, "Door closure alignment");
    }
}
