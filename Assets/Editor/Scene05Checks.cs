using System.Collections;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using Phase5=Scene05Story.Phase;

public static partial class Scene01StoryChecks
{
    public static void CheckRoom()
    {
        double start=EditorApplication.timeSinceStartup;
        EditorApplication.update+=StartTests;
        void StartTests()
        {
            if(EditorApplication.timeSinceStartup-start<3) return;
            EditorApplication.update-=StartTests;
            if(Application.isBatchMode) typeof(MainMenuChecks).GetMethod("SetReviewResolution",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static).Invoke(null,null);
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
            SessionState.SetBool("Scene05.CheckOnly",true);
            RequestChecks();
            EditorApplication.isPlaying=true;
        }
    }
    public static void BuildAndCheckRoom() {Scene05Setup.Build(); CheckRoom();}

    static IEnumerator RoomChecks()
    {
        SceneManager.LoadSceneAsync("Scene04");
        yield return Wait(()=>Object.FindAnyObjectByType<Scene02Story>()?.Started==true,"load Scene04",35);
        night=Object.FindAnyObjectByType<Scene02Story>(); player=night.player;
        var evening=night.CaptureState(); evening.phase=Scene02Story.Phase.GoHome;
        night.RestoreState(evening);
        Check(player.StandUp(),"stand in H1");
        Check(MinhSaveGame.TrySaveAt(player,MinhSaveGame.SlotPath(1),out var error),error);
        yield return CheckH1Exits(1,Scene02Story.Phase.GoHome,"Scene05");
        Scene05Story room=Object.FindAnyObjectByType<Scene05Story>();player=room.player;
        yield return Delay(.84);
        Check(room.Current==Phase5.Pan && room.screenLight.activeSelf && !player.GameplayInputEnabled,"no pan");
        yield return Shot("05_Pan");
        yield return Delay(1.94); yield return Shot("05_Typing");
        yield return Wait(()=>room.Current==Phase5.Line,"line");
        yield return Shot("05_Line");
        yield return Wait(()=>room.Current==Phase5.Raise,"pocket");
        yield return Delay(.54);yield return Shot("05_Pocket");
        yield return Wait(()=>room.Current==Phase5.Lock,"lock");
        Check(!room.screenLight.activeSelf && !room.minh.gameObject.activeSelf && room.phone.gameObject.activeSelf,"bad POV");
        yield return Shot("05_Lock");
        var panel=room.phone.GetComponentsInChildren<MeshRenderer>().Single(m=>m.name=="Screen_UI");
        Check(panel.sharedMaterial.GetTexture("_BaseMap") is RenderTexture rt && rt.IsCreated(),"phone render target");
        var aperture=panel.GetComponent<MeshFilter>().sharedMesh.bounds;
        Vector3 diagonal=panel.transform.TransformVector(aperture.size);
        Check(Mathf.Abs(diagonal.magnitude-new Vector2(.0668f,.1428f).magnitude)<.00001f,"phone size");
        foreach(int x in new[]{-1,1}) foreach(int y in new[]{-1,1})
        {
            var vertex=aperture.center+Vector3.Scale(aperture.extents,new Vector3(x,y,0));
            var screen=player.view.WorldToScreenPoint(panel.transform.TransformPoint(vertex));
            var touch=room.OnPanel(screen);
            Check(Vector2.Distance(touch,new Vector2(x>0?420:0,y>0?0:906))<.15f,"phone input corner "+touch);
        }
        Pass("66.8 x 142.8 mm display. Live UI on the glass. Four bounds corners project to the touch coordinates.");
        Pass("Pan, line, monitor off and phone raised. Game view "+Screen.width+" x "+Screen.height);
        var mouse=InputSystem.AddDevice<Mouse>();
        var keys=InputSystem.AddDevice<Keyboard>();
        IEnumerator PressE()
        {
            int frame=Time.frameCount;
            InputSystem.QueueStateEvent(keys,new KeyboardState(Key.E));
            yield return Wait(()=>Time.frameCount>=frame+3,"E key down");
            InputSystem.QueueStateEvent(keys,new KeyboardState());
            yield return Wait(()=>Time.frameCount>=frame+6,"E key up");
        }
        IEnumerator Point(float x,float y,bool down,bool hud=false)
        {
            float scale=Screen.height*.88f/906;
            Vector2 p=hud ? new Vector2(x,Screen.height-y) : new Vector2(Screen.width*.5f+(x-210)*scale,Screen.height*.94f-y*scale);
            InputSystem.QueueStateEvent(mouse,new MouseState{position=p}.WithButton(MouseButton.Left,down));
            yield return Delay(.095);
        }
        IEnumerator Tap(int x,int y) { yield return Point(x,y,true);yield return Point(x,y,false); }
        yield return Point(210,771,true);yield return Point(210,358,true);yield return Point(210,358,false);
        yield return Wait(()=>room.Current==Phase5.Home,"swipe");
        yield return Shot("05_Home");
        IEnumerator DragUp(int distance){
            yield return Point(205,803,true);yield return Point(205,803-distance,true);
            yield return Point(205,803-distance,false);
        }
        IEnumerator Roll(float value){
            InputSystem.QueueStateEvent(mouse,new MouseState{position=new Vector2(Screen.width*.5f,Screen.height*.5f),scroll=new Vector2(0,value)});
            yield return Delay(.15);
        }
        var cluePhotos=Scene05Story.Posts.Where(a=>a.clue).Select(a=>a.photo).OrderBy(a=>a);
        var expected=Scene06Boundary.Main.Concat(Scene06Boundary.Locked.Select(a=>"key_"+a)).Append("coin").OrderBy(a=>a);
        Check(Scene05Story.Posts.Length==18 && cluePhotos.SequenceEqual(expected) && Scene05Story.Posts.All(a=>Resources.Load<Texture2D>("PhoneReading/"+a.photo)),"missing clue or photo");
        yield return Tap(65,120);
        Check(room.Reading==Scene05Story.Reader.Facebook && room.ScrollLimit>6000,"Facebook");
        yield return Shot("05_Facebook");
        yield return DragUp(330);
        Check(room.ReaderOffset>300,"Facebook drag");
        yield return Shot("05_Found");
        yield return Tap(25,545);
        yield return Shot("05_Liked");
        float feedTop=room.ReaderOffset;
        yield return Roll(-120);
        Check(room.ReaderOffset>feedTop,"Facebook wheel");
        for(int i=0;i<24 && room.ReaderOffset<room.ScrollLimit;i++) yield return Roll(-600);
        Check(Mathf.Abs(room.ReaderOffset-room.ScrollLimit)<.5f,"feed bottom");
        yield return Shot("05_FeedEnd");
        yield return Tap(68,25);Check(room.ReaderOffset<1,"tap top");
        yield return Tap(354,67);
        Check(room.Capture().lostOnly && room.ReaderOffset<1,"lost items filter");
        yield return DragUp(628);yield return DragUp(301);
        yield return Shot("05_Keys");
        feedTop=room.ReaderOffset;
        yield return Tap(26,73);
        Check(room.Reading==Scene05Story.Reader.None && room.Current==Phase5.Home,"home from group");
        yield return Tap(263,120);Check(room.Reading==Scene05Story.Reader.Safari && room.ScrollLimit>850,"Safari");
        yield return Shot("05_Safari");
        yield return DragUp(542);
        yield return Shot("05_Article");
        yield return Tap(358,72);Check(room.Capture().largePrint,"text size");
        float newsTop=room.ReaderOffset;
        Check(newsTop>510 && MinhSaveGame.TrySaveAt(player,MinhSaveGame.SlotPath(0),out error),"reading save "+error);
        yield return Tap(222,864);
        Check(room.Reading==Scene05Story.Reader.None,"bottom bar");
        yield return Tap(65,120);
        Check(room.Reading==Scene05Story.Reader.Facebook && Mathf.Abs(room.ReaderOffset-feedTop)<.5f,"remember feed");
        Check(MinhSaveGame.TryLoad(player,out error) && room.Reading==Scene05Story.Reader.Safari && Mathf.Abs(room.ReaderOffset-newsTop)<.5f,"restore reading");
        yield return Delay(.25);yield return Shot("05_Large");
        for(int i=0;i<12 && room.ReaderOffset<room.ScrollLimit;i++)yield return DragUp(600);
        Check(Mathf.Abs(room.ReaderOffset-room.ScrollLimit)<.5f,"article bottom");
        yield return Shot("05_ArticleEnd");yield return Tap(26,68);
        Pass("Three apps, 13 scene-linked clues, student posts, wheel, swipe, filter, text size, return home, scroll positions and reading save/load.");
        // Also play the direct route without reader state or progress.
        room.Restore(new Scene05Story.State{phase=Phase5.Home});
        yield return Tap(160,120);yield return Tap(27,72);
        Check(room.Current==Phase5.Home,"Halo back");
        yield return Tap(160,120);Check(room.Current==Phase5.Inbox,"Halo");
        yield return Shot("05_Inbox");
        yield return Tap(105,220);yield return Tap(110,329);Check(room.Current==Phase5.Inbox,"locked chat opened");
        yield return Tap(108,141);Check(room.Current==Phase5.Chat,"chat with mom");
        Pass("Only the conversation with Me Trang is interactive inside Halo.");
        Time.timeScale=3;
        yield return Wait(()=>room.Count==5,"5 messages");
        player.SetPaused(true); yield return Delay(.35);Check(room.Count==5,"paused chat advanced"); player.SetPaused(false);
        Check(MinhSaveGame.TrySaveAt(player,MinhSaveGame.SlotPath(0),out error) && MinhSaveGame.TryLoad(player,out error) && room.Count==5,"save in chat "+error);
        Time.timeScale=1;
        yield return Tap(18,68);yield return Tap(18,68);
        int heldCount=room.Count;
        yield return Tap(259,117);yield return Delay(.3);
        Check(room.Reading==Scene05Story.Reader.Safari && room.Count==heldCount,"chat changed outside app");
        yield return Tap(25,77);yield return Tap(163,124);yield return Tap(105,145);
        Check(room.Current==Phase5.Chat && room.Count==heldCount,"resume chat");
        Time.timeScale=3;
        yield return Wait(()=>room.Count==8,"8 messages");
        Time.timeScale=1;yield return Shot("05_Chat");
        yield return Wait(()=>room.Current==Phase5.Choice,"first choice");
        yield return Shot("05_Choices");
        var choice=room.Capture();
        foreach(int i in new[]{0,1,2,3})
        {
            Time.timeScale=6;
            room.Restore(choiceCopy());
            Check(room.Choose(i) && !room.Choose(i),"choose once");
            if(i==3)
            {
                yield return Wait(()=>room.Current==Phase5.Choice,"reason");
                yield return Shot("05_Reason");
                Check(room.Choose(1),"joke 2");
            }
            yield return Wait(()=>room.Current==Phase5.Done,"last message",15);
            int balance=new[]{0,3000000,1000000,1000000}[i];
            Check(room.Balance==balance && room.Last==new[]{"Ok","OK","thế nhé","Ok"}[i],"wrong money/last line "+i);
            Time.timeScale=1;
            if(i==1) yield return Shot("05_Transfer");
            if(i==2)
            {
                yield return Tap(209,886);yield return Tap(67,117);
                Check(room.Reading==Scene05Story.Reader.Facebook && room.Balance==1000000,"after chat group");
                yield return Tap(16,74);yield return Tap(160,125);yield return Tap(103,142);
                Check(room.Current==Phase5.Done && room.Balance==1000000,"chat reopened without duplicate credit");
            }
            float s=Mathf.Min(Screen.width/1600f,Screen.height/900f);
            yield return Point(96*s,48*s,true,true);yield return Point(96*s,48*s,false,true);
            yield return Wait(()=>room.Current==Phase5.Explore,"lower phone");
            Check(player.Seated && player.GameplayInputEnabled && room.Balance==balance,"seat");
            if(i==0) yield return Shot("05_Seat");
            yield return PressE();
            Check(!player.Seated,"E to stand "+i);
            var at=player.transform.position;
            var move=typeof(MinhPlayerController).GetMethod("MovePlayer",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
            for(int j=0;j<10;j++) move.Invoke(player,new object[]{Vector2.right,false,.02f});
            Check(Vector3.Distance(at,player.transform.position)>.36f,"aisle blocked");
            for(int j=0;j<10;j++) move.Invoke(player,new object[]{Vector2.left,false,.02f});
            Physics.SyncTransforms();
            player.transform.rotation=Quaternion.LookRotation(Vector3.left);
            player.SetStoryView(Vector3.up*1.64f,46);
            Check(player.GetInteractionTarget()==room.bed,"bed raycast");
            Check(MinhSaveGame.TrySaveAt(player,MinhSaveGame.SlotPath(0),out error) && MinhSaveGame.TryLoad(player,out error) && room.Balance==balance && !player.Seated,"restore balance "+error);
            Pass(Scene05Story.amounts[i]+(i==3?" / joke":"")+" -> "+Scene05Story.Currency(room.Balance)+", final reply "+room.Last+", phone closed, stood up, bed reachable, save restored.");
        }
        Scene05Story.State choiceCopy()=>new Scene05Story.State{phase=choice.phase,count=choice.count};
        yield return Shot("05_Bed");
        room.Restore(choiceCopy());
        Time.timeScale=5;Check(room.Choose(3),"10M");
        yield return Wait(()=>room.Current==Phase5.Choice,"second choice");
        Check(room.Choose(0),"startup");
        yield return Wait(()=>room.Current==Phase5.Rush,"rush");
        Time.timeScale=.42f;
        yield return Wait(()=>room.door.localEulerAngles.y>200,"kick");
        yield return Shot("05_Kick");
        yield return Delay(1.18);
        yield return Shot("05_Rush");
        yield return Wait(()=>room.Current==Phase5.Ending,"ending");
        Time.timeScale=1;
        yield return Shot("05_Ending");
        Check(HucerEndingArchive.Get(2)?.titleVi=="ĂN ĐÒN","archive title");
        Check(HucerMainMenu.Instance.ReplayEnding(2),"replay");
        yield return Wait(()=>Object.FindAnyObjectByType<Scene05Story>()?.Current==Phase5.Choice,"load ending");
        room=Object.FindAnyObjectByType<Scene05Story>();
        Check(room.Count==11 && room.Last=="Mày lấy ngần ấy tiền để làm gì","replay at wrong choice");
        Pass("10M / startup -> door kick, charge, Ending 3, archive and replay from second choice.");
        HucerMainMenu.Instance.ShowRoot();Check(HucerMainMenu.Instance.Continue(0),"continue");
        yield return Wait(()=>Object.FindAnyObjectByType<Scene05Story>()?.Current==Phase5.Explore,"load room");
        room=Object.FindAnyObjectByType<Scene05Story>();player=room.player;
        yield return Delay(.45);
        Check(room.Balance==1000000 && player.GetInteractionTarget()==room.bed,"bed after loading");
        yield return PressE();
        Check(room.Current==Phase5.Sleep,"E did not start sleep "+room.Current+" "+player.GameplayInputEnabled+" "+player.Seated+" "+player.GetInteractionTarget());
        InputSystem.RemoveDevice(mouse);
        InputSystem.RemoveDevice(keys);
        yield return Wait(()=>SceneManager.GetActiveScene().name=="Scene06","scene 6");
        Check(Scene06Boundary.Balance==1000000,"money lost");
        yield return Shot("06_Entry");
        Pass("Continue, bed interaction, fade, Scene06 with 1,000,000.");
    }
}
