using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class MinhPlayerSetup
{
    const string ScenePath = "Assets/Scenes/Scene01_H1_506.unity";
    const string Request = "Temp/MinhPlayerSetup.request";

    static MinhPlayerSetup() { EditorApplication.delayCall += RequestedSetup; }

    static void RequestedSetup()
    {
        if (!File.Exists(Request)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorApplication.delayCall += RequestedSetup;
            return;
        }
        File.Delete(Request);
        try
        {
            if (UnityEngine.Object.FindFirstObjectByType<MinhPlayerController>() == null) Configure();
            else
            {
                var toggle = GameObject.Find("Classroom_LightSwitch").GetComponent<WorldInteractable>();
                toggle.lightFixtures = GameObject.Find("01_H1_Room506_ExistingModel").GetComponentsInChildren<Renderer>()
                    .Where(r => r.name.Contains("Classroom_SMALL_") && r.sharedMaterial.name.EndsWith("M_F6_CeilingLED")).ToArray();
                Require(toggle.lightFixtures.Length == 1, "Expected the classroom LED mesh batch");
                var player = UnityEngine.Object.FindFirstObjectByType<MinhPlayerController>();
                player.gameObject.layer = LayerMask.NameToLayer("Ignore Raycast");
                EnsureCorridorBounds(player.transform.parent);
                EditorSceneManager.SaveScene(toggle.gameObject.scene);
            }
            if (File.Exists("Temp/MinhGameplayChecks.request"))
                EditorApplication.delayCall += () => EditorApplication.isPlaying = true;
        }
        catch (Exception e) { File.WriteAllText("Temp/MinhPlayerSetup.error.txt", e.ToString()); Debug.LogException(e); }
    }

    [MenuItem("The Hucer/Player/Configure Minh in scene 1")]
    public static void Configure()
    {
        var scene = SceneManager.GetSceneByPath(ScenePath);
        Require(scene.IsValid() && scene.isLoaded && !EditorApplication.isPlaying, "Open scene 1 in Edit Mode");
        Require(!scene.GetRootGameObjects().Any(o => o.name == "08_Minh_Gameplay"), "Player already configured; edit it directly");
        CheckStamina();
        var environment = scene.GetRootGameObjects().Single(o => o.name == "01_H1_Room506_ExistingModel");
        var o = Find(environment.transform, "Anchor_Origin").position;
        var x = Find(environment.transform, "Anchor_X").position - o;
        var y = Find(environment.transform, "Anchor_Y").position - o;
        var z = Find(environment.transform, "Anchor_Z").position - o;
        Vector3 P(float a, float b, float c) => o + x * a + y * b + z * c;
        var cast = scene.GetRootGameObjects().Single(r => r.name == "03_Characters_StaticBlocking");
        var minh = Find(cast.transform, "MINH");
        File.Copy(ScenePath, "Temp/Scene01_before_player.unity", true);
        SceneManager.SetActiveScene(scene);
        var root = new GameObject("08_Minh_Gameplay");
        try
        {
            var stand = new GameObject("Minh_StandPoint").transform;
            stand.SetParent(root.transform); stand.position = P(4.32f, 1.28f, .015f);
            var actor = new GameObject("Minh_Player");
            actor.transform.SetParent(root.transform);
            actor.layer = LayerMask.NameToLayer("Ignore Raycast");
            actor.transform.position = P(3.2f, 1.28f, 0);
            actor.transform.rotation = Quaternion.LookRotation(y, Vector3.up);
            var motor = actor.AddComponent<CharacterController>();
            motor.height = 1.78f; motor.radius = .25f; motor.center = Vector3.up * .89f;
            motor.skinWidth = .025f; motor.stepOffset = .16f; motor.slopeLimit = 45;
            motor.minMoveDistance = 0; motor.enabled = false;
            var cameraObject = new GameObject("Minh_FirstPerson_Camera");
            cameraObject.transform.SetParent(actor.transform);
            cameraObject.transform.position = Find(minh, "Head").position + Vector3.up * .16f + y * .04f;
            cameraObject.transform.localRotation = Quaternion.identity;
            var camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 70; camera.nearClipPlane = .035f; camera.farClipPlane = 100;
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.025f, .038f, .075f);
            camera.enabled = false;
            cameraObject.AddComponent<AudioListener>().enabled = false;
            var torch = new GameObject("Flashlight_Beam");
            torch.transform.SetParent(cameraObject.transform);
            torch.transform.localPosition = new Vector3(.12f, -.1f, .18f);
            torch.transform.localRotation = Quaternion.identity;
            var beam = torch.AddComponent<Light>();
            beam.type = LightType.Spot; beam.range = 18; beam.intensity = 7;
            beam.spotAngle = 54; beam.innerSpotAngle = 30;
            beam.color = new Color(1, .95f, .84f); beam.shadows = LightShadows.Soft; beam.enabled = false;
            var player = actor.AddComponent<MinhPlayerController>();
            player.view = camera; player.standPoint = stand; player.flashlight = beam;
            player.hiddenBody = minh.GetComponentsInChildren<Renderer>();

            // Colliders for people are separate from their posed, scaled FBX transforms.
            var obstacles = new GameObject("NPC_Collisions").transform;
            obstacles.SetParent(root.transform);
            var people = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<SkinnedMeshRenderer>());
            foreach (var skin in people)
            {
                if (player.hiddenBody.Contains(skin)) continue;
                var hip = skin.bones.First(b => b.name == "Hips");
                var obstacle = new GameObject("Collision_" + skin.transform.root.name);
                obstacle.transform.SetParent(obstacles);
                obstacle.transform.position = new Vector3(hip.position.x, 0, hip.position.z);
                var capsule = obstacle.AddComponent<CapsuleCollider>();
                bool teacher = skin.name.StartsWith("AN_");
                capsule.height = teacher ? 1.78f : 1.37f;
                capsule.radius = teacher ? .36f : .27f;
                capsule.center = Vector3.up * capsule.height / 2;
            }

            var pickup = new GameObject("Flashlight_Pickup_TEST");
            pickup.transform.SetParent(root.transform); pickup.transform.position = P(3.65f, 1.8f, .846f);
            var dark = AssetDatabase.LoadAssetAtPath<Material>("Assets/TheHucer/Scene01/Materials/H1_Room506__M_F6_DarkSteel.mat");
            var pale = AssetDatabase.LoadAssetAtPath<Material>("Assets/TheHucer/Scene01/Materials/H1_Room506__M_F6_WarmWhitePVC.mat");
            Part("Body", pickup.transform, Vector3.zero, new Vector3(.045f, .045f, .20f), dark);
            Part("Lens", pickup.transform, y * .11f, new Vector3(.055f, .055f, .025f), pale);
            var item = pickup.AddComponent<WorldInteractable>();
            item.action = WorldInteractable.Interaction.Pickup; item.itemId = "flashlight"; item.displayName = "Nhặt đèn pin";

            // An invisible hit box covers the pair of switches already in the H1 model.
            var wallSwitch = new GameObject("Classroom_LightSwitch");
            wallSwitch.transform.SetParent(root.transform); wallSwitch.transform.position = P(4, 11.68f, 1.32f);
            wallSwitch.AddComponent<BoxCollider>().size = new Vector3(.38f, .20f, .11f);
            var toggle = wallSwitch.AddComponent<WorldInteractable>();
            toggle.action = WorldInteractable.Interaction.LightSwitch; toggle.displayName = "Bật / tắt đèn lớp";
            toggle.controlledLights = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Light>()).Where(l => l.name == "Ceiling_LED").ToArray();
            toggle.lightFixtures = environment.GetComponentsInChildren<Renderer>().Where(r => r.name.Contains("Classroom_SMALL_") && r.sharedMaterial.name.EndsWith("M_F6_CeilingLED")).ToArray();
            Require(toggle.controlledLights.Length == 6, "Expected six classroom lights");
            Require(toggle.lightFixtures.Length == 1, "Expected the classroom LED mesh batch");
            EnsureCorridorBounds(root.transform);
            Physics.SyncTransforms();
            Require(!Physics.CheckCapsule(stand.position + Vector3.up * .29f, stand.position + Vector3.up * 1.53f, .25f, ~0, QueryTriggerInteraction.Ignore), "Stand point is obstructed");
            Require(obstacles.childCount == 36, "Expected collisions for 34 NPCs, Nam and An");
            Require(scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<SkinnedMeshRenderer>()).Count() == 37, "Story/NPC meshes changed");
            Undo.RegisterCreatedObjectUndo(root, "Configure Minh first person");
            EditorSceneManager.SaveScene(scene);
            File.WriteAllText("Temp/MinhPlayerSetup.complete.txt", "Seated first-person Minh; E stand; WASD; Shift 8s; 1s delay + 5s recovery; test flashlight pickup + light switch. Inventory HUD deferred.");
            Debug.Log("MINH_PLAYER_SETUP_OK");
        }
        catch { UnityEngine.Object.DestroyImmediate(root); throw; }
    }

    static void EnsureCorridorBounds(Transform root)
    {
        if (root.Find("Corridor_Boundaries")) return;
        var environment = GameObject.Find("01_H1_Room506_ExistingModel").transform;
        var origin = Find(environment, "Anchor_Origin").position;
        var x = Find(environment, "Anchor_X").position - origin;
        var y = Find(environment, "Anchor_Y").position - origin;
        var z = Find(environment, "Anchor_Z").position - origin;
        var bounds = new GameObject("Corridor_Boundaries").transform; bounds.SetParent(root);
        // shortcut: only the room/corridor slice exists; remove end barriers when the full floor is imported.
        foreach (float end in new[] { -.08f, 12.08f })
        {
            var wall = new GameObject("Unbuilt_Corridor_End"); wall.transform.SetParent(bounds);
            wall.transform.position = origin + x * 6.4f + y * end + z * 1.72f;
            wall.AddComponent<BoxCollider>().size = new Vector3(2.8f, 3.44f, .16f);
        }
    }

    static void Part(string name, Transform parent, Vector3 at, Vector3 size, Material material)
    {
        var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
        part.name = name; part.transform.SetParent(parent); part.transform.localPosition = at;
        part.transform.localScale = size; part.GetComponent<Renderer>().sharedMaterial = material;
    }

    static Transform Find(Transform parent, string name) => parent.GetComponentsInChildren<Transform>().Single(t => t.name == name);
    static void Require(bool value, string message) { if (!value) throw new InvalidOperationException(message); }

    [MenuItem("The Hucer/Player/Check stamina")]
    public static void CheckStamina()
    {
        var stamina = new SprintStamina();
        for (int i = 0; i < 479; i++) stamina.Tick(true, true, 1f / 60);
        Require(stamina.Remaining > 0 && stamina.Remaining < .018f, "Sprint must last eight seconds");
        stamina.Tick(true, true, 1f / 60);
        Require(stamina.Remaining == 0 && stamina.Exhausted, "Sprint did not exhaust at eight seconds");
        stamina.Tick(false, true, 1);
        Require(stamina.Remaining == 0, "Recovery must wait one second");
        stamina.Tick(false, true, 5);
        Require(Mathf.Approximately(stamina.Remaining, 8) && !stamina.CanSprint(true), "Held Shift must not restart after exhaustion");
        stamina.Tick(false, false, 0);
        Require(stamina.CanSprint(true), "Releasing Shift must allow sprint again");
        var split = new SprintStamina();
        split.Tick(true, true, 4); split.Tick(false, false, 1.5f);
        Require(Mathf.Abs(split.Remaining - 4.8f) < .001f, "Recovery delay must handle frames crossing its boundary");
        split.Tick(false, false, 20); split.Tick(false, false, -1);
        Require(split.Remaining == 8, "Stamina must stay within capacity");
        File.WriteAllText("Temp/MinhStaminaChecks.txt", "PASS: eight-second exhaustion, delayed recovery, five-second refill, held-Shift exhaustion latch, frame boundary and capacity.");
        Debug.Log("MINH_STAMINA_CHECKS_OK");
    }
}
