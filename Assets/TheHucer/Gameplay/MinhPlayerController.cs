using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public sealed partial class MinhPlayerController : MonoBehaviour
{
    public Camera view;
    public Transform standPoint;
    public Renderer[] hiddenBody;
    public Light flashlight;
    public float walkSpeed = 2.3f;
    public float runSpeed = 4.2f;
    public float crouchSpeed = 1.2f;
    public float mouseSensitivity = .12f;
    public float interactionDistance = 2.25f;
    public UnityEvent onPrimaryAction = new UnityEvent();
    public bool GameplayInputEnabled { get; set; } = true;
    public Scene01Story Story { get; private set; }
    public Scene02Story NightStory { get; private set; }
    public Scene05Story RoomStory { get; private set; }
    public Scene07Story Finale { get; private set; }
    public bool CinematicActive => Finale || (RoomStory && RoomStory.CinematicActive) || (Story && Story.CinematicActive) || (NightStory && NightStory.CinematicActive);
    public Scene06Boundary Search => NightStory ? NightStory.search : null;
    public bool Seated { get; private set; } = true;
    public bool IsPaused { get; private set; }
    public RadialInventoryHUD Backpack { get; private set; }
    public bool InventoryOpen => Backpack && Backpack.IsOpen;
    public bool IsCrouched { get; private set; }
    public IReadOnlyList<string> Inventory => inventory;
    public SprintStamina Stamina { get; } = new SprintStamina();
    readonly List<string> inventory = new List<string>();
    CharacterController motor;
    float pitch, fallSpeed;
    WorldInteractable target;
    GUIStyle promptStyle;
    GUIStyle pauseTitleStyle, pauseButtonStyle;
    float timeScaleBeforePause;
    bool audioPausedBeforePause;
    internal bool ConfirmingQuit { get; private set; }
    string saveError;
    Texture2D pauseBackground;
    float staminaBarAlpha, staminaFullIdle;
    const float StandingHeight = 1.78f, CrouchingHeight = .72f, CrouchingEyeHeight = .52f;

    void Awake()
    {
        motor = GetComponent<CharacterController>();
        Story = GetComponent<Scene01Story>();
        NightStory = GetComponent<Scene02Story>();
        RoomStory = GetComponent<Scene05Story>();
        Finale = GetComponent<Scene07Story>();
        gameObject.layer = LayerMask.NameToLayer("Ignore Raycast");
        motor.enabled = false;
        foreach (var cam in FindObjectsByType<Camera>(FindObjectsSortMode.None))
            if (cam.gameObject.scene == gameObject.scene) cam.enabled = cam == view;
        foreach (var listener in FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
            if (listener.gameObject.scene == gameObject.scene) listener.enabled = listener.gameObject == view.gameObject;
        foreach (var renderer in hiddenBody) if (renderer) renderer.forceRenderingOff = true;
        view.tag = "MainCamera";
        if (flashlight) flashlight.enabled = false;
        Backpack = GetComponent<RadialInventoryHUD>();
        if (!Backpack) Backpack = gameObject.AddComponent<RadialInventoryHUD>();
    }

    void Start()
    {
        if(HucerMainMenu.Instance) HucerMainMenu.Instance.PlayerReady(this);
        else if (Story || NightStory || RoomStory || Finale) BeginStory(true);
        else LockCursor(true);
    }
    public void BeginStory(bool newGame)
    {
        if (Story) Story.BeginOrResume(newGame);
        if (NightStory) NightStory.BeginOrResume(newGame);
        if (RoomStory) RoomStory.BeginOrResume(newGame);
        if (Finale) Finale.BeginOrResume(newGame);
    }
    void OnDisable() { if (Backpack) Backpack.SetOpen(false); if (IsPaused) SetPaused(false); LockCursor(false); }
    void OnApplicationFocus(bool focused) { if (!focused) LockCursor(false); }

    void Update()
    {
        if(HucerMainMenu.BlocksInput || (Finale && Finale.Ended) || (RoomStory && RoomStory.Leaving)) return;
        if (NightStory && (NightStory.CurrentPhase == Scene02Story.Phase.Ending2 || NightStory.CurrentPhase == Scene02Story.Phase.Departed)) return;
        var keyboard = Keyboard.current;
        var mouse = Mouse.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
        {
            if (Search && Search.ClosePanel()) return;
            if (InventoryOpen) { Backpack.SetOpen(false); return; }
            if (ConfirmingQuit) { ConfirmingQuit=false; return; }
            SetPaused(!IsPaused);
            return;
        }
        if (IsPaused) return;
        if (keyboard != null && keyboard.tabKey.wasPressedThisFrame && GameplayInputEnabled)
        {
            target = null;
            Backpack.SetOpen(!InventoryOpen);
            return;
        }
        if (InventoryOpen)
        {
            target = null;
            if (!GameplayInputEnabled) Backpack.SetOpen(false);
            else if (mouse != null)
            {
                Backpack.UpdatePointer(mouse.position.ReadValue());
                if(mouse.leftButton.wasPressedThisFrame && SelectItem(Backpack.SelectedItemId)) Backpack.SetOpen(false);
            }
            return;
        }
        bool roomInteract = (RoomStory || Search) && GameplayInputEnabled && keyboard != null && keyboard.eKey.wasPressedThisFrame;
        if (roomInteract && Cursor.lockState != CursorLockMode.Locked)
        {
            LockCursor(true);
            if (Seated) StandUp();
            else GetInteractionTarget()?.TryInteract(this);
            return;
        }
        if (Cursor.lockState != CursorLockMode.Locked)
        {
            target = null;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame && GameplayInputEnabled)
                LockCursor(true);
            return;
        }
        if (!GameplayInputEnabled) { target = null; return; }
        bool sprint = keyboard != null && (keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed);
        if (mouse != null)
        {
            Vector2 delta = mouse.delta.ReadValue() * mouseSensitivity;
            transform.Rotate(0, delta.x, 0);
            pitch = Mathf.Clamp(pitch - delta.y, -80, 80);
            view.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
        }
        if (Seated)
        {
            UpdateStaminaVisibility(sprint, Time.deltaTime);
            if (keyboard != null && keyboard.eKey.wasPressedThisFrame) StandUp();
            return;
        }
        Vector2 move = Vector2.zero;
        if (keyboard != null)
        {
            move = new Vector2((keyboard.dKey.isPressed ? 1 : 0) - (keyboard.aKey.isPressed ? 1 : 0),
                               (keyboard.wKey.isPressed ? 1 : 0) - (keyboard.sKey.isPressed ? 1 : 0));
        }
        SetCrouched(keyboard != null && (keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed));
        UpdateEyeHeight(Time.deltaTime);
        MovePlayer(move, sprint, Time.deltaTime);
        target = GetInteractionTarget();
        if (keyboard != null && keyboard.eKey.wasPressedThisFrame && target) target.TryInteract(this);
        if (mouse != null && mouse.leftButton.wasPressedThisFrame) UsePrimaryAction();
    }

    public bool StandUp()
    {
        if (!GameplayInputEnabled || IsPaused || InventoryOpen || CinematicActive || !Seated || !standPoint) return false;
        Vector3 bottom = standPoint.position + Vector3.up * (motor.radius + .04f);
        Vector3 top = standPoint.position + Vector3.up * (motor.height - motor.radius);
        if (Physics.CheckCapsule(bottom, top, motor.radius, ~0, QueryTriggerInteraction.Ignore)) return false;
        transform.position = standPoint.position;
        // Keep the direction in which the player was looking while seated.
        view.transform.localPosition = new Vector3(0, 1.64f, 0);
        motor.enabled = true;
        Seated = false;
        return true;
    }

    public bool SetCrouched(bool crouched)
    {
        if (IsPaused || InventoryOpen || Seated) return false;
        if (IsCrouched == crouched) return true;
        if (!crouched && Physics.CheckCapsule(transform.position + Vector3.up * (motor.radius + .04f),
            transform.position + Vector3.up * (StandingHeight - motor.radius), motor.radius,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return false;
        IsCrouched = crouched;
        motor.height = crouched ? CrouchingHeight : StandingHeight;
        motor.center = Vector3.up * (motor.height / 2);
        return true;
    }

    void UpdateEyeHeight(float seconds)
    {
        var eye = view.transform.localPosition;
        eye.y = Mathf.MoveTowards(eye.y, IsCrouched ? CrouchingEyeHeight : 1.64f, 6f * seconds);
        view.transform.localPosition = eye;
    }

    internal void ShowRecovery(){staminaBarAlpha=1;staminaFullIdle=0;}
    void UpdateStaminaVisibility(bool sprintHeld, float seconds)
    {
        if (sprintHeld || Stamina.Fraction < 1)
        {
            staminaBarAlpha = 1;
            staminaFullIdle = 0;
            return;
        }
        float before = staminaFullIdle;
        staminaFullIdle = Mathf.Min(2.5f, staminaFullIdle + Mathf.Max(0, seconds));
        float fadeTime = Mathf.Max(0, staminaFullIdle - 2) - Mathf.Max(0, before - 2);
        staminaBarAlpha = Mathf.Max(0, staminaBarAlpha - fadeTime / .5f);
    }

    void MovePlayer(Vector2 input, bool sprintHeld, float seconds)
    {
        if (IsPaused || InventoryOpen || Seated || seconds <= 0) return;
        Vector3 direction = transform.right * input.x + transform.forward * input.y;
        direction = Vector3.ClampMagnitude(direction, 1);
        bool running = !IsCrouched && Stamina.CanSprint(sprintHeld) && direction.sqrMagnitude > .001f;
        if (motor.isGrounded && fallSpeed < 0) fallSpeed = -2f;
        fallSpeed = Mathf.Max(-30f, fallSpeed - 20f * seconds);
        Vector3 before = transform.position;
        motor.Move((direction * (IsCrouched ? crouchSpeed : running ? runSpeed : walkSpeed) + Vector3.up * fallSpeed) * seconds);
        Vector3 moved = transform.position - before; moved.y = 0;
        Footsteps(moved.magnitude,running,seconds,direction.sqrMagnitude>.001f);
        Stamina.Tick(running && moved.sqrMagnitude > .000001f, sprintHeld, seconds);
        UpdateStaminaVisibility(sprintHeld, seconds);
    }

    public WorldInteractable GetInteractionTarget()
    {
        if (IsPaused || InventoryOpen || !view || !Physics.Raycast(view.transform.position, view.transform.forward, out var hit,
                interactionDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return null;
        var interactable = hit.collider.GetComponentInParent<WorldInteractable>();
        return interactable && interactable.CanInteract ? interactable : null;
    }

    internal bool Consume(string id)
    {
        if (!inventory.Remove(id)) return false;
        if (HeldItem == id) Equip(null);
        return true;
    }

    public bool Collect(string itemId)
    {
        if (string.IsNullOrWhiteSpace(itemId) || inventory.Count >= RadialInventoryHUD.SlotCount) return false;
        inventory.Add(itemId);
        if(itemId=="flashlight" && HeldItem==null) Equip(itemId);
        return true;
    }

    public void UsePrimaryAction()
    {
        if (!GameplayInputEnabled || IsPaused || InventoryOpen || CinematicActive) return;
        if (Search && Search.Eat()) return;
        if (HeldItem!=null && HeldItem!="flashlight") return;
        if (flashlight && flashlight.gameObject.activeInHierarchy && inventory.Contains("flashlight"))
        {
            Equip("flashlight");
            flashlight.enabled=!flashlight.enabled;
        }
        onPrimaryAction.Invoke();
    }

    public void SetPaused(bool paused)
    {
        if (IsPaused == paused) return;
        if (Backpack) Backpack.SetOpen(false);
        IsPaused = paused;
        ConfirmingQuit = false;
        target = null;
        if (paused)
        {
            CapturePauseBackground();
            timeScaleBeforePause = Time.timeScale;
            audioPausedBeforePause = AudioListener.pause;
            Time.timeScale = 0;
            AudioListener.pause = true;
            saveError = null;
        }
        else
        {
            Time.timeScale = timeScaleBeforePause;
            AudioListener.pause = audioPausedBeforePause;
            if (pauseBackground) { Destroy(pauseBackground); pauseBackground = null; }
        }
        LockCursor(!paused && GameplayInputEnabled);
    }

    void CapturePauseBackground()
    {
        var previousTarget = view.targetTexture;
        var previousActive = RenderTexture.active;
        var frame = new RenderTexture(Mathf.Max(1, Screen.width), Mathf.Max(1, Screen.height), 24);
        try
        {
            view.targetTexture = frame;
            view.Render();
            RenderTexture.active = frame;
            pauseBackground = new Texture2D(frame.width, frame.height, TextureFormat.RGB24, false);
            pauseBackground.ReadPixels(new Rect(0, 0, frame.width, frame.height), 0, 0);
            pauseBackground.Apply();
        }
        finally
        {
            view.targetTexture = previousTarget;
            RenderTexture.active = previousActive;
            frame.Release(); Destroy(frame);
        }
    }

    public void SaveAndQuit()
    {
        if(HucerMainMenu.Instance) { HucerMainMenu.Instance.OpenSave(this,HucerMainMenu.AfterSave.Quit);return; }
        if (!MinhSaveGame.TrySave(this, out saveError)) return;
        SetPaused(false);
        HucerMainMenu.Quit();
    }

    internal void RestoreSave(MinhSaveGame.Data data)
    {
        motor.enabled = false;
        transform.SetPositionAndRotation(data.position, Quaternion.Euler(0, data.yaw, 0));
        pitch = data.pitch;
        view.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
        Seated = data.seated;
        IsCrouched = data.crouched;
        motor.height = IsCrouched ? CrouchingHeight : StandingHeight;
        motor.center = Vector3.up * motor.height / 2;
        view.transform.localPosition = data.eyeLocal;
        motor.enabled = !Seated;
        fallSpeed = 0;
        inventory.Clear(); inventory.AddRange(data.inventory);
        if (Story) inventory.RemoveAll(item => item == "flashlight");
        Stamina.Restore(data.stamina, data.exhausted, data.recoveryDelay);
        stride=0;
        Equip(null);
        if(!Search && !string.IsNullOrEmpty(data.heldItem)) Equip(data.heldItem);
        if (flashlight) flashlight.enabled = data.flashlightOn && inventory.Contains("flashlight");
    }

    internal void SetStoryPose(Vector3 position, Quaternion rotation, Vector3 eye, bool seated)
    {
        motor.enabled = false;
        transform.SetPositionAndRotation(position, rotation);
        Seated = seated; IsCrouched = false; fallSpeed = 0;
        motor.height = StandingHeight; motor.center = Vector3.up * StandingHeight / 2;
        SetStoryView(eye, 0);
        motor.enabled = !seated;
    }

    internal void SetStoryView(Vector3 eye, float angle)
    {
        pitch = angle;
        view.transform.localPosition = eye;
        view.transform.localRotation = Quaternion.Euler(angle, 0, 0);
        target = null;
    }

    static void LockCursor(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    void OnGUI()
    {
        if (HucerMainMenu.Visible || !view || !view.enabled) return;
        if (IsPaused) { DrawPauseMenu(); return; }
        if (Search && Search.PanelOpen) return;
        if (!InventoryOpen) DrawObjective();
        if (CinematicActive) return;
        if (!InventoryOpen && GameplayInputEnabled) DrawHeldName();
        if (InventoryOpen) return;
        if (promptStyle == null) promptStyle = new GUIStyle(GUI.skin.label)
            { alignment = TextAnchor.MiddleCenter, fontSize = 16 };
        string prompt = !RoomStory && !Search && Cursor.lockState != CursorLockMode.Locked ? HucerSettings.Text("Bấm chuột để tiếp tục · Esc tạm dừng","Click to resume · Esc to pause") :
            Seated ? HucerSettings.Text("E · Đứng lên","E · Stand up") : target ? "E · " + target.LocalizedName : "";
        GUI.Label(new Rect(0, Screen.height * .57f, Screen.width, 40), prompt, promptStyle);
        if (Cursor.lockState == CursorLockMode.Locked)
            GUI.Label(new Rect(Screen.width / 2f - 8, Screen.height / 2f - 12, 16, 24), "·", promptStyle);
        if (staminaBarAlpha <= 0) return;
        Color old = GUI.color;
        Rect bar = new Rect(Screen.width / 2f - 110, Screen.height - 38, 220, 6);
        GUI.color = new Color(.05f, .05f, .05f, .8f * staminaBarAlpha); GUI.DrawTexture(bar, Texture2D.whiteTexture);
        GUI.color = Stamina.Exhausted ? new Color(.9f, .45f, .3f, staminaBarAlpha) : new Color(.8f, .85f, .8f, staminaBarAlpha);
        bar.width *= Stamina.Fraction; GUI.DrawTexture(bar, Texture2D.whiteTexture);
        GUI.color = old;
    }

    void DrawPauseMenu()
    {
        if(pauseTitleStyle==null)
        {
            var font=Resources.Load<Font>("BackpackHUD/BeVietnamPro-Regular");
            pauseTitleStyle=new GUIStyle(GUI.skin.label){font=font,fontSize=29,alignment=TextAnchor.MiddleCenter};
            pauseButtonStyle=new GUIStyle(GUI.skin.label){font=font,fontSize=21,alignment=TextAnchor.MiddleCenter};
        }
        var oldColor=GUI.color;var oldMatrix=GUI.matrix;
        if(pauseBackground) GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),pauseBackground,ScaleMode.ScaleAndCrop);
        GUI.color=new Color(0,0,0,.7f);GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture);GUI.color=oldColor;
        float scale=Mathf.Min(Screen.width/800f,Screen.height/600f);
        GUI.matrix=Matrix4x4.TRS(new Vector3(Screen.width/2f,Screen.height/2f,0),Quaternion.identity,new Vector3(scale,scale,1));
        string title=ConfirmingQuit ? HucerSettings.Text("Thoát game mà không lưu?","Quit without saving?") : HucerSettings.Text("TẠM DỪNG","PAUSED");
        GUI.Label(new Rect(-320,-207,640,50),title,pauseTitleStyle);
        if(ConfirmingQuit)
            GUI.Label(new Rect(-350,-130,700,50),HucerSettings.Text("Tiến độ chưa lưu sẽ bị mất.","Unsaved progress will be lost."),pauseButtonStyle);
        string[] labels=ConfirmingQuit
            ? new[]{HucerSettings.Text("Hủy","Cancel"),HucerSettings.Text("Thoát không lưu","Quit without saving")}
            : new[]{HucerSettings.Text("Tiếp tục","Resume"),HucerSettings.Text("Lưu và quay lại menu","Save and return to menu"),
                HucerSettings.Text("Lưu và thoát game","Save and quit"),HucerSettings.Text("Rời khỏi và không lưu","Quit without saving")};
        for(int i=0;i<labels.Length;i++)
        {
            var rect=new Rect(-270,(ConfirmingQuit ? -38 : -119)+i*76,540,62);
            if(rect.Contains(Event.current.mousePosition))
            {
                GUI.color=new Color(1,.94f,.85f,.085f);GUI.DrawTexture(rect,Texture2D.whiteTexture);GUI.color=oldColor;
            }
            GUI.Label(rect,labels[i],pauseButtonStyle);
            if(!GUI.Button(rect,GUIContent.none,GUIStyle.none)) continue;
            ChoosePauseAction(i);
            break;
        }
        if(!string.IsNullOrEmpty(saveError)) GUI.Label(new Rect(-270,183,540,75),saveError,pauseButtonStyle);
        GUI.matrix=oldMatrix;GUI.color=oldColor;
    }

    internal void ChoosePauseAction(int index)
    {
        if(ConfirmingQuit)
        {
            if(index==0) ConfirmingQuit=false;
            else HucerMainMenu.Quit();
        }
        else if(index==0) SetPaused(false);
        else if(index==3) ConfirmingQuit=true;
        else if(index==2) SaveAndQuit();
        else if(HucerMainMenu.Instance) HucerMainMenu.Instance.OpenSave(this,HucerMainMenu.AfterSave.MainMenu);
    }
}
