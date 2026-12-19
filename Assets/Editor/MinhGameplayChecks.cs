using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;

// Opt-in Play Mode checks. All scene changes are discarded when Play Mode exits.
[InitializeOnLoad]
public static class MinhGameplayChecks
{
    [MenuItem("The Hucer/Player/Run Play Mode checks")]
    public static void RunPlayModeChecks()
    {
        Check(!EditorApplication.isPlayingOrWillChangePlaymode, "Stop Play Mode before running checks");
        File.WriteAllText("Temp/MinhGameplayChecks.request", "");
        EditorApplication.isPlaying = true;
    }

    static MinhGameplayChecks()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.EnteredPlayMode && File.Exists("Temp/MinhGameplayChecks.request"))
            {
                File.Delete("Temp/MinhGameplayChecks.request");
                EditorApplication.delayCall += Run;
            }
        };
    }

    static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    static void Run()
    {
        File.Delete("Temp/MinhGameplayChecks.error.txt");
        File.Delete("Temp/MinhGameplayChecks.complete.txt");
        var report = new StringBuilder();
        try
        {
            var player = UnityEngine.Object.FindFirstObjectByType<MinhPlayerController>();
            Check(player != null, "Player not configured");
            player.GameplayInputEnabled = false;
            var motor = player.GetComponent<CharacterController>();
            Check((Physics.DefaultRaycastLayers & (1 << player.gameObject.layer)) == 0, "Player collision layer must be excluded from interaction rays");
            Check(player.Seated && !motor.enabled, "Minh must start seated");
            Check(player.view.enabled && UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).Count(c => c.enabled) == 1, "Expected one active first-person camera");
            Check(player.hiddenBody.All(r => r.forceRenderingOff), "Minh body must not clip into his view");
            Capture(player.view, "Minh_Seated.png");
            report.AppendLine("PASS: seated eye view, one active camera, hidden first-person body.");
            Check(player.StandUp(), "Standing exit from the last desk is obstructed");
            Check(!player.Seated && motor.enabled && Mathf.Abs(player.view.transform.localPosition.y - 1.64f) < .001f, "Standing eye height incorrect");
            report.AppendLine("PASS: E stand-up destination is free; eye height 1.64m.");
            var method = typeof(MinhPlayerController).GetMethod("MovePlayer", BindingFlags.Instance | BindingFlags.NonPublic);
            void Move(Vector2 input, bool sprint, float dt) => method.Invoke(player, new object[] { input, sprint, dt });
            void At(Vector3 position)
            {
                motor.enabled = false; player.transform.position = position; motor.enabled = true; Physics.SyncTransforms();
            }
            var stand = player.standPoint.position;
            Vector3 start = player.transform.position;
            for (int i = 0; i < 50; i++) Move(Vector2.up, false, .02f);
            float walked = Vector3.ProjectOnPlane(player.transform.position - start, Vector3.up).magnitude;
            Check(walked > 2.15f && walked < 2.4f, "WASD route along the desks is obstructed: " + walked);
            report.AppendLine("PASS: walking beside desks advances " + walked.ToString("F2") + "m in 1s.");
            var open = new Vector3(0, .015f, -10.3f);
            At(open); start = player.transform.position;
            for (int i = 0; i < 5; i++) Move(Vector2.up, false, .02f);
            float straight = Vector3.ProjectOnPlane(player.transform.position - start, Vector3.up).magnitude;
            At(open); start = player.transform.position;
            for (int i = 0; i < 5; i++) Move(Vector2.one, false, .02f);
            float diagonal = Vector3.ProjectOnPlane(player.transform.position - start, Vector3.up).magnitude;
            Check(Mathf.Abs(straight - diagonal) < .015f, "Diagonal walking is faster than straight movement");
            At(open);
            for (int i = 0; i < 400; i++) Move(i % 2 == 0 ? Vector2.up : Vector2.down, true, .02f);
            Check(player.Stamina.Remaining < .001f && player.Stamina.Exhausted, "Eight seconds of actual running must empty stamina");
            Check(Mathf.Abs(player.transform.position.y - .015f) < .09f, "Movement produced an upward jump or floor penetration");
            for (int i = 0; i < 300; i++) Move(Vector2.zero, true, .02f);
            Check(player.Stamina.Fraction > .999f && !player.Stamina.CanSprint(true), "Held Shift exhaustion latch/recovery failed");
            Move(Vector2.zero, false, .02f);
            Check(player.Stamina.CanSprint(true), "Releasing Shift did not re-arm sprint");
            report.AppendLine("PASS: normalized diagonal speed; 8s run drains stamina; delayed 5s recovery; no upward jump.");
            At(new Vector3(-4.32f, .015f, -4));
            for (int i = 0; i < 100; i++) Move(Vector2.right, false, .02f);
            Check(player.transform.position.x > -4.66f, "Player passed through classroom side wall");
            report.AppendLine("PASS: classroom wall blocks movement.");

            At(stand);
            var pickup = GameObject.Find("Flashlight_Pickup_TEST").GetComponent<WorldInteractable>();
            player.view.transform.LookAt(pickup.transform.position);
            Physics.SyncTransforms();
            Capture(player.view, "Minh_PickupAim.png");
            var aimed = player.GetInteractionTarget();
            Physics.Raycast(player.view.transform.position, player.view.transform.forward, out var aimedHit, player.interactionDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            Check(aimed == pickup, "Flashlight cannot be targeted: hit=" + (aimedHit.collider ? aimedHit.collider.name : "none") + " at=" + aimedHit.point + " eye=" + player.view.transform.position + " item=" + pickup.transform.position);
            pickup.available = false;
            Check(player.GetInteractionTarget() == null && !pickup.TryInteract(player), "Disabled pickup accepted E");
            pickup.available = true;
            float reach = player.interactionDistance; player.interactionDistance = .1f;
            Check(player.GetInteractionTarget() == null, "Interaction ignored distance limit");
            player.interactionDistance = reach;
            var blocker = GameObject.CreatePrimitive(PrimitiveType.Cube);
            blocker.transform.position = Vector3.Lerp(player.view.transform.position, pickup.transform.position, .5f);
            blocker.transform.localScale = Vector3.one * .22f; Physics.SyncTransforms();
            Check(player.GetInteractionTarget() == null, "Interaction passed through a blocker");
            UnityEngine.Object.DestroyImmediate(blocker); Physics.SyncTransforms();
            Check(pickup.TryInteract(player) && player.Inventory.Contains("flashlight"), "Pickup did not enter inventory");
            Check(!pickup.gameObject.activeSelf && !pickup.TryInteract(player), "Pickup could be collected twice");
            player.UsePrimaryAction(); Check(player.flashlight.enabled, "Primary click did not enable owned flashlight");
            player.UsePrimaryAction(); Check(!player.flashlight.enabled, "Second click did not disable flashlight");
            report.AppendLine("PASS: E availability/range/occlusion; one-time pickup; inventory ownership; left-click flashlight on/off.");

            var wallSwitch = GameObject.Find("Classroom_LightSwitch").GetComponent<WorldInteractable>();
            At(new Vector3(-4.1f, .015f, -10.6f));
            player.view.transform.LookAt(wallSwitch.transform.position); Physics.SyncTransforms();
            Check(player.GetInteractionTarget() == wallSwitch, "Classroom switch cannot be targeted");
            wallSwitch.TryInteract(player); Check(wallSwitch.controlledLights.All(l => !l.enabled), "Switch did not turn off all lights");
            wallSwitch.TryInteract(player); Check(wallSwitch.controlledLights.All(l => l.enabled), "Switch did not turn lights back on");
            report.AppendLine("PASS: E toggles six classroom lights both ways.");
            At(stand); player.view.transform.localRotation = Quaternion.identity;
            Capture(player.view, "Minh_Standing.png");
            CheckCrouchAndStaminaHud(player, report);
            File.WriteAllText("Temp/MinhGameplayChecks.complete.txt", report.ToString());
            Debug.Log("MINH_GAMEPLAY_CHECKS_OK\n" + report);
        }
        catch (Exception e)
        {
            File.WriteAllText("Temp/MinhGameplayChecks.error.txt", report + "\n" + e);
            Debug.LogException(e);
        }
        finally { EditorApplication.isPlaying = false; }
    }

    static void CheckCrouchAndStaminaHud(MinhPlayerController player, StringBuilder report)
    {
        var flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var motor = player.GetComponent<CharacterController>();
        var eye = typeof(MinhPlayerController).GetMethod("UpdateEyeHeight", flags);
        var move = typeof(MinhPlayerController).GetMethod("MovePlayer", flags);
        var hud = typeof(MinhPlayerController).GetMethod("UpdateStaminaVisibility", flags);
        var alpha = typeof(MinhPlayerController).GetField("staminaBarAlpha", flags);
        var idle = typeof(MinhPlayerController).GetField("staminaFullIdle", flags);
        void Hud(bool held, float seconds) => hud.Invoke(player, new object[] { held, seconds });
        void At(Vector3 position)
        {
            motor.enabled = false; player.transform.position = position; motor.enabled = true; Physics.SyncTransforms();
        }
        At(new Vector3(0, .015f, -10.3f));
        var feet = player.transform.position;
        Check(player.SetCrouched(true), "Crouch did not activate");
        eye.Invoke(player, new object[] { 1f });
        Check(player.IsCrouched && Mathf.Abs(motor.height - .72f) < .001f &&
            Mathf.Abs(player.view.transform.localPosition.y - .52f) < .001f && player.transform.position == feet,
            "Crouch must lower the capsule/eye without moving feet");
        player.Stamina.Restore(8, false, 0);
        move.Invoke(player, new object[] { Vector2.up, true, .1f });
        Check(Vector3.ProjectOnPlane(player.transform.position - feet, Vector3.up).magnitude < .14f &&
            player.Stamina.Remaining == 8, "Crouch allowed sprinting or consumed stamina");
        var ceiling = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ceiling.transform.position = player.transform.position + Vector3.up * 1.2f;
        ceiling.transform.localScale = new Vector3(.8f, .1f, .8f); Physics.SyncTransforms();
        Check(!player.SetCrouched(false) && player.IsCrouched, "Player stood through an overhead obstacle");
        UnityEngine.Object.DestroyImmediate(ceiling); Physics.SyncTransforms();
        Check(player.SetCrouched(false) && !player.IsCrouched && Mathf.Abs(motor.height - 1.78f) < .001f,
            "Player did not stand after overhead space cleared");
        report.AppendLine("PASS: crouch eye=0.52m, capsule=0.72m; feet fixed, slow movement, no sprint; blocked stand-up waits for clearance.");

        At(new Vector3(-4.32f, .015f, -1.85f));
        player.SetCrouched(true); eye.Invoke(player, new object[] { 1f });
        player.view.transform.LookAt(new Vector3(-3.2f, .34f, -1.85f));
        Capture(player.view, "Minh_Crouch_UnderDesk.png");
        string file = Path.GetFullPath("Temp/CrouchCheck_" + Guid.NewGuid().ToString("N") + ".json");
        try
        {
            bool SaveCall(string name)
            {
                object[] args = { player, file, null };
                return (bool)typeof(MinhSaveGame).GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, args);
            }
            Check(SaveCall("TrySaveAt"), "Cannot save crouch state");
            Check(player.SetCrouched(false), "Cannot stand before restoring crouch state");
            Check(SaveCall("TryLoadAt") && player.IsCrouched && Mathf.Abs(motor.height - .72f) < .001f,
                "Save/load lost crouch state or collider height");
        }
        finally { File.Delete(file); File.Delete(file + ".bak"); File.Delete(file + ".tmp"); }
        player.SetCrouched(false); eye.Invoke(player, new object[] { 1f });
        report.AppendLine("PASS: crouched posture and collision height survive save/load.");

        player.Stamina.Restore(8, false, 0); alpha.SetValue(player, 0f); idle.SetValue(player, 0f);
        Hud(false, 3); Check((float)alpha.GetValue(player) == 0, "Full stamina appeared without Shift");
        Hud(true, .01f); Check((float)alpha.GetValue(player) == 1, "Shift did not reveal stamina");
        Hud(false, 2); Check((float)alpha.GetValue(player) == 1, "Full stamina hid before two seconds");
        Hud(false, .25f); Check(Mathf.Abs((float)alpha.GetValue(player) - .5f) < .001f, "Stamina did not fade smoothly");
        Hud(true, .01f); Check((float)alpha.GetValue(player) == 1, "Shift did not interrupt fade-out");
        player.Stamina.Restore(2, false, 0); Hud(false, 20);
        Check((float)alpha.GetValue(player) == 1, "Recovering stamina became hidden");
        player.Stamina.Restore(8, false, 0); Hud(false, 2);
        Check((float)alpha.GetValue(player) == 1, "Full stamina skipped its two-second hold");
        Hud(false, .5f); Check((float)alpha.GetValue(player) == 0, "Stamina did not finish fade-out");
        report.AppendLine("PASS: stamina starts hidden; Shift/recovery reveal it; full holds 2s then fades over 0.5s; Shift cancels fading.");
    }

    static void Capture(Camera camera, string name)
    {
        var prior = RenderTexture.active;
        var previousTarget = camera.targetTexture;
        var target = new RenderTexture(1280, 720, 24);
        var texture = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        try
        {
            camera.targetTexture = target; camera.Render(); camera.Render(); RenderTexture.active = target;
            texture.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); texture.Apply();
            Directory.CreateDirectory("Scene01_Review");
            File.WriteAllBytes("Scene01_Review/" + name, texture.EncodeToPNG());
        }
        finally
        {
            camera.targetTexture = previousTarget; RenderTexture.active = prior;
            target.Release(); UnityEngine.Object.DestroyImmediate(target); UnityEngine.Object.DestroyImmediate(texture);
        }
    }
}
