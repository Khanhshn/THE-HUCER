using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

public static partial class Scene01StoryChecks
{
    static IEnumerator HauntingChecks()
    {
        yield return Delay(2.44);
        yield return Shot("Scene03_Mist");
        yield return Delay(1.23);
        yield return Shot("Scene03_Appears");
        yield return Wait(()=>night.CurrentPhase==Scene02Story.Phase.Chase,"start chase",8);
        Check(player.GameplayInputEnabled && player.Objective=="CHẠY !!!" && night.spirit.gameObject.activeInHierarchy,"Missing chase controls or objective");
        Check(Mathf.Abs(night.PursuitSpeed-2.99f)<.001f,"Incorrect pursuit speed");
        var p=night.spirit.position; player.SetPaused(true); yield return Delay(.3);
        Check(night.spirit.position==p,"Paused spirit moved"); player.SetPaused(false);
        yield return Shot("Scene03_Run");
        yield return Wait(()=>night.CurrentPhase==Scene02Story.Phase.Caught,"contact with H",8);
        yield return Delay(.29);
        yield return Shot("Scene03_Fright");
        yield return Wait(()=>night.CurrentPhase==Scene02Story.Phase.Ending2,"ending 2");
        Check(HucerEndingArchive.Get(1)?.titleVi=="OAN HỒN GIẬN DỮ","Ending 2 title or checkpoint");
        yield return Shot("Scene03_Ending2");
        var previousNight=night;
        Check(HucerMainMenu.Instance.ReplayEnding(1),"Ending 2 replay refused");
        yield return Wait(()=>UnityEngine.Object.FindAnyObjectByType<Scene02Story>()!=previousNight && UnityEngine.Object.FindAnyObjectByType<Scene02Story>()?.CurrentPhase==Scene02Story.Phase.Chase,"replay chase",30);
        night=UnityEngine.Object.FindAnyObjectByType<Scene02Story>();player=night.player;
        Check(night.ChasedMetres<1 && !night.CinematicActive && player.GameplayInputEnabled,"Replay did not return to pursuit checkpoint");
        Pass("Locked rear door, mist, staff doors, H appearance, pause, contact, scare, Ending 2 and replay at the start of the chase.");
        var chase=night.CaptureState();
        var move=typeof(MinhPlayerController).GetMethod("MovePlayer",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
        // Sample after gameplay Update, outside the scene reload and editor update loop.
        float speed=0, stamina=player.Stamina.Remaining;
        bool sampled=false;
        IEnumerator Sprint()
        {
            yield return null;
            float started=Time.time, distance=night.ChasedMetres;
            while (Time.time-started<.25f)
            {
                move.Invoke(player,new object[]{Vector2.up,true,Time.deltaTime});
                yield return null;
            }
            speed=(night.ChasedMetres-distance)/(Time.time-started);
            sampled=true;
        }
        night.StartCoroutine(Sprint());
        yield return Wait(()=>sampled,"sprint speed sample",4);
        Check(player.Stamina.Remaining<stamina && Mathf.Abs(speed-2.99f)<.1f,"Sprint changed H's speed: "+speed);
        Pass("H travels at 1.3 times base walking speed while Minh sprints. Measured "+speed.ToString("F3")+" m/s.");
        chase.chased=Scene02Story.PursuitLimit-.3f; night.RestoreState(chase);
        yield return Wait(()=>night.CurrentPhase==Scene02Story.Phase.Escape,"staff room to 505 distance",4);
        Check(Mathf.Abs(night.ChasedMetres-Scene02Story.PursuitLimit)<.002f &&
            Mathf.Abs(Vector3.Distance(night.spirit.position,chase.spiritPosition)-.3f)<.005f &&
            player.Objective=="Rời khỏi H1","Distance/escape objective");
        yield return Delay(.85);
        Check(night.exits.All(e=>!e.GetComponent<BoxCollider>().enabled && !e.available),"Exit blocker remained enabled");
        Physics.SyncTransforms();
        void Clear(Vector3 start,Vector3 dir,float distance,string label)
        {
            bool hit=Physics.CapsuleCast(start+Vector3.up*.32f,start+Vector3.up*1.43f,.24f,dir,out var obstruction,distance,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            Check(!hit,label+" still blocked by "+obstruction.collider?.name+" at "+obstruction.point);
        }
        for(int i=0;i<3;i++) Clear(NightPoint(11,55.59f+3.3f*i,.81f),Vector3.left,1.15f,"Front "+i);
        Clear(NightPoint(-6.9f,52,.81f),Vector3.right,1.05f,"Rear");
        Clear(NightPoint(6.4f,63.5f,.81f),Vector3.back,1.2f,"North folding gate");
        Clear(NightPoint(6.4f,48.6f,.81f),Vector3.forward,1.2f,"South glass door");
        Clear(NightPoint(-4.15f,48.6f,.81f),Vector3.forward,1.15f,"Staff");
        // The first 15 cm riser starts immediately behind the gate.
        Clear(NightPoint(9.17f,117.85f,1.08f),Vector3.back,.93f,"Secondary left");
        Clear(NightPoint(13.16f,117.85f,1.08f),Vector3.back,.93f,"Secondary right");
        yield return Shot("Scene03_Escape");
        Pass("After "+night.ChasedMetres+" m H stops in place and all exits open.");
        for (int i=0;i<3;i++)
        {
            float y=55.59f+3.3f*i-.71f;
            Check(night.CrossedExit(NightPoint(11.55f,y,.78f),NightPoint(11.78f,y,.78f)), "Missing front exit "+i);
        }
        Check(night.CrossedExit(NightPoint(15.62f,117,.26f),NightPoint(15.88f,117,.03f)) &&
            !night.CrossedExit(NightPoint(15.62f,117,4.36f),NightPoint(15.88f,117,4.36f)), "Secondary stair boundary");
        Check(!Scene02Story.At505(NightPoint(6.3f,65.2f,11.56f)),"505 triggered on floor 4");
        chase.chased=300;
        Check(Scene02Story.ValidState(chase),"Legacy chase save rejected");
        night.RestoreState(chase);
        yield return Wait(()=>night.CurrentPhase==Scene02Story.Phase.Escape,"old save over new limit",2);
        Check(night.spirit.position==chase.spiritPosition,"Over-limit save moved H");
        Teleport(NightPoint(6.3f,64.15f,15.175f));
        chase.chased=60;chase.spiritPosition=NightPoint(6.3f,60,15.175f);chase.trail=new[]{player.transform.position};
        night.RestoreState(chase);
        yield return WalkNight(NightPoint(6.3f,66.6f,15.175f),4);
        Check(night.CurrentPhase==Scene02Story.Phase.Chase && night.exits.All(e=>e.GetComponent<BoxCollider>().enabled),"Minh alone stopped H");
        yield return Wait(()=>night.CurrentPhase==Scene02Story.Phase.Escape,"H reaches first door 505",6);
        Check(Scene02Story.At505(night.spirit.position) && Mathf.Abs(night.spirit.position.x+6.3f)<.01f &&
            Mathf.Abs(Vector3.Distance(night.spirit.position,chase.spiritPosition)-(night.ChasedMetres-60))<.01f, "H teleported to 505");
        string slot=MinhSaveGame.SlotPath(2);
        Check(MinhSaveGame.TrySaveAt(player,slot,out var error),"Escape save "+error);
        Check(MinhSaveGame.TryLoadAt(player,slot,out error) && night.CurrentPhase==Scene02Story.Phase.Escape,"Escape restore "+error);
        Pass("Legacy chase resumes safely. Minh passing 505 keeps exits locked until H reaches the door. No teleport. Escape survives save and restore.");
        yield return CheckH1Exits(2,Scene02Story.Phase.Escape,Scene02Story.EveningScene);
        yield return EveningChecks();
    }

    static IEnumerator CheckH1Exits(int slotIndex, Scene02Story.Phase phase, string destination)
    {
        for(int i=0;i<5;i++)
        {
            if(i>0)
            {
                HucerMainMenu.Instance.ShowRoot();
                Check(HucerMainMenu.Instance.Continue(slotIndex),"Continue from "+phase);
                yield return Wait(()=>UnityEngine.Object.FindAnyObjectByType<Scene02Story>()?.CurrentPhase==phase,"exit load "+phase,20);
                night=UnityEngine.Object.FindAnyObjectByType<Scene02Story>();player=night.player;
            }
            Teleport(i==4 ? NightPoint(14.25f,116.95f,.79f) : i==3 ? NightPoint(-6.85f,52,.79f) : NightPoint(10.95f,55.59f+3.3f*i,.79f));
            yield return null;
            var motor=player.GetComponent<CharacterController>();
            for(int j=0;j<40 && night.CurrentPhase==phase;j++)
            {
                motor.Move((i==3 ? Vector3.right : Vector3.left)*.065f+Vector3.down*.045f);
                yield return null;
            }
            Check(night.CurrentPhase==Scene02Story.Phase.Departed,"Handoff failed at exit "+i+" position "+player.transform.position);
            yield return Wait(()=>SceneManager.GetActiveScene().name==destination,"handoff to "+destination,20);
        }
        Pass("The controller exited through each of the three front doors, rear door and secondary steps. All five loaded "+destination+".");
    }
}
