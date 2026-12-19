using System;
using System.IO;
using UnityEngine;

// Story code captures a decision before branching, then unlocks its ending when reached.
public static class HucerEndingArchive
{
    public const int Count=6;
    [Serializable] public sealed class Entry { public string titleVi,titleEn,decisionId; }
    public static event Action<string> DecisionRestored;
    static void CheckIndex(int index) { if(index<0||index>=Count) throw new ArgumentOutOfRangeException(nameof(index)); }
    public static string CheckpointPath(int index) { CheckIndex(index);return Path.Combine(MinhSaveGame.SaveDirectory,"TheHucer_EndingDecision"+(index+1)+".json"); }
    static string EntryPath(int index) => CheckpointPath(index)+".ending";
    public static bool CaptureDecision(int index,string decisionId,MinhPlayerController player,out string error,Scene01Story.State storyOverride = null)
    {
        CheckIndex(index);
        if(string.IsNullOrWhiteSpace(decisionId)) { error=HucerSettings.Text("Thiếu mã lựa chọn.","Missing decision ID.");return false; }
        return MinhSaveGame.TrySaveDecisionAt(player,CheckpointPath(index),out error,decisionId,storyOverride);
    }
    public static bool Unlock(int index,string titleVi,string titleEn,out string error)
    {
        error=null;
        try
        {
            if(!MinhSaveGame.TryReadAt(CheckpointPath(index),out var data,out error)) return false;
            if(string.IsNullOrWhiteSpace(data.decisionId)||string.IsNullOrWhiteSpace(titleVi)||string.IsNullOrWhiteSpace(titleEn))
                throw new InvalidDataException("Missing decision or translated ending title");
            var entry=new Entry{titleVi=titleVi,titleEn=titleEn,decisionId=data.decisionId};
            string path=EntryPath(index),temporary=path+".tmp";
            File.WriteAllText(temporary,JsonUtility.ToJson(entry));
            if(File.Exists(path)) File.Replace(temporary,path,path+".bak"); else File.Move(temporary,path);
            return true;
        }
        catch(Exception e) { error=e.Message;return false; }
    }
    public static Entry Get(int index)
    {
        try
        {
            string path=EntryPath(index);
            if(!File.Exists(path)||new FileInfo(path).Length>16384) return null;
            var entry=JsonUtility.FromJson<Entry>(File.ReadAllText(path));
            return entry!=null&&!string.IsNullOrWhiteSpace(entry.titleVi)&&!string.IsNullOrWhiteSpace(entry.titleEn)&&
                MinhSaveGame.TryReadAt(CheckpointPath(index),out var data,out _)&&data.decisionId==entry.decisionId ? entry:null;
        }
        catch { return null; }
    }
    public static void NotifyRestored(string id) { if(!string.IsNullOrEmpty(id)) DecisionRestored?.Invoke(id); }
}
