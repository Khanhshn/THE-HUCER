using System.Linq;
using UnityEngine;
using UnityEngine.AI;

// Scene six uses H1's existing wake, doors, rig, scare and ending, without chapter three's distance limit.
public sealed partial class Scene02Story
{
    void BeginSearch(State state)
    {
        ResetHaunting();
        Started=true;
        CurrentPhase=state?.phase??Phase.Waking;
        fade=blink=0;
        frontDoor.ApplyOpening(state?.frontOpen==true?1:0);
        rearDoor.ApplyOpening(state?.rearOpen==true?1:0);
        PoseDoors(1,0);
        foreach(var d in doors)
        {
            if(d.fold) d.root.localScale=new Vector3(.06f,1,1);
            if(d.root.name.StartsWith("SouthCorridor")) d.root.rotation=Quaternion.Euler(0,d.swing,0);
        }
        search.Resume(state);
        spirit.gameObject.SetActive(!search.Finished);
        spiritLight.enabled=true;spiritLight.intensity=.42f;
        if(CurrentPhase==Phase.Waking) sequence=StartCoroutine(Wake());
        else if(CurrentPhase==Phase.Caught) CatchSearch();
        else if(!search.PanelOpen) Control(true);
    }
    internal void EnterClass(float time)=>AnimateHa(1,time);
    internal void LeaveSchool()=>sequence=StartCoroutine(Depart());
    void SearchTick()
    {
        if(CurrentPhase!=Phase.Explore || search.InRitual)return;
        if(search.Finished){search.CheckDeparture();return;}
        bool contact=search.MoveHa(Time.deltaTime);
        AnimateHa(1,Time.time*(search.Detected?1.5f:1));
        spiritLight.intensity=search.Detected?.92f:.42f;
        if(contact) CatchSearch();
    }
    void CatchSearch()
    {
        search.ClosePanel();
        // Archive only when actually caught. The replay keeps the puzzle and resets H. to the lounge.
        CurrentPhase=Phase.Explore;
        search.Archiving=true;
        checkpoint=HucerEndingArchive.CaptureDecision(1,"scene06_search",player,out archiveError);
        search.Archiving=false;
        sequence=StartCoroutine(Caught());
    }
}

public sealed partial class Scene06Boundary
{
    public const string SeenTag="Phát hiện người chơi";
    public NavMeshData walkable;
    public float patrolSpeed=2.15f;
    public bool Detected => night.spirit.CompareTag(SeenTag);
    internal bool Archiving;
    NavMeshDataInstance navigation;
    NavMeshPath route;
    Vector3[] corners;
    int cursor;
    float repath;
    static readonly Vector3 Origin=new Vector3(4.15f,-14.38f,35.10f);
    static readonly float[] Stops={84f,28.4f,-35.1f,-56.5f};
    Vector3 Goal => new Vector3(-6.4f,3.6f*(data.floor-5)+.025f,Stops[data.stop]);
    internal static int Floor(Vector3 p)=>Mathf.Clamp(5+Mathf.RoundToInt(p.y/3.6f),1,6);
    internal static bool Sees(Vector3 a,Vector3 b)=>Floor(a)==Floor(b) && (a-b).sqrMagnitude<=100;
    internal static int Stair(int floor,int roll)
    {
        // At a terminal floor both travel outcomes use the only existing flight.
        if(roll>=80)return 0;
        if(floor<=1)return 1;
        if(floor>=6)return -1;
        return roll<40?1:-1;
    }
    void StartPatrol()
    {
        if(!navigation.valid)navigation=NavMesh.AddNavMeshData(walkable);
        route=new NavMeshPath();cursor=0;corners=null;repath=0;
        night.spirit.position=data.ghost;
        night.spirit.tag="Untagged";
    }
    void OnDestroy(){if(navigation.valid)navigation.Remove();}
    internal bool PathTo(Vector3 goal)
    {
        if(!NavMesh.SamplePosition(night.spirit.position,out var from,1.55f,-1) ||
            !NavMesh.SamplePosition(goal,out var to,1.55f,-1) ||
            !NavMesh.CalculatePath(from.position,to.position,-1,route) || route.status!=NavMeshPathStatus.PathComplete)
            return false;
        corners=route.corners;
        cursor=0;
        return true;
    }
    void NextStop()
    {
        if(data.stop==0 || data.stop==3)data.direction=data.stop==0?1:-1;
        else if(!data.climbing)
        {
            int change=Stair(data.floor,Random.Range(0,100));
            if(change!=0)
            {
                data.floor+=change;
                data.climbing=true;
                return;
            }
            data.direction*=-1;
        }
        data.climbing=false;
        data.stop+=data.direction;
    }
    internal bool MoveHa(float dt)
    {
        var h=night.spirit;
        Vector3 feet=transform.position;
        bool chase=Sees(h.position,feet);
        if(chase!=Detected)
        {
            h.tag=chase?SeenTag:"Untagged";
            if(chase) Sound(7);
            corners=null;
        }
        if(chase && Floor(feet)==5 && ((feet.x> -4.95f && feet.z<0 && feet.z> -12) || (h.position.x> -4.95f && h.position.z<0 && h.position.z> -12)))
        {
            foreach(var door in new[]{night.frontDoor,night.rearDoor})
                if(!door.IsOpen && Vector3.Distance(h.position,door.transform.position)<2.7f)door.ApplyOpening(1);
        }
        repath-=dt;
        if(corners==null || (chase && repath<=0))
        {
            repath=.14f;
            if(!PathTo(chase?feet:Goal))return false;
        }
        float budget=dt*(chase?night.PursuitSpeed:patrolSpeed);
        while(cursor<corners.Length && budget>0)
        {
            Vector3 target=corners[cursor], d=target-h.position;
            var flat=new Vector3(d.x,0,d.z);
            if(flat.sqrMagnitude>.0001f) h.rotation=Quaternion.RotateTowards(h.rotation,Quaternion.LookRotation(flat),500*dt);
            h.position=Vector3.MoveTowards(h.position,target,budget);
            budget-=d.magnitude;
            if((target-h.position).sqrMagnitude<.000001f)cursor++;
        }
        if(!chase && cursor==corners.Length){NextStop();corners=null;}
        return chase && Vector3.Distance(h.position,feet)<.62f &&
            !Physics.Linecast(h.position+Vector3.up,feet+Vector3.up,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
    }
}
