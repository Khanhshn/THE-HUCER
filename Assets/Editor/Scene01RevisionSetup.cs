using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class Scene01RevisionSetup
{
    const string Request = "Temp/Scene01RevisionSetup.request";
    static Scene01RevisionSetup() { EditorApplication.update += Requested; }
    static void Requested()
    {
        if (!File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        File.Delete(Request);
        try
        {
            var scene = SceneManager.GetSceneByPath("Assets/Scenes/Scene01_H1_506.unity");
            if (!scene.IsValid() || !scene.isLoaded) scene = EditorSceneManager.OpenScene("Assets/Scenes/Scene01_H1_506.unity", OpenSceneMode.Additive);
            Apply(scene);
        }
        catch (Exception e) { File.WriteAllText("Temp/Scene01RevisionSetup.error.txt", e.ToString()); Debug.LogException(e); }
    }
    [MenuItem("The Hucer/Scene 1/Update controls board and presentation desks")]
    public static void Configure() { File.WriteAllText(Request, ""); }
    public static void Apply(Scene scene)
    {
        SceneManager.SetActiveScene(scene);
        var story = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Scene01Story>(true)).Single();
        var root = scene.GetRootGameObjects().Single(r => r.name == "10_Scene01_Story").transform;
        story.sceneFlashlight = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).Single(t => t.name == "Flashlight_Pickup_TEST").gameObject;
        story.sceneFlashlight.SetActive(false); story.player.flashlight.gameObject.SetActive(false);
        var boxes = story.presentation.GetComponents<BoxCollider>();
        var second = boxes.Length > 1 ? boxes[1] : story.presentation.gameObject.AddComponent<BoxCollider>();
        second.center = story.presentation.transform.InverseTransformPoint(story.P(-3, 8.525f, .85f));
        second.size = boxes[0].size;
        var board = root.Find("Scene01_ControlsBoard");
        if (!board)
        {
            board = new GameObject("Scene01_ControlsBoard").transform; board.SetParent(root);
            board.position = story.P(1.45f, .12f, 2.05f);
            var forward = (story.mapY.position - story.mapOrigin.position).normalized;
            board.rotation = Quaternion.LookRotation(-forward, Vector3.up);
            var materials = "Assets/TheHucer/Scene01/Materials/";
            var green = AssetDatabase.LoadAssetAtPath<Material>(materials + "H1_Room506__M_F6_Chalkboard.mat");
            var frame = AssetDatabase.LoadAssetAtPath<Material>(materials + "H1_Room506__M_F6_WarmWhitePVC.mat");
            Part(board, "Chalkboard", Vector3.zero, new Vector3(4.76f, 1.5f, .055f), green);
            foreach (float sign in new[] { -1f, 1f })
            {
                Part(board, "Frame_Vertical", new Vector3(sign * 2.40f, 0, -.012f), new Vector3(.04f, 1.58f, .07f), frame);
                Part(board, "Frame_Horizontal", new Vector3(0, sign * .77f, -.012f), new Vector3(4.84f, .04f, .07f), frame);
            }
            Part(board, "Chalk_Tray", new Vector3(0, -.79f, -.07f), new Vector3(4.84f, .035f, .16f), frame);
            Text(board, "Title", new Vector3(0, .64f, -.043f), Scene01ControlsBoard.Section.Title, 64, .024f, TextAnchor.UpperCenter);
            Text(board, "Movement", new Vector3(-2.18f, .31f, -.043f), Scene01ControlsBoard.Section.Movement, 56, .018f, TextAnchor.UpperLeft);
            Text(board, "Stamina", new Vector3(.08f, .31f, -.043f), Scene01ControlsBoard.Section.Stamina, 56, .018f, TextAnchor.UpperLeft);
        }
        var details = new StringBuilder();
        foreach (var skin in story.minhModel.GetComponentsInChildren<SkinnedMeshRenderer>())
            details.AppendLine("Bones: " + string.Join(",", skin.bones.Select(b => b.name)));
        foreach (var mesh in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MeshRenderer>()).Where(r => r.sharedMaterial && r.sharedMaterial.name.Contains("Chalkboard")))
            details.AppendLine("Board: " + mesh.name + " center=" + mesh.bounds.center + " size=" + mesh.bounds.size);
        Physics.SyncTransforms(); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        File.WriteAllText("Temp/Scene01RevisionSetup.complete.txt", "PASS: flashlight hidden; two presentation tables; 4.84m framed controls board only in scene 1.\n" + details);
        Debug.Log("SCENE01_REVISION_SETUP_OK");
    }
    static void Part(Transform parent, string name, Vector3 at, Vector3 size, Material material)
    {
        var obj = GameObject.CreatePrimitive(PrimitiveType.Cube); obj.name = name; obj.transform.SetParent(parent);
        obj.transform.localPosition = at; obj.transform.localRotation = Quaternion.identity; obj.transform.localScale = size;
        obj.GetComponent<Renderer>().sharedMaterial = material;
    }
    static void Text(Transform parent, string name, Vector3 at, Scene01ControlsBoard.Section section, int size, float characterSize, TextAnchor anchor)
    {
        var obj = new GameObject(name); obj.transform.SetParent(parent); obj.transform.localPosition = at; obj.transform.localRotation = Quaternion.identity;
        var text = obj.AddComponent<TextMesh>(); text.font = Resources.Load<Font>("BackpackHUD/BeVietnamPro-Regular");
        text.fontSize = size; text.characterSize = characterSize; text.anchor = anchor; text.alignment = anchor == TextAnchor.UpperCenter ? TextAlignment.Center : TextAlignment.Left;
        text.color = new Color(.9f, .92f, .84f); text.lineSpacing = 1.25f;
        obj.GetComponent<Renderer>().sharedMaterial = text.font.material;
        var content = obj.AddComponent<Scene01ControlsBoard>(); content.section = section; content.Refresh();
    }
}
