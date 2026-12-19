using System.Linq;
using UnityEngine;

public sealed class Scene01Door : MonoBehaviour
{
    public Scene01Story story;
    public Scene02Story nightStory;
    public string doorId;
    public Transform[] leftLeaf, rightLeaf;
    public Vector3 leftPivot, rightPivot, outward, alongWall;
    public WorldInteractable interaction;
    public bool IsOpen { get; private set; }
    Transform[] parts;
    Vector3[] closedPositions;
    Quaternion[] closedRotations;
    int leftCount;

    void Awake()
    {
        parts = leftLeaf.Concat(rightLeaf).ToArray(); leftCount = leftLeaf.Length;
        closedPositions = parts.Select(part => part.position).ToArray();
        closedRotations = parts.Select(part => part.rotation).ToArray();
        interaction.onInteract.AddListener(() => { if (story) story.RequestDoor(this); else if (nightStory) nightStory.RequestDoor(this); });
    }

    public void ApplyOpening(float amount)
    {
        amount = Mathf.Clamp01(amount);
        for (int i = 0; i < parts.Length; i++)
        {
            bool left = i < leftCount;
            var pivot = left ? leftPivot : rightPivot;
            var rotation = Quaternion.AngleAxis((left ? -68 : 68) * amount, Vector3.up);
            parts[i].SetPositionAndRotation(pivot + rotation * (closedPositions[i] - pivot), rotation * closedRotations[i]);
        }
        IsOpen = amount >= .999f;
        GetComponent<BoxCollider>().enabled = !IsOpen;
        interaction.available = amount < .001f;
    }

    public bool PlayerHasExited(Vector3 position)
    {
        var offset = position - transform.position;
        return IsOpen && Vector3.Dot(offset, outward) > .3f &&
            Mathf.Abs(Vector3.Dot(offset, alongWall)) < 1.1f && Mathf.Abs(offset.y + 1.1f) < 2;
    }
}
