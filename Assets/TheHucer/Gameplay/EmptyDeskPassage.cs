using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

// Empty benches allow passage through collision changes only; visible meshes never move.
public sealed class EmptyDeskPassage : MonoBehaviour
{
    public MinhPlayerController player;
    public Transform environment, mapOrigin, mapY;
    public CapsuleCollider[] people = new CapsuleCollider[0];
    public int OpenDeskCount => desks.Count(d => d.open);
    sealed class Part { public MeshCollider collider; public Mesh original, passage; public bool enabled; }
    sealed class Desk { public Part[] parts; public Vector3 seat, back; public bool open; }
    readonly List<Desk> desks = new List<Desk>();
    float nextCheck;
    void Start()
    {
        Vector3 forward = (mapY.position - mapOrigin.position).normalized;
        var groups = environment.GetComponentsInChildren<MeshFilter>()
            .Select(f => new { filter = f, match = Regex.Match(f.name, @"_Desk_R\d+_C\d+") })
            .Where(pair => pair.match.Success).GroupBy(pair => pair.match.Value);
        foreach (var group in groups)
        {
            var filters = group.Select(pair => pair.filter).ToArray();
            var points = filters.SelectMany(f => f.sharedMesh.vertices.Select(f.transform.TransformPoint)).ToArray();
            // Only the upper face of the desktop (0.7825 m). Backrest vertices at
            // 0.749 and 0.765 m would shift the cut and leave a lip on the empty bench.
            var tops = filters.Where(f => f.GetComponent<Renderer>().sharedMaterials.Any(m => m && (m.name.Contains("WornWood") || m.name.Contains("DeskVarnish"))))
                .SelectMany(f => f.sharedMesh.vertices.Select(f.transform.TransformPoint))
                .Where(v => v.y - mapOrigin.position.y > .775f && v.y - mapOrigin.position.y < .785f).ToArray();
            var seats = points.Where(v => v.y - mapOrigin.position.y > .42f && v.y - mapOrigin.position.y < .49f).ToArray();
            if (tops.Length == 0 || seats.Length == 0) continue;
            Vector3 top = (new Vector3(tops.Min(v => v.x), 0, tops.Min(v => v.z)) + new Vector3(tops.Max(v => v.x), 0, tops.Max(v => v.z))) / 2;
            Vector3 seat = seats.Aggregate(Vector3.zero, (a, b) => a + b) / seats.Length;
            Vector3 back = Vector3.Dot(seat - top, forward) < 0 ? -forward : forward;
            seat = top + back * .57f;
            var parts = new List<Part>();
            foreach (var filter in filters)
            {
                var collider = filter.GetComponent<MeshCollider>();
                if (!collider || !collider.sharedMesh) continue;
                var mesh = collider.sharedMesh;
                var vertices = mesh.vertices;
                var triangles = mesh.triangles;
                var kept = new List<int>();
                // Keep the desk top and legs; the empty seat/back must not block a narrow gap.
                bool InDesk(int i) => Vector3.Dot(filter.transform.TransformPoint(vertices[i]) - top, back) <= .28f;
                for (int i = 0; i < triangles.Length; i += 3)
                    if (InDesk(triangles[i]) && InDesk(triangles[i+1]) && InDesk(triangles[i+2]))
                    { kept.Add(triangles[i]); kept.Add(triangles[i+1]); kept.Add(triangles[i+2]); }
                Mesh passage = null;
                if (kept.Count > 0)
                {
                    passage = Instantiate(mesh); passage.name = mesh.name + "_EmptySeatCollision";
                    passage.triangles = kept.ToArray(); passage.RecalculateBounds();
                }
                parts.Add(new Part { collider = collider, original = mesh, passage = passage, enabled = collider.enabled });
            }
            desks.Add(new Desk { parts = parts.ToArray(), seat = seat, back = back });
        }
        Refresh();
    }
    void Update() { if (Time.time >= nextCheck) { Refresh(); nextCheck = Time.time + .2f; } }
    public void Refresh()
    {
        bool changed = false;
        foreach (var desk in desks)
        {
            Vector3 side = Vector3.Cross(Vector3.up, desk.back);
            bool AtSeat(Vector3 position) => Mathf.Abs(Vector3.Dot(position - desk.seat, side)) < 1.25f &&
                Mathf.Abs(Vector3.Dot(position - desk.seat, desk.back)) < .42f && Mathf.Abs(position.y - mapOrigin.position.y) < 1;
            bool occupied = (player.Seated && AtSeat(player.transform.position)) ||
                people.Any(c => c && c.enabled && c.gameObject.activeInHierarchy && AtSeat(c.transform.position));
            bool open = !occupied;
            if (desk.open == open) continue;
            desk.open = open;
            changed = true;
            foreach (var part in desk.parts)
            {
                part.collider.sharedMesh = open ? part.passage : part.original;
                part.collider.enabled = part.enabled && (!open || part.passage != null);
            }
        }
        if (changed) Physics.SyncTransforms();
    }
    void OnDestroy()
    {
        foreach (var part in desks.SelectMany(d => d.parts))
        {
            if (part.collider) { part.collider.sharedMesh = part.original; part.collider.enabled = part.enabled; }
            if (part.passage) Destroy(part.passage);
        }
    }
}
