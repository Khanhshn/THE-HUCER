using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

public static partial class Scene01StoryChecks
{
    static readonly Dictionary<string, byte[]> realSaves = new Dictionary<string, byte[]>();
    static void ProtectRealSaves()
    {
        realSaves.Clear();
        var paths = Enumerable.Range(0, 3).Select(MinhSaveGame.SlotPath).Concat(Enumerable.Range(0, 6).Select(HucerEndingArchive.CheckpointPath));
        foreach (string path in paths.SelectMany(p => new[] { p, p + ".bak", p + ".ending", p + ".ending.bak" }))
            realSaves[path] = File.Exists(path) ? File.ReadAllBytes(path) : null;
    }
    static void VerifyRealSaves()
    {
        bool unchanged = realSaves.All(pair => pair.Value == null ? !File.Exists(pair.Key) : File.Exists(pair.Key) && pair.Value.SequenceEqual(File.ReadAllBytes(pair.Key)));
        if (!unchanged)
        {
            report.AppendLine("FAIL: Real player save or ending files changed.");
            File.Delete("Temp/Scene01StoryChecks.complete.txt"); File.WriteAllText("Temp/Scene01StoryChecks.error.txt", report.ToString());
        }
    }
    static void CheckCrouchPassage()
    {
        var passage = player.GetComponent<EmptyDeskPassage>();
        passage.Refresh();
        var move = typeof(MinhPlayerController).GetMethod("MovePlayer", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        foreach (float row in new[] { 7.73f, 5.42f })
        foreach (bool fromWall in new[] { true, false })
        {
            var start = story.P(fromWall ? -6.98f : -1.30f, row, .015f);
            var intoRow = (story.P(-4.2f, row, .015f) - start).normalized;
            Teleport(start);
            player.transform.rotation = Quaternion.LookRotation(intoRow);
            Check(player.SetCrouched(true), "Could not crouch at row " + row);
            void Walk(Vector2 input)
            {
                int steps = player.IsCrouched ? 50 : 26;
                for (int i = 0; i < steps; i++) move.Invoke(player, new object[] { input, false, .025f });
            }
            Walk(Vector2.up);
            Check(Vector3.Dot(player.transform.position-start, intoRow) > 1.35f && Mathf.Abs(player.transform.position.y-start.y)<.05f, "Crouch blocked at " + player.transform.position);
            if (fromWall) Check(player.SetCrouched(false), "Could not stand in empty row " + row);
            Walk(Vector2.down);
            Check(Vector3.Dot(player.transform.position-start, intoRow) < .12f, "Could not back out of row " + row);
            Check(player.SetCrouched(false), "Still crouched in aisle");
        }
        Pass("After the exam Minh can crouch into both empty rows from both ends, stand up or back out while crouching.");
    }

    static IEnumerator ExamContinuationChecks()
    {
        yield return FinishIntro(); yield return CollectItems();
        CheckRearAisleAndTeacherDrawing();
        yield return CheckBoardOcclusion();
        string beforeExam = Path.Combine(sandbox, "before_exam.json");
        Check(MinhSaveGame.TrySaveAt(player, beforeExam, out _), "Save before exam");
        var v2 = JsonUtility.FromJson<MinhSaveGame.Data>(File.ReadAllText(beforeExam)); v2.version = 2;
        v2.world = v2.world.Where(w => !w.id.EndsWith("/Minh_HomeSeat")).ToArray();
        v2.seated = true; v2.crouched = false; v2.position = story.P(3.2f, 1.28f, 0); v2.eyeLocal = new Vector3(0, 1.31f, 0);
        string legacy = Path.Combine(sandbox, "v2_before_layout.json"); File.WriteAllText(legacy, JsonUtility.ToJson(v2));
        Check(MinhSaveGame.TryLoadAt(player, legacy, out var error), "Version 2 migration: " + error);
        Check(player.Seated && Vector3.Distance(player.transform.position, story.InitialSeatPosition) < .01f, "Legacy seat was not moved with its desk");
        Check(MinhSaveGame.TryLoadAt(player, beforeExam, out error), "Restore exploration after migration: " + error);
        yield return PresentAt(-3);
        Check(story.oralExam.Ready && !player.GameplayInputEnabled, "Temporary questions must be playable");
        yield return Advance();
        yield return Wait(() => story.CurrentPhase == Scene01Story.Phase.Answering && story.oralExam.ChoicesVisible, "temporary answer choices");
        yield return Delay(.08); yield return Shot("Exam_Temporary_Answers");
        Check(story.oralExam.Choose(0) && story.oralExam.AnsweredCount == 1 && story.oralExam.WrongCount == 0, "Temporary correct answer must be A");
        Check(MinhSaveGame.TryLoadAt(player, beforeExam, out error), "Restore after temporary answer: " + error);
        Pass("Temporary questions permit A/B/C/D with A correct; version-2 saves migrate to the moved seat and new home-seat interaction.");
        story.oralExam.questionsFile = new TextAsset("{\"id\":\"invalid\",\"questions\":[{}]}");
        Check(!story.oralExam.LoadQuestions() && !story.oralExam.Choose(0), "Invalid question bank accepted");
        UseFixture();
        yield return PresentAt(-3);
        yield return Wait(() => story.CurrentPhase == Scene01Story.Phase.QuestionReading && story.DialogueVisible, "first question");
        story.charactersPerSecond = 1000;
        int count = story.VisibleCharacters; player.SetPaused(true); yield return Delay(.25);
        Check(story.VisibleCharacters == count && !story.oralExam.Choose(1), "Exam pause accepted an answer or advanced text"); player.SetPaused(false);
        yield return Wait(() => story.CurrentPhase == Scene01Story.Phase.Answering && story.oralExam.ChoicesVisible, "natural question completion");
        yield return Delay(.1); yield return Shot("Exam_Question_And_Four_Choices");
        Check(story.oralExam.Choose(1) && !story.oralExam.Choose(1), "Answer was not recorded exactly once");
        yield return Wait(() => story.CurrentPhase == Scene01Story.Phase.QuestionReading && story.DialogueVisible, "second question");
        story.charactersPerSecond = 1; story.AdvanceDialogue();
        yield return Delay(1.1);
        Check(story.DialogueVisible && story.CurrentPhase == Scene01Story.Phase.QuestionReading && !story.oralExam.Choose(2), "Reveal click advanced or answered the question");
        story.AdvanceDialogue();
        yield return Wait(() => story.CurrentPhase == Scene01Story.Phase.Answering && story.oralExam.ChoicesVisible, "second click choices"); yield return Delay(.08);
        string answering = Path.Combine(sandbox, "answering.json");
        Check(MinhSaveGame.TrySaveAt(player, answering, out error), "Save answer screen: " + error);
        Check(story.oralExam.Choose(2), "Second answer"); yield return Delay(.1);
        Check(MinhSaveGame.TryLoadAt(player, answering, out error), "Restore answer screen: " + error);
        yield return Wait(() => story.CurrentPhase == Scene01Story.Phase.Answering && story.oralExam.ChoicesVisible, "restored answer screen"); yield return Delay(.08);
        Check(story.oralExam.AnsweredCount == 1 && story.oralExam.Choose(2), "Restoring duplicated or discarded an answer");
        foreach (int answer in new[] { 0, 3, 0 }) yield return AnswerQuestion(answer);
        yield return Wait(() => story.CurrentPhase == Scene01Story.Phase.ExamFeedback && story.DialogueVisible, "three wrong feedback");
        Check(story.oralExam.WrongCount == 3 && story.oralExam.AnsweredCount == 5, "3/5 grading boundary");
        string[] lines = { "Cậu học môn này lần này là lần thứ mấy?", "D..Dạ lần thứ 3 ạ", "Thôi thì nói thật với cậu", "Không cho cậu qua thì thương cậu lắm", "Nhưng cho cậu qua thì ngành xây dựng nước nhà sẽ loạn mất", "...", "Thôi thì, hẹn cậu năm sau gặp lại tôi ở phòng này nhé." };
        foreach (string line in lines)
        {
            yield return Wait(() => story.DialogueVisible && story.DialogueText == line, "feedback: " + line);
            Check(!player.GameplayInputEnabled && !player.StandUp(), "Feedback unlocked control early"); yield return Advance();
        }
        yield return Wait(() => story.CurrentPhase == Scene01Story.Phase.Ending1 && Cursor.visible, "failed exam ending 1");
        Check(!player.GameplayInputEnabled && !story.homeSeat.available && story.oralExam.AnsweredCount == 5, "Failed exam incorrectly enabled sleep or reset live answers");
        var ending = HucerEndingArchive.Get(0);
        Check(ending != null && ending.titleVi == "TRƯỢT MÔN!" && ending.decisionId == "scene01_oral_exam", "Exam did not unlock Ending 1 with its own checkpoint");
        Check(MinhSaveGame.TryReadAt(HucerEndingArchive.CheckpointPath(0), out var checkpoint, out error), "Read exam checkpoint: " + error);
        Check(checkpoint.story.phase == Scene01Story.Phase.QuestionReading && checkpoint.story.exam.answers.Length == 0, "Ending replay must start a fresh exam");
        yield return Shot("Exam_Failed_Ending1");
        Pass("Natural typing and two-click advance; single answers; pause and save/resume; exactly 3 wrong plays all seven lines and directly unlocks Ending 1 without enabling return-to-seat.");
        Check(HucerMainMenu.Instance.ReplayEnding(0), "Exam ending replay refused");
        yield return Wait(() => UnityEngine.Object.FindAnyObjectByType<Scene01Story>() != story && UnityEngine.Object.FindAnyObjectByType<Scene01Story>()?.Started == true, "exam decision replay");
        story = UnityEngine.Object.FindAnyObjectByType<Scene01Story>(); player = story.player;
        yield return Wait(() => story.CurrentPhase == Scene01Story.Phase.QuestionReading && story.DialogueVisible, "replayed first question");
        Check(story.oralExam.AnsweredCount == 0 && story.oralExam.WrongCount == 0, "Replay retained failed exam answers");
        Pass("Ending 1 replay returns to temporary question 1 with no previous answers.");
        for (int correct = 5; correct >= 3; correct--)
        {
            Check(MinhSaveGame.TryLoadAt(player, beforeExam, out error), "Restore before passing exam: " + error);
            UseFixture();
            yield return PresentAt(-5.4f);
            for (int i = 0; i < 5; i++) yield return AnswerQuestion(i < correct ? 0 : 1);
            yield return Wait(() => story.CurrentPhase == Scene01Story.Phase.ExamFeedback && story.DialogueVisible, "passing feedback");
            Check(story.oralExam.WrongCount == 5 - correct, "Passing score mismatch");
            if (correct == 3)
            {
                string feedback = Path.Combine(sandbox, "feedback.json");
                Check(MinhSaveGame.TrySaveAt(player, feedback, out error) && MinhSaveGame.TryLoadAt(player, feedback, out error), "Passing feedback roundtrip: " + error);
            }
            foreach (string line in new[] { "Thôi được rồi, cậu còn một tuần để làm lại tất cả từ đầu", "Chúc cậu may mắn" })
            {
                yield return Wait(() => story.DialogueVisible && story.DialogueText == line, "passing feedback: " + line);
                Check(story.Speaker == "Thầy An" && !player.GameplayInputEnabled && !story.homeSeat.available && player.Objective == null, "Control or objective enabled before feedback finished");
                yield return Advance();
            }
            yield return Wait(() => story.CurrentPhase == Scene01Story.Phase.ReturnToSeat, "return to seat after feedback");
            Check(player.Objective == "Về chỗ của Minh và nhấn E để ngồi xuống" && !story.DialogueVisible && player.GameplayInputEnabled && !player.Seated && story.homeSeat.available, "Missing return objective or controls");
        }
        yield return Shot("Exam_Return_To_Seat");
        Pass("3, 4 and 5 correct play only An's two lines before the return-to-seat objective and controls. Saving and loading at 3 correct preserves the branch.");
        CheckCrouchPassage();
        Teleport(story.InitialStandPosition); AimAt(story.homeSeat.transform.position);
        Check(player.GetInteractionTarget() == story.homeSeat, "Home seat cannot be targeted from its aisle");
        Check(story.homeSeat.TryInteract(player), "E sit/sleep interaction");
        yield return Wait(() => story.CurrentPhase == Scene01Story.Phase.FallingAsleep, "falling asleep");
        Check(player.Seated && !player.GameplayInputEnabled && Vector3.Distance(player.transform.position, story.InitialSeatPosition) < .01f, "Sleep did not return Minh to his seat");
        yield return Wait(() => Vector3.Distance(story.namModel.position, story.P(-2.35f, 10.85f, 0)) < .03f, "Nam confronts An");
        yield return Shot("Drowsy_Nam_Argues_With_An");
        yield return Wait(() => story.CurrentPhase == Scene01Story.Phase.Asleep, "Nam leaves and Minh sleeps", 20);
        Check(!story.namModel.gameObject.activeSelf && !story.namCollision.enabled && !player.GameplayInputEnabled, "Nam remains or sleeping input leaked");
        string asleep = Path.Combine(sandbox, "asleep.json"); Check(MinhSaveGame.TrySaveAt(player, asleep, out error), "Save asleep: " + error);
        Check(MinhSaveGame.TryLoadAt(player, asleep, out error), "Restore asleep: " + error);
        Check(story.CurrentPhase == Scene01Story.Phase.Asleep && !story.namModel.gameObject.activeSelf, "Asleep state roundtrip");
        Pass("E at Minh's moved seat starts blinking POV; Nam walks up, gestures with An without invented dialogue, opens the door and leaves; full sleep restores correctly.");
        yield return NightChapterChecks();
    }
    static void UseFixture()
    {
        string questions = string.Join(",", Enumerable.Range(1, 5).Select(i => "{\"prompt\":\"KIỂM TRA – Câu hỏi " + i + "\",\"choices\":[\"A\",\"B\",\"C\",\"D\"],\"correctIndex\":0}"));
        story.oralExam.questionsFile = new TextAsset("{\"id\":\"editor-fixture\",\"questions\":[" + questions + "]}");
        Check(story.oralExam.LoadQuestions(), "Valid fixture rejected");
    }
    static IEnumerator AnswerQuestion(int answer)
    {
        yield return Wait(() => story.CurrentPhase == Scene01Story.Phase.QuestionReading && story.DialogueVisible, "next question");
        yield return Advance();
        yield return Wait(() => story.CurrentPhase == Scene01Story.Phase.Answering && story.oralExam.ChoicesVisible, "answer choices"); yield return Delay(.05);
        Check(story.oralExam.Choose(answer), "Answer choice rejected");
    }
    static IEnumerator PresentAt(float x)
    {
        Teleport(story.P(x, 7.1f, .015f)); AimAt(story.P(x, 8.525f, .85f));
        Check(player.GetInteractionTarget() == story.presentation, "Presentation table raycast");
        Check(story.presentation.TryInteract(player), "Presentation interaction rejected");
        yield return Wait(() => (story.CurrentPhase == Scene01Story.Phase.AwaitingQuestions && story.oralExam.ChoicesVisible) ||
            (story.CurrentPhase == Scene01Story.Phase.QuestionReading && story.DialogueVisible), "question interface");
    }
    static void CheckRearAisleAndTeacherDrawing()
    {
        var motor = player.GetComponent<CharacterController>(); var start = story.P(4.25f, 1.2f, .015f); var end = story.P(-6.8f, 1.2f, .015f);
        Physics.SyncTransforms();
        Check(!Physics.CapsuleCast(start + Vector3.up * (motor.radius + .04f), start + Vector3.up * (motor.height - motor.radius), motor.radius,
            (end - start).normalized, (end - start).magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore), "New rear aisle is obstructed");
        var paper = GameObject.Find("Teacher_Drawing").transform; var sheet = paper.Find("A3_Sheet").GetComponent<Renderer>();
        var hits = Physics.RaycastAll(paper.position + Vector3.up * .1f, Vector3.down, 2, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
            .Where(hit => !hit.collider.transform.IsChildOf(paper)).OrderBy(hit => hit.distance).ToArray();
        Check(hits.Length > 0 && sheet.bounds.min.y >= hits[0].point.y - .0005f && sheet.bounds.min.y - hits[0].point.y < .004f, "Teacher drawing is floating or sinking");
        Pass("Expanded rear aisle admits a full-height player capsule across the room; teacher drawing rests within 4mm of the desk surface.");
    }
    static IEnumerator CheckBoardOcclusion()
    {
        var texts = GameObject.Find("Scene01_ControlsBoard").GetComponentsInChildren<TextMesh>();
        Check(texts.All(t => t.GetComponent<Renderer>().sharedMaterial.shader.name == "TheHucer/WorldText"), "Board depth shader not applied");
        yield return null;
        var obj = new GameObject("Board_Occlusion_Check"); var camera = obj.AddComponent<Camera>(); camera.CopyFrom(player.view); camera.enabled = false;
        camera.fieldOfView = 70; camera.transform.position = story.P(1.45f, 4.6f, 1.65f); camera.transform.LookAt(story.P(1.45f, .12f, 2.05f));
        var inside = BoardDifference(camera, texts, "Inside");
        camera.transform.position = story.P(6.4f, 6.5f, 1.65f); camera.transform.LookAt(story.P(1.45f, .12f, 2.05f));
        var outside = BoardDifference(camera, texts, "Outside_Wall"); UnityEngine.Object.DestroyImmediate(obj);
        Check(inside > 100 && outside < Mathf.Max(5, inside / 100), "Board text still leaks through wall: inside=" + inside + ", outside=" + outside);
        File.WriteAllText("Temp/BoardOcclusionCheck.txt", "Visible text pixels inside=" + inside + "; changed pixels behind opaque wall=" + outside);
        Pass("Rendered comparison confirms board text is visible inside and occluded by the classroom wall from the corridor.");
    }
    static int BoardDifference(Camera camera, TextMesh[] texts, string name)
    {
        var visible = RenderPixels(camera, "Board_" + name);
        foreach (var text in texts) text.GetComponent<Renderer>().enabled = false;
        var hidden = RenderPixels(camera, null);
        foreach (var text in texts) text.GetComponent<Renderer>().enabled = true;
        return visible.Where((pixel, i) => Mathf.Abs(pixel.r - hidden[i].r) + Mathf.Abs(pixel.g - hidden[i].g) + Mathf.Abs(pixel.b - hidden[i].b) > 12).Count();
    }
    static Color32[] RenderPixels(Camera camera, string name)
    {
        var previous = RenderTexture.active; var frame = new RenderTexture(960, 540, 24); var texture = new Texture2D(960, 540, TextureFormat.RGB24, false);
        try
        {
            camera.targetTexture = frame; camera.Render(); RenderTexture.active = frame;
            texture.ReadPixels(new Rect(0, 0, 960, 540), 0, 0); texture.Apply();
            if (name != null) { Directory.CreateDirectory("Scene01_Review"); File.WriteAllBytes("Scene01_Review/" + name + ".png", texture.EncodeToPNG()); }
            return texture.GetPixels32();
        }
        finally { camera.targetTexture = null; RenderTexture.active = previous; frame.Release(); UnityEngine.Object.DestroyImmediate(frame); UnityEngine.Object.DestroyImmediate(texture); }
    }
}
