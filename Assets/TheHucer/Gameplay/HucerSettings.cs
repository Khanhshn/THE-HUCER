using UnityEngine;

#if UNITY_EDITOR
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Assembly-CSharp-Editor")]
#endif

public static class HucerSettings
{
    public static bool English { get; private set; }
    public static int FrameRate { get; private set; } = 60;
    public static float Master { get; private set; } = .8f;
    public static float Music { get; private set; } = .55f;
    public static float Effects { get; private set; } = .8f;
    public static string Text(string vi, string en) => English ? en : vi;

    public static void Load()
    {
        English = PlayerPrefs.GetInt("Hucer.Language",0)==1;
        FrameRate = PlayerPrefs.GetInt("Hucer.FPS",60)==30 ? 30 : 60;
        Master = Mathf.Clamp01(PlayerPrefs.GetFloat("Hucer.Master",.8f));
        Music = Mathf.Clamp01(PlayerPrefs.GetFloat("Hucer.Music",.55f));
        Effects = Mathf.Clamp01(PlayerPrefs.GetFloat("Hucer.Effects",.8f));
        Apply();
    }
    public static void SetLanguage(bool english) { English=english; Commit(); }
    public static void SetFrameRate(int fps) { FrameRate=fps==30 ? 30 : 60; Commit(); }
    public static void SetVolumes(float master,float music,float effects)
    {
        Master=Mathf.Clamp01(master);Music=Mathf.Clamp01(music);Effects=Mathf.Clamp01(effects);
        Commit();
    }
    static void Commit()
    {
        PlayerPrefs.SetInt("Hucer.Language",English?1:0);PlayerPrefs.SetInt("Hucer.FPS",FrameRate);
        PlayerPrefs.SetFloat("Hucer.Master",Master);PlayerPrefs.SetFloat("Hucer.Music",Music);PlayerPrefs.SetFloat("Hucer.Effects",Effects);
        PlayerPrefs.Save();Apply();
    }
    public static void Apply()
    {
        QualitySettings.vSyncCount=0;Application.targetFrameRate=FrameRate;
        AudioListener.volume=Master;
        foreach(var source in Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include))
        {
            var channel=source.GetComponent<HucerAudioChannel>();
            if(!channel) channel=source.gameObject.AddComponent<HucerAudioChannel>();
            channel.Apply();
        }
    }
}
