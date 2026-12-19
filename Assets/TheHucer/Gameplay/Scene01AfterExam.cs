using System.Collections;
using UnityEngine;

public sealed partial class Scene01Story
{
    Vector3 namCollisionPosition;
    bool drowsyActive;
    float drowsySeconds;
    public float argumentSeconds = 5, npcWalkSpeed = 2.6f;
    internal Vector3 InitialSeatPosition => seatedPlayerPosition;
    internal Vector3 InitialStandPosition => originalStandPoint;

    void InitializeAfterExam()
    {
        namCollisionPosition = namCollision.transform.position;
        homeSeat.onInteract.AddListener(RequestSleep);
    }
    void ResetAfterExam()
    {
        drowsyActive = false; drowsySeconds = 0;
        namModel.gameObject.SetActive(true); namCollision.enabled = true;
        namCollision.transform.position = namCollisionPosition;
        namCollision.height = 1.37f; namCollision.center = Vector3.up * .685f;
        homeSeat.available = false;
    }
    internal void EnterExamPhase(Phase phase)
    {
        CurrentPhase = phase; SetControl(false);
        bool choices = phase == Phase.Answering || phase == Phase.AwaitingQuestions;
        Cursor.lockState = choices ? CursorLockMode.None : CursorLockMode.Locked; Cursor.visible = choices;
    }
    IEnumerator ConductExam(bool resumeChoices)
    {
        PlacePresentationActors(true); ShowMinh(false); player.SetStoryView(seatedEye, 0); player.view.fieldOfView = 70;
        frontDoor.interaction.available = rearDoor.interaction.available = presentation.available = false;
        yield return oralExam.Run(resumeChoices);
        yield return ExamFeedback();
    }
    IEnumerator ExamFeedback()
    {
        CurrentPhase = Phase.ExamFeedback; SetControl(false);
        if (oralExam.WrongCount < 3)
        {
            yield return Say(An, T("Thôi được rồi, cậu còn một tuần để làm lại tất cả từ đầu", "All right, you have one week to redo everything from scratch."));
            yield return Say(An, T("Chúc cậu may mắn", "Good luck."));
            PrepareReturnToSeat();
            yield break;
        }
        yield return Say(An, T("Cậu học môn này lần này là lần thứ mấy?", "How many times have you taken this course?"));
        yield return Say("Minh", T("D..Dạ lần thứ 3 ạ", "T..This is my third time, sir."));
        yield return Say(An, T("Thôi thì nói thật với cậu", "Let me be honest with you."));
        yield return Say(An, T("Không cho cậu qua thì thương cậu lắm", "I would feel bad if I failed you."));
        yield return Say(An, T("Nhưng cho cậu qua thì ngành xây dựng nước nhà sẽ loạn mất", "But if I passed you, our country's construction industry would be in trouble."));
        yield return Say("Minh", "...");
        yield return Say(An, T("Thôi thì, hẹn cậu năm sau gặp lại tôi ở phòng này nhé.", "Well then, I'll see you again in this room next year."));
        // Replaying this ending starts a fresh exam rather than repeating the failed result.
        var decision = CaptureState(); decision.phase = Phase.QuestionReading; decision.exam.answers = new int[0];
        bool captured = HucerEndingArchive.CaptureDecision(0, "scene01_oral_exam", player, out storyError, decision);
        if (!captured) Debug.LogWarning(storyError);
        yield return FailCourse(captured);
    }
    void PrepareReturnToSeat()
    {
        CurrentPhase = Phase.ReturnToSeat;
        if (player.Seated) player.SetStoryPose(player.standPoint.position, seatedPlayerRotation, new Vector3(0, 1.64f, 0), false);
        frontDoor.interaction.available = rearDoor.interaction.available = presentation.available = false;
        homeSeat.available = true; SetControl(true);
    }
    public void RequestSleep()
    {
        if (CurrentPhase != Phase.ReturnToSeat || player.IsPaused || player.InventoryOpen) return;
        sequence = StartCoroutine(FallAsleep());
    }
    void LateUpdate()
    {
        if (!drowsyActive || player.IsPaused || HucerMainMenu.Visible) return;
        drowsySeconds += Time.deltaTime;
        blink = .98f * Mathf.Pow((Mathf.Sin(drowsySeconds * 2.7f) + 1) * .5f, 10);
        fade = Mathf.Lerp(.04f, .20f, Mathf.Clamp01(drowsySeconds / 18));
        var eye = seatedEye; eye.y -= Mathf.Min(.08f, drowsySeconds * .005f);
        player.view.transform.localPosition = eye;
        player.view.transform.LookAt(P(-2.8f, 10.85f, 1.6f));
    }
    IEnumerator FallAsleep()
    {
        CurrentPhase = Phase.FallingAsleep; SetControl(false); homeSeat.available = false;
        minhPose.Restore(); player.SetStoryPose(seatedPlayerPosition, seatedPlayerRotation, seatedEye, true); ShowMinh(false);
        player.standPoint.position = originalStandPoint;
        for (float time = 0; time < .45f; time += Time.deltaTime)
        {
            while (player.IsPaused || HucerMainMenu.Visible) yield return null;
            blink = Mathf.SmoothStep(0, 1, time / .45f); yield return null;
        }
        anPose.Restore(); teacherCollision.transform.position = teacherCollisionPosition;
        teacherCollision.height = teacherCollisionHeight; teacherCollision.center = teacherCollisionCenter;
        namPose.Restore(); namModel.position = P(4.3f, 1.28f + rearRowAdvance, 0); Stand(namModel, Forward);
        namCollision.height = 1.84f; namCollision.center = Vector3.up * .92f;
        blink = 0; drowsySeconds = 0; drowsyActive = true;
        yield return WalkNam(P(4.3f, 10.85f, 0));
        yield return WalkNam(P(-2.35f, 10.85f, 0));
        Face(anModel, namModel.position - anModel.position); Face(namModel, anModel.position - namModel.position);
        var arguingNam = new PoseCache(namModel); var arguingAn = new PoseCache(anModel);
        for (float time = 0; time < argumentSeconds; time += Time.deltaTime)
        {
            while (player.IsPaused || HucerMainMenu.Visible) yield return null;
            arguingNam.Restore(); arguingAn.Restore();
            Gesture(namModel, anModel.position, time * 9); Gesture(anModel, namModel.position, time * 7 + 2);
            yield return null;
        }
        arguingAn.Restore(); arguingNam.Restore();
        yield return WalkNam(P(4.3f, 10.8f, 0));
        yield return OpenDoor(frontDoor);
        yield return WalkNam(P(6.3f, 10.8f, 0));
        namModel.gameObject.SetActive(false); namCollision.enabled = false;
        for (float time = 0; time < .6f; time += Time.deltaTime)
        {
            while (player.IsPaused || HucerMainMenu.Visible) yield return null;
            frontDoor.ApplyOpening(1 - time / .6f); yield return null;
        }
        frontDoor.ApplyOpening(0); frontDoor.interaction.available = false;
        drowsyActive = false;
        var from = player.view.transform.localPosition; var rotation = player.view.transform.localRotation; float darkness = fade;
        for (float time = 0; time < 2.8f; time += Time.deltaTime)
        {
            while (player.IsPaused || HucerMainMenu.Visible) yield return null;
            float t = Mathf.SmoothStep(0, 1, time / 2.8f);
            player.view.transform.localPosition = Vector3.Lerp(from, new Vector3(0, .835f, .55f), t);
            player.view.transform.localRotation = Quaternion.Slerp(rotation, Quaternion.Euler(78, 0, 0), t);
            blink = t; fade = Mathf.Lerp(darkness, 1, t); yield return null;
        }
        ApplySleepingEnd();
        yield return ContinueToScene02();
    }
    IEnumerator ContinueToScene02()
    {
        for (float t = 0; t < .8f; t += Time.deltaTime)
        {
            while (player.IsPaused || HucerMainMenu.Visible) yield return null;
            yield return null;
        }
        if (!Application.CanStreamedLevelBeLoaded(Scene02Story.SceneName))
        {
            storyError = T("Không tìm thấy cảnh 2 trong bản game.", "Scene 2 is missing from this build.");
            Debug.LogError(storyError); yield break;
        }
        Scene02Story.PrepareArrival(player);
        yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(Scene02Story.SceneName);
    }
    void ApplySleepingEnd()
    {
        CurrentPhase = Phase.Asleep; drowsyActive = false; SetControl(false);
        minhPose.Restore(); ApplySleepPose(); ShowMinh(false);
        player.SetStoryPose(seatedPlayerPosition, seatedPlayerRotation, new Vector3(0, .835f, .55f), true);
        player.SetStoryView(new Vector3(0, .835f, .55f), 78);
        namModel.gameObject.SetActive(false); namCollision.enabled = false;
        anPose.Restore(); teacherCollision.transform.position = teacherCollisionPosition;
        teacherCollision.height = teacherCollisionHeight; teacherCollision.center = teacherCollisionCenter;
        homeSeat.available = false; fade = blink = 1;
    }
    static void Face(Transform model, Vector3 direction)
    {
        direction = Vector3.ProjectOnPlane(direction, Vector3.up).normalized;
        if (direction.sqrMagnitude > .01f) model.rotation = Quaternion.FromToRotation(Facing(model), direction) * model.rotation;
    }
    static void Stand(Transform model, Vector3 forward)
    {
        Face(model, forward);
        foreach (var side in new[] { "Left", "Right" })
        {
            var hip = Bone(model, side + "UpperLeg"); Aim(model, side + "UpperLeg", side + "LowerLeg", hip.position + Vector3.down * .45f);
            var knee = Bone(model, side + "LowerLeg"); Aim(model, side + "LowerLeg", side + "Foot", knee.position + Vector3.down * .43f);
            var foot = Bone(model, side + "Foot"); Aim(model, side + "Foot", side + "Toes", foot.position + forward * .18f - Vector3.up * .055f);
            var shoulder = Bone(model, side + "UpperArm"); Aim(model, side + "UpperArm", side + "LowerArm", shoulder.position + Vector3.down * .3f + forward * .03f);
            var elbow = Bone(model, side + "LowerArm"); Aim(model, side + "LowerArm", side + "Hand", elbow.position + Vector3.down * .27f + forward * .06f);
        }
    }
    IEnumerator WalkNam(Vector3 target)
    {
        Vector3 direction = Vector3.ProjectOnPlane(target - namModel.position, Vector3.up).normalized;
        Stand(namModel, direction);
        var left = Bone(namModel, "LeftUpperLeg"); var right = Bone(namModel, "RightUpperLeg");
        var leftRotation = left.rotation; var rightRotation = right.rotation;
        var axis = Vector3.Cross(Vector3.up, direction);
        float step = 0;
        while (Vector3.Distance(namModel.position, target) > .015f)
        {
            while (player.IsPaused || HucerMainMenu.Visible) yield return null;
            namModel.position = Vector3.MoveTowards(namModel.position, target, npcWalkSpeed * Time.deltaTime);
            namCollision.transform.position = namModel.position;
            step += Time.deltaTime * 10;
            left.rotation = Quaternion.AngleAxis(Mathf.Sin(step) * 14, axis) * leftRotation;
            right.rotation = Quaternion.AngleAxis(-Mathf.Sin(step) * 14, axis) * rightRotation;
            yield return null;
        }
        namModel.position = target; namCollision.transform.position = target;
        left.rotation = leftRotation; right.rotation = rightRotation;
    }
    static void Gesture(Transform model, Vector3 toward, float time)
    {
        Vector3 forward = Vector3.ProjectOnPlane(toward - model.position, Vector3.up).normalized;
        foreach (var side in new[] { "Left", "Right" })
        {
            float sign = side == "Left" ? -1 : 1;
            var shoulder = Bone(model, side + "UpperArm");
            Aim(model, side + "UpperArm", side + "LowerArm", shoulder.position + forward * .26f - Vector3.up * .14f);
            var elbow = Bone(model, side + "LowerArm");
            Aim(model, side + "LowerArm", side + "Hand", elbow.position + forward * .3f + Vector3.up * (.12f + .13f * Mathf.Sin(time + sign)));
        }
        var head = Bone(model, "Head"); head.rotation = Quaternion.AngleAxis(Mathf.Sin(time) * 6, Vector3.Cross(Vector3.up, forward)) * head.rotation;
    }
}
