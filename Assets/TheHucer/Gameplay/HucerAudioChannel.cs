using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public sealed class HucerAudioChannel : MonoBehaviour
{
    public bool music;
    public float baseVolume=1;
    AudioSource source;
    void Awake() { source=GetComponent<AudioSource>();baseVolume=source.volume; }
    void OnEnable() => Apply();
    public void Apply()
    {
        if(!source) source=GetComponent<AudioSource>();
        source.volume=baseVolume*(music?HucerSettings.Music:HucerSettings.Effects);
    }
}
