using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using static HucerSettings;

// Chapter 3 shares the night map so the camera and inventory cross the chapter boundary intact.
public sealed partial class Scene02Story
{
    public Transform spirit;
    public Transform nightMap;
    public Material mistMaterial;
    public AudioClip slamSound, scareSound;
    public const string EndingTitle = "OAN HỒN GIẬN DỮ";
    public float ChasedMetres { get; private set; }
    public float PursuitSpeed { get; private set; }
    // Staff doorway to 505 via the main stairs, including four climbs and three cross-landings.
    internal const float PursuitLimit = 120.67f;
    internal static readonly Vector3 Door505 = new Vector3(-5.55f,.015f,16.4f);
    static readonly Vector3 Staff = new Vector3(4.15f,-14.385f,33.57f);
    readonly Queue<Vector3> trail = new Queue<Vector3>();
    Vector3 lastSample, previousFeet;
    bool stoppedAt505, checkpoint;
    float releaseTime, watchStart505;
    string archiveError;
    readonly List<(Transform root, float swing, bool staff, bool fold)> doors = new List<(Transform,float,bool,bool)>();

    void SetupLobbyDoors()
    {
        PursuitSpeed = player.walkSpeed * 1.3f;
        var pieces = nightMap.GetComponentsInChildren<Transform>();
        foreach (var pivot in pieces.Where(t=>t.name.StartsWith("Pivot_")))
        {
            string id = pivot.name.Substring(6);
            var root = new GameObject(id).transform;
            // Swing the paired front panels from both jambs so the centre stays clear.
            string hinge = id.StartsWith("Front_") ? id.Replace("_L2","_L1").Replace("_L3","_L4") : id;
            root.position = hinge==id ? pivot.position : pieces.Single(t=>t.name=="Pivot_"+hinge).position;
            root.SetParent(nightMap,true);
            foreach (var part in pieces.Where(t=>t.name.StartsWith("Leaf_"+id+"__")))
                part.SetParent(root,true);
            bool staff = id.StartsWith("Staff_");
            float sign = hinge.EndsWith("_L") || hinge.EndsWith("_L1") ? 1 : -1;
            if (staff || id.StartsWith("RearExit")) sign *= -1;
            doors.Add((root,sign*(staff ? 101 : 88),staff,id.StartsWith("Fold_")));
        }
    }

    internal void PoseDoors(float staffAmount, float exitAmount)
    {
        foreach (var door in doors)
        {
            if (door.fold) door.root.localScale = new Vector3(Mathf.Lerp(1,.065f,exitAmount),1,1);
            else door.root.rotation = Quaternion.Euler(0,door.swing*(door.staff ? staffAmount : exitAmount),0);
        }
        foreach (var exit in exits)
        {
            exit.GetComponent<BoxCollider>().enabled = exitAmount < .99f;
            exit.available = exitAmount == 0;
        }
    }
    internal const float Watch505=5f, Fade505=1.45f;
    Material[] beforeFade505, fading505;
    bool TouchingH(Vector3 feet) =>
        (feet-spirit.position).sqrMagnitude<=.56f*.56f &&
        !Physics.Linecast(spirit.position+Vector3.up,feet+Vector3.up,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);

