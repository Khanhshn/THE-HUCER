using System;
using System.Collections;
using System.Linq;
using UnityEngine;

public sealed partial class Scene02Story : MonoBehaviour
{
    public const string SceneName = "Scene02_H1_Night";
    public enum Phase { Waking, Explore, Complete, GateReveal, Apparition, Chase, Caught, Ending2, Escape, Departed, CleanerDialogue, GoHome }
    [Serializable] public sealed class State
    {
        public Phase phase;
        public string[] triedExits;
        public bool frontOpen, rearOpen;
        public bool gateSeen;
        public Vector3 spiritPosition;
        public Vector3[] trail;
        public float chased;
        public int cleanerLine;
        public bool at505;
        public float elapsed505;
        public Scene06Boundary.Progress search;
    }
    public Scene06Boundary search;
    public MinhPlayerController player;
    public Transform standPoint;
    public Scene01Door frontDoor, rearDoor;
    public WorldInteractable[] exits;
    public Renderer[] darkFixtures;
    public float wakingSeconds = 3.8f;
    public Transform gateViewStart, gateViewEnd, gateLookAt;
    public float floorTwoHeight;
    public float gateRevealSeconds = 3.5f;
    public bool Started { get; private set; }
    public Phase CurrentPhase { get; private set; }
    public bool CinematicActive => Started && CurrentPhase != Phase.Explore && CurrentPhase != Phase.Chase && CurrentPhase != Phase.Escape && CurrentPhase != Phase.GoHome;
    public bool GateSeen { get; private set; }
    public int TriedCount => tried.Count(value => value);
    public bool AllExitsTried => TriedCount == exits.Length;
    static string[] arrivalInventory;
    bool[] tried;
    State restored;
    Coroutine sequence;
    float fade = 1, blink = 1, noticeUntil;
    string notice;
    Vector3 seatPosition, seatEye;
    Quaternion seatRotation;
    GUIStyle textStyle;

