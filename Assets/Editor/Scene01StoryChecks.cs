using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static partial class Scene01StoryChecks
{
    const string Request = "Temp/Scene01StoryChecks.request";
    static readonly Stack<IEnumerator> tasks = new Stack<IEnumerator>();
    static readonly StringBuilder report = new StringBuilder();
    static bool running, language;
    static string sandbox;
    static Scene01Story story;
    static MinhPlayerController player;
    static double deadline;
    static Scene01StoryChecks()
    {
        EditorApplication.update += Requested;
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.EnteredPlayMode && File.Exists(Request))
            { File.Delete(Request); EditorApplication.delayCall += Begin; }
            if (state == PlayModeStateChange.ExitingPlayMode && running) Cleanup();
        };
    }
    static void Requested()
    {
        if (File.Exists("Temp/Scene02Checks.request") && !running && !EditorApplication.isCompiling && !EditorApplication.isUpdating && !EditorApplication.isPlayingOrWillChangePlaymode)
        {
            File.Delete("Temp/Scene02Checks.request"); SessionState.SetBool("Scene02.CheckOnly", true); RequestChecks();
        }
        if (File.Exists(Request) && !running && !EditorApplication.isCompiling && !EditorApplication.isUpdating && !EditorApplication.isPlayingOrWillChangePlaymode)
            EditorApplication.isPlaying = true;
    }
    [MenuItem("The Hucer/Scene 1/Run story checks")]
    public static void RequestChecks() { File.WriteAllText(Request, ""); }
    static void Begin()
    {
        running = true; report.Clear(); tasks.Clear(); language = HucerSettings.English; HucerSettings.SetLanguage(false);
        File.Delete("Temp/Scene01StoryChecks.error.txt"); File.Delete("Temp/Scene01StoryChecks.complete.txt");
        ProtectRealSaves();
        sandbox = Path.GetFullPath("Temp/StoryCheck_" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(sandbox);
        MinhSaveGame.TestDirectory = sandbox; Application.runInBackground = true;
        SceneManager.sceneLoaded += Loaded;
        EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView")).Focus();
        deadline = EditorApplication.timeSinceStartup + 300;
        bool nightOnly = SessionState.GetBool("Scene02.CheckOnly", false); SessionState.SetBool("Scene02.CheckOnly", false);
        bool roomOnly = SessionState.GetBool("Scene05.CheckOnly", false); SessionState.SetBool("Scene05.CheckOnly", false);
        bool searchOnly=SessionState.GetBool("Scene06.CheckOnly",false);SessionState.SetBool("Scene06.CheckOnly",false);
        tasks.Push(searchOnly ? SearchChecks() : roomOnly ? RoomChecks() : nightOnly ? NightOnlyChecks() : Run()); EditorApplication.update += Tick;
    }
    static void Loaded(Scene scene, LoadSceneMode mode)
    {
        foreach (var s in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Scene01Story>()))
        { s.openingSeconds = 4; s.wakingSeconds = 1; s.presentationPanSeconds = 2; s.charactersPerSecond = 38; s.npcWalkSpeed = 12; s.argumentSeconds = 1.2f; }
    }
    static void Tick()
    {
        try
        {
            Check(EditorApplication.timeSinceStartup < deadline, "Overall story check timeout");
            while (tasks.Count > 0)
            {
                var task = tasks.Peek();
                if (!task.MoveNext()) { tasks.Pop(); continue; }
                if (task.Current is IEnumerator nested) { tasks.Push(nested); continue; }
                return;
            }
            File.WriteAllText("Temp/Scene01StoryChecks.complete.txt", report.ToString()); Debug.Log("SCENE01_STORY_CHECKS_OK\n" + report);
            Directory.CreateDirectory("Docs/Validation"); File.WriteAllText("Docs/Validation/Scene01StoryChecks.latest.txt", report.ToString());
            File.Delete("Docs/Validation/Scene01StoryChecks.latest.error.txt");
            EditorApplication.isPlaying = false;
        }
        catch (Exception e)
        {
            report.AppendLine("FAIL: " + e); File.WriteAllText("Temp/Scene01StoryChecks.error.txt", report.ToString()); Debug.LogError(report.ToString());
            Directory.CreateDirectory("Docs/Validation"); File.WriteAllText("Docs/Validation/Scene01StoryChecks.latest.error.txt", report.ToString());
            EditorApplication.isPlaying = false;
        }
    }
    static void Cleanup()
    {
        EditorApplication.update -= Tick; SceneManager.sceneLoaded -= Loaded;
        MinhSaveGame.TestDirectory = null; HucerSettings.SetLanguage(language);
        Time.timeScale = 1; AudioListener.pause = false; running = false; tasks.Clear();
        VerifyRealSaves();
        foreach (string diagnostic in new[] { "MinhSleepClearance", "BoardOcclusionCheck", "TeacherDrawingSupport" })
            if (File.Exists("Temp/" + diagnostic + ".txt")) File.Copy("Temp/" + diagnostic + ".txt", "Docs/Validation/" + diagnostic + ".latest.txt", true);
        if (Application.isBatchMode || SessionState.GetBool("Scene01.ChecksAndExit", false)) EditorApplication.Exit(report.ToString().Contains("FAIL:") ? 1 : 0);
    }
    static void Check(bool ok, string message) { if (!ok) throw new InvalidOperationException(message); }
    static void Pass(string text) { report.AppendLine("PASS: " + text); File.WriteAllText("Temp/Scene01StoryChecks.progress.txt", report.ToString()); }
    static IEnumerator Wait(Func<bool> condition, string label, double seconds = 12)
    {
        double until = EditorApplication.timeSinceStartup + seconds;
        while (!condition()) { Check(EditorApplication.timeSinceStartup < until, "Timeout: " + label); yield return null; }
    }
    static IEnumerator Delay(double seconds)
    { double until = EditorApplication.timeSinceStartup + seconds; while (EditorApplication.timeSinceStartup < until) yield return null; }
    static IEnumerator Shot(string name)
    {
        yield return Delay(.15);
        Directory.CreateDirectory("Scene01_Review"); ScreenCapture.CaptureScreenshot(Path.GetFullPath("Scene01_Review/Story_" + name + ".png"));
        yield return Delay(.25);
    }
    static IEnumerator Advance()
    {
        yield return Wait(() => story.DialogueVisible, "dialogue");
        var text = story.DialogueText;
        if (!story.DialogueFullyShown)
        {
            story.AdvanceDialogue(); Check(story.DialogueFullyShown, "First click must reveal complete text");
            yield return Delay(.05); Check(story.DialogueVisible && story.DialogueText == text, "Reveal click advanced the line");
        }
        story.AdvanceDialogue(); yield return Delay(.08);
    }
    static IEnumerator FinishIntro()
    {
        yield return Wait(() => story.CurrentPhase == Scene01Story.Phase.TeacherIntro && story.DialogueVisible, "teacher intro");
        yield return Advance();
        yield return Wait(() => story.CurrentPhase == Scene01Story.Phase.RollCall && story.DialogueVisible, "roll call");
        string[] lines = { "Xin mời anh Nguyễn Văn Minh chuẩn bị bài, tiếp theo là anh Trần Hải Nam", "Kìa, thầy gọi mày lên trước đấy, chuẩn bị bài đi cu", "Hả...", "Anh NGUYỄN VĂN MINH có mặt ở đây không ạ?", "C...Có ạ", "Xin mời anh lên đây" };
        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i]; yield return Wait(() => story.DialogueVisible && story.DialogueText == line, "line: " + line);
            Check(!player.GameplayInputEnabled && !player.StandUp(), "Player control leaked during dialogue");
            if (i == 1)
            {
                var head = story.namModel.GetComponentsInChildren<Transform>().Single(t => t.name == "Head");
                Check(Vector3.Dot(player.view.transform.forward, (head.position + Vector3.up * .1f - player.view.transform.position).normalized) > .99f, "Nam is outside the dialogue camera shot");
                story.AdvanceDialogue(); yield return Shot("Nam_Turns");
            }
            yield return Advance();
        }
        yield return Wait(() => story.CurrentPhase == Scene01Story.Phase.Explore, "free exploration");
        CheckRigidDeskMeshes();
    }
    static void AimAt(Vector3 point)
    {
        var direction = point - player.view.transform.position;
        player.transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(direction, Vector3.up), Vector3.up);
        player.SetStoryView(player.view.transform.localPosition, -Mathf.Atan2(direction.y, new Vector2(direction.x, direction.z).magnitude) * Mathf.Rad2Deg);
        Physics.SyncTransforms();
    }
    static void Teleport(Vector3 position)
    { player.GetComponent<CharacterController>().enabled = false; player.transform.position = position; player.GetComponent<CharacterController>().enabled = !player.Seated; Physics.SyncTransforms(); }
    static IEnumerator WalkThrough(Scene01Door door)
    {
        var motor = player.GetComponent<CharacterController>();
        Physics.SyncTransforms();
        Check(!Physics.CapsuleCast(player.transform.position + Vector3.up * (motor.radius + .04f),
            player.transform.position + Vector3.up * (motor.height - motor.radius), motor.radius,
            door.outward, 1.6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore), "Open door physically blocks passage: " + door.doorId);
        player.transform.rotation = Quaternion.LookRotation(door.outward, Vector3.up);
        var move = typeof(MinhPlayerController).GetMethod("MovePlayer", BindingFlags.NonPublic | BindingFlags.Instance);
        for (int i = 0; i < 50 && story.CurrentPhase == Scene01Story.Phase.Explore; i++)
        { move.Invoke(player, new object[] { Vector2.up, false, .025f }); yield return null; }
    }
    static IEnumerator CollectItems()
    {
        Check(player.GameplayInputEnabled && player.Seated, "Post-dialogue control state");
        Check(player.Objective.Contains("đứng lên"),"Missing stand objective");
        Check(player.StandUp(), "Minh cannot stand up");
        Check(player.Objective.Contains("bản vẽ") && player.Objective.Contains("sổ tay"),"Missing collection objective");
        var before = player.transform.position;
        typeof(MinhPlayerController).GetMethod("MovePlayer", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(player, new object[] { Vector2.up, false, .1f });
        Check(Vector3.ProjectOnPlane(player.transform.position - before, Vector3.up).magnitude > .1f, "Walking must work before collecting either item");
        Teleport(before);
        AimAt(story.drawing.GetComponentsInChildren<Renderer>().First().bounds.center);
        Check(player.GetInteractionTarget() == story.drawing, "Drawing cannot be targeted from Minh stand point");
        Check(story.drawing.TryInteract(player), "Drawing pickup");
        Check(player.Objective.Contains("sổ tay") && !player.Objective.Contains("bản vẽ"),"Collected item remained in objective");
        yield return null; Check(player.GameplayInputEnabled, "One item disabled walking");
        AimAt(story.notebook.transform.position + Vector3.up * .02f);
        Check(player.GetInteractionTarget() == story.notebook, "Notebook cannot be targeted from Minh stand point");
        Check(story.notebook.TryInteract(player), "Notebook pickup");
        Check(player.Objective.Contains("trình bày"),"Missing presentation objective");
        yield return Wait(() => story.CurrentPhase == Scene01Story.Phase.Explore, "exploration");
        Check(story.HasRequiredItems && !story.drawing.gameObject.activeSelf && !story.notebook.gameObject.activeSelf, "Pickup/inventory state");
    }
    static IEnumerator Run()
    {
        Check(HucerMainMenu.Instance, "Main menu missing"); HucerMainMenu.Instance.NewGame();
        yield return Wait(() => UnityEngine.Object.FindAnyObjectByType<Scene01Story>()?.Started == true, "new game scene 1");
        story = UnityEngine.Object.FindAnyObjectByType<Scene01Story>(); player = story.player;
        Check(story.CurrentPhase == Scene01Story.Phase.Opening && player.Seated && !player.GameplayInputEnabled, "New game must start cinematic and seated");
        Check(player.hiddenBody.All(r => !r.forceRenderingOff), "Minh hidden in opening pan");
        CheckSleepClearance();
        Check(story.sceneFlashlight && !story.sceneFlashlight.activeInHierarchy && !player.flashlight.gameObject.activeInHierarchy, "Flashlight must not appear in scene 1");
        Check(UnityEngine.Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None).Length == 29, "Expected 26 NPCs plus Minh/Nam/An");
        Check(!story.frontDoor.IsOpen && !story.rearDoor.IsOpen, "Initial doors must be closed");
        story.frontDoor.ApplyOpening(.5f);
        Check(story.frontDoor.GetComponent<BoxCollider>().enabled && !story.frontDoor.IsOpen, "Half-open door must block passage until the animation finishes");
        story.frontDoor.ApplyOpening(0);
        var panPosition = player.view.transform.position; player.SetPaused(true); yield return Delay(.2);
        Check(player.view.transform.position == panPosition, "Pause did not freeze opening pan"); player.SetPaused(false);
        yield return Shot("Opening_Classroom");
        yield return Delay(3.7); yield return Shot("Opening_Minh_Asleep");
        yield return Wait(() => story.CurrentPhase == Scene01Story.Phase.TeacherIntro && story.DialogueVisible, "teacher close shot");
        Check(!story.DialogueFullyShown && !player.StandUp() && !story.drawing.TryInteract(player), "Cinematic input/pickup gating");
        int count = story.VisibleCharacters; var cameraPosition = player.view.transform.position;
        player.SetPaused(true); yield return Delay(.3);
        Check(count == story.VisibleCharacters && player.view.transform.position == cameraPosition && Cursor.visible, "Pause did not freeze dialogue/camera");
        player.SetPaused(false); yield return Shot("Dialogue_Centered_Partial");
        story.AdvanceDialogue(); yield return Shot("Teacher_Dialogue");
        string teacherSave = Path.Combine(sandbox, "teacher.json");
        Check(MinhSaveGame.TrySaveAt(player, teacherSave, out _), "Save during dialogue");
        Pass("New Game enters scene 1; 26 NPCs + Minh/Nam/An; sleeping Minh visible; closed doors; teacher shot; pause freezes text/camera.");
        yield return FinishIntro();
        Pass("Exact dialogue order; click reveals before advancing; Nam turns; first-person wake-up; control locked until final line.");
        string noItems = Path.Combine(sandbox, "no_items.json");
        Check(MinhSaveGame.TrySaveAt(player, noItems, out _), "Save before collecting items");
        story.RequestDoor(story.rearDoor); yield return Wait(() => story.DialogueVisible, "door without items");
        Check(story.CurrentPhase == Scene01Story.Phase.DoorWarning && !story.rearDoor.IsOpen, "Door warning must work without collecting items");
        yield return Advance(); Check(MinhSaveGame.TryLoadAt(player, noItems, out _), "Restore before item collection");
        yield return CollectItems(); yield return Shot("Items_Collected");
        var stand = player.transform.position;
        Teleport(story.P(1.45f, 3.5f, .015f)); AimAt(story.P(1.45f, .12f, 2.05f)); yield return Shot("Controls_Board");
        var board = GameObject.Find("Scene01_ControlsBoard");
        Check(board && board.GetComponentsInChildren<Scene01ControlsBoard>().Length == 3, "Scene 1 controls board missing");
        var instructions = string.Join(" ", board.GetComponentsInChildren<TextMesh>().Select(t => t.text));
        Check(new[]{"W A S D", "CHUỘT", "SHIFT", "TAB", "THỂ LỰC", "Tương tác"}.All(instructions.Contains), "Incomplete board instructions");
        Teleport(stand);
        Pass("E stand-up and immediate walking before pickups; no scene-1 flashlight; optional pickup order; rear controls board includes all requested controls and stamina.");
        string explore = Path.Combine(sandbox, "explore.json"); Check(MinhSaveGame.TrySaveAt(player, explore, out var error), "Exploration save: " + error);
        Teleport(story.P(4.1f, 10.8f, .015f)); AimAt(story.frontDoor.transform.position);
        Check(player.GetInteractionTarget() == story.frontDoor.interaction, "Front door raycast target");
        story.frontDoor.interaction.TryInteract(player); yield return Wait(() => story.DialogueVisible, "door warning");
        Check(!story.frontDoor.IsOpen && story.DialogueText == "Cậu này bỏ về à? Vậy thì năm sau gặp lại nhé!", "Door warning/closure");
        yield return Advance(); yield return Wait(() => story.CurrentPhase == Scene01Story.Phase.Explore, "warning complete");
        story.frontDoor.interaction.TryInteract(player); yield return Wait(() => story.frontDoor.IsOpen, "front door opening");
        Check(MinhSaveGame.TryReadAt(HucerEndingArchive.CheckpointPath(0), out var decision, out _) && decision.story.warned && !decision.story.frontOpen, "Decision checkpoint must precede door opening");
        yield return WalkThrough(story.frontDoor);
        yield return Wait(() => story.CurrentPhase == Scene01Story.Phase.Ending1, "ending 1"); yield return Delay(.9); yield return Shot("Ending1");
        Check(HucerEndingArchive.Get(0)?.titleVi == "TRƯỢT MÔN!", "Ending archive unlock");
        Check(HucerMainMenu.Instance.ReplayEnding(0), "Ending replay refused");
        yield return Wait(() => UnityEngine.Object.FindAnyObjectByType<Scene01Story>() != story && UnityEngine.Object.FindAnyObjectByType<Scene01Story>()?.Started == true, "decision replay");
        story = UnityEngine.Object.FindAnyObjectByType<Scene01Story>(); player = story.player;
        Check(story.CurrentPhase == Scene01Story.Phase.Explore && story.DoorWarningSeen && !story.frontDoor.IsOpen, "Decision replay lost warning/closed door");
        Pass("Front door first E warns and stays shut; second E opens; crossing triggers TRƯỢT MÔN; ending archive replays the pre-open decision.");
        Check(MinhSaveGame.TryLoadAt(player, explore, out error), "Reload exploration: " + error);
        Teleport(story.P(4.1f, 1.2f, .015f)); AimAt(story.rearDoor.transform.position);
        Check(player.GetInteractionTarget() == story.rearDoor.interaction, "Rear door raycast target");
        story.rearDoor.interaction.TryInteract(player); yield return Wait(() => story.DialogueVisible, "rear warning");
        Check(!story.rearDoor.IsOpen, "Rear door opened on first E"); yield return Advance();
        yield return Wait(() => story.CurrentPhase == Scene01Story.Phase.Explore, "rear warning complete");
        story.rearDoor.interaction.TryInteract(player); yield return Wait(() => story.rearDoor.IsOpen, "rear opening");
        yield return WalkThrough(story.rearDoor);
        yield return Wait(() => story.CurrentPhase == Scene01Story.Phase.Ending1, "rear ending");
        Pass("Rear door has the same two-press warning/open/exit ending branch.");
        Check(MinhSaveGame.TryLoadAt(player, explore, out error), "Reload before presentation: " + error);
        Teleport(story.P(-3, 7.1f, .015f)); AimAt(story.P(-3, 8.525f, .85f));
        Check(player.GetInteractionTarget() == story.presentation, "Neighboring presentation table is obstructed");
        story.presentation.TryInteract(player);
        yield return Wait(() => story.CurrentPhase == Scene01Story.Phase.QuestionReading && story.DialogueVisible, "neighboring table transition");
        Check(MinhSaveGame.TryLoadAt(player, explore, out error), "Reload before opposite presentation table: " + error);
        Teleport(story.P(-5.4f, 7.1f, .015f)); AimAt(story.presentation.transform.position);
        Check(player.GetInteractionTarget() == story.presentation, "Presentation target is obstructed");
        story.presentation.TryInteract(player);
        yield return Wait(() => story.CurrentPhase == Scene01Story.Phase.Presentation && story.presentedDrawing.activeSelf, "presentation actors");
        yield return Delay(.8); yield return Shot("Presentation_TwoShot");
        yield return Wait(() => story.CurrentPhase == Scene01Story.Phase.QuestionReading && story.DialogueVisible, "presentation finish");
        Check(player.Seated && Vector3.Distance(player.transform.position, story.P(-5.4f, 7.73f, 0)) < .01f, "Minh final seated position");
        Check(Vector3.Distance(story.anModel.position, story.P(-5.4f, 9.31f, -.36f)) < .01f && !player.hiddenBody.Any(r => !r.forceRenderingOff), "An opposite Minh / first-person body hiding");
        yield return Shot("Presentation_POV");
        string complete = Path.Combine(sandbox, "complete.json"); Check(MinhSaveGame.TrySaveAt(player, complete, out error), "Complete save: " + error);
        Teleport(story.P(-6.8f, 5, .015f)); Check(MinhSaveGame.TryLoadAt(player, complete, out error), "Complete restore: " + error);
        yield return null;
        Check(player.Seated && story.CurrentPhase == Scene01Story.Phase.QuestionReading && !story.presentation.available, "Question-reading state roundtrip");
        Pass("Both front tables trigger the presentation fade/pan and playable temporary questions; saves/restores.");
        Check(MinhSaveGame.TryLoadAt(player, teacherSave, out error), "Dialogue save restore: " + error);
        yield return Wait(() => story.CurrentPhase == Scene01Story.Phase.TeacherIntro && story.DialogueVisible, "restored teacher dialogue");
        Check(!player.GameplayInputEnabled && !player.StandUp(), "Dialogue save enabled gameplay early");
        Pass("Saving during dialogue resumes that cinematic segment with controls locked; both open doors physically permit the controller to walk through.");
        var legacy = JsonUtility.FromJson<MinhSaveGame.Data>(File.ReadAllText(explore)); legacy.story = null; legacy.hasStory = false; legacy.version = 1;
        legacy.inventory = new[] { "flashlight" }; legacy.flashlightOn = true;
        legacy.world = legacy.world.Where(w => w.id.EndsWith("Flashlight_Pickup_TEST") || w.id.EndsWith("Classroom_LightSwitch")).ToArray();
        string oldPath = Path.Combine(sandbox, "legacy.json"); File.WriteAllText(oldPath, JsonUtility.ToJson(legacy));
        Check(MinhSaveGame.TryLoadAt(player, oldPath, out error), "Legacy save compatibility: " + error);
        Check(story.CurrentPhase == Scene01Story.Phase.Opening && player.Seated, "Legacy save must start updated intro");
        Check(!player.Inventory.Contains("flashlight") && !player.flashlight.enabled && !story.sceneFlashlight.activeInHierarchy, "Legacy save brought the scene 1 flashlight back");
        Pass("Legacy saves migrate to the updated intro without a flashlight in the world, backpack or beam; all test saves/endings isolated from the real profile.");
        yield return ExamContinuationChecks();
    }

    static void CheckSleepClearance()
    {
        Check(TriangleInBox(new Vector3(-2, 0, 0), new Vector3(2, 0, 0), new Vector3(0, 2, 0), Vector3.one), "Triangle/box crossing self-check");
        Check(!TriangleInBox(new Vector3(2, 2, 2), new Vector3(3, 2, 2), new Vector3(2, 3, 2), Vector3.one), "Triangle/box separation self-check");
        var center = story.P(2.8f, 1.85f + story.rearRowAdvance, .75875f);
        var half = new Vector3(1.19f, .02275f, .225f);
        int intersections = 0, tested = 0; var details = new StringBuilder();
        foreach (var skin in story.minhModel.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            var mesh = new Mesh(); skin.BakeMesh(mesh);
            // This FBX's scale of 100 is already included by BakeMesh; do not apply it a second time.
            var points = mesh.vertices.Select(v => skin.transform.position + skin.transform.rotation * v).ToArray();
            var vertices = points.Select(v => v - center).ToArray(); var triangles = mesh.triangles;
            var worldBounds = new Bounds(points[0], Vector3.zero); foreach (var point in points) worldBounds.Encapsulate(point);
            var renderBounds = skin.bounds; renderBounds.Expand(.04f);
            string bakeInfo = "vertices=" + vertices.Length + "; triangles=" + triangles.Length / 3 + "; scale=" + skin.transform.lossyScale + "; baked=" + mesh.bounds + "; world=" + skin.bounds + "; sample=" + (vertices.Length > 0 ? (vertices[0] + center).ToString("F4") : "empty");
            File.WriteAllText("Temp/MinhSleepBake.txt", bakeInfo);
            Check(vertices.Length > 100 && triangles.Length > 300 && vertices.Any(v => Mathf.Abs(v.x) < half.x && Mathf.Abs(v.z) < half.z) &&
                renderBounds.Contains(worldBounds.min) && renderBounds.Contains(worldBounds.max) && worldBounds.size.sqrMagnitude > skin.bounds.size.sqrMagnitude * .5f,
                "Sleeping mesh bake or world coordinates are invalid: " + bakeInfo + "; calculated=" + worldBounds);
            tested += triangles.Length / 3;
            for (int i = 0; i < triangles.Length; i += 3)
                if (TriangleInBox(vertices[triangles[i]], vertices[triangles[i + 1]], vertices[triangles[i + 2]], half))
                {
                    intersections++;
                    if (intersections < 7) details.AppendLine(skin.name + ": " + (vertices[triangles[i]] + center) + ", " + (vertices[triangles[i + 1]] + center) + ", " + (vertices[triangles[i + 2]] + center));
                }
            UnityEngine.Object.DestroyImmediate(mesh);
        }
        File.WriteAllText("Temp/MinhSleepClearance.txt", "Triangles tested=" + tested + "; tabletop intersections=" + intersections + "\n" + details);
        Check(intersections == 0, "Sleeping Minh intersects tabletop: " + intersections + " triangles. " + details);
        Pass("Baked sleeping character mesh has zero triangle intersections with the solid tabletop, including arms and hands.");
    }
    static bool TriangleInBox(Vector3 a, Vector3 b, Vector3 c, Vector3 half)
    {
        var edges = new[] { b - a, c - b, a - c }; var axes = new List<Vector3> { Vector3.right, Vector3.up, Vector3.forward, Vector3.Cross(b - a, c - a) };
        foreach (var edge in edges) { axes.Add(Vector3.Cross(edge, Vector3.right)); axes.Add(Vector3.Cross(edge, Vector3.up)); axes.Add(Vector3.Cross(edge, Vector3.forward)); }
        foreach (var axis in axes)
        {
            if (axis.sqrMagnitude < .0000000001f) continue;
            float x = Vector3.Dot(a, axis), y = Vector3.Dot(b, axis), z = Vector3.Dot(c, axis);
            float radius = Mathf.Abs(axis.x) * half.x + Mathf.Abs(axis.y) * half.y + Mathf.Abs(axis.z) * half.z;
            if (Mathf.Min(x, Mathf.Min(y, z)) > radius || Mathf.Max(x, Mathf.Max(y, z)) < -radius) return false;
        }
        return true;
    }
}