    void ResetVeil505()
    {
        if(fading505==null)return;
        if(haSkin)haSkin.sharedMaterials=beforeFade505;
        foreach(var m in fading505)Destroy(m);
        beforeFade505=fading505=null;
    }
    void FadeAtDoor(float seconds)
    {
        if(seconds<Watch505)return;
        if(seconds>=Watch505+Fade505)
        {
            spiritLight.enabled=false;
            spirit.gameObject.SetActive(false);
            ResetVeil505();
            return;
        }
        if(fading505==null)
        {
            beforeFade505=haSkin.sharedMaterials;
            fading505=FinaleFilm.VeilMaterials(beforeFade505);
            foreach(var m in fading505)m.SetColor("_BaseColor",m.GetColor("_BaseColor")*new Color(.51f,.68f,.87f,1));
            haSkin.sharedMaterials=fading505;
        }
        float opacity=1-Mathf.SmoothStep(0,1,(seconds-Watch505)/Fade505);
        foreach(var m in fading505)m.SetFloat("_Opacity",opacity);
        spiritLight.intensity=.52f*opacity;
    }
    void ResetHaunting()
    {
        ResetVeil505();
        trail.Clear(); ChasedMetres=0; stoppedAt505=false; noticeUntil=0;
        spirit.gameObject.SetActive(false); mist.SetActive(false); spiritLight.enabled=false;
        SetFright(0); PoseDoors(0,0); archiveError=null;
    }
    void ResumeHaunting(State state)
    {
        if (CurrentPhase == Phase.Complete || CurrentPhase == Phase.Apparition)
        {
            if(CurrentPhase==Phase.Complete)
                player.SetStoryPose(exits[3].transform.position+new Vector3(-1.2f,-1.295f,0),Quaternion.LookRotation(Vector3.right),Vector3.up*1.64f,false);
            player.SetStoryView(Vector3.up*(player.IsCrouched ? .52f : 1.64f),0);
            sequence=StartCoroutine(Apparition());
            return;
        }
        if (CurrentPhase == Phase.Departed) { sequence=StartCoroutine(Depart()); return; }
        spirit.position=state.spiritPosition; spirit.gameObject.SetActive(true); FacePlayer();
        // Older v5 saves can contain up to 500 m of pursuit.
        ChasedMetres=Mathf.Min(state.chased,PursuitLimit); stoppedAt505=state.at505;
        foreach (var p in state.trail ?? Array.Empty<Vector3>()) trail.Enqueue(p);
        lastSample=trail.Count>0 ? trail.Last() : spirit.position;
        previousFeet=player.transform.position;
        bool free=CurrentPhase==Phase.Escape;
        // Restored escape saves start with open exits, independently of the remaining danger at 505.
        PoseDoors(1,free ? 1 : 0);releaseTime=Time.time-1;
        watchStart505=Time.time-state.elapsed505;
        if(free && stoppedAt505)FadeAtDoor(state.elapsed505);
        checkpoint=MinhSaveGame.TryReadAt(HucerEndingArchive.CheckpointPath(1),out _,out _);
        if (CurrentPhase==Phase.Caught || CurrentPhase==Phase.Ending2)
        { sequence=StartCoroutine(Caught()); return; }
        Control(true);
    }

    IEnumerator Apparition()
    {
        CurrentPhase=Phase.Apparition; Control(false);
        notice=Text("Cửa đã bị khóa.","The door is locked."); noticeUntil=Time.time+1.35f;
        var cam=player.view.transform;
        var from=cam.rotation;
        Vector3 handle=exits[3].transform.position + new Vector3(-.06f,-.29f,.18f);
        var locked=Quaternion.LookRotation(handle-cam.position);
        var toward=Quaternion.LookRotation(Staff+Vector3.up*1.23f-cam.position);
        spirit.position=Staff+Vector3.forward*.66f;
        spirit.rotation=Quaternion.LookRotation(Vector3.back);
        mist.SetActive(true); spiritLight.enabled=true;
        bool slammed=false;
        for(float t=0;t<5.05f;t+=Time.deltaTime)
        {
            while(player.IsPaused || HucerMainMenu.Visible) yield return null;
            cam.rotation=t<1.25f ? Quaternion.Slerp(from,locked,Mathf.SmoothStep(0,1,t/.32f)) :
                Quaternion.Slerp(locked,toward,Mathf.SmoothStep(0,1,(t-1.25f)/1.35f));
            float smoke=Mathf.SmoothStep(0,1,(t-1.75f)/.95f)*(1-Mathf.SmoothStep(0,1,(t-3.95f)/1.1f));
            smokeInstance.SetFloat("_Density",smoke*Mathf.Lerp(1,.31f,Mathf.SmoothStep(0,1,(t-2.7f)/.4f)));
            spiritLight.intensity=1.15f*Mathf.SmoothStep(0,1,(t-1.75f)/1.05f);
            if(t>=2.68f) spirit.gameObject.SetActive(true);
            if(t>=3.23f && !slammed) { slammed=true; audioFX.PlayOneShot(slamSound); }
            float burst=Mathf.Clamp01((t-3.23f)/.36f);
            PoseDoors(1-Mathf.Pow(1-burst,4)+.13f*Mathf.Sin(burst*Mathf.PI),0);
            float step=Mathf.SmoothStep(0,1,(t-3.35f)/1.38f);
            spirit.position=Staff+Vector3.forward*Mathf.Lerp(.66f,-1.18f,step);
            FacePlayer(); AnimateHa(step, t);
            yield return null;
        }
        mist.SetActive(false); PoseDoors(1,0);
        player.transform.rotation=Quaternion.Euler(0,toward.eulerAngles.y,0);
        player.SetStoryView(Vector3.up*(player.IsCrouched ? .52f : 1.64f),Mathf.DeltaAngle(0,toward.eulerAngles.x));
        CurrentPhase=Phase.Chase;
        trail.Clear(); lastSample=previousFeet=player.transform.position; trail.Enqueue(lastSample);
        ChasedMetres=0; Control(true);
        checkpoint=HucerEndingArchive.CaptureDecision(1,"scene03_run",player,out archiveError);
        if (!checkpoint) Debug.LogWarning(archiveError);
    }

