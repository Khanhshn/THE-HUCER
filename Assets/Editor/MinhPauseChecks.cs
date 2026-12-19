using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

[InitializeOnLoad]
public static class MinhPauseChecks
{
    const string Request = "Temp/MinhPauseChecks.request";
    static readonly StringBuilder report = new StringBuilder();
    static string temporaryDirectory;
    static MinhPlayerController player;
    static float originalTimeScale;
    static bool originalAudioPause;

    static MinhPauseChecks()
    {
        EditorApplication.delayCall += BeginRequested;
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.EnteredPlayMode && File.Exists(Request))
            {
                File.Delete(Request);
                EditorApplication.delayCall += Run;
            }
        };
    }

    static void BeginRequested()
    {
        if (!File.Exists(Request)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += BeginRequested;
            return;
        }
        if (!EditorApplication.isPlayingOrWillChangePlaymode) EditorApplication.isPlaying = true;
    }

    [MenuItem("The Hucer/Player/Check pause menu")]
    public static void RequestChecks()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode first");
        File.WriteAllText(Request, "");
        BeginRequested();
    }

    static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    static bool SaveOrLoad(string method, string path)
    {
        var call = typeof(MinhSaveGame).GetMethod(method, BindingFlags.Static | BindingFlags.NonPublic);
        object[] args = { player, path, null };
        return (bool)call.Invoke(null, args);
    }

    static void Run()
    {
        originalTimeScale = Time.timeScale; originalAudioPause = AudioListener.pause;
        report.Clear(); File.Delete("Temp/MinhPauseChecks.error.txt");
        File.Delete("Temp/MinhPauseChecks.complete.txt");
        temporaryDirectory = Path.GetFullPath("Temp/PauseSaveCheck_" + Guid.NewGuid().ToString("N"));
        try
        {
            player = UnityEngine.Object.FindFirstObjectByType<MinhPlayerController>();
            Check(player, "Missing Minh player");
            var gameView = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
            if (gameView != null) EditorWindow.GetWindow(gameView).Focus();
            player.GameplayInputEnabled = false;
            var items = UnityEngine.Object.FindObjectsByType<WorldInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var pickup = items.Single(item => item.name == "Flashlight_Pickup_TEST");
            var lights = items.Single(item => item.action == WorldInteractable.Interaction.LightSwitch);
            Time.timeScale = .6f; AudioListener.pause = false;
            Vector3 before = player.transform.position;
            float stamina = player.Stamina.Remaining;
            bool beam = player.flashlight.enabled;
            int primaryCalls = 0;
            player.onPrimaryAction.AddListener(() => primaryCalls++);
            var originalKeyboard = Keyboard.current;
            var testKeyboard = InputSystem.AddDevice<Keyboard>();
            var update = typeof(MinhPlayerController).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic);
            try
            {
                void Escape(bool pressed)
                {
                    testKeyboard.MakeCurrent();
                    InputSystem.QueueStateEvent(testKeyboard, pressed ? new KeyboardState(Key.Escape) : new KeyboardState());
                    InputSystem.Update(); update.Invoke(player, null);
                }
                Escape(true);
                Check(player.IsPaused, "Esc key did not open pause");
                Escape(false); Escape(true);
                Check(!player.IsPaused && Mathf.Approximately(Time.timeScale, .6f), "Esc key did not close pause");
                Escape(false); Escape(true);
                Check(player.IsPaused, "Esc key could not reopen pause");
            }
            finally
            {
                InputSystem.RemoveDevice(testKeyboard);
                if (originalKeyboard != null && originalKeyboard.added) originalKeyboard.MakeCurrent();
            }
            player.SetPaused(true);
            var backgroundField = typeof(MinhPlayerController).GetField("pauseBackground", BindingFlags.Instance | BindingFlags.NonPublic);
            var background = backgroundField.GetValue(player) as Texture2D;
            Check(background && background.width > 0 && background.height > 0, "Pause must capture the current gameplay frame");
            player.SetPaused(true);
            Check(backgroundField.GetValue(player) == background, "Repeated pause replaced the frozen frame");
            Check(player.IsPaused && Time.timeScale == 0 && AudioListener.pause, "Pause must stop time and audio");
            Check(Cursor.lockState == CursorLockMode.None && Cursor.visible, "Pause must release the mouse");
            typeof(MinhPlayerController).GetMethod("MovePlayer", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(player, new object[] { Vector2.up, true, 1f });
            player.UsePrimaryAction();
            Check(player.transform.position == before && player.Stamina.Remaining == stamina, "Player moved or spent stamina while paused");
            Check(player.flashlight.enabled == beam && primaryCalls == 0 && player.GetInteractionTarget() == null &&
                !pickup.TryInteract(player) && !player.StandUp(), "Gameplay actions leaked through the pause menu");
            report.AppendLine("PASS: Esc opens/closes pause through Input System; time/audio, movement, stamina and interactions stop; cursor is free.");
            player.SetPaused(false);
            Check(backgroundField.GetValue(player) == null, "Resume did not release the frozen frame");
            Check(Mathf.Approximately(Time.timeScale, .6f) && !AudioListener.pause, "Resume failed to restore the prior time/audio state");
            report.AppendLine("PASS: frozen gameplay background is captured once and released on resume; prior time/audio restored.");
            if (player.Seated) Check(player.StandUp(), "Cannot stand for save test");
            pickup.gameObject.SetActive(true); pickup.available = true;
            Check(pickup.TryInteract(player), "Cannot prepare collected pickup state");
            lights.SetLights(false); player.flashlight.enabled = true;
            player.Stamina.Restore(3.25f, true, .7f);
            player.view.transform.localRotation = Quaternion.Euler(13, 0, 0);
            player.SetPaused(true);
            Directory.CreateDirectory(temporaryDirectory);
            string path = Path.Combine(temporaryDirectory, "save.json");
            var position = player.transform.position;
            var eye = player.view.transform.localPosition;
            int inventoryCount = player.Inventory.Count;
            Check(SaveOrLoad("TrySaveAt", path) && File.Exists(path), "Save did not produce a file");
            player.transform.position += Vector3.right * .05f;
            player.Collect("pause_check_extra"); player.Stamina.Restore(8, false, 0);
            pickup.gameObject.SetActive(true); pickup.available = true;
            lights.SetLights(true); player.flashlight.enabled = false;
            player.view.transform.localRotation = Quaternion.Euler(-20, 0, 0);
            Check(SaveOrLoad("TryLoadAt", path), "Saved file could not load");
            Check(Vector3.Distance(player.transform.position, position) < .001f && player.view.transform.localPosition == eye &&
                Mathf.Abs(Mathf.DeltaAngle(player.view.transform.localEulerAngles.x, 13)) < .01f, "Pose/camera did not round-trip");
            Check(player.Inventory.Count == inventoryCount && !pickup.gameObject.activeSelf && !pickup.available &&
                player.flashlight.enabled && lights.controlledLights.All(light => !light.enabled), "Inventory or world states did not round-trip");
            Check(player.Stamina.Remaining == 3.25f && player.Stamina.Exhausted && player.Stamina.RecoveryDelay == .7f &&
                player.IsPaused && Time.timeScale == 0, "Stamina or pause state did not round-trip");
            report.AppendLine("PASS: save/load preserves pose, camera, stamina/delay, inventory, pickup, flashlight and switch state.");
            Check(SaveOrLoad("TrySaveAt", path) && File.Exists(path + ".bak"), "Second save did not preserve a backup");
            string valid = File.ReadAllText(path);
            Directory.CreateDirectory(path + ".tmp");
            Check(!SaveOrLoad("TrySaveAt", path) && File.ReadAllText(path) == valid, "Failed write damaged the existing save");
            Directory.Delete(path + ".tmp");
            File.WriteAllText(path, "broken json");
            Check(SaveOrLoad("TryLoadAt", path), "Corrupt main save did not fall back to backup");
            string wrongScene = Path.Combine(temporaryDirectory, "wrong-scene.json");
            File.WriteAllText(wrongScene, valid.Replace(player.gameObject.scene.name, "DifferentScene"));
            Check(!SaveOrLoad("TryLoadAt", wrongScene) && player.transform.position == position, "Wrong-scene save was applied");
            report.AppendLine("PASS: backup/atomic replacement, failed-write preservation, corrupt-file recovery and scene validation.");
            string existingSave = File.Exists(MinhSaveGame.SavePath) ? File.ReadAllText(MinhSaveGame.SavePath) : null;
            var duplicate = new GameObject(pickup.name); duplicate.transform.SetParent(pickup.transform.parent);
            duplicate.AddComponent<WorldInteractable>();
            player.SaveAndQuit();
            Check(player.IsPaused && EditorApplication.isPlaying && Time.timeScale == 0, "Failed save must keep the game paused, without quitting");
            Check((File.Exists(MinhSaveGame.SavePath) ? File.ReadAllText(MinhSaveGame.SavePath) : null) == existingSave, "Checks changed the player's real save");
            UnityEngine.Object.DestroyImmediate(duplicate);
            // Clear the intentional save error before taking the menu preview.
            player.SetPaused(false); lights.SetLights(true); player.SetPaused(true);
            report.AppendLine("PASS: save failure keeps the game open; real player save remains untouched.");
            CaptureAndFinish();
        }
        catch (Exception e) { Fail(e); }
    }

    static void CaptureAndFinish()
    {
        var gameView = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
        if (gameView != null) EditorWindow.GetWindow(gameView).Focus();
        Directory.CreateDirectory("Scene01_Review");
        string screenshot = Path.GetFullPath("Scene01_Review/Minh_PauseMenu.png");
        double start = EditorApplication.timeSinceStartup;
        bool captured = false;
        void Poll()
        {
            try
            {
                if (!captured && EditorApplication.timeSinceStartup - start > .5)
                {
                    ScreenCapture.CaptureScreenshot(screenshot); captured = true;
                }
                if (EditorApplication.timeSinceStartup - start < 1.5) return;
                EditorApplication.update -= Poll;
                File.WriteAllText("Temp/MinhPauseChecks.complete.txt", report.ToString());
                Debug.Log("MINH_PAUSE_CHECKS_OK\n" + report);
                Finish();
            }
            catch (Exception e) { EditorApplication.update -= Poll; Fail(e); }
        }
        EditorApplication.update += Poll;
    }

    static void Fail(Exception error)
    {
        File.WriteAllText("Temp/MinhPauseChecks.error.txt", report + "\n" + error);
        Debug.LogException(error); Finish();
    }

    static void Finish()
    {
        if (player && player.IsPaused) player.SetPaused(false);
        Time.timeScale = originalTimeScale; AudioListener.pause = originalAudioPause;
        if (Directory.Exists(temporaryDirectory))
        {
            foreach (var file in Directory.GetFiles(temporaryDirectory)) File.Delete(file);
            var blockedWrite = Path.Combine(temporaryDirectory, "save.json.tmp");
            if (Directory.Exists(blockedWrite)) Directory.Delete(blockedWrite);
            Directory.Delete(temporaryDirectory);
        }
        EditorApplication.isPlaying = false;
    }
}
