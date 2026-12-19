using System.Collections;
using System.Linq;
using UnityEngine;

public static partial class Scene01StoryChecks
{
    static IEnumerator EveningChecks()
    {
        yield return Wait(()=>Object.FindAnyObjectByType<Scene02Story>()?.Started==true,"wake in scene 4",15);
        night=Object.FindAnyObjectByType<Scene02Story>(); player=night.player;
        Check(night.cleaner && !night.spirit && player.Seated && !player.GameplayInputEnabled &&
            Vector3.Distance(player.transform.position,new Vector3(-3.2f,0,-2.66f))<.05f,"Wrong cast or seat in 506");
        Check(player.Inventory.OrderBy(id=>id).SequenceEqual(new[]{"drawing","notebook"}) &&
            !player.flashlight.gameObject.activeInHierarchy && !GameObject.Find("Scene02_Flashlight_UnderMinhDesk"),"Dream item leaked into chapter 4");
        var lights=Object.FindObjectsByType<Light>().Where(l=>l.enabled).ToArray();
        Check(lights.Any(l=>l.name=="506_LED") && lights.Any(l=>l.name=="Hall_LED"),"Missing classroom or corridor lighting");
        yield return Delay(2.52);
        yield return Shot("Scene04_Wake");
        string[] lines={"Em kia, em không về nhà à mà còn ngủ ở đây!","???","À dạ em về ngay ạ","Ừ, về đi không lát lại có người tìm"};
        var facing=player.transform.forward;
        var hand=night.cleaner.GetComponentsInChildren<Transform>().First(b=>b.name=="RightHand");
        Vector3 initial=Vector3.zero, pointing=Vector3.zero;
        for(int i=0;i<4;i++)
        {
            yield return Wait(()=>night.cleanerText==lines[i],"cleaner line "+i,10);
            Check(night.CurrentPhase==Scene02Story.Phase.CleanerDialogue && player.Seated && !player.GameplayInputEnabled && player.Objective==null,"Control leaked at line "+i);
            if(i==0)
            {
                initial=hand.position;
                int count=night.cleanerLetters;
                player.SetPaused(true);night.AdvanceCleaner();yield return Delay(.25);
                Check(night.cleanerLetters==count,"Pause advanced the cleaner");
                player.SetPaused(false);
            }
            if(i==1) Check(Vector3.Angle(player.view.transform.forward,night.cleaner.transform.position+Vector3.up*.80f-player.view.transform.position)<1 && Mathf.Abs(player.view.fieldOfView-53)<.01f,"Minh did not turn to the cleaner");
            if(i==2)
            {
                string path=MinhSaveGame.SlotPath(1);
                Check(MinhSaveGame.TrySaveAt(player,path,out var problem) && MinhSaveGame.TryLoadAt(player,path,out problem),"Restore conversation: "+problem);
                yield return Wait(()=>night.cleanerText==lines[i],"resume dialogue");
            }
            if(i==3)
            {
                pointing=hand.position;
                Check(Vector3.Distance(initial,pointing)>.3f,"Missing pointing pose "+initial+" "+pointing);
            }
            if(night.cleanerLetters<lines[i].Length)night.AdvanceCleaner();
            Check(night.cleanerLetters==lines[i].Length,"Click did not reveal the entire line");
            yield return Shot("Scene04_Line_"+(i+1));
            night.AdvanceCleaner();
        }
        yield return Wait(()=>night.CurrentPhase==Scene02Story.Phase.GoHome,"go home");
        Check(player.GameplayInputEnabled && player.Objective=="Đi về" && player.Seated && Vector3.Angle(facing,player.view.transform.forward)<1 && Mathf.Abs(player.view.fieldOfView-70)<.01f,"Missing objective or control");
        Check(Vector3.Distance(hand.position,pointing)>.25f,"No neutral pose after last line");
        yield return Shot("Scene04_GoHome");
        Check(player.StandUp(),"Cannot stand up in chapter 4");
        AimAt(night.cleaner.transform.position+Vector3.up);
        yield return Shot("Scene04_Standing");
        Pass("Chapter 4 wakes at Minh's desk with only his notebook and drawing. Four exact lines, click, pause, resume, turn, pointing and neutral poses, objective and stand-up passed.");
        Check(night.exits.All(e=>!e.available && !e.GetComponent<BoxCollider>().enabled),"Chapter 4 exits locked");
        Teleport(NightPoint(4.1f,92.4f,15.175f)); AimAt(night.frontDoor.transform.position);
        Check(player.GetInteractionTarget()==night.frontDoor.interaction && night.frontDoor.interaction.TryInteract(player),"Room door unusable");
        yield return Wait(()=>night.frontDoor.IsOpen,"room door");
        yield return WalkNight(NightPoint(6.4f,92.4f,15.175f),5);
        AimAt(NightPoint(6.4f,54,16.7f));
        yield return Shot("Scene04_Corridor");
        yield return WalkToLobby();
        Check(!night.GateSeen && player.Objective=="Đi về" && night.CurrentPhase==Scene02Story.Phase.GoHome,"Dream sequence repeated");
        AimAt(night.exits[1].transform.position);
        yield return Shot("Scene04_Lobby");
        Pass("Minh can walk from 506 to the lit ground floor without another gate sequence or chase.");
        Check(MinhSaveGame.TrySaveAt(player,MinhSaveGame.SlotPath(1),out var error),"Go home save: "+error);
        yield return CheckH1Exits(1,Scene02Story.Phase.GoHome,"Scene05");
        yield return Shot("Scene05_Room");
    }
}
