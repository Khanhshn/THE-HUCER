using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class ClassroomDeskLayout
{
    const string Marker = "09_TeacherSide_PairedDesks";
    static ClassroomDeskLayout() { EditorApplication.delayCall += Requested; }

    static void Requested()
    {
        if (!File.Exists("Temp/DeskPairLayout.request")) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorApplication.delayCall += Requested;
            return;
        }
        File.Delete("Temp/DeskPairLayout.request");
        try
        {
            PairDesks();
            if (File.Exists("Temp/MinhGameplayChecks.request"))
                EditorApplication.delayCall += () => EditorApplication.isPlaying = true;
        }
        catch (Exception e) { File.WriteAllText("Temp/DeskPairLayout.error.txt", e.ToString()); Debug.LogException(e); }
    }

    [MenuItem("The Hucer/Scene 1/Pair teacher-side front desks")]
    public static void PairDesks()
    {
        var scene = SceneManager.GetSceneByPath("Assets/Scenes/Scene01_H1_506.unity");
        Require(scene.IsValid() && scene.isLoaded && !EditorApplication.isPlaying, "Open scene 1 in Edit Mode");
        Require(!scene.GetRootGameObjects().Any(o => o.name == Marker), "Desk pairs already applied; edit their transforms directly");
        var env = scene.GetRootGameObjects().Single(o => o.name == "01_H1_Room506_ExistingModel");
        var transforms = env.GetComponentsInChildren<Transform>();
        var origin = transforms.Single(t => t.name == "Anchor_Origin").position;
        var x = transforms.Single(t => t.name == "Anchor_X").position - origin;
        var forward = transforms.Single(t => t.name == "Anchor_Y").position - origin;
        var up = transforms.Single(t => t.name == "Anchor_Z").position - origin;
        Vector3 P(float a, float b, float c) => origin + x * a + forward * b + up * c;
        var meshes = env.GetComponentsInChildren<MeshFilter>();
        MeshFilter[] Parts(int row, int col) => meshes.Where(m => m.name.Contains("_Desk_R" + row + "_C" + col + "_")).ToArray();
        for (int col = 1; col <= 2; col++)
            Require(Parts(6, col).Length >= 2 && Parts(5, col).Length >= 2, "Missing front desk meshes");
        File.Copy(scene.path, "Temp/Scene01_before_paired_desks.unity", true);
        Undo.IncrementCurrentGroup();
        int undo = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Pair the first two teacher-side desk rows");
        try
        {
            var report = new StringBuilder();
            for (int col = 1; col <= 2; col++)
            {
                var front = Parts(6, col); var rear = Parts(5, col);
                Undo.RecordObjects(front.Concat(rear).Select(m => m.transform).ToArray(), "Pair desks");
                var pivot = P(col == 1 ? -5.4f : -3f, 8.75f, 0);
                var rotation = Quaternion.AngleAxis(180, up);
                foreach (var part in front)
                {
                    part.transform.position = pivot + rotation * (part.transform.position - pivot);
                    part.transform.rotation = rotation * part.transform.rotation;
                }
                // Each top is 0.45m deep: the two centers must be 0.45m apart.
                foreach (var part in rear) part.transform.position += forward * .93f;
                var frontEdge = TopRange(front, 8.75f, origin, forward, up);
                var rearEdge = TopRange(rear, 8.30f, origin, forward, up);
                float gap = Mathf.Abs(frontEdge.x - rearEdge.y);
                Require(gap < .002f, "Paired tabletops do not meet: " + gap + "m");
                report.AppendLine("PASS: teacher-side column " + col + ", rows 1/2 face each other; top seam gap=" + gap.ToString("F5") + "m.");
            }
            var marker = new GameObject(Marker);
            if (marker.scene != scene) SceneManager.MoveGameObjectToScene(marker, scene);
            Undo.RegisterCreatedObjectUndo(marker, "Mark paired desks");
            Physics.SyncTransforms();
            SceneManager.SetActiveScene(scene);
            var cameraObject = new GameObject("Review_Paired_Desks");
            try
            {
                cameraObject.transform.position = P(-.8f, 10.6f, 2.3f);
                cameraObject.transform.LookAt(P(-4.2f, 8.5f, .62f));
                var camera = cameraObject.AddComponent<Camera>(); camera.enabled = false;
                camera.fieldOfView = 62; camera.nearClipPlane = .04f; camera.farClipPlane = 100;
                Scene01Builder.CaptureReview();
            }
            finally { UnityEngine.Object.DestroyImmediate(cameraObject); }
            EditorSceneManager.SaveScene(scene);
            Undo.CollapseUndoOperations(undo);
            File.WriteAllText("Temp/DeskPairLayout.complete.txt", report.ToString());
            Debug.Log("DESK_PAIR_LAYOUT_OK\n" + report);
        }
        catch { Undo.RevertAllDownToGroup(undo); throw; }
    }

    static Vector2 TopRange(MeshFilter[] parts, float center, Vector3 origin, Vector3 forward, Vector3 up)
    {
        var points = parts.SelectMany(part => part.sharedMesh.vertices.Select(v => part.transform.TransformPoint(v) - origin))
            .Where(p => Vector3.Dot(p, up) > .735f && Vector3.Dot(p, up) < .785f &&
                Mathf.Abs(Vector3.Dot(p, forward) - center) < .24f).Select(p => Vector3.Dot(p, forward)).ToArray();
        Require(points.Length >= 8, "Missing tabletop vertices for layout validation");
        return new Vector2(points.Min(), points.Max());
    }

    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
