using System;
using System.IO;
using System.Linq;
using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;
using Q=Scene06Boundary;
using Object=UnityEngine.Object;

public static partial class Scene01StoryChecks
{
    public static void BuildAndCheck6(){Scene06Setup.Build();Check6();}
    public static void Check6()
    {
        var start=EditorApplication.timeSinceStartup;
        EditorApplication.update+=Load;
        void Load()
        {
            if(EditorApplication.timeSinceStartup-start<2.8)return;
            EditorApplication.update-=Load;
            typeof(MainMenuChecks).GetMethod("SetReviewResolution",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static).Invoke(null,null);
            EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
            SessionState.SetBool("Scene06.CheckOnly",true);
            RequestChecks();EditorApplication.isPlaying=true;
        }
    }
    static IEnumerator Door505Checks()
    {
        SceneManager.LoadSceneAsync(Scene02Story.SceneName);
        yield return Wait(()=>Object.FindAnyObjectByType<Scene02Story>()?.Started==true,"night 505",35);
        night=Object.FindAnyObjectByType<Scene02Story>();player=night.player;
        yield return Wait(()=>night.CurrentPhase==Scene02Story.Phase.Explore,"night wake");
        player.SetStoryPose(new Vector3(-6.35f,.015f,13.96f),Quaternion.identity,Vector3.up*1.64f,false);
        var chase=night.CaptureState();
        chase.phase=Scene02Story.Phase.Chase;chase.chased=60;chase.gateSeen=true;
        chase.spiritPosition=new Vector3(-6.35f,.018f,18.6f);
        chase.trail=new[]{player.transform.position};
        night.RestoreState(chase);
        Check(HucerEndingArchive.CaptureDecision(1,"scene03_run",player,out var e),e);
        yield return Wait(()=>night.CurrentPhase==Scene02Story.Phase.Escape,"arrive at 505");
        var stop=night.spirit.position;
        Check(Scene02Story.At505(stop) && night.CaptureState().at505,"505 trigger");
        AimAt(stop+Vector3.up*1.24f);
        yield return Shot("02_Watch505");
        yield return Wait(()=>night.CaptureState().elapsed505>3.9f,"danger");
        Check(night.spirit.gameObject.activeSelf && night.spirit.position==stop,"moved before 5s");
        string slot=MinhSaveGame.SlotPath(1);
        Check(MinhSaveGame.TrySaveAt(player,slot,out e),e);
        player.SetPaused(true);float frozen=night.CaptureState().elapsed505;
        yield return Delay(.24);
        Check(Mathf.Abs(frozen-night.CaptureState().elapsed505)<.02f,"paused clock");
        player.SetPaused(false);
        yield return Wait(()=>night.CaptureState().elapsed505>5.28f,"fade 505");
        var mat=night.spirit.GetComponentInChildren<SkinnedMeshRenderer>().sharedMaterial;
        Check(mat.HasProperty("_Opacity") && mat.GetFloat("_Opacity")<1 && mat.GetFloat("_Opacity")>0,"505 intermediate opacity");
        yield return Shot("02_Fade505");
        Teleport(stop+Vector3.back*.32f);
        yield return Wait(()=>!night.spirit.gameObject.activeSelf,"despawn");
        Check(night.CurrentPhase==Scene02Story.Phase.Escape && night.exits.All(d=>!d.GetComponent<BoxCollider>().enabled),"unsafe after five seconds");
        yield return Shot("02_Gone505");
        Check(MinhSaveGame.TryLoadAt(player,slot,out e),e);
        Check(night.spirit.gameObject.activeSelf && Mathf.Abs(night.CaptureState().elapsed505-frozen)<.15f,"restore countdown");
        Teleport(stop+Vector3.back*.32f);
        yield return Wait(()=>night.CurrentPhase==Scene02Story.Phase.Caught,"touch while stopped",3);
        yield return Wait(()=>night.CurrentPhase==Scene02Story.Phase.Ending2,"505 ending",6);
        Check(HucerEndingArchive.Get(1)!=null,"505 ending archive");
        Pass("At 505: stationary and lethal for 5 s including pause/save/load, then safe during fade and gone. Early contact triggered the scare and Ending 2.");
    }
    static IEnumerator SearchChecks()
    {
        yield return Door505Checks();
        SceneManager.LoadSceneAsync("Scene05");
        yield return Wait(()=>Object.FindAnyObjectByType<Scene05Story>()?.Current==Scene05Story.Phase.Pan,"load room",30);
        var room=Object.FindAnyObjectByType<Scene05Story>();
        room.Restore(new Scene05Story.State{phase=Scene05Story.Phase.Explore,first=2,count=13});
        Check(room.Balance==1000000 && room.player.StandUp() && room.bed.TryInteract(room.player),"bed");
        yield return Wait(()=>Object.FindAnyObjectByType<Q>()?.night.Started==true,"load search",35);
        night=Object.FindAnyObjectByType<Scene02Story>();player=night.player;
        var q=night.search;
        yield return Wait(()=>night.CurrentPhase==Scene02Story.Phase.Explore,"wake");
        Check(q && q.Money==1000000 && player.Seated && q.finds.Length==13 && q.finds.Select(a=>a.itemId).Distinct().Count()==13 && Q.Floor(night.spirit.position)==1,"start");
        yield return Wait(()=>!ShaderUtil.anythingCompiling,"finish H1 shaders",35);
        yield return Shot("06_Wake");
        Check(RenderPixels(player.view,null).Count(p=>p.r<25 && p.g>230 && p.b>230)<10000,"cyan render");
        Check(Vector3.Distance(night.spirit.position,q.Capture().ghost)<.2f,"spirit state");
        Check(player.StandUp(),"506 standing");
        night.frontDoor.ApplyOpening(1);night.rearDoor.ApplyOpening(1);
        Check(!Q.Sees(Vector3.zero,Vector3.up*3.6f) && Q.Sees(Vector3.zero,Vector3.right*10) && !Q.Sees(Vector3.zero,Vector3.right*10.01f),"radius");
        var rolls=Enumerable.Range(0,100);
        foreach(int i in new[]{-1,0,1})Check(rolls.Count(r=>Q.Stair(4,r)==i)==(i==0?20:40),"stair odds");
        Check(rolls.Count(r=>Q.Stair(1,r)==1)==80 && rolls.Count(r=>Q.Stair(6,r)==-1)==80,"end floors");
        foreach(int i in new[]{0,1,2})Check(rolls.Count(r=>Q.Roll(r)==i)==new[]{60,30,10}[i],"bar odds");
        Pass("Scene05 sleep -> 506 with 1M. Spirit starts at F1. Same floor, 10 m inclusive. All 100 rolls checked for stairs and snacks.");
        // Traverse a complete floor change along each staircase with the actual patrol mover.
        var initial=night.CaptureState();
        var move=typeof(MinhPlayerController).GetMethod("MovePlayer",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
        int Steps(bool fast,Vector2 input){
            player.SetStoryPose(new Vector3(-6.4f,.024f,3f),Quaternion.identity,Vector3.up*1.64f,false);
            int before=player.StepCount;
            for(int k=0;k<80;k++)move.Invoke(player,new object[]{input,fast,.025f});
            return player.StepCount-before;
        }
        int walk=Steps(false,Vector2.up),run=Steps(true,Vector2.up);
        Check(walk>0 && run>walk && Steps(true,Vector2.zero)==0,"step cadence "+walk+" "+run);
        Pass("Steps in two seconds: walk "+walk+", sprint "+run+", idle 0.");
        player.SetStoryPose(new Vector3(-3.2f,.02f,-2.66f),Quaternion.Euler(0,180,0),Vector3.up*1.31f,true);
        player.Stamina.Restore(8,false,0);
        foreach(int stop in new[]{1,2})
        {
            var snapshot=night.CaptureState();
            snapshot.search.floor=3;snapshot.search.climbing=true;snapshot.search.stop=stop;
            snapshot.search.ghost=new Vector3(-6.4f,-10.78f,stop==1?28.4f:-35.1f);
            night.RestoreState(snapshot);
            float minX=0,maxX=-9;
            for(int j=0;j<800 && q.Capture().climbing;j++)
            {
                var before=night.spirit.position;
                q.MoveHa(.04f);
                Check(Vector3.Distance(before,night.spirit.position)<.1f,"patrol jumped");
                minX=Mathf.Min(minX,night.spirit.position.x);maxX=Mathf.Max(maxX,night.spirit.position.x);
            }
            Check(!q.Capture().climbing && Q.Floor(night.spirit.position)==3 && (stop==1?maxX>3:minX< -11),"stair "+stop+" "+night.spirit.position);
        }
        night.RestoreState(initial);
        Pass("Continuous patrol movement via both main and secondary stairs, F2 to F3.");
        var ws=Object.FindObjectsByType<WorldInteractable>(FindObjectsInactive.Include);
        WorldInteractable Find(string id)=>ws.Single(o=>o.itemId==id);
        var shop3=Find("c6_vm3");var shop5=Find("c6_vm5");var altar=Find("c6_ritual");
        Check(!altar.TryInteract(player) && q.locks.All(o=>!o.TryInteract(player)),"premature locks");
        Check(MinhSaveGame.TrySave(player,out var error),"initial save "+error);
        player.SetStoryPose(new Vector3(2.43f,-7.18f,31.02f),Quaternion.identity,Vector3.up*1.64f,false);
        AimAt(shop3.transform.position);
        yield return Delay(3.5);yield return Shot("06_Vending");
        Check(shop3.TryInteract(player) && !q.Buy(true,true) && q.Money==1000000,"coin absent");
        yield return Shot("06_Store");
        Check(q.Buy(true) && q.Money==0 && q.tray.gameObject.activeSelf,"cash");
        Check(shop3.TryInteract(player) && !q.Buy(true) && !q.Buy(false),"double purchase / no money");
        q.ClosePanel();
        Check(q.tray.TryInteract(player) && !q.tray.TryInteract(player),"cash tray");
        Check(MinhSaveGame.TryLoad(player,out error),error);
        Check(shop5.TryInteract(player) && !q.Buy(true) && q.Buy(false) && q.held.activeSelf && q.Money==750000,"snack shop");
        yield return Shot("06_Bar");
        var bar=q.Capture().equipped;
        player.Stamina.Restore(0,true,1);
        player.UsePrimaryAction();
        Check(!player.Inventory.Contains(bar) && !q.held.activeSelf && Mathf.Abs(player.Stamina.Fraction-int.Parse(bar.Substring(3))*.01f)<.001f,"snack consumption");
        foreach(var machine in new[]{shop3,shop5})
        {
            var funds=night.CaptureState();
            funds.search.money=249999;
            night.RestoreState(funds);
            int count=player.Inventory.Count;
            Check(machine.TryInteract(player) && !q.Buy(false) && q.Money==249999 && player.Inventory.Count==count,"snack below price");
            q.ClosePanel();
            funds.search.money=250000;
            night.RestoreState(funds);
            Check(machine.TryInteract(player) && q.Buy(false) && q.Money==0 && player.Inventory.Count==count+1 && q.Eat(),"snack exact price");
        }
        Pass("F3/F5: 250,000 VND buys one bar. 249,999 VND rejected with no change to wallet or bag.");
        Check(MinhSaveGame.TryLoad(player,out error),error);
        foreach(string snack in Q.Bars)
        {
            player.Collect(snack);Check(q.Equip(snack),"equip");
            player.Stamina.Restore(0,true,1);player.UsePrimaryAction();
            Check(Mathf.Abs(player.Stamina.Fraction-int.Parse(snack.Substring(3))*.01f)<.001f && !q.Eat(),"recovery");
        }
        Pass("Locks, incomplete ritual, both shops, no coin, insufficient cash, cash tray, repeated purchase, equip and consume each snack.");
        var h=night.spirit;
        Vector3 origin=h.position;
        var faults=new System.Collections.Generic.List<string>();
        void Inspect(WorldInteractable item)
        {
            string id=item.itemId;
            var p=item.transform.position;float floor=(Q.Floor(p)-5)*3.6f;
            bool bin=id=="coin"||id=="eraser", shelf=id.StartsWith("drawing") && p.y-floor<.7f;
            Vector3 a=p+Vector3.right*.745f;
            if(id.StartsWith("key_"))a=p+Vector3.left*.94f;
            if(id.StartsWith("c6_vm")||id=="pencil")a=p+Vector3.back*1.04f;
            if(id.StartsWith("c6_") && !id.Contains("vm"))a=p+Vector3.left*1.45f;
            if(id=="c6_ritual")a=p+Vector3.right*1.79f;
            if(bin)a=p+Vector3.right*.9f;
            a.y=floor+.016f;
            player.SetStoryPose(a,Quaternion.identity,Vector3.up*1.64f,false);
            if(shelf){player.SetCrouched(true);player.SetStoryView(Vector3.up*.52f,0);}
            AimAt(p);
            Physics.SyncTransforms();
            if(!NavMesh.SamplePosition(a,out var dest,.52f,-1) || !q.PathTo(dest.position))faults.Add(id+" nav "+a);
            if(player.GetInteractionTarget()!=item)
            {
                Physics.Raycast(player.view.transform.position,player.view.transform.forward,out var hit,3,Physics.DefaultRaycastLayers);
                faults.Add(id+" ray "+a+" -> "+p+" hit "+hit.collider?.name+" "+hit.point);
            }
        }
        foreach(var w in q.locks.Concat(new[]{shop3,shop5,altar}))Inspect(w);
        Check(MinhSaveGame.TryLoad(player,out error),error);
        var freeRoute=night.CaptureState();freeRoute.search.money=0;night.RestoreState(freeRoute);
        foreach(string id in new[]{"drawing_01","key_404","drawing_02","student_card","key_207","drawing_03","coin","pencil","drawing_04","key_603","drawing_05","drawing_06","eraser"})
        {
            if(id=="pencil")Check(shop3.TryInteract(player)&&q.Buy(true,true)&&!player.Inventory.Contains("coin")&&q.Money==0,"coin tray");
            var item=Find(id);Inspect(item);
            if(id=="drawing_02")
            {
                player.flashlight.enabled=true;
                yield return Delay(.4);
                yield return Wait(()=>!ShaderUtil.anythingCompiling,"compile torch shaders",35);
                Check(RenderPixels(player.view,null).Count(p=>p.r<25 && p.g>230 && p.b>230)<10000,"torch shader not ready");
            }
            if(id=="drawing_01"||id=="drawing_02"||id=="coin"||id=="pencil"||id=="key_404")yield return Shot("06_"+id);
            if(id=="drawing_01")
            {
                var paused=night.spirit.position;
                player.SetPaused(true);yield return Delay(.1);
                Check(night.spirit.position==paused && !item.TryInteract(player),"pause interaction");player.SetPaused(false);
            }
            Check(item.TryInteract(player)&&!item.TryInteract(player),"pickup "+id);
            if(id=="drawing_02") player.flashlight.enabled=false;
            if(id.StartsWith("key_"))
            {
                int i=Array.IndexOf(Q.Locked,int.Parse(id.Substring(4)));
                Check(!q.locks[i*2].TryInteract(player) && player.Inventory.Contains(id) && !q.Unlocked(i),"stored key opened door");
                Check(player.SelectItem(id) && player.HeldItem==id,"equip key");
                if(i==0){
                    Check(MinhSaveGame.TrySaveAt(player,MinhSaveGame.SlotPath(1),out error),error);
                    Check(player.SelectItem(id) && player.HeldItem==null,"put away");
                    Check(MinhSaveGame.TryLoadAt(player,MinhSaveGame.SlotPath(1),out error) && player.HeldItem==id,"restore key "+error);
                    yield return Shot("06_HeldKey");
                }
                Check(q.locks[i*2].TryInteract(player) && player.HeldItem==null&&!player.Inventory.Contains(id)&&q.Unlocked(i)&&!q.locks[i*2+1].TryInteract(player),"key "+id);
                Physics.SyncTransforms();
                foreach(var leaf in q.locks.Skip(i*2).Take(2))
                {
                    var c=leaf.transform.position;
                    if(Physics.CapsuleCast(c-Vector3.up*.82f-Vector3.right*.9f,c+Vector3.up*.4f-Vector3.right*.9f,.215f,Vector3.right,out var hit,1.8f,Physics.DefaultRaycastLayers))faults.Add(leaf.name+" obstacle "+hit.collider.name);
                }
            }
            if(id=="drawing_03")
            {
                var slot=MinhSaveGame.SlotPath(1);
                Check(MinhSaveGame.TrySaveAt(player,slot,out error)&&MinhSaveGame.TryLoadAt(player,slot,out error)&&q.Unlocked(0)&&q.Unlocked(1)&&q.Collected==4,"mid-save "+error);
            }
        }
        foreach(var problem in faults)Debug.Log("PROBE6 "+problem);
        Check(q.Collected==9 && q.Capture().events==511,"main count or events");
        player.Backpack.SetOpen(true);yield return Shot("06_Bag");player.Backpack.SetOpen(false);
        Pass("Zero cash, reference order, 13 pickups, no duplicates, each key consumed and both entrances opened, 9 events and mid-save.");
        Check(MinhSaveGame.TryLoad(player,out error),error);
        foreach(var w in q.finds.Where(w=>w.itemId.StartsWith("key_")))Check(w.TryInteract(player),"unordered key");
        Check(q.Equip("key_603") && !q.locks[1].TryInteract(player) && player.Inventory.Contains("key_603") && player.Inventory.Contains("key_404"),"wrong key");
        for(int i=0;i<3;i++)Check(q.Equip("key_"+Q.Locked[i]) && q.locks[i*2+1].TryInteract(player),"rear");
        Pass("Held key restored. Stored and mismatched keys rejected. All three pairs of doors required the matching held key.");
        foreach(string id in Q.Main.Reverse().Where(x=>x!="pencil"))Check(Find(id).TryInteract(player),id);
        Check(!altar.TryInteract(player) && shop3.TryInteract(player) && q.Buy(true) && q.tray.TryInteract(player),"missing pencil");
        foreach(var id in Q.Main.Concat(new[]{"flashlight"})){
            Check(player.SelectItem(id) && player.HeldItem==id,"hold "+id);
            if(id=="student_card"||id=="flashlight")yield return Shot("06_Held_"+id);
        }
        var target505=altar.transform.position+Vector3.right*1.79f;
        target505.y=.025f;
        foreach(float z in new[]{1.23f,16.4f})
        {
            var path=new NavMeshPath();
            Check(NavMesh.CalculatePath(new Vector3(-6.4f,.02f,z),target505,NavMesh.AllAreas,path)
               && path.status==NavMeshPathStatus.PathComplete,"altar approach "+z);
        }
        player.SetStoryPose(new Vector3(1.30f,.024f,12.48f),Quaternion.LookRotation(Vector3.back),Vector3.up*1.64f,false);
        AimAt(altar.transform.position+Vector3.up*.14f);
        yield return Shot("06_Room505");
        Pass("Both doors of 505 have a walkable route to the joined central desks.");
        Inspect(altar);
        Check(altar.TryInteract(player) && q.InRitual,"start ritual");
        Check(q.offerings.activeInHierarchy && Vector3.Distance(altar.transform.position,new Vector3(1.3f,.812f,7.7f))<.01f,"missing ritual items");
        yield return Shot("06_Offerings");
        yield return Delay(1.24);
        yield return Shot("06_Assembly");
        q.RitualStep();q.RitualStep();yield return Shot("06_Identity");
        q.RitualStep();q.RitualStep();
        yield return ReleaseChecks(q);
        yield return Shot("06_Release");
        Pass("Alternate order using cash, 505 rejects 8/9 and completes at 9/9.");
        Check(MinhSaveGame.TryLoad(player,out error),error);
        player.view.fieldOfView=70;
        player.SetStoryPose(new Vector3(1.3f,.02f,-2.45f),Quaternion.identity,Vector3.up*1.64f,false);
        h.position=new Vector3(-6.38f,.025f,-1.23f);
        AimAt(h.position+Vector3.up*1.3f);
        yield return Wait(()=>q.Detected,"detect through room");
        yield return Wait(()=>h.position.x> -4.72f,"enter 506",6);
        yield return Shot("06_Ha");
        yield return Wait(()=>night.CurrentPhase==Scene02Story.Phase.Ending2,"ending 2",12);
        Check(HucerEndingArchive.Get(1)?.titleVi==Scene02Story.EndingTitle,"archive");
        yield return Shot("06_Ending2");
        Check(HucerMainMenu.Instance.ReplayEnding(1),"replay");
        yield return Wait(()=>Object.FindAnyObjectByType<Q>()?.night.CurrentPhase==Scene02Story.Phase.Explore,"replay6",30);
        Check(Q.Floor(Object.FindAnyObjectByType<Q>().night.spirit.position)==1,"replay ghost");
        Pass("H. entered 506, caught Minh, reached Ending 2 and replayed safely in Scene06.");
        Check(faults.Count==0,string.Join(" / ",faults));
        Pass("Navigation, raycast reach and entrance clearance checks passed.");
        yield return FinaleChecks();
    }
}
