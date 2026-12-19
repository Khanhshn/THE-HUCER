using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;

public static partial class Scene01StoryChecks
{
    static Scene02Story night;
    static Vector3 NightPoint(float x, float y, float z) => new Vector3(-x, z - 15.16f, -(y - 81.6f));
    static IEnumerator NightOnlyChecks()
    {
        player = UnityEngine.Object.FindAnyObjectByType<MinhPlayerController>(); player.Collect("drawing"); player.Collect("notebook");
        Scene02Story.PrepareArrival(player);
        var load = UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(Scene02Story.SceneName);
        yield return Wait(() => load.isDone, "load night-only check scene", 30);
        yield return NightChapterChecks();
    }
    static IEnumerator NightChapterChecks()
    {
        yield return Wait(() => UnityEngine.Object.FindAnyObjectByType<Scene02Story>()?.Started == true, "automatic scene 2 transition", 30);
        night = UnityEngine.Object.FindAnyObjectByType<Scene02Story>(); player = night.player;
        var gateAnchor=player.gameObject.scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>()).Single(t=>t.name=="Night_Anchor_SecondaryGate_LookAt");
        Check(Vector3.Distance(night.gateLookAt.position,gateAnchor.position)<.001f,"Gate cinematic still targets the old gate position");
        var gateSight=night.gateLookAt.position-night.gateViewEnd.position;
        Check(!Physics.Raycast(night.gateViewEnd.position,gateSight.normalized,gateSight.magnitude-.35f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore),"The new landing obstructs the gate cinematic");
        Check(night.CurrentPhase == Scene02Story.Phase.Waking && !player.GameplayInputEnabled && player.Seated, "Night must start asleep with locked controls");
        Check(player.Inventory.Contains("drawing") && player.Inventory.Contains("notebook") && !player.Inventory.Contains("flashlight"), "Chapter transition lost items or granted flashlight early");
        var skins = player.gameObject.scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<SkinnedMeshRenderer>(true)).Where(r=>r.gameObject.activeInHierarchy).ToArray();
        Check(skins.Length == 1 && !night.spirit.gameObject.activeInHierarchy && !GameObject.Find("Scene01_ControlsBoard"), "Night cast: "+string.Join(",",skins.Select(s=>s.name)));
        Check(UnityEngine.Object.FindObjectsByType<Light>().Where(l => l.gameObject.scene == player.gameObject.scene).All(l => l == player.flashlight || l.type == LightType.Directional), "Classroom lights remain on");
        yield return Wait(() => night.CurrentPhase == Scene02Story.Phase.Explore && player.GameplayInputEnabled, "night wake", 10);
        yield return Shot("Scene02_Empty_Classroom_Moonlight");
        var nightPixels = RenderPixels(player.view, null);
        Check(nightPixels.Count(p => p.r < 25 && p.g > 230 && p.b > 230) < 10000, "Night scene has a cyan render artifact");
        Check(player.StandUp(), "Cannot stand up in scene 2"); yield return Delay(.3);
        var passage = player.GetComponent<EmptyDeskPassage>(); passage.Refresh();
        Check(passage.OpenDeskCount == 20, "All night desks must have clear bench gaps: " + passage.OpenDeskCount);
        CheckRigidDeskMeshes();
        Vector3 gapStart = NightPoint(4.3f, 84.30f, 15.175f), gapEnd = NightPoint(2.15f, 84.30f, 15.175f);
        CheckSeatCollision(passage, gapStart, gapEnd);
        Teleport(gapStart); yield return WalkNight(gapEnd, 5);
        Check(Mathf.Abs(player.transform.position.y-gapStart.y)<.08f,"Empty-seat passage lifted the player onto the bench");
        AimAt(NightPoint(2.8f,84.83f,15.92f));
        yield return Shot("Scene02_Original_Benches_Empty_Passage");
        var torch = GameObject.Find("Scene02_Flashlight_UnderMinhDesk").GetComponent<WorldInteractable>();
        var lens = torch.transform.Find("Lens").GetComponent<Renderer>().bounds;
        Check(player.Objective.Contains("ngăn bàn") && Mathf.Abs(lens.min.y-.5875f)<.002f &&
            Physics.Raycast(lens.center+Vector3.back*.04f,Vector3.down,out var shelf,.06f) &&
            Mathf.Abs(shelf.point.y-lens.min.y)<.002f, "Flashlight is not resting on Minh's shelf");
        Check(player.SetCrouched(true), "Night crouch failed");
        typeof(MinhPlayerController).GetMethod("UpdateEyeHeight", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(player, new object[] { 1f });
        AimAt(torch.transform.position); Check(player.GetInteractionTarget() == torch, "Shelf flashlight cannot be targeted while crouching");
        yield return Shot("Scene02_Flashlight_Shelf");
        Check(torch.TryInteract(player) && !torch.gameObject.activeSelf && player.Inventory.Contains("flashlight"), "Flashlight pickup failed");
        player.UsePrimaryAction(); Check(player.flashlight.enabled, "Flashlight does not turn on"); player.UsePrimaryAction(); Check(!player.flashlight.enabled, "Flashlight does not turn off"); player.UsePrimaryAction();
        Teleport(NightPoint(4.32f, 84.26f, 15.175f)); player.SetCrouched(false);
        typeof(MinhPlayerController).GetMethod("UpdateEyeHeight", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(player, new object[] { 1f });
        Pass("Scene 1 sleep automatically enters scene 2; inventory carried; 01:00 empty room, weak moonlight, no NPC/controls board; all 20 empty desk gaps walkable; crouch/E picks up flashlight; left click toggles beam.");
        Teleport(NightPoint(4.1f, 92.4f, 15.175f)); AimAt(night.frontDoor.transform.position);
        Check(player.GetInteractionTarget() == night.frontDoor.interaction && night.frontDoor.interaction.TryInteract(player), "Night classroom door interaction");
        yield return Wait(() => night.frontDoor.IsOpen, "night classroom door opens");
        yield return WalkNight(NightPoint(6.4f, 92.4f, 15.175f), 5);
        yield return WalkToLobby();
        Pass("The actual character controller walks from room 506 through the corridor and descends every main staircase flight to floor 1 without teleporting through geometry.");
        Check(night.GateSeen, "Floor-2 secondary-gate cinematic did not run");
        Check(night.exits.Length == 4, "Expected three front doors and one rear door");
        night.TryExit(3); Check(night.TriedCount == 0, "Rear exit was counted before the front doors");
        for (int i = 0; i < 3; i++)
        {
            var exit = night.exits[i];
            Teleport(exit.transform.position + Vector3.right * 1.2f - Vector3.up * 1.34f); AimAt(exit.transform.position);
            Check(player.GetInteractionTarget() == exit && exit.TryInteract(player), "Cannot target front locked exit " + i);
            Check(night.TriedCount == i + 1 && night.CurrentPhase == Scene02Story.Phase.Explore, "Front door count or early completion");
        }
        string path = MinhSaveGame.SlotPath(0); Check(MinhSaveGame.TrySaveAt(player, path, out var error), "Save scene 2: " + error);
        var original = File.ReadAllBytes(path);
        player.SetPaused(true);
        yield return Shot("Pause_Quit_Option");
        player.ChoosePauseAction(3);
        Check(player.ConfirmingQuit && player.IsPaused && !HucerMainMenu.Visible,"Quit confirmation must stay paused");
        yield return Shot("Pause_Quit_Confirm");
        player.ChoosePauseAction(0);
        Check(!player.ConfirmingQuit && player.IsPaused,"Cancel should return to pause");
        player.ChoosePauseAction(0);
        Check(!player.IsPaused && original.SequenceEqual(File.ReadAllBytes(path)), "Pause changed save or failed to resume");
        Pass("Flashlight rests on the shelf and can be picked up. Quit without saving, cancel and resume preserve the slot.");
        HucerMainMenu.Instance.ShowRoot(); Check(HucerMainMenu.Instance.Continue(0), "Continue scene 2 refused");
        var previous = night;
        yield return Wait(() => UnityEngine.Object.FindAnyObjectByType<Scene02Story>() != previous && UnityEngine.Object.FindAnyObjectByType<Scene02Story>()?.Started == true, "load scene 2 from main menu", 30);
        night = UnityEngine.Object.FindAnyObjectByType<Scene02Story>(); player = night.player;
        Check(night.TriedCount == 3 && night.GateSeen && player.Inventory.Contains("flashlight") && player.flashlight.enabled && !night.CinematicActive, "Scene-2 save lost progress or replayed intro");
        var rear = night.exits[3]; Teleport(rear.transform.position + Vector3.left * 1.2f - Vector3.up * 1.31f); AimAt(rear.transform.position);
        Check(player.GetInteractionTarget() == rear && rear.TryInteract(player), "Rear locked door not targetable");
        Check(night.AllExitsTried && night.CurrentPhase == Scene02Story.Phase.Apparition && !player.GameplayInputEnabled, "Rear door did not start scene 3");
        foreach (var exit in night.exits) Check(exit.GetComponent<BoxCollider>().enabled, "A locked exit became passable");
        yield return Shot("Scene02_All_Exits_Locked");
        Pass("Three front doors precede the rear exit. Continue restores night progress and the last locked door starts scene 3.");
        CheckLockedH1Doors();
        yield return HauntingChecks();
    }
    static void CheckRigidDeskMeshes()
    {
        var original = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/TheHucer/Scene01/H1_Room506.fbx").GetComponentsInChildren<MeshFilter>().ToDictionary(f=>f.name,f=>f.sharedMesh);
        var environment=player.GetComponent<EmptyDeskPassage>().environment;
        float offset=0;
        foreach(var filter in environment.GetComponentsInChildren<MeshFilter>().Where(f=>f.name.Contains("_Desk_R")))
        {
            var before=original[filter.name].vertices;var after=filter.sharedMesh.vertices;
            Check(before.Length==after.Length,"Visible desk topology changed: "+filter.name);
            for(int i=0;i<before.Length;i++) offset=Mathf.Max(offset,Vector3.Distance(before[i],after[i]));
        }
        Check(offset<.00001f,"Visible desk/chair vertices moved by "+offset+"m");
        Pass("All visible desk/chair vertices match the original model: no seat movement, stretching or added gap.");
    }
    static void CheckSeatCollision(EmptyDeskPassage passage, Vector3 start, Vector3 end)
    {
        bool Blocked(Vector3 from, Vector3 direction, float distance) => Physics.CapsuleCast(from+Vector3.up*.29f,from+Vector3.up*1.49f,.25f,direction,distance,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        var previous=passage.people;
        var occupant=new GameObject("SeatCollisionCheck");occupant.layer=LayerMask.NameToLayer("Ignore Raycast");
        occupant.transform.position=NightPoint(3.2f,84.26f,15.175f);
        var person=occupant.AddComponent<CapsuleCollider>();person.radius=.05f;person.height=.1f;
        try
        {
            passage.people=new[]{person};passage.Refresh();
            Check(passage.OpenDeskCount==19,"Occupied bench did not close its passage");
            Check(Blocked(start,(end-start).normalized,Vector3.Distance(start,end)),"Occupied bench does not block the player");
            person.enabled=false;passage.Refresh();
            Check(passage.OpenDeskCount==20 && !Blocked(start,(end-start).normalized,Vector3.Distance(start,end)),"Empty bench still blocks the passage");
            Check(Blocked(NightPoint(3.2f,84.30f,15.175f),Vector3.back,1.1f),"Opening a bench also removed the tabletop collision");
        }
        finally { passage.people=previous;passage.Refresh();UnityEngine.Object.DestroyImmediate(occupant); }
        Pass("Original-position empty bench allows a full-height player capsule through; an occupied bench blocks it, reopens when vacated, and the tabletop remains solid.");
    }
    [Serializable] class ClosedDoorList { public ClosedDoorPoint[] doors; }
    [Serializable] class ClosedDoorPoint { public string id; public Vector3 position; }
    static void CheckLockedH1Doors()
    {
        var secondaryGate=night.gateLookAt.position;secondaryGate.y=NightPoint(0,0,.79f).y;secondaryGate.z+=.65f;
        Check(Physics.CapsuleCast(secondaryGate+Vector3.up*.29f,secondaryGate+Vector3.up*1.49f,.25f,Vector3.back,1.3f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore),"Relocated secondary gate is passable");
        foreach(var point in new[]{NightPoint(6.4f,63.5f,.79f),NightPoint(6.4f,48.6f,.79f),NightPoint(-4.15f,48.6f,.79f)})
        {
            Vector3 direction=point.z>25 ? Vector3.forward : Vector3.back;
            Check(Physics.CapsuleCast(point+Vector3.up*.29f,point+Vector3.up*1.49f,.25f,direction,1.2f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore),"Main lobby/staff door is passable at "+point);
        }
        var doors=JsonUtility.FromJson<ClosedDoorList>(File.ReadAllText("Assets/TheHucer/Scene02/closed_classroom_doors.json")).doors;
        Check(doors.Length==106,"Expected 106 other-classroom door groups");
        foreach(var door in doors)
        {
            var point=door.position+Vector3.left*1.1f+Vector3.up*.03f;
            Check(Physics.CapsuleCast(point+Vector3.up*.29f,point+Vector3.up*1.49f,.25f,Vector3.right,1.5f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore),"Classroom door is passable: "+door.id);
        }
        var removedDoor=NightPoint(6.1f,46.8f,.79f);
        Check(Physics.CapsuleCast(removedDoor+Vector3.up*.29f,removedDoor+Vector3.up*1.49f,.25f,Vector3.right,1.5f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore),"Old 104 corridor entrance remains passable");
        Pass("Main accordion gate, south glass door and staff-room entrance are physically closed; relocated rear exit remains interactive.");
        Pass("All 106 other-classroom door groups are physically closed; the removed corridor entrance is a solid staff-room wall.");
    }
    static IEnumerator WalkToLobby()
    {
        yield return WalkNight(NightPoint(6.4f, 53.2f, 15.175f), 12);
        yield return WalkNight(NightPoint(-6.25f, 53.2f, 15.175f), 7);
        var arrival = NightPoint(-6.25f, 57.6f, 16.16f);
        Check(Physics.Raycast(arrival, Vector3.down, out var floorHit, 2) && Mathf.Abs(floorHit.point.y) < .05f && floorHit.normal.y > .8f, "Upper stair arrival has no upward-facing floor collider");
        yield return WalkNight(NightPoint(-6.25f, 57.6f, 15.175f), 3);
        for (int floor = 5; floor >= 2; floor--)
        {
            float high = .76f + (floor - 1) * 3.6f;
            yield return WalkNight(NightPoint(-6.25f, 61.95f, high - 1.2f + .02f), 5);
            yield return WalkNight(NightPoint(-6.25f, 62.7f, high - 1.2f + .02f), 3);
            yield return WalkNight(NightPoint(-1.05f, 62.7f, high - 2.4f + .02f), 5);
            yield return WalkNight(NightPoint(-1.05f, 57.6f, high - 3.6f + .02f), 5);
            if (floor > 2) yield return WalkNight(NightPoint(-6.25f, 57.6f, high - 3.6f + .02f), 5);
        }
    }
    static IEnumerator WalkNight(Vector3 target, double seconds)
    {
        var move = typeof(MinhPlayerController).GetMethod("MovePlayer", BindingFlags.Instance | BindingFlags.NonPublic);
        float speed = player.walkSpeed; player.walkSpeed = 6;
        double until = UnityEditor.EditorApplication.timeSinceStartup + seconds;
        while (Vector3.Distance(player.transform.position, target) > .28f)
        {
            Check(UnityEditor.EditorApplication.timeSinceStartup < until, "Night route blocked at " + player.transform.position + ", target=" + target + "; obstacles=" +
                string.Join(",", Physics.CapsuleCastAll(player.transform.position + Vector3.up * .29f, player.transform.position + Vector3.up * 1.49f, .25f,
                    (target-player.transform.position).normalized, .5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore).Select(h=>h.collider.name+" at "+h.point)));
            if (night.CinematicActive)
            {
                if (night.CurrentPhase == Scene02Story.Phase.GateReveal)
                { yield return Delay(2); yield return Shot("Scene02_Secondary_Gate_Reveal"); }
                yield return Wait(() => !night.CinematicActive, "secondary gate cinematic", 10);
                until += 5;
            }
            Vector3 direction = player.transform.InverseTransformDirection(target - player.transform.position); direction.y = 0;
            var input = new Vector2(direction.x, direction.z); if (input.magnitude > 1) input.Normalize();
            move.Invoke(player, new object[] { input, false, Time.deltaTime }); yield return null;
        }
        player.walkSpeed = speed;
    }
}
