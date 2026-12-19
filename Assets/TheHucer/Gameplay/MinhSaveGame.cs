using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

public static class MinhSaveGame
{
    [Serializable] internal sealed class Data
    {
        public int version = 8;
        public int finale;
        public Scene05Story.State room;
        public string scene;
        public string savedUtc,decisionId;
        public Vector3 position, eyeLocal;
        public float yaw, pitch, stamina, recoveryDelay;
        public bool seated, crouched, exhausted, flashlightOn;
        public string[] inventory;
        public string heldItem;
        public WorldState[] world;
        public Scene01Story.State story;
        public bool hasStory;
        public Scene02Story.State night;
        public bool hasNight;
    }

    [Serializable] internal sealed class WorldState
    {
        public string id;
        public bool active, available, lightsOn;
    }

    internal static string TestDirectory;
    internal static string SaveDirectory => TestDirectory ?? Application.persistentDataPath;
    public sealed class SlotInfo
    {
        public bool available,occupied;
        public string savedTime;
    }
    public static string SlotPath(int slot)
    {
        if(slot<0||slot>=3) throw new ArgumentOutOfRangeException(nameof(slot));
        return Path.Combine(SaveDirectory,"TheHucer_Save"+(slot+1).ToString("00")+".json");
    }
    public static string SavePath => SlotPath(0);
    public static bool SlotOccupied(int slot) => File.Exists(SlotPath(slot))||File.Exists(SlotPath(slot)+".bak");
    public static SlotInfo GetSlotInfo(int slot)
    {
        var info=new SlotInfo{occupied=SlotOccupied(slot)};
        if(!TryReadAt(SlotPath(slot),out var data,out _)) return info;
        info.available=true;
        DateTime time;
        if(!DateTime.TryParse(data.savedUtc,null,System.Globalization.DateTimeStyles.RoundtripKind,out time))
            time=File.GetLastWriteTime(File.Exists(SlotPath(slot))?SlotPath(slot):SlotPath(slot)+".bak");
        info.savedTime=time.ToLocalTime().ToString("dd/MM/yyyy · HH:mm");
        return info;
    }
    internal static bool TryReadAt(string path,out Data data,out string error)
    {
        data=null;error=null;
        foreach(string candidate in new[]{path,path+".bak"})
        {
            if(!File.Exists(candidate)) continue;
            try
            {
                if(new FileInfo(candidate).Length>1024*1024) throw new InvalidDataException("Save file is too large");
                var parsed=JsonUtility.FromJson<Data>(File.ReadAllText(candidate));
                ValidateShape(parsed);data=parsed;return true;
            }
            catch(Exception e) { error=HucerSettings.Text("Không đọc được bản lưu: ","Cannot read save: ")+e.Message; }
        }
        return false;
    }
    public static bool TrySave(MinhPlayerController player, out string error) => TrySaveAt(player, SavePath, out error);
    public static bool TryLoad(MinhPlayerController player, out string error) => TryLoadAt(player, SavePath, out error);

