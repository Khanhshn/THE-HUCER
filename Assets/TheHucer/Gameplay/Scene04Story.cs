using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using static HucerSettings;

// The same H1 controller handles the classroom doors and the five exits in both versions of H1.
public sealed partial class Scene02Story
{
    public const string EveningScene = "Scene04";
    public GameObject cleaner;
    public AnimationClip cleanerMotion;
    internal int cleanerLine;
    internal string cleanerText;
    internal int cleanerLetters;
    bool nextLine;
    float normalFov;
    GUIStyle cleanerName, cleanerWords, cleanerHint;

    internal static bool ValidEvening(State state) =>
        state.phase == Phase.Waking || state.phase == Phase.GoHome || state.phase == Phase.Departed ||
        (state.phase == Phase.CleanerDialogue && state.cleanerLine >= 0 && state.cleanerLine < 4);

    void BeginEvening(State state)
    {
        if (!Started) normalFov = player.view.fieldOfView;
        player.view.fieldOfView = normalFov;
        Started = true;
        CurrentPhase = state?.phase ?? Phase.Waking;
        cleanerText = null;
        cleanerLine = state?.cleanerLine ?? 0;
        fade = blink = 0;
        if (state == null)
        {
            player.Collect("drawing");
            player.Collect("notebook");
        }
        player.flashlight.enabled = false;
        player.flashlight.gameObject.SetActive(false);
        frontDoor.ApplyOpening(state?.frontOpen == true ? 1 : 0);
        rearDoor.ApplyOpening(state?.rearOpen == true ? 1 : 0);
        PoseDoors(0,1);
        previousFeet = player.transform.position;
        if (CurrentPhase == Phase.GoHome || CurrentPhase == Phase.Departed)
        {
            CleanerPose(1);
            if (CurrentPhase == Phase.Departed) sequence = StartCoroutine(Depart());
            else Control(true);
            return;
        }
        CleanerPose(0);
        if (CurrentPhase == Phase.Waking) sequence = StartCoroutine(Wake());
        else sequence = StartCoroutine(CleanerConversation(cleanerLine));
    }

    void UpdateEvening()
    {
        if (CurrentPhase == Phase.GoHome)
        {
            var feet = player.transform.position;
            if (!player.Seated && CrossedExit(previousFeet, feet)) sequence = StartCoroutine(Depart());
            previousFeet = feet;
        }
        else if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) AdvanceCleaner();
    }

    internal void AdvanceCleaner()
    {
        if (cleanerText == null || player.IsPaused || HucerMainMenu.Visible) return;
        if (cleanerLetters < cleanerText.Length) cleanerLetters = cleanerText.Length;
        else nextLine = true;
    }

    void CleanerPose(float t) => cleanerMotion.SampleAnimation(cleaner, t * cleanerMotion.length);

    IEnumerator EveningMotion(float duration, System.Action<float> sample)
    {
        for (float elapsed = 0; elapsed < duration; elapsed += Time.deltaTime)
        {
            while (player.IsPaused || HucerMainMenu.Visible) yield return null;
            sample(Mathf.SmoothStep(0, 1, elapsed / duration));
            yield return null;
        }
        sample(1);
    }

    IEnumerator CleanerConversation(int first)
    {
        Control(false);
        CurrentPhase = Phase.CleanerDialogue;
        player.SetStoryPose(seatPosition, seatRotation, seatEye, true);
        var camera = player.view.transform;
        var start = camera.rotation;
        var target = Quaternion.LookRotation(cleaner.transform.position + Vector3.up * .80f - camera.position);
        void LookAtCleaner(float t)
        {
            camera.rotation = Quaternion.Slerp(start, target, t);
            player.view.fieldOfView = Mathf.Lerp(normalFov, 53, t);
        }
        string[] lines = {
            Text("Em kia, em không về nhà à mà còn ngủ ở đây!", "Hey, why are you still sleeping here? Aren't you going home?"),
            "???",
            Text("À dạ em về ngay ạ", "Oh, yes. I'm leaving right now."),
            Text("Ừ, về đi không lát lại có người tìm", "Go on, then. Someone might come looking for you soon.")
        };
        if (first > 0) LookAtCleaner(1);
        if (first == 3) CleanerPose(.5f);
        for (int i = first; i < lines.Length; i++)
        {
            cleanerLine = i;
            if (i == 1 && first == 0)
                yield return EveningMotion(1.15f, LookAtCleaner);
            if (i == 3 && first < 3)
                yield return EveningMotion(.9f, t => CleanerPose(.5f*t));
            cleanerText = lines[i]; cleanerLetters = 0; nextLine = false;
            float typed = 0;
            while (!nextLine)
            {
                if (!player.IsPaused && !HucerMainMenu.Visible)
                {
                    typed += Time.deltaTime * 32;
                    cleanerLetters = Mathf.Max(cleanerLetters, Mathf.Min((int)typed, cleanerText.Length));
                }
                yield return null;
            }
            cleanerText = null;
            yield return null;
        }
        yield return EveningMotion(.85f, t => CleanerPose(.5f + .5f*t));
        yield return EveningMotion(.85f, t => LookAtCleaner(1 - t));
        player.SetStoryView(seatEye, 0);
        previousFeet = player.transform.position;
        CurrentPhase = Phase.GoHome;
        Control(true);
    }

    void DrawEvening()
    {
        if (CurrentPhase == Phase.Waking)
            DrawText(new Rect(25, Screen.height-80, Screen.width-50, 42), Text("22:00 · Phòng 506, tòa H1", "22:00 · Room 506, H1"));
        if (cleanerText == null) return;
        if (cleanerName == null)
        {
            cleanerName = new GUIStyle(textStyle);
            cleanerName.normal.textColor = new Color(1,.88f,.65f);
            cleanerWords = new GUIStyle(textStyle);
            cleanerHint = new GUIStyle(textStyle);
            cleanerHint.normal.textColor = new Color(.85f,.85f,.8f);
        }
        float scale = Mathf.Clamp(Mathf.Min(Screen.width/1600f,Screen.height/900f),.7f,1.8f);
        cleanerName.fontSize = Mathf.RoundToInt(22*scale);
        cleanerWords.fontSize = Mathf.RoundToInt(25*scale);
        cleanerHint.fontSize = Mathf.RoundToInt(16*scale);
        void Caption(float bottom, float height, string words, GUIStyle style)
        {
            var r = new Rect(Screen.width*.06f, Screen.height-bottom*scale, Screen.width*.88f, height*scale);
            var old = GUI.color;
            GUI.color = Color.black;
            GUI.Label(new Rect(r.x+1,r.y+2,r.width,r.height),words,style);
            GUI.color = old;
            GUI.Label(r,words,style);
        }
        Caption(221,44,cleanerLine == 0 || cleanerLine == 3 ? Text("Cô lao công","Cleaner") : "Minh",cleanerName);
        Caption(179,96,cleanerText.Substring(0,cleanerLetters),cleanerWords);
        Caption(78,36,cleanerLetters == cleanerText.Length ? Text("Chuột trái · Tiếp tục","Left click · Continue") :
            Text("Chuột trái · Hiện hết lời thoại","Left click · Show full dialogue"),cleanerHint);
    }
}
