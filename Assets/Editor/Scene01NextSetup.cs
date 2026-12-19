using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class Scene01NextSetup
{
    const string Request = "Temp/Scene01NextSetup.request";
    const string Marker = "11_Scene01_ExamAndRearAisle";
    static Scene01NextSetup() { EditorApplication.update += Requested; }
    static void Requested()
    {
        if (!File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        File.Delete(Request);
        try { Apply(); }
        catch (Exception e) { File.WriteAllText("Temp/Scene01NextSetup.error.txt", e.ToString()); Debug.LogException(e); }
    }
    [MenuItem("The Hucer/Scene 1/Configure oral exam and rear aisle")]
    public static void Apply()
    {
        var scene = SceneManager.GetSceneByPath("Assets/Scenes/Scene01_H1_506.unity");
        if (!scene.IsValid() || !scene.isLoaded) scene = EditorSceneManager.OpenScene("Assets/Scenes/Scene01_H1_506.unity", OpenSceneMode.Additive);
        SceneManager.SetActiveScene(scene);
        var roots = scene.GetRootGameObjects();
        var story = roots.SelectMany(r => r.GetComponentsInChildren<Scene01Story>(true)).Single();
        var env = roots.Single(r => r.name == "01_H1_Room506_ExistingModel").transform;
        var people = roots.Single(r => r.name == "07_Background_NPCs").transform;
        var props = roots.Single(r => r.name == "04_DesignReview_Props").transform;
        Vector3 forward = (story.mapY.position - story.mapOrigin.position).normalized;
        float Y(Vector3 point) => Vector3.Dot(point - story.mapOrigin.position, forward);
        var collisions = story.player.transform.parent.Find("NPC_Collisions").GetComponentsInChildren<CapsuleCollider>(true);
        if (!roots.Any(r => r.name == Marker))
        {
            var removed = env.GetComponentsInChildren<MeshFilter>(true).Where(m => m.name.Contains("_Desk_R2_")).ToArray();
            Check(removed.Length >= 4, "Missing row directly in front of Minh");
            foreach (var mesh in removed) mesh.gameObject.SetActive(false);
            var delta = forward * 1.38f;
            foreach (var mesh in env.GetComponentsInChildren<MeshFilter>(true).Where(m => m.name.Contains("_Desk_R1_"))) mesh.transform.position += delta;
            int hidden = 0, moved = 0;
            foreach (Transform npc in people)
            {
                if (npc.name.Contains("_Row5_")) { npc.gameObject.SetActive(false); hidden++; }
                else if (npc.name.Contains("_Row6_")) { npc.position += delta; moved++; }
            }
            Check(hidden == 8 && moved == 6, "Unexpected rear-row NPC layout");
            foreach (var capsule in collisions)
            {
                float y = Y(capsule.transform.position);
                if (Mathf.Abs(y - 2.66f) < .08f) capsule.gameObject.SetActive(false);
                else if (Mathf.Abs(y - 1.28f) < .08f) capsule.transform.position += delta;
            }
            story.minhModel.position += delta; story.namModel.position += delta;
            story.player.transform.position += delta; story.player.standPoint.position += delta;
            foreach (Transform prop in props) if (Y(prop.position) < 3) prop.position += delta;
            story.notebook.transform.position += delta;
            var review = roots.SelectMany(r => r.GetComponentsInChildren<Camera>(true)).FirstOrDefault(c => c.name == "Review_Minh_Nam");
            if (review) review.transform.position += delta;
            new GameObject(Marker);
        }
        story.rearRowAdvance = 1.38f;
        story.namCollision = collisions.Where(c => c.gameObject.activeSelf).OrderBy(c => Vector3.ProjectOnPlane(c.transform.position - story.namModel.position, Vector3.up).sqrMagnitude).First();
        Check(Vector3.ProjectOnPlane(story.namCollision.transform.position - story.namModel.position, Vector3.up).magnitude < .08f, "Nam collision does not match his moved seat");
        var oral = story.GetComponent<Scene01OralExam>(); if (!oral) oral = story.gameObject.AddComponent<Scene01OralExam>();
        oral.story = story; oral.questionsFile = Resources.Load<TextAsset>("Scene01/OralExam"); story.oralExam = oral;
        var storyRoot = roots.Single(r => r.name == "10_Scene01_Story").transform;
        var seat = storyRoot.Find("Minh_HomeSeat");
        if (!seat)
        {
            seat = new GameObject("Minh_HomeSeat").transform; seat.SetParent(storyRoot);
            var box = seat.gameObject.AddComponent<BoxCollider>(); box.size = new Vector3(.7f, .78f, .30f);
            seat.gameObject.AddComponent<WorldInteractable>();
        }
        seat.position = story.player.transform.position + Vector3.up * .44f;
        story.homeSeat = seat.GetComponent<WorldInteractable>(); story.homeSeat.action = WorldInteractable.Interaction.Custom;
        story.homeSeat.displayName = "Ngồi xuống nghỉ"; story.homeSeat.displayNameEn = "Sit down and rest"; story.homeSeat.available = false;
        FixTeacherDrawing(story, env, props);
        SetBoardMaterial(storyRoot);
        Physics.SyncTransforms();
        int active = roots.SelectMany(r => r.GetComponentsInChildren<SkinnedMeshRenderer>()).Count();
        Check(active == 29, "Expected 26 background NPCs and Minh/Nam/An after removing eight seats");
        Check(Mathf.Abs(Y(story.player.transform.position) - 2.66f) < .01f, "Minh did not move forward one row");
        Check(!env.GetComponentsInChildren<MeshFilter>().Any(m => m.name.Contains("_Desk_R2_")), "Removed row remains active");
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
        File.WriteAllText("Temp/Scene01NextSetup.complete.txt", "PASS: 5 rows / 20 desk units; rear row moved 1.38m; 26 background NPCs; home seat + oral exam; teacher drawing supported; depth-tested board text.\n");
        Debug.Log("SCENE01_NEXT_SETUP_OK");
    }
    static void FixTeacherDrawing(Scene01Story story, Transform env, Transform props)
    {
        Vector3 forward = (story.mapY.position - story.mapOrigin.position).normalized;
        var candidates = new System.Collections.Generic.List<(Vector3 a, Vector3 b, Vector3 c, float area)>();
        foreach (var filter in env.GetComponentsInChildren<MeshFilter>())
        {
            var renderer = filter.GetComponent<Renderer>();
            if (!renderer || !renderer.sharedMaterial || !renderer.sharedMaterial.name.Contains("Wood")) continue;
            var vertices = filter.sharedMesh.vertices.Select(v => filter.transform.TransformPoint(v)).ToArray(); var triangles = filter.sharedMesh.triangles;
            for (int i = 0; i < triangles.Length; i += 3)
            {
                var a = vertices[triangles[i]]; var b = vertices[triangles[i + 1]]; var c = vertices[triangles[i + 2]];
                var cross = Vector3.Cross(b - a, c - a); var center = (a + b + c) / 3;
                if (cross.sqrMagnitude > .00001f && Mathf.Abs(cross.normalized.y) > .99f && center.y > .7f && center.y < 1.1f &&
                    Vector3.Dot(center - story.mapOrigin.position, forward) > 9.5f) candidates.Add((a, b, c, cross.magnitude / 2));
            }
        }
        Check(candidates.Count > 0, "Teacher desk surface not found");
        float area = candidates.Max(t => t.area), top = candidates.Where(t => t.area > area * .8f).Max(t => t.a.y);
        var surface = candidates.Where(t => t.area > area * .8f && Mathf.Abs(t.a.y - top) < .002f).ToArray();
        var bounds = new Bounds(surface[0].a, Vector3.zero);
        foreach (var tri in surface) { bounds.Encapsulate(tri.a); bounds.Encapsulate(tri.b); bounds.Encapsulate(tri.c); }
        var paper = props.Cast<Transform>().OrderByDescending(p => Vector3.Dot(p.position - story.mapOrigin.position, forward)).First();
        paper.name = "Teacher_Drawing"; paper.position = new Vector3(bounds.center.x, top + .002f, bounds.center.z);
        File.WriteAllText("Temp/TeacherDrawingSupport.txt", "Teacher tabletop=" + bounds + "; paper=" + paper.position);
    }
    static void SetBoardMaterial(Transform root)
    {
        const string path = "Assets/TheHucer/Scene01/Materials/ControlsBoard_WorldText.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            var shader = Shader.Find("TheHucer/WorldText"); Check(shader, "Depth-tested text shader not imported");
            material = new Material(shader); AssetDatabase.CreateAsset(material, path);
        }
        foreach (var text in root.Find("Scene01_ControlsBoard").GetComponentsInChildren<TextMesh>())
        {
            text.GetComponent<Renderer>().sharedMaterial = material;
            text.GetComponent<Scene01ControlsBoard>().Refresh();
        }
    }
    static void Check(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    public static void RunBatch()
    {
        try { SessionState.SetBool("Scene01.ChecksAndExit", true); EditorSceneManager.OpenScene("Assets/Scenes/Scene01_H1_506.unity", OpenSceneMode.Single); Apply(); Scene01StoryChecks.RequestChecks(); EditorApplication.isPlaying = true; }
        catch (Exception e) { File.WriteAllText("Temp/Scene01NextSetup.error.txt", e.ToString()); Debug.LogException(e); EditorApplication.Exit(1); }
    }
}