    void UpdateHaunting()
    {
        if (CurrentPhase!=Phase.Chase && CurrentPhase!=Phase.Escape) return;
        Vector3 feet=player.transform.position;
        if (CurrentPhase==Phase.Chase)
        {
            // Follow Minh's actual route around corners and up stairs, never a chord through a floor.
            if ((feet-lastSample).sqrMagnitude>=.0225f) { trail.Enqueue(feet); lastSample=feet; }
            AdvanceSpirit(Mathf.Min(PursuitSpeed*Time.deltaTime,PursuitLimit-ChasedMetres));
            bool atDoor=At505(spirit.position);
            if (TouchingH(feet)) { sequence=StartCoroutine(Caught()); return; }
            if (atDoor || ChasedMetres>=PursuitLimit-.001f) { Release(atDoor); return; }
        }
        else
        {
            if(stoppedAt505 && Time.time-watchStart505<Watch505 && TouchingH(feet))
            { sequence=StartCoroutine(Caught()); return; }
            float f=Mathf.SmoothStep(0,1,(Time.time-releaseTime)/.65f);
            if (Time.time-releaseTime<.85f || exits[0].GetComponent<BoxCollider>().enabled) PoseDoors(1,f);
            if (CrossedExit(previousFeet,feet)) { sequence=StartCoroutine(Depart()); return; }
        }
        if(spirit.gameObject.activeSelf)
        {
            AnimateHa(CurrentPhase==Phase.Chase || trail.Count>0 ? 1 : 0,Time.time);
            if(CurrentPhase==Phase.Escape && stoppedAt505)FadeAtDoor(Time.time-watchStart505);
        }
        previousFeet=feet;
    }
    internal static bool At505(Vector3 p) => Mathf.Abs(p.y-Door505.y)<.48f && p.x>=-7.85f && p.x<=-4.90f && Mathf.Abs(p.z-Door505.z)<=.85f;
    void AdvanceSpirit(float budget)
    {
        while (budget>0 && trail.Count>0 && !At505(spirit.position))
        {
            Vector3 target=trail.Peek(), before=spirit.position;
            Vector3 flat=Vector3.ProjectOnPlane(target-before,Vector3.up);
            if (flat.sqrMagnitude>.00001f) spirit.rotation=Quaternion.LookRotation(flat);
            spirit.position=Vector3.MoveTowards(before,target,budget);
            float step=Vector3.Distance(before,spirit.position);
            ChasedMetres=Mathf.Min(PursuitLimit,ChasedMetres+step);
            if ((target-spirit.position).sqrMagnitude>1e-8f) break;
            trail.Dequeue(); budget-=step;
        }
    }
    void Release(bool byDoor)
    {
        CurrentPhase=Phase.Escape; stoppedAt505=byDoor; watchStart505=releaseTime=Time.time;
        trail.Clear();
        if(byDoor) FacePlayer();
        previousFeet=player.transform.position;
        audioFX.PlayOneShot(slamSound,.48f);
    }
    internal bool CrossedExit(Vector3 before,Vector3 now)
    {
        if (now.y > -13.85f || now.y < -15.65f) return false;
        for(int i=0;i<exits.Length;i++)
        {
            var door=exits[i].transform.position;
            float sign=i==3 ? 1 : -1;
            if ((before.x-door.x)*sign<=0 && (now.x-door.x)*sign>0 && Mathf.Abs(now.z-door.z)<(i==3 ? 1.14f : 1.51f)) return true;
        }
        return before.x>=-15.75f && now.x< -15.75f && now.z>=-36.65f && now.z<=-34.05f;
    }
    IEnumerator Depart()
    {
        CurrentPhase=Phase.Departed; Control(false);
        for(float time=0; time<.85f;time+=Time.deltaTime) { fade=time/.85f; yield return null; }
        fade=1;
        SceneManager.LoadSceneAsync(search ? "Scene07" : cleaner ? "Scene05" : EveningScene);
    }
}
