using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed partial class Scene01Story : MonoBehaviour
{
    public enum Phase { Opening, TeacherIntro, Waking, RollCall, CollectItems, Explore, DoorWarning, Presentation, Complete, Ending1,
        QuestionReading, Answering, ExamFeedback, ReturnToSeat, FallingAsleep, Asleep, AwaitingQuestions }
    [Serializable] public sealed class State
    {
        public Phase phase;
        public bool warned, frontOpen, rearOpen;
        public Scene01OralExam.Progress exam;
    }
    public MinhPlayerController player;
    public Transform minhModel, namModel, anModel, mapOrigin, mapX, mapY, mapZ;
    public WorldInteractable drawing, notebook, presentation;
    public Scene01Door frontDoor, rearDoor;
    public GameObject presentedDrawing;
    public GameObject sceneFlashlight;
    public Scene01OralExam oralExam;
    public WorldInteractable homeSeat;
    public CapsuleCollider namCollision;
    public float rearRowAdvance;
    public CapsuleCollider teacherCollision;
    public float openingSeconds = 9, wakingSeconds = 2.6f, presentationPanSeconds = 3.5f;
    public float charactersPerSecond = 38;
    public Phase CurrentPhase { get; private set; } = Phase.Opening;
    public bool Started { get; private set; }
    public bool CinematicActive => isActiveAndEnabled && Started && CurrentPhase != Phase.CollectItems &&
        CurrentPhase != Phase.Explore && CurrentPhase != Phase.ReturnToSeat;
    public bool DialogueVisible { get; private set; }
    public string DialogueText { get; private set; } = "";
    public string Speaker { get; private set; } = "";
    public int VisibleCharacters => Mathf.Min(DialogueText.Length, (int)typedCharacters);
    public bool DialogueFullyShown => VisibleCharacters == DialogueText.Length;
    public bool HasRequiredItems => player.Inventory.Contains("drawing") && player.Inventory.Contains("notebook");
    public bool DoorWarningSeen { get; private set; }
    const string DecisionId = "scene01_leave_class";
    float typedCharacters, fade, blink;
    bool advanceLine, lineRevealedByClick, endingVisible, checkpointCaptured, doorAnimating;
    string storyError;
    State restored;
    Vector3 seatedPlayerPosition, seatedEye, originalStandPoint;
    Quaternion seatedPlayerRotation;
    Vector3 teacherCollisionPosition, teacherCollisionCenter;
    float teacherCollisionHeight;
    PoseCache minhPose, namPose, anPose;
    Coroutine sequence;
    GUIStyle speakerStyle, dialogueStyle, hintStyle, endingStyle, buttonStyle;
    Texture2D dialogueVeil;

    sealed class PoseCache
    {
        readonly Transform[] bones;
        readonly Vector3[] positions;
        readonly Quaternion[] rotations;
        public PoseCache(Transform root)
        {
            bones = root.GetComponentsInChildren<Transform>();
            positions = bones.Select(t => t.localPosition).ToArray();
            rotations = bones.Select(t => t.localRotation).ToArray();
        }
        public void Restore()
        {
            for (int i = 0; i < bones.Length; i++) { bones[i].localPosition = positions[i]; bones[i].localRotation = rotations[i]; }
        }
    }

    void Awake()
    {
        minhPose = new PoseCache(minhModel); namPose = new PoseCache(namModel); anPose = new PoseCache(anModel);
        seatedPlayerPosition = player.transform.position; seatedPlayerRotation = player.transform.rotation;
        seatedEye = player.view.transform.localPosition; originalStandPoint = player.standPoint.position;
        teacherCollisionPosition = teacherCollision.transform.position;
        teacherCollisionCenter = teacherCollision.center; teacherCollisionHeight = teacherCollision.height;
        presentation.onInteract.AddListener(RequestPresentation);
        InitializeAfterExam();
    }

    public Vector3 P(float x, float y, float z) => mapOrigin.position + (mapX.position - mapOrigin.position) * x +
        (mapY.position - mapOrigin.position) * y + (mapZ.position - mapOrigin.position) * z;
    Vector3 Forward => (mapY.position - mapOrigin.position).normalized;
    static Transform Bone(Transform model, string name) => model.GetComponentsInChildren<Transform>().Single(t => t.name == name);
    static Vector3 Facing(Transform model)
    {
        var direction = Bone(model, "LeftToes").position - Bone(model, "LeftFoot").position;
        return Vector3.ProjectOnPlane(direction, Vector3.up).normalized;
    }
    static void Aim(Transform model, string name, string child, Vector3 target)
    {
        var joint = Bone(model, name); var end = Bone(model, child);
        joint.rotation = Quaternion.FromToRotation(end.position - joint.position, target - joint.position) * joint.rotation;
    }
    void ShowMinh(bool show) { foreach (var renderer in player.hiddenBody) if (renderer) renderer.forceRenderingOff = !show; }

    public void BeginOrResume(bool newGame)
    {
        if (sequence != null) StopCoroutine(sequence);
        Started = true; DialogueVisible = false; endingVisible = false; fade = blink = 0;
        doorAnimating = false;
        minhPose.Restore(); namPose.Restore(); anPose.Restore();
        ResetAfterExam();
        if (oralExam) oralExam.RestoreProgress(newGame ? null : restored?.exam);
        teacherCollision.transform.position = teacherCollisionPosition;
        teacherCollision.center = teacherCollisionCenter; teacherCollision.height = teacherCollisionHeight;
        player.standPoint.position = originalStandPoint; presentedDrawing.SetActive(false);
        if (sceneFlashlight) sceneFlashlight.SetActive(false);
        if (player.flashlight) { player.flashlight.enabled = false; player.flashlight.gameObject.SetActive(false); }
        if (newGame || restored == null)
        {
            CurrentPhase = Phase.Opening; DoorWarningSeen = false;
            drawing.available = !player.Inventory.Contains("drawing"); drawing.gameObject.SetActive(drawing.available);
            notebook.available = !player.Inventory.Contains("notebook"); notebook.gameObject.SetActive(notebook.available);
            presentation.available = true;
            frontDoor.ApplyOpening(0); rearDoor.ApplyOpening(0);
            player.standPoint.position = originalStandPoint;
            player.SetStoryPose(seatedPlayerPosition, seatedPlayerRotation, seatedEye, true);
        }
        else
        {
            CurrentPhase = restored.phase == Phase.CollectItems ? Phase.Explore : restored.phase; DoorWarningSeen = restored.warned;
            frontDoor.ApplyOpening(restored.frontOpen ? 1 : 0); rearDoor.ApplyOpening(restored.rearOpen ? 1 : 0);
        }
        checkpointCaptured = frontDoor.IsOpen || rearDoor.IsOpen;
        sequence = StartCoroutine(ResumePhase());
    }

    public State CaptureState() => new State
    {
        phase = CurrentPhase, warned = DoorWarningSeen, frontOpen = frontDoor.IsOpen, rearOpen = rearDoor.IsOpen,
        exam = oralExam ? oralExam.CaptureProgress() : null
    };
    public void RestoreState(State state)
    {
        restored = state;
        if (Started) BeginOrResume(false);
    }

    IEnumerator ResumePhase()
    {
        switch (CurrentPhase)
        {
            case Phase.Opening: yield return Opening(); break;
            case Phase.TeacherIntro: ApplySleepPose(); SetTeacherCamera(); yield return TeacherIntro(); break;
            case Phase.Waking: yield return WakeAndRollCall(); break;
            case Phase.RollCall: SetSeatedView(); yield return RollCall(); break;
            case Phase.DoorWarning:
                CurrentPhase = Phase.Explore; yield return DoorWarning(); break;
            case Phase.Presentation: yield return PresentDrawing(); break;
            case Phase.Complete:
                yield return ConductExam(false);
                break;
            case Phase.QuestionReading:
            case Phase.Answering:
            case Phase.AwaitingQuestions:
                yield return ConductExam(CurrentPhase == Phase.Answering); break;
            case Phase.ExamFeedback:
                PlacePresentationActors(true); ShowMinh(false); yield return ExamFeedback(); break;
            case Phase.ReturnToSeat:
                PlacePresentationActors(false); PrepareReturnToSeat(); break;
            case Phase.FallingAsleep: yield return FallAsleep(); break;
            case Phase.Asleep: ApplySleepingEnd(); yield return ContinueToScene02(); break;
            case Phase.Ending1: yield return FailCourse(); break;
            default: SetControl(true); break;
        }
    }

    void SetControl(bool enabled)
    {
        if (player.Backpack) player.Backpack.SetOpen(false);
        player.GameplayInputEnabled = enabled;
        ShowMinh(false);
        if (!player.IsPaused && !HucerMainMenu.Visible)
        { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
    }

    void Update()
    {
        if (!Started || player.IsPaused || HucerMainMenu.BlocksInput) return;
        if (DialogueVisible && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) AdvanceDialogue();
        if (CurrentPhase == Phase.Explore && (frontDoor.PlayerHasExited(player.transform.position) || rearDoor.PlayerHasExited(player.transform.position)))
            sequence = StartCoroutine(FailCourse());
    }

    public void AdvanceDialogue()
    {
        if (!DialogueVisible || player.IsPaused || HucerMainMenu.Visible) return;
        if (!DialogueFullyShown) { typedCharacters = DialogueText.Length; lineRevealedByClick = true; }
        else advanceLine = true;
    }
    internal IEnumerator Say(string name, string text, bool automatic = false)
    {
        Speaker = name; DialogueText = text; typedCharacters = 0; advanceLine = false; lineRevealedByClick = false; DialogueVisible = true;
        float readHold = 0;
        yield return null;
        while (!advanceLine)
        {
            if (!player.IsPaused && !HucerMainMenu.Visible) typedCharacters = Mathf.Min(text.Length, typedCharacters + charactersPerSecond * Time.deltaTime);
            if (automatic && DialogueFullyShown && !lineRevealedByClick && !player.IsPaused && !HucerMainMenu.Visible)
            { readHold += Time.deltaTime; if (readHold >= 1) advanceLine = true; }
            yield return null;
        }
        DialogueVisible = false;
        yield return null;
    }
    static string T(string vi, string en) => HucerSettings.Text(vi, en);
    string An => T("Thầy An", "Professor An");

    IEnumerator Opening()
    {
        CurrentPhase = Phase.Opening; SetControl(false); ApplySleepPose(); ShowMinh(true);
        player.flashlight.enabled = false; player.view.fieldOfView = 70;
        yield return CameraMove(P(-6.7f, .65f, 2.15f), P(-6.5f, 10, 2.15f), P(-.3f, 6.1f, 1.1f), P(-1, 3.4f, 1.05f), openingSeconds * .6f);
        yield return CameraMove(P(-6.5f, 10, 2.15f), P(4.35f, 2.85f + rearRowAdvance, 1.85f), P(-1, 3.4f, 1.05f), P(2.55f, 1.65f + rearRowAdvance, .93f), openingSeconds * .4f);
        yield return new WaitForSeconds(1.2f);
        SetTeacherCamera(); yield return TeacherIntro();
    }
    void SetTeacherCamera()
    {
        SetControl(false); ShowMinh(true);
        Vector3 center = new Vector3(anModel.position.x, 1.3f, anModel.position.z);
        player.view.transform.position = center + Facing(anModel) * 1.45f;
        player.view.transform.LookAt(center); player.view.fieldOfView = 42;
    }
    IEnumerator TeacherIntro()
    {
        CurrentPhase = Phase.TeacherIntro;
        yield return Say(An, T("Chúng ta buổi hôm nay sẽ chữa bài tập cơ kết cấu nhé, thầy sẽ gọi ngẫu nhiên nên anh chị nào chưa chuẩn bị được cái gì có thể ra khỏi lớp",
            "Today we will go over the structural mechanics exercises. I will call on students at random, so anyone who has not prepared anything may leave the classroom."));
        yield return WakeAndRollCall();
    }
    IEnumerator WakeAndRollCall()
    {
        CurrentPhase = Phase.Waking; SetControl(false); ShowMinh(false); player.view.fieldOfView = 70;
        var sleep = new Vector3(0, .835f, .55f);
        for (float time = 0; time < wakingSeconds; time += Time.deltaTime)
        {
            while (player.IsPaused || HucerMainMenu.Visible) yield return null;
            float t = Mathf.Clamp01(time / wakingSeconds), smooth = Mathf.SmoothStep(0, 1, t);
            player.view.transform.localPosition = Vector3.Lerp(sleep, seatedEye, smooth);
            player.view.transform.localRotation = Quaternion.Euler(Mathf.Lerp(78, 0, smooth), 0, 0);
            blink = (1 - t) * Mathf.Pow(Mathf.Cos(t * 3 * Mathf.PI), 2);
            yield return null;
        }
        while (player.IsPaused || HucerMainMenu.Visible) yield return null;
        blink = 0; minhPose.Restore(); SetSeatedView(); yield return RollCall();
    }
    void SetSeatedView()
    {
        SetControl(false); minhPose.Restore(); ShowMinh(false); player.view.fieldOfView = 70;
        player.SetStoryPose(seatedPlayerPosition, seatedPlayerRotation, seatedEye, true);
    }
    IEnumerator RollCall()
    {
        CurrentPhase = Phase.RollCall;
        yield return Say(An, T("Xin mời anh Nguyễn Văn Minh chuẩn bị bài, tiếp theo là anh Trần Hải Nam", "Nguyễn Văn Minh, please prepare your work. Trần Hải Nam will be next."));
        var head = Bone(namModel, "Head"); var original = head.rotation;
        float turn = Mathf.Clamp(Vector3.SignedAngle(Facing(namModel), Vector3.ProjectOnPlane(minhModel.position - namModel.position, Vector3.up), Vector3.up), -75, 75);
        var turned = Quaternion.AngleAxis(turn, Vector3.up) * original;
        var cameraRotation = player.view.transform.rotation;
        var towardNam = Quaternion.LookRotation(head.position + Vector3.up * .1f - player.view.transform.position, Vector3.up);
        for (float time = 0; time < .45f; time += Time.deltaTime)
        {
            while (player.IsPaused || HucerMainMenu.Visible) yield return null;
            float t = Mathf.SmoothStep(0, 1, time / .45f);
            head.rotation = Quaternion.Slerp(original, turned, t);
            player.view.transform.rotation = Quaternion.Slerp(cameraRotation, towardNam, t);
            yield return null;
        }
        while (player.IsPaused || HucerMainMenu.Visible) yield return null;
        head.rotation = turned; player.view.transform.rotation = towardNam;
        yield return Say("Nam", T("Kìa, thầy gọi mày lên trước đấy, chuẩn bị bài đi cu", "Hey, he called you up first. Get your work ready."));
        yield return Say("Minh", T("Hả...", "Huh..."));
        var eye = player.view.transform.position;
        yield return CameraMove(eye, eye, eye + player.view.transform.forward, eye + player.transform.forward, .35f);
        player.SetStoryView(seatedEye, 0);
        yield return Say(An, T("Anh NGUYỄN VĂN MINH có mặt ở đây không ạ?", "Is NGUYỄN VĂN MINH here?"));
        yield return Say("Minh", T("C...Có ạ", "Y...Yes, sir."));
        yield return Say(An, T("Xin mời anh lên đây", "Please come up here."));
        namPose.Restore(); CurrentPhase = Phase.Explore; SetControl(true);
    }

    public void RequestDoor(Scene01Door door)
    {
        if (!Started || CurrentPhase != Phase.Explore || door.IsOpen || player.IsPaused || doorAnimating) return;
        if (!DoorWarningSeen) { sequence = StartCoroutine(DoorWarning()); return; }
        if (!checkpointCaptured)
        {
            if (!HucerEndingArchive.CaptureDecision(0, DecisionId, player, out storyError)) return;
            checkpointCaptured = true;
        }
        sequence = StartCoroutine(OpenDoor(door));
    }
    IEnumerator DoorWarning()
    {
        CurrentPhase = Phase.DoorWarning; SetControl(false);
        yield return Say(An, T("Cậu này bỏ về à? Vậy thì năm sau gặp lại nhé!", "Leaving already? Then I will see you again next year!"));
        DoorWarningSeen = true; CurrentPhase = Phase.Explore; SetControl(true);
    }
    IEnumerator OpenDoor(Scene01Door door)
    {
        doorAnimating = true;
        for (float time = 0; time < .65f; time += Time.deltaTime)
        {
            while (player.IsPaused || HucerMainMenu.Visible) yield return null;
            door.ApplyOpening(Mathf.SmoothStep(0, 1, time / .65f)); yield return null;
        }
        while (player.IsPaused || HucerMainMenu.Visible) yield return null;
        door.ApplyOpening(1);
        doorAnimating = false;
    }
    IEnumerator FailCourse(bool unlock = true)
    {
        CurrentPhase = Phase.Ending1; SetControl(false);
        if (unlock && !HucerEndingArchive.Unlock(0, "TRƯỢT MÔN!", "FAILED THE COURSE!", out storyError)) Debug.LogWarning(storyError);
        yield return Fade(0, 1, .7f);
        endingVisible = true; Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
    }

    public void RequestPresentation()
    {
        if (!Started || CurrentPhase != Phase.Explore || !HasRequiredItems || player.IsPaused || doorAnimating) return;
        sequence = StartCoroutine(PresentDrawing());
    }
    IEnumerator PresentDrawing()
    {
        CurrentPhase = Phase.Presentation; SetControl(false);
        yield return Fade(0, 1, .55f);
        frontDoor.ApplyOpening(0); rearDoor.ApplyOpening(0);
        PlacePresentationActors(true); ShowMinh(true); player.view.fieldOfView = 60;
        var start = P(-3.05f, 8.55f, 1.65f); var target = P(-5.4f, 8.5f, 1.05f);
        player.view.transform.position = start; player.view.transform.LookAt(target);
        yield return Fade(1, 0, .65f);
        yield return CameraMove(start, P(-4.35f, 7.2f, 1.46f), target, P(-5.4f, 9.31f, 1.12f), presentationPanSeconds);
        ShowMinh(false);
        var from = player.view.transform.position; var fromRotation = player.view.transform.rotation;
        var final = player.transform.TransformPoint(seatedEye);
        for (float time = 0; time < .75f; time += Time.deltaTime)
        {
            while (player.IsPaused || HucerMainMenu.Visible) yield return null;
            float t = Mathf.SmoothStep(0, 1, time / .75f);
            player.view.transform.SetPositionAndRotation(Vector3.Lerp(from, final, t), Quaternion.Slerp(fromRotation, player.transform.rotation, t));
            player.view.fieldOfView = Mathf.Lerp(60, 70, t);
            yield return null;
        }
        while (player.IsPaused || HucerMainMenu.Visible) yield return null;
        player.SetStoryView(seatedEye, 0); player.view.fieldOfView = 70;
        yield return ConductExam(false);
    }
    void PlacePresentationActors(bool movePlayer)
    {
        minhPose.Restore(); anPose.Restore();
        minhModel.position = P(-5.4f, 7.73f, -.36f);
        anModel.position = P(-5.4f, 9.31f, -.36f);
        anModel.rotation = Quaternion.FromToRotation(Facing(anModel), -Forward) * anModel.rotation;
        Sit(anModel, -Forward);
        player.standPoint.position = P(-6.98f, 7.73f, .015f);
        if (movePlayer) player.SetStoryPose(P(-5.4f, 7.73f, 0), seatedPlayerRotation, seatedEye, true);
        teacherCollision.transform.position = P(-5.4f, 9.31f, 0);
        teacherCollision.height = 1.37f; teacherCollision.center = Vector3.up * .685f;
        presentedDrawing.SetActive(true);
    }
    static void Sit(Transform model, Vector3 forward)
    {
        foreach (var side in new[] { "Left", "Right" })
        {
            var hip = Bone(model, side + "UpperLeg");
            Aim(model, side + "UpperLeg", side + "LowerLeg", hip.position + forward * .4f + Vector3.down * .02f);
            var knee = Bone(model, side + "LowerLeg");
            Aim(model, side + "LowerLeg", side + "Foot", knee.position + Vector3.down * .4f);
            var foot = Bone(model, side + "Foot");
            Aim(model, side + "Foot", side + "Toes", foot.position + forward * .15f - Vector3.up * .055f);
            var shoulder = Bone(model, side + "UpperArm");
            Aim(model, side + "UpperArm", side + "LowerArm", shoulder.position + forward * .21f + Vector3.down * .15f);
            var elbow = Bone(model, side + "LowerArm");
            Aim(model, side + "LowerArm", side + "Hand", elbow.position + forward * .26f - Vector3.up * .03f);
        }
    }
    void ApplySleepPose()
    {
        minhPose.Restore();
        Vector3 right = player.transform.right;
        foreach (var pair in new[] { ("Spine", 40f), ("Chest", 25f), ("Head", 30f) })
        {
            var bone = Bone(minhModel, pair.Item1); bone.rotation = Quaternion.AngleAxis(pair.Item2, right) * bone.rotation;
        }
        Bone(minhModel, "Spine").position += Vector3.up * .075f;
        for (int i = 0; i < 2; i++)
        {
            string side = i == 0 ? "Left" : "Right"; float dx = i == 0 ? -.22f : .22f;
            Aim(minhModel, side + "UpperArm", side + "LowerArm", P(3.2f + dx, 1.69f + rearRowAdvance, .91f));
            Aim(minhModel, side + "LowerArm", side + "Hand", P(3.2f + dx * .45f, 1.91f + rearRowAdvance, .91f));
            var hand = Bone(minhModel, side + "Hand");
            Aim(minhModel, side + "Hand", side + "Fingers", hand.position + Forward * .15f);
        }
    }
    IEnumerator CameraMove(Vector3 from, Vector3 to, Vector3 lookFrom, Vector3 lookTo, float duration)
    {
        for (float time = 0; time < duration; time += Time.deltaTime)
        {
            while (player.IsPaused || HucerMainMenu.Visible) yield return null;
            float t = Mathf.SmoothStep(0, 1, time / duration);
            player.view.transform.position = Vector3.Lerp(from, to, t);
            player.view.transform.LookAt(Vector3.Lerp(lookFrom, lookTo, t));
            yield return null;
        }
        while (player.IsPaused || HucerMainMenu.Visible) yield return null;
        player.view.transform.position = to; player.view.transform.LookAt(lookTo);
    }
    IEnumerator Fade(float from, float to, float seconds)
    {
        for (float time = 0; time < seconds; time += Time.deltaTime)
        {
            while (player.IsPaused || HucerMainMenu.Visible) yield return null;
            fade = Mathf.Lerp(from, to, time / seconds); yield return null;
        }
        while (player.IsPaused || HucerMainMenu.Visible) yield return null;
        fade = to;
    }

    void OnGUI()
    {
        if (!Started || player.IsPaused || HucerMainMenu.Visible || !player.view.enabled) return;
        GUI.depth = -20;
        var color = GUI.color; var matrix = GUI.matrix;
        if (blink > 0)
        {
            GUI.color = Color.black; float height = Screen.height * .5f * blink;
            GUI.DrawTexture(new Rect(0, 0, Screen.width, height), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(0, Screen.height - height, Screen.width, height), Texture2D.whiteTexture);
        }
        if (fade > 0) { GUI.color = new Color(0, 0, 0, fade); GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture); }
        GUI.color = color;
        if (speakerStyle == null)
        {
            var font = Resources.Load<Font>("BackpackHUD/BeVietnamPro-Regular");
            speakerStyle = new GUIStyle(GUI.skin.label) { font = font, fontSize = 25, alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(1, .88f, .65f) } };
            dialogueStyle = new GUIStyle(GUI.skin.label) { font = font, fontSize = 28, wordWrap = true, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
            hintStyle = new GUIStyle(GUI.skin.label) { font = font, fontSize = 17, alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(.85f, .85f, .8f) } };
            endingStyle = new GUIStyle(dialogueStyle) { fontSize = 62, alignment = TextAnchor.MiddleCenter };
            buttonStyle = new GUIStyle(dialogueStyle) { fontSize = 25, alignment = TextAnchor.MiddleCenter };
            dialogueVeil = new Texture2D(64, 64) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    float edge = Mathf.SmoothStep(0, 1, x / 6f) * Mathf.SmoothStep(0, 1, (63 - x) / 6f);
                    dialogueVeil.SetPixel(x, y, new Color(.025f, .035f, .045f, .16f * edge * Mathf.Pow(Mathf.Sin(y / 63f * Mathf.PI), 2)));
                }
            dialogueVeil.Apply();
        }
        float scale = Mathf.Min(Screen.width / 1920f, Screen.height / 1080f);
        GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 1920 * scale) / 2, (Screen.height - 1080 * scale) / 2), Quaternion.identity, Vector3.one * scale);
        if (DialogueVisible)
        {
            GUI.DrawTexture(new Rect(0, 780, 1920, 260), dialogueVeil);
            ShadowLabel(new Rect(160, 803, 1600, 42), Speaker, speakerStyle);
            ShadowLabel(new Rect(160, 853, 1600, 125), DialogueText.Substring(0, VisibleCharacters), dialogueStyle);
            ShadowLabel(new Rect(160, 984, 1600, 32), DialogueFullyShown ? T("Chuột trái · Tiếp tục", "Left click · Continue") : T("Chuột trái · Hiện hết lời thoại", "Left click · Show full dialogue"), hintStyle);
        }
        if (endingVisible)
        {
            GUI.Label(new Rect(200, 310, 1520, 170), T("ENDING 1\nTRƯỢT MÔN!", "ENDING 1\nFAILED THE COURSE!"), endingStyle);
            if (GUI.Button(new Rect(650, 620, 620, 65), T("Quay lại lựa chọn", "Return to the decision"), buttonStyle)) HucerMainMenu.Instance.ReplayEnding(0);
            if (GUI.Button(new Rect(650, 715, 620, 65), T("Về menu chính", "Main menu"), buttonStyle)) HucerMainMenu.Instance.ShowRoot();
        }
        if (!string.IsNullOrEmpty(storyError)) GUI.Label(new Rect(200, 180, 1520, 90), storyError, dialogueStyle);
        GUI.matrix = matrix; GUI.color = color;
    }

    static void ShadowLabel(Rect rect, string text, GUIStyle style)
    {
        var color = GUI.color; GUI.color = new Color(0, 0, 0, .8f);
        GUI.Label(new Rect(rect.x + 2, rect.y + 2, rect.width, rect.height), text, style);
        GUI.color = color; GUI.Label(rect, text, style);
    }
    void OnDestroy() { if (dialogueVeil) Destroy(dialogueVeil); }
}