    public static void PrepareArrival(MinhPlayerController previous) => arrivalInventory = previous.Inventory.ToArray();
    void Awake()
    {
        SetupLobbyDoors();
        if (!cleaner)
        {
            SetupSpiritEffects();
            RenderSettings.ambientLight = new Color(.14f, .17f, .22f);
            foreach (var renderer in darkFixtures)
            { var block = new MaterialPropertyBlock(); block.SetColor("_EmissionColor", Color.black); renderer.SetPropertyBlock(block); }
        }
        seatPosition = player.transform.position; seatRotation = player.transform.rotation;
        seatEye = player.view.transform.localPosition;
        tried = new bool[exits.Length];
        for (int i = 0; i < exits.Length; i++)
        {
            int index = i; exits[i].onInteract.AddListener(() => TryExit(index));
        }
    }
    public void BeginOrResume(bool newGame)
    {
        StopAllCoroutines();
        if (search) { BeginSearch(newGame ? null : restored); return; }
        if (cleaner) { BeginEvening(newGame ? null : restored); return; }
        ResetHaunting();
        Started = true;
        if (newGame || restored == null)
        {
            foreach (string id in arrivalInventory ?? new string[0])
                if (!player.Inventory.Contains(id)) player.Collect(id);
            arrivalInventory = null;
            tried = new bool[exits.Length]; CurrentPhase = Phase.Waking; GateSeen = false;
            frontDoor.ApplyOpening(0); rearDoor.ApplyOpening(0);
        }
        else
        {
            tried = exits.Select(e => restored.triedExits.Contains(e.itemId)).ToArray();
            CurrentPhase = restored.phase;
            GateSeen = restored.gateSeen;
            frontDoor.ApplyOpening(restored.frontOpen ? 1 : 0); rearDoor.ApplyOpening(restored.rearOpen ? 1 : 0);
        }
        if (CurrentPhase != Phase.Waking) fade = blink = 0;
        if (CurrentPhase == Phase.Waking) sequence = StartCoroutine(Wake());
        else if (CurrentPhase == Phase.GateReveal)
        {
            player.SetStoryView(new Vector3(0, 1.64f, 0), 0); sequence = StartCoroutine(RevealGate());
        }
        else if (CurrentPhase == Phase.Explore) Control(true);
        else ResumeHaunting(restored);
    }
    public State CaptureState() => new State
    {
        search=search ? search.Capture() : null,
        phase = CurrentPhase, triedExits = exits.Where((e, i) => tried[i]).Select(e => e.itemId).ToArray(),
        frontOpen = frontDoor.IsOpen, rearOpen = rearDoor.IsOpen, gateSeen = GateSeen,
        cleanerLine = cleanerLine, spiritPosition = spirit ? spirit.position : Vector3.zero, chased = ChasedMetres, trail = trail.ToArray(), at505 = stoppedAt505,
        elapsed505 = CurrentPhase==Phase.Escape && stoppedAt505 ? Mathf.Clamp(Time.time-watchStart505,0,Watch505+Fade505) : 0
    };
    public void RestoreState(State value) { restored = value; if (Started) BeginOrResume(false); }
    public static bool ValidState(State value) => value != null && Enum.IsDefined(typeof(Phase), value.phase) &&
        value.triedExits != null && value.triedExits.Length <= 32 && value.triedExits.All(id => !string.IsNullOrWhiteSpace(id)) &&
        value.triedExits.Distinct().Count() == value.triedExits.Length &&
        value.elapsed505>=0 && value.elapsed505<=Watch505+Fade505+.001f && value.chased >= 0 && value.chased <= 500 && value.spiritPosition.sqrMagnitude < 1000000 &&
        (value.trail == null || (value.trail.Length <= 6000 && value.trail.All(v => v.sqrMagnitude < 1000000)));
    void Control(bool enabled)
    {
        player.GameplayInputEnabled = enabled;
        if (player.Backpack) player.Backpack.SetOpen(false);
        if (!player.IsPaused && !HucerMainMenu.Visible) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
    }
    IEnumerator Wake()
    {
        Control(false); player.SetStoryPose(seatPosition, seatRotation, new Vector3(0, .835f, .55f), true);
        for (float time = 0; time < wakingSeconds; time += Time.deltaTime)
        {
            while (player.IsPaused || HucerMainMenu.Visible) yield return null;
            float t = Mathf.Clamp01(time / wakingSeconds), rise = Mathf.SmoothStep(0, 1, t);
            fade = 1 - Mathf.Clamp01(t * 2.5f);
            blink = t < .82f ? Mathf.Pow((Mathf.Cos(t * Mathf.PI * 7) + 1) * .5f, 5) * (1 - t) : 0;
            player.SetStoryView(Vector3.Lerp(new Vector3(0, .835f, .55f), seatEye, rise), Mathf.Lerp(78,search?28:0,rise));
            yield return null;
        }
        fade = blink = 0; player.SetStoryView(seatEye,search?28:0);
        if (cleaner) { yield return CleanerConversation(0); yield break; }
        CurrentPhase = Phase.Explore; Control(true);
    }
    void Update()
    {
        if (!Started || player.IsPaused || HucerMainMenu.Visible) return;
        if (search) { SearchTick(); return; }
        if (cleaner) { UpdateEvening(); return; }
        UpdateHaunting();
        if (CurrentPhase != Phase.Explore || GateSeen || player.InventoryOpen || player.Seated) return;
        if (player.transform.position.y <= floorTwoHeight + .22f)
            sequence = StartCoroutine(RevealGate());
    }
    IEnumerator RevealGate()
    {
        CurrentPhase = Phase.GateReveal; Control(false);
        var camera = player.view.transform; Vector3 eye = camera.localPosition; Quaternion rotation = camera.localRotation;
        // A brief cut establishes the secondary stair landing before the camera leans over its railing.
        for (float time = 0; time < .2f; time += Time.deltaTime)
        { while (player.IsPaused || HucerMainMenu.Visible) yield return null; fade = time / .2f; yield return null; }
        for (float time = 0; time < gateRevealSeconds; time += Time.deltaTime)
        {
            while (player.IsPaused || HucerMainMenu.Visible) yield return null;
            float t = time / gateRevealSeconds;
            camera.position = Vector3.Lerp(gateViewStart.position, gateViewEnd.position, Mathf.SmoothStep(0, 1, Mathf.Min(1, t * 1.8f)));
            camera.LookAt(gateLookAt.position); fade = Mathf.Clamp01(1 - t * 9); yield return null;
        }
        for (float time = 0; time < .2f; time += Time.deltaTime)
        { while (player.IsPaused || HucerMainMenu.Visible) yield return null; fade = time / .2f; yield return null; }
        camera.localPosition = eye; camera.localRotation = rotation;
        GateSeen = true; CurrentPhase = Phase.Explore;
        for (float time = 0; time < .25f; time += Time.deltaTime)
        { while (player.IsPaused || HucerMainMenu.Visible) yield return null; fade = 1 - time / .25f; yield return null; }
        fade = 0; Control(true);
    }
    public void RequestDoor(Scene01Door door)
    {
        if (CinematicActive || player.IsPaused || player.InventoryOpen || door.IsOpen) return;
        StartCoroutine(OpenDoor(door));
    }
    IEnumerator OpenDoor(Scene01Door door)
    {
        door.interaction.available = false;
        for (float t = 0; t < .55f; t += Time.deltaTime)
        {
            while (player.IsPaused || HucerMainMenu.Visible) yield return null;
            door.ApplyOpening(Mathf.Max(.001f, t / .55f)); yield return null;
        }
        door.ApplyOpening(1);
    }
    public void TryExit(int index)
    {
        if (index < 0 || index >= exits.Length || CurrentPhase != Phase.Explore || player.IsPaused || player.InventoryOpen || HucerMainMenu.Visible) return;
        if (!GateSeen) return;
        if (index == exits.Length - 1 && tried.Take(exits.Length - 1).Any(value => !value))
        { notice = HucerSettings.Text("Hãy kiểm tra ba cửa chính trước.", "Check the three front doors first."); noticeUntil = Time.time + 3; return; }
        tried[index] = true;
        notice = HucerSettings.Text("Cửa đã bị khóa.", "The door is locked."); noticeUntil = Time.time + 3;
        if (AllExitsTried) sequence = StartCoroutine(Apparition());
    }
    void OnGUI()
    {
        if (!Started || player.IsPaused || HucerMainMenu.Visible || player.InventoryOpen) return;
        if (textStyle == null) textStyle = new GUIStyle(GUI.skin.label)
        { font = Resources.Load<Font>("BackpackHUD/BeVietnamPro-Regular"), fontSize = 21, alignment = TextAnchor.MiddleCenter, wordWrap = true };
        var old = GUI.color;
        if (fade > 0) { GUI.color = new Color(0, 0, 0, fade); GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture); }
        if (blink > 0)
        {
            GUI.color = Color.black;
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height * blink * .51f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(0, Screen.height * (1 - blink * .51f), Screen.width, Screen.height * blink * .51f), Texture2D.whiteTexture);
        }
        GUI.color = old;
        if (cleaner) { DrawEvening(); return; }
        if (CurrentPhase == Phase.Ending2) { DrawEnding2(); return; }
        if (search) return;
        if (CurrentPhase == Phase.Waking || CurrentPhase == Phase.GateReveal)
            DrawText(new Rect(25, Screen.height - 80, Screen.width - 50, 42), CurrentPhase == Phase.Waking ?
                HucerSettings.Text("01:00 · Phòng 506, tòa H1", "01:00 · Room 506, H1") :
                HucerSettings.Text("Cửa sắt cầu thang phụ đã đóng.", "The secondary staircase gate is closed."));
        if (Time.time < noticeUntil) DrawText(new Rect(25, Screen.height * .66f, Screen.width - 50, 60), notice);
    }
    void DrawText(Rect rect, string text)
    {
        var old = GUI.color; GUI.color = new Color(0, 0, 0, .85f); var shadow = rect; shadow.position += Vector2.one * 2;
        GUI.Label(shadow, text, textStyle); GUI.color = old; GUI.Label(rect, text, textStyle);
    }
}
