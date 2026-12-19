using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using static HucerSettings;

public sealed partial class Scene05Story : MonoBehaviour
{
    public const string SceneName="Scene05";
    public MinhPlayerController player;
    public Transform minh, phone, door, mom, broom;
    public GameObject screenLight;
    public Renderer monitor;
    public Material drawing, dark;
    public AudioClip typing, power, send, receive, slam, step;
    public WorldInteractable bed;
    AudioSource fx;
    Camera view;
    float elapsed,fade,drag,pressedY;
    bool dragging,started;
    static readonly Vector3 seat=new Vector3(1.87f,.005f,2.19f), eye=new Vector3(0,1.29f,0);
    static readonly Quaternion facing=Quaternion.Euler(0,90,0);
    internal bool CinematicActive => Current != Phase.Explore;
    internal bool Leaving => Current==Phase.Sleep || Current==Phase.Ending;
    bool Blocked => !started || player.IsPaused || HucerMainMenu.BlocksInput;
    void Awake()
    {
        fx=GetComponent<AudioSource>();
        view=player.view;
        bed.onInteract.AddListener(Sleep);
        FindPanel();
        SetupActors();
    }
    void Play(AudioClip clip,float gain=1) { if (clip) fx.PlayOneShot(clip,gain); }
    internal void BeginOrResume(bool fresh)
    {
        if (fresh)
        {
            player.Collect("drawing"); player.Collect("notebook");
            Restore(new State());
        }
        else Control();
    }
    internal void Restore(State saved)
    {
        started=true; state=saved;
        ResetReaderInput();readerDirty=true;
        messages=Transcript(state);
        Balance=0;
        for(int i=0;i<Count;i++) Balance+=messages[i].credit;
        creditTime=-10; fade=drag=scrollBack=0; dragging=false;
        door.localRotation=Quaternion.identity;
        mom.gameObject.SetActive(false);
        fx.Stop();
        if(Current!=Phase.Explore) player.SetStoryPose(seat,facing,eye,true);
        if(Current==Phase.Rush && !checkpoint)
            checkpoint=MinhSaveGame.TryReadAt(HucerEndingArchive.CheckpointPath(2),out var data,out archiveError) && data.decisionId=="C05_Halo_10M";
        Enter(Current);
    }
    void Control()
    {
        player.GameplayInputEnabled=!CinematicActive;
        bool pointer=Current>=Phase.Lock && Current<=Phase.Done || Current==Phase.Ending;
        Cursor.lockState=pointer ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible=pointer;
    }
    void Enter(Phase next)
    {
        state.phase=next; elapsed=0;
        if(next!=Phase.Home)state.reader=Reader.None;
        Control();
        bool on=next<=Phase.Line;
        monitor.sharedMaterial=on ? drawing : dark;
        screenLight.SetActive(on);
        minh.gameObject.SetActive(next<=Phase.Shutdown);
        lap.SetActive(next==Phase.Raise);
        phone.gameObject.SetActive(next>=Phase.Raise && next<=Phase.Lower || next==Phase.Rush);
        view.fieldOfView=next>=Phase.Explore ? 70 : 64;
        if (next>=Phase.Raise && next<=Phase.Lower || next==Phase.Rush)
        {
            player.SetStoryView(eye,13);
            PhonePose(next==Phase.Raise ? 0 : 1);
        }
        switch(next)
        {
            case Phase.Pan: Pan(0); break;
            case Phase.Line: case Phase.Shutdown:
                view.transform.position=new Vector3(1.29f,1.43f,1.79f);
                view.transform.LookAt(new Vector3(2.29f,1.055f,2.22f));
                view.fieldOfView=44;
                if(next==Phase.Shutdown) Play(power);
                break;
            case Phase.Explore:
                fade=0;
                break;
            case Phase.Rush:
                mom.gameObject.SetActive(true); Rush(0);
                break;
            case Phase.Ending:
                fade=1;
                if(!checkpoint || !HucerEndingArchive.Unlock(2,"ĂN ĐÒN","IN TROUBLE",out archiveError))
                    Debug.LogWarning(archiveError ?? "Chapter 5 checkpoint unavailable");
                break;
        }
    }
    void Pan(float t)
    {
        float k=Mathf.SmoothStep(0,1,t);
        var c=view.transform;
        c.position=Vector3.Lerp(new Vector3(.74f,1.54f,.13f),new Vector3(1.59f,1.29f,1.13f),k);
        c.LookAt(Vector3.Lerp(new Vector3(.96f,1.13f,2.52f),new Vector3(2.054f,1.058f,2.164f),k));
        view.fieldOfView=Mathf.Lerp(69,48,k);
        fade=1-Mathf.SmoothStep(0,1,t*5);
    }
    void PhonePose(float amount)
    {
        // Use the imported front surface as the framing reference.
        float halfHeight=Mathf.Max(panelSize.y,panelSize.x/view.aspect)*.5f;
        float depth=halfHeight/(Mathf.Tan(view.fieldOfView*Mathf.Deg2Rad*.5f)*.88f)-panelCenter.z;
        phone.localPosition=Vector3.Lerp(new Vector3(.175f,-.40f,.17f),new Vector3(0,0,depth),amount);
        phone.localRotation=Quaternion.Slerp(Quaternion.Euler(-65,34,-27),Quaternion.identity,amount);
    }
    internal void Sleep()
    {
        if (Blocked || Current!=Phase.Explore || player.Seated || player.InventoryOpen) return;
        Scene06Boundary.Balance=Balance;
        Enter(Phase.Sleep);
    }
    void Update()
    {
        if (Blocked) { dragging=false;ResetReaderInput();return; }
        elapsed+=Time.deltaTime;
        var mouse=Mouse.current;
        bool click=mouse!=null && mouse.leftButton.wasPressedThisFrame;
        var pos=mouse==null ? Vector2.zero : mouse.position.ReadValue();
        var p=OnPanel(pos);
        bool inside=new Rect(0,0,420,906).Contains(p);
        if(Reading!=Reader.None)
        {
            ScrollReader(mouse,p,inside,click);
            return;
        }
        if(click && inside && state.second!=0)
        {
            if((Current==Phase.Inbox || Current==Phase.Chat || Current==Phase.Done) && p.y>=875)
            { Enter(Phase.Home);return; }
            if((Current==Phase.Inbox || Current==Phase.Chat || Current==Phase.Done) && new Rect(0,46,54,58).Contains(p))
            { Enter(Current==Phase.Inbox?Phase.Home:Phase.Inbox);return; }
        }
        if(click && (Current==Phase.Done || (Current==Phase.Home || Current==Phase.Inbox) && ConversationOver)
            && CloseRect.Contains(new Vector2(pos.x,Screen.height-pos.y)))
        { Play(power,.5f);Enter(Phase.Lower);return; }
        switch(Current)
        {
            case Phase.Pan:
                Pan(elapsed/4.25f); Type(elapsed);
                if(elapsed>=4.25f) Enter(Phase.Line);
                break;
            case Phase.Line:
                if(elapsed>4.15f || click && elapsed>.55f) Enter(Phase.Shutdown);
                break;
            case Phase.Shutdown:
                if(elapsed>.62f) Enter(Phase.Raise);
                break;
            case Phase.Raise:
                float lift=Mathf.SmoothStep(0,1,(elapsed-.48f)/1.10f);
                float glance=Mathf.SmoothStep(0,1,elapsed/.58f)*(1-lift);
                view.transform.localRotation=Quaternion.Euler(13+58*glance,44*glance,0);
                PhonePose(1);
                var hip=seat+new Vector3(.081f,.46f+.32f*lift,-.183f);
                phone.position=Vector3.Lerp(hip,phone.position,lift);
                phone.rotation=Quaternion.Slerp(Quaternion.Euler(45,122,-29),phone.rotation,lift);
                if(elapsed>=1.58f) Enter(Phase.Lock);
                break;
            case Phase.Lock:
                if(click && inside) { pressedY=p.y; dragging=true; }
                if(dragging)
                {
                    drag=Mathf.Max(0,pressedY-p.y);
                    if(drag>=85) { dragging=false;Enter(Phase.Unlock); }
                    else if(mouse==null || !mouse.leftButton.isPressed) dragging=false;
                }
                else drag=Mathf.MoveTowards(drag,0,Time.deltaTime*560);
                break;
            case Phase.Unlock:
                if(elapsed>.36f) {drag=0; Enter(Phase.Home);}
                break;
            case Phase.Home:
                if(!click || !inside || p.y<74 || p.y>189)break;
                if(p.x>=18 && p.x<112) OpenReader(Reader.Facebook);
                else if(p.x>=116 && p.x<208){Play(send,.38f);Enter(Phase.Inbox);}
                else if(p.x>=217 && p.x<306) OpenReader(Reader.Safari);
                break;
            case Phase.Inbox:
                if(click && new Rect(0,104,420,88).Contains(p)) {scrollBack=0;Enter(ConversationOver?Phase.Done:Phase.Chat);}
                break;
            case Phase.Chat: case Phase.Done:
                if(mouse!=null && inside) scrollBack=Mathf.Max(0,scrollBack+mouse.scroll.ReadValue().y*.55f);
                if(Current==Phase.Chat) ChatUpdate(click && inside && p.y>104 && p.y<836);
                break;
            case Phase.Lower:
                PhonePose(1-Mathf.SmoothStep(0,1,elapsed/.62f));
                if(elapsed>=.62f) {player.SetStoryView(eye,6);Enter(Phase.Explore);}
                break;
            case Phase.Rush: Rush(elapsed); break;
            case Phase.Sleep:
                fade=Mathf.SmoothStep(0,1,elapsed/1.1f);
                if(elapsed>=1.2f) { enabled=false; SceneManager.LoadSceneAsync("Scene06"); }
                break;
        }
    }
}