    static WorldInteractable[] Objects(MinhPlayerController player) => UnityEngine.Object
        .FindObjectsByType<WorldInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None)
        .Where(item => item.gameObject.scene == player.gameObject.scene).ToArray();

    static string Id(Transform item) => item.parent ? Id(item.parent) + "/" + item.name : item.name;

    internal static bool TrySaveAt(MinhPlayerController player, string path, out string error) => WriteSave(player,path,out error,null);
    internal static bool TrySaveDecisionAt(MinhPlayerController player, string path, out string error,string decisionId, Scene01Story.State storyOverride = null) => WriteSave(player,path,out error,decisionId,storyOverride);
    static bool WriteSave(MinhPlayerController player, string path, out string error,string decisionId, Scene01Story.State storyOverride = null)
    {
        error = null;
        try
        {
            var data = new Data
            {
                savedUtc = DateTime.UtcNow.ToString("O"), decisionId = decisionId,
                story = storyOverride ?? (player.Story && player.Story.Started ? player.Story.CaptureState() : null),
                hasStory = player.Story && player.Story.Started,
                night = player.NightStory && player.NightStory.Started ? player.NightStory.CaptureState() : null,
                hasNight = player.NightStory && player.NightStory.Started,
                finale = player.Finale ? player.Finale.Checkpoint : 0,
                room = player.RoomStory ? player.RoomStory.Capture() : null,
                scene = player.gameObject.scene.name, position = player.transform.position,
                eyeLocal = player.view.transform.localPosition,
                yaw = player.transform.eulerAngles.y,
                pitch = Mathf.DeltaAngle(0, player.view.transform.localEulerAngles.x),
                seated = player.Seated, crouched = player.IsCrouched, stamina = player.Stamina.Remaining,
                recoveryDelay = player.Stamina.RecoveryDelay, exhausted = player.Stamina.Exhausted,
                heldItem = player.Search ? null : player.HeldItem,
                inventory = player.Inventory.ToArray(), flashlightOn = player.flashlight && player.flashlight.enabled,
                world = Objects(player).Select(item => new WorldState
                {
                    id = Id(item.transform), active = item.gameObject.activeSelf, available = item.available,
                    lightsOn = item.controlledLights.Any(light => light && light.enabled)
                }).ToArray()
            };
            Validate(data, player);
            string json = JsonUtility.ToJson(data, true);
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
            string temporary = path + ".tmp";
            using (var file = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
            using (var writer = new StreamWriter(file, new UTF8Encoding(false)))
            {
                writer.Write(json); writer.Flush(); file.Flush(true);
            }
            // Commit only after the complete file has reached disk; keep the previous save as backup.
            if (File.Exists(path)) File.Replace(temporary, path, path + ".bak");
            else File.Move(temporary, path);
            return true;
        }
        catch (Exception e)
        {
            Debug.LogWarning("Save failed: " + e.Message);
            error = HucerSettings.Text("Không thể lưu trò chơi. Game chưa thoát; bạn có thể thử lại hoặc tiếp tục.","Could not save. The game is still open; retry or resume playing.");
            return false;
        }
    }

    internal static bool TryLoadAt(MinhPlayerController player, string path, out string error)
    {
        error = null;
        foreach (string candidate in new[] { path, path + ".bak" })
        {
            if (!File.Exists(candidate)) continue;
            try
            {
                if (new FileInfo(candidate).Length > 1024 * 1024) throw new InvalidDataException("Save file is too large");
                var data = JsonUtility.FromJson<Data>(File.ReadAllText(candidate));
                Validate(data, player);
                var objects = Objects(player).ToDictionary(item => Id(item.transform));
                foreach (var state in data.world)
                {
                    var item = objects[state.id];
                    item.available = state.available;
                    item.gameObject.SetActive(state.active);
                    if (item.action == WorldInteractable.Interaction.LightSwitch) item.SetLights(state.lightsOn);
                }
                if (data.version < 3 && data.seated && player.Story && data.story != null &&
                    (data.story.phase == Scene01Story.Phase.Explore || data.story.phase == Scene01Story.Phase.CollectItems))
                    data.position = player.Story.InitialSeatPosition;
                player.RestoreSave(data);
                if (player.Story) player.Story.RestoreState(data.story);
                if (player.NightStory) player.NightStory.RestoreState(data.night);
                if (player.RoomStory) player.RoomStory.Restore(data.room);
                if (player.Finale) player.Finale.Restore(data.finale);
                Physics.SyncTransforms();
                if (data.version < 3 && player.Story && !player.Seated && !player.Story.CinematicActive)
                {
                    var motor = player.GetComponent<CharacterController>();
                    if (Physics.CheckCapsule(player.transform.position + Vector3.up * (motor.radius + .04f),
                        player.transform.position + Vector3.up * (motor.height - motor.radius), motor.radius,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                        player.SetStoryPose(player.Story.InitialStandPosition, player.transform.rotation, new Vector3(0, 1.64f, 0), false);
                }
                error = null;
                HucerEndingArchive.NotifyRestored(data.decisionId);
                return true;
            }
            catch (Exception e) { error = HucerSettings.Text("Không đọc được bản lưu: ","Cannot read save: ") + e.Message; }
        }
        return false;
    }

    static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    static bool Finite(Vector3 value) => Finite(value.x) && Finite(value.y) && Finite(value.z) && value.sqrMagnitude < 10000000000f;

    static void ValidateShape(Data data)
    {
        // JsonUtility serializes a null nested class as a default object; presence needs an explicit flag.
        if (data != null && (data.version == 1 || !data.hasStory)) data.story = null;
        if (data != null && (data.version < 4 || !data.hasNight)) data.night = null;
        bool evening = data?.scene == Scene02Story.EveningScene;
        bool search = data?.scene == "Scene06";
        bool finale = data?.scene == "Scene07";
        if(finale && (data.version<8 || data.hasStory || data.hasNight || data.finale<0 || data.finale>3))
            throw new InvalidDataException("Invalid finale progress");
        bool room = data?.scene == Scene05Story.SceneName;
        if (room && (data.version < 6 || data.story != null || data.night != null || !Scene05Story.Valid(data.room, data.seated)))
            throw new InvalidDataException("Invalid chapter 5 progress");
        if (data == null || data.version < 1 || data.version > 8 || (data.scene != HucerMainMenu.GameplayScene && data.scene != Scene02Story.SceneName && !evening && !room && !search && !finale) ||
            !Finite(data.position) || !Finite(data.eyeLocal) || !Finite(data.yaw) || !Finite(data.pitch) ||
            Mathf.Abs(data.pitch) > 80.01f || !Finite(data.stamina) || data.stamina < 0 || data.stamina > 8 ||
            !Finite(data.recoveryDelay) || data.recoveryDelay < 0 || data.recoveryDelay > 1 ||
            (data.seated && data.crouched) || data.inventory == null || data.inventory.Length > RadialInventoryHUD.SlotCount || data.inventory.Any(string.IsNullOrWhiteSpace) || (!string.IsNullOrEmpty(data.heldItem) && !data.inventory.Contains(data.heldItem)) || data.world == null ||
            data.world.Any(state => state == null || string.IsNullOrWhiteSpace(state.id)))
            throw new InvalidDataException("Invalid save data or scene version");
        if (data.story != null && !Enum.IsDefined(typeof(Scene01Story.Phase), data.story.phase))
            throw new InvalidDataException("Invalid story phase");
        if (data.story != null && !Scene01OralExam.ValidProgress(data.story.exam)) throw new InvalidDataException("Invalid exam progress");
        if (search)
        {
            if (data.version<7 || data.hasStory || !Scene02Story.ValidState(data.night) ||
                !Scene06Boundary.Valid(data.night,data.inventory))
                throw new InvalidDataException("Invalid H1 search progress");
        }
        else if (data.scene == Scene02Story.SceneName || evening)
        {
            if (data.version < 4 || data.story != null || !Scene02Story.ValidState(data.night) ||
                (evening ? !Scene02Story.ValidEvening(data.night) : (int)data.night.phase > (int)Scene02Story.Phase.Departed))
                throw new InvalidDataException("Invalid H1 progress");
        }
        else if (data.night != null) throw new InvalidDataException("Wrong chapter state");
    }
    static void Validate(Data data, MinhPlayerController player)
    {
        ValidateShape(data);
        if(data.scene!=player.gameObject.scene.name) throw new InvalidDataException("Wrong scene");
        if (player.NightStory && data.night.triedExits.Any(id => !player.NightStory.exits.Any(exit => exit.itemId == id)))
            throw new InvalidDataException("Unknown scene 2 exit");
        var ids = Objects(player).Select(item => Id(item.transform)).ToArray();
        var expected = data.version == 2 && player.Story && player.Story.homeSeat ? ids.Where(id => id != Id(player.Story.homeSeat.transform)).ToArray() : ids;
        if (ids.Distinct().Count() != ids.Length || data.world.Select(state => state.id).Distinct().Count() != data.world.Length ||
            (!player.RoomStory && data.story == null && data.night == null ? data.world.Any(state => !ids.Contains(state.id)) :
                !expected.OrderBy(id => id).SequenceEqual(data.world.Select(state => state.id).OrderBy(id => id))))
            throw new InvalidDataException("Interactable objects have changed or use duplicate hierarchy names");
        // Saves made before scene 1's story may contain only the original flashlight and light switch.
    }
}
