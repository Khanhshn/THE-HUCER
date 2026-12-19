using UnityEngine;
using UnityEngine.Events;

public sealed class WorldInteractable : MonoBehaviour
{
    public enum Interaction { Pickup, LightSwitch, Custom }
    public Interaction action;
    public bool available = true;
    public string displayName = "Vật phẩm";
    public string itemId;
    public string displayNameEn;
    public string LocalizedName => !HucerSettings.English ? displayName : !string.IsNullOrEmpty(displayNameEn) ? displayNameEn :
        itemId=="flashlight" ? "Pick up flashlight" : action==Interaction.LightSwitch ? "Toggle classroom lights" : "Interact";
    public Light[] controlledLights = new Light[0];
    public Renderer[] lightFixtures = new Renderer[0];
    public UnityEvent onInteract = new UnityEvent();
    public bool CanInteract => available && isActiveAndEnabled;

    public bool TryInteract(MinhPlayerController player)
    {
        if (!CanInteract || player == null || player.IsPaused || player.InventoryOpen || HucerMainMenu.Visible ||
            !player.GameplayInputEnabled || player.CinematicActive) return false;
        if (player.Search && action==Interaction.Custom && itemId!=null && itemId.StartsWith("c6_"))
            return player.Search.Interact(this);
        if (action == Interaction.Pickup)
        {
            if (player.Search && !player.Search.CanTake(itemId)) return false;
            if (!player.Collect(itemId)) return false;
            if (player.Search) player.Search.Taken(itemId);
            available = false;
            onInteract.Invoke();
            gameObject.SetActive(false);
        }
        else if (action == Interaction.LightSwitch)
        {
            Light first = System.Array.Find(controlledLights, light => light != null);
            if (first == null) return false;
            bool turnOn = !first.enabled;
            SetLights(turnOn);
            onInteract.Invoke();
        }
        else onInteract.Invoke();
        return true;
    }

    public void SetLights(bool turnOn)
    {
        foreach (var light in controlledLights) if (light) light.enabled = turnOn;
        foreach (var fixture in lightFixtures)
        {
            if (!fixture) continue;
            var properties = new MaterialPropertyBlock();
            fixture.GetPropertyBlock(properties);
            properties.SetColor("_EmissionColor", turnOn ? fixture.sharedMaterial.GetColor("_EmissionColor") : Color.black);
            fixture.SetPropertyBlock(properties);
        }
    }
}
