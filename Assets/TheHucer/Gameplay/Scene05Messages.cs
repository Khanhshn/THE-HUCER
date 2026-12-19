using System;
using System.Collections.Generic;
using UnityEngine;
using static HucerSettings;

public sealed partial class Scene05Story
{
    public enum Phase { Pan, Line, Shutdown, Raise, Lock, Unlock, Home, Inbox, Chat, Choice, Done, Lower, Explore, Rush, Ending, Sleep }
    public enum Reader { None, Facebook, Safari }
    [Serializable] public sealed class State
    {
        public Phase phase;
        public Reader reader;
        public float feedY, newsY;
        public bool lostOnly, largePrint;
        public int first = -1, second = -1, count;
    }
    internal static readonly string[] amounts = { "con đùa", "100k", "1 triệu", "10 triệu" };
    internal static readonly string[] reasons = { "Con lấy làm vốn khởi nghiệp, mẹ thì biết cái gì", "Con đùa" };
    readonly struct Message
    {
        public readonly string words;
        public readonly bool sent;
        public readonly int credit;
        public Message(string words, bool sent, int credit=0) { this.words=words; this.sent=sent; this.credit=credit; }
    }

    // Reconstruct the transcript, including the exact point when a transfer arrives, on load.
    static List<Message> Transcript(State s)
    {
        var lines = new List<Message>();
        void Mom(string words,int credit=0) => lines.Add(new Message(words,false,credit));
        void Minh(string words) => lines.Add(new Message(words,true));
        Mom("Con zai của mẹ dạo này có ổn không đấy");
        Mom("Mẹ với bố vừa đi du lịch về mà chẳng có thằng con trời đánh nào đi theo quấy rầy");
        Mom("hihi");
        Minh("Con thì vẫn ổn");
        Minh("Nhưng ví con thì không xD");
        Mom("Trời tao biết ngay mày tiêu tiền như nước mà");
        Mom("mới tuần trước vừa bơm nay đã cạn rồi");
        Mom("Thế giờ cần bao nhiêu?");
        if (s.first < 0) return lines;
        Minh(amounts[s.first]);
        if (s.first == 3)
        {
            Mom("Hả");
            Mom("Mày lấy ngần ấy tiền để làm gì");
            if (s.second < 0) return lines;
            Minh(reasons[s.second]);
            if (s.second == 0)
            {
                Mom("Mày dạo này thèm ăn roi rồi đúng không");
                return lines;
            }
        }
        if (s.first == 1)
        {
            Mom("Èo");
            Mom("Ít thế, m tằn tiện thế này sao mà có người yêu");
            Mom("Đây để mẹ gửi mày 3 triệu, thích tiêu gì thì tiêu",3000000);
            Minh("Ố zồ ô");
            Minh("Lên chùa không biết lạy ai");
            Minh("thôi con đi ngủ đây, mai còn đến lớp sớm");
            Minh("hihi");
            Mom("OK");
        }
        else if (s.first == 2)
        {
            Mom("Ok, chờ tí",1000000);
            Minh("Cảm ơn mẹ iu <3");
            Mom("Ờ, tiêu ít thôi");
            Mom("thế nhé");
        }
        else
        {
            Mom("vớ vẩn",s.second == 1 ? 1000000 : 0);
            Mom("Mày làm ví của bố mày hú hồn 1 phen đấy con");
            Minh("Haha");
            Minh("Thôi con đi ngủ đây");
            Minh("Đồ án trường này bào con quá");
            Mom("Ok");
        }
        return lines;
    }

    State state = new State();
    List<Message> messages;
    internal Phase Current => state.phase;
    internal int Balance { get; private set; }
    internal int Count => state.count;
    internal string Last => Count == 0 ? "" : messages[Count-1].words;
    internal static string Currency(int amount) => amount.ToString("N0",System.Globalization.CultureInfo.GetCultureInfo("vi-VN"))+" VNĐ";
    bool PendingChoice => state.first == -1 || (state.first==3 && state.second==-1);
    internal Reader Reading=>state.reader;
    internal bool ConversationOver=>!PendingChoice && state.second!=0 && Count==messages.Count;
    internal State Capture() => new State {
        phase=Current,first=state.first,second=state.second,count=Count,reader=Reading,
        feedY=state.feedY,newsY=state.newsY,lostOnly=state.lostOnly,largePrint=state.largePrint
    };
    internal static bool Valid(State s,bool seated)
    {
        if (s==null || !Enum.IsDefined(typeof(Phase),s.phase) || s.first < -1 || s.first > 3 ||
            s.second < -1 || s.second > 1 || (s.second>=0 && s.first!=3) || (!seated && s.phase!=Phase.Explore)) return false;
        if (!Enum.IsDefined(typeof(Reader),s.reader) || (s.reader!=Reader.None && s.phase!=Phase.Home)
            || !(s.newsY>=0 && s.newsY<50000 && s.feedY>=0 && s.feedY<50000))return false;
        if (s.phase < Phase.Home) return s.count==0 && s.first==-1;
        int length=Transcript(s).Count;
        if (s.count < (s.second>=0 ? 12 : s.first>=0 ? 9 : 0) || s.count>length) return false;
        if(s.phase==Phase.Home || s.phase==Phase.Inbox)return s.second!=0;
        if (s.phase==Phase.Chat) return true;
        if (s.count!=length) return false;
        if (s.first<0 || (s.first==3 && s.second<0)) return s.phase==Phase.Choice;
        if (s.second==0) return s.phase==Phase.Rush;
        return s.phase==Phase.Done || s.phase==Phase.Lower || s.phase==Phase.Explore;
    }

    float scrollBack,creditTime;
    string archiveError;
    bool checkpoint;
    internal bool Choose(int index)
    {
        var options = state.first==-1 ? amounts : reasons;
        if (Blocked || Current!=Phase.Choice || index<0 || index>=options.Length) return false;
        if (state.first==-1) state.first=index;
        else
        {
            if (index==0) checkpoint=HucerEndingArchive.CaptureDecision(2,"C05_Halo_10M",player,out archiveError);
            state.second=index;
        }
        messages=Transcript(state);
        Enter(Phase.Chat);
        Deliver();
        return true;
    }
    void Deliver()
    {
        scrollBack=0;
        elapsed=0;
        var line=messages[state.count++];
        if (line.credit>0) { Balance=line.credit; creditTime=Time.time; }
        Play(line.sent ? send : receive,.48f);
    }
    void ChatUpdate(bool advance)
    {
        float wait=Count==0 ? .55f : Mathf.Clamp(.7f+Last.Length*.037f,1.05f,3.4f);
        if (elapsed < wait && (!advance || elapsed<.15f)) return;
        if (Count<messages.Count) Deliver();
        else if (PendingChoice) Enter(Phase.Choice);
        else if (state.second==0) Enter(Phase.Rush);
        else Enter(Phase.Done);
    }
}
