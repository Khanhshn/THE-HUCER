using System.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

public static partial class Scene01StoryChecks
{
    static IEnumerator ReleaseChecks(Scene06Boundary q)
    {
        Time.timeScale=2;
        foreach(string beat in new[]{"Arrival","Light","Ha","Hand","File"})
        {
            yield return Wait(()=>q.ReleaseShot==beat,beat,22);
            if(beat=="File")Time.timeScale=1;
            float start=Time.time;
            float delay=beat=="Arrival"?1.45f:beat=="Light"?2.15f:beat=="Hand"?1.22f:.4f;
            yield return Wait(()=>Time.time-start>delay,"beat");
            yield return Shot("07_"+beat);
            if(beat=="Arrival"){
                yield return Wait(()=>Time.time-start>4.15f,"centre approach");
                yield return Shot("07_Centre");
            }
            if(beat=="Light"){
                var h=q.night.spirit.position;
                Check(Mathf.Abs(h.x-1.30f)<.03f && Mathf.Abs(h.z-4.28f)<.03f,"wrong H. mark");
            }
        }
        Check(MinhSaveGame.TrySaveAt(player,MinhSaveGame.SlotPath(1),out var e),e);
        q.Accepted=true;
        yield return Wait(()=>q.Finished,"release");
        Check(!q.PanelOpen && !q.night.spirit.gameObject.activeSelf && player.GameplayInputEnabled && player.Objective.Contains("Rời khỏi H1"),"quest");
        Check(MinhSaveGame.TrySaveAt(player,MinhSaveGame.SlotPath(2),out e),e);
        Pass("505: H. entered, transformed, spoke, handed over the file and disappeared. Exit objective and save OK.");
    }
    static IEnumerator FinaleChecks()
    {
        HucerMainMenu.Instance.ShowRoot();
        Check(HucerMainMenu.Instance.Continue(2),"finale load");
        yield return Wait(()=>Object.FindAnyObjectByType<Scene06Boundary>()?.Finished==true,"exit restore",30);
        night=Object.FindAnyObjectByType<Scene02Story>();player=night.player;
        yield return CheckH1Exits(2,Scene02Story.Phase.Explore,"Scene07");
        yield return Wait(()=>Object.FindAnyObjectByType<Scene07Story>()?.Shot=="Wake","wake",30);
        var s=Object.FindAnyObjectByType<Scene07Story>();
        yield return Delay(2.65);yield return Shot("07_Wake");
        Time.timeScale=2.4f;
        yield return Wait(()=>s.Shot=="Desk","desk");
        yield return Shot("07_Desk");
        yield return Wait(()=>s.Choice,"choice");yield return Shot("07_Choice");
        Check(MinhSaveGame.TrySaveAt(s.player,MinhSaveGame.SlotPath(1),out var error),error);
        s.player.SetPaused(true);s.Decide(true);
        Check(s.Choice && s.Checkpoint==1,"pause did not block decision");
        s.player.SetPaused(false);
        s.Decide(true);
        foreach(var shot in new[]{"Tap","Dial","Ring","Morning","Class","Entry","Cuff","Wrists","Escort","Talk","Memory","Wide","Facade","Ending"})
        {
            yield return Wait(()=>s.Shot==shot,shot,25);
            Check(s.memoryGrille.activeSelf==(shot!="Memory"),"upper bars visibility in "+shot);
            var start=Time.time;float delay=shot switch{"Tap"=>0,"Dial"=>0,"Ring"=>3.3f,"Cuff"=>.54f,"Wrists"=>.42f,"Entry"=>1.3f,"Escort"=>1.9f,"Memory"=>.85f,"Facade"=>6f,_=>1};
            yield return Wait(()=>Time.time-start>=delay,"hold");
            yield return Shot("07_"+shot);
        }
        Check(HucerEndingArchive.Get(4)!=null,"true ending");
        Check(HucerMainMenu.Instance.ReplayEnding(4),"true replay");
        yield return Wait(()=>Object.FindAnyObjectByType<Scene07Story>()?.Choice==true,"restore decision",30);
        Pass("Scene07: dialled 113, two rings, operator, arrest, rumour, facade, true ending and return to both choices.");
        s=Object.FindAnyObjectByType<Scene07Story>();
        Time.timeScale=2;
        s.Decide(false);
        foreach(var shot in new[]{"Ignore","Review","Night","Burst","Rush","Ending"})
        {
            yield return Wait(()=>s.Shot==shot,shot,24);
            if(shot=="Night")Time.timeScale=1;
            if(shot=="Night")yield return Delay(1.24);
            if(shot=="Rush")yield return Delay(.78);
            yield return Shot("07_Bad"+shot);
        }
        Check(HucerEndingArchive.Get(5)!=null && HucerEndingArchive.Get(4)!=null,"bad ending");
        Check(HucerMainMenu.Instance.ReplayEnding(5),"bad replay");
        yield return Wait(()=>Object.FindAnyObjectByType<Scene07Story>()?.Choice==true,"bad restore decision",30);
        Pass("Ignored file, review, night attack, bad ending. Both archive entries replay the choice.");
    }
}
