using UnityEngine;
using static HucerSettings;

public sealed partial class MinhPlayerController
{
    GUIStyle objectiveTitle, objectiveText;
    internal string Objective
    {
        get
        {
            if (Story && Story.Started)
            {
                if (Story.CurrentPhase == Scene01Story.Phase.ReturnToSeat)
                    return Text("Về chỗ của Minh và nhấn E để ngồi xuống", "Return to your seat and press E to sit");
                if (Story.CurrentPhase == Scene01Story.Phase.Answering)
                    return Text("Trả lời thầy An", "Answer the teacher") + "   " + Story.oralExam.AnsweredCount + " / 5";
                if (Story.CinematicActive) return null;
                if (Seated) return Text("Nhấn E để đứng lên", "Press E to stand up");
                if (Story.HasRequiredItems) return Text("Đến bàn ghép phía trước để trình bày bản vẽ", "Present your drawing at the front desks");
                if (inventory.Contains("drawing")) return Text("Lấy sổ tay trên bàn Minh", "Pick up your notebook");
                if (inventory.Contains("notebook")) return Text("Lấy bản vẽ trên bàn Minh", "Pick up your drawing");
                return Text("Lấy bản vẽ và sổ tay trên bàn Minh", "Collect your drawing and notebook");
            }
            if (Search) return NightStory.CurrentPhase==Scene02Story.Phase.Explore ? Search.Objective : null;
            if (RoomStory && !RoomStory.CinematicActive) return Seated ? Text("Nhấn E để đứng lên", "Press E to stand up") : Text("Đến giường và nhấn E để đi ngủ", "Go to bed and press E to sleep");
            if (!NightStory || !NightStory.Started || NightStory.CinematicActive) return null;
            if (NightStory.CurrentPhase == Scene02Story.Phase.GoHome) return Text("Đi về", "Go home");
            if (NightStory.CurrentPhase == Scene02Story.Phase.Chase) return Text("CHẠY !!!", "RUN !!!");
            if (NightStory.CurrentPhase == Scene02Story.Phase.Escape) return Text("Rời khỏi H1", "Leave H1");
            if (Seated) return Text("Nhấn E để đứng lên", "Press E to stand up");
            if (!inventory.Contains("flashlight") && !NightStory.GateSeen && !NightStory.frontDoor.IsOpen && !NightStory.rearDoor.IsOpen)
                return Text("Tìm đèn pin trong ngăn bàn Minh", "Find the flashlight on your desk shelf");
            if (!NightStory.GateSeen) return Text("Xuống sảnh chính tầng 1", "Go to the ground-floor lobby");
            if (NightStory.TriedCount == 3) return Text("Kiểm tra cửa sau sảnh chính", "Check the rear lobby door");
            return Text("Thử ba cửa chính ở sảnh tầng 1", "Check the three main lobby doors") + "   " + NightStory.TriedCount + " / 3";
        }
    }

    void DrawObjective()
    {
        var line = Objective;
        if (string.IsNullOrEmpty(line)) return;
        bool urgent = NightStory && NightStory.CurrentPhase == Scene02Story.Phase.Chase;
        var accent = urgent ? new Color(1,.34f,.27f) : new Color(.96f,.79f,.49f);
        if (objectiveText == null)
        {
            objectiveTitle = new GUIStyle(GUI.skin.label) { font = Resources.Load<Font>("BackpackHUD/BeVietnamPro-SemiBold"), padding = new RectOffset() };
            objectiveText = new GUIStyle(objectiveTitle) { wordWrap = true };
        }
        float s = Mathf.Clamp(Mathf.Min(Screen.width/1600f,Screen.height/900f),.72f,1.45f);
        objectiveTitle.fontSize = Mathf.RoundToInt(13*s);
        objectiveText.fontSize = Mathf.RoundToInt((urgent ? 27 : 18)*s);
        float width = Mathf.Min(Screen.width*.45f,(urgent ? 196 : 348)*s);
        float height = objectiveText.CalcHeight(new GUIContent(line),width-34*s)+47*s;
        var rect = new Rect(26*s,26*s,width,height);
        Color previous = GUI.color;
        GUI.color = new Color(.018f,.025f,.035f,.79f);
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = accent;
        GUI.DrawTexture(new Rect(rect.x,rect.y,3*s,height),Texture2D.whiteTexture);
        objectiveTitle.normal.textColor = accent;
        objectiveText.normal.textColor = urgent ? accent : Color.white;
        GUI.color = Color.white;
        GUI.Label(new Rect(rect.x+17*s,rect.y+10*s,width-25*s,21*s),Text("NHIỆM VỤ","OBJECTIVE"),objectiveTitle);
        GUI.Label(new Rect(rect.x+17*s,rect.y+31*s,width-34*s,height-31*s),line,objectiveText);
        GUI.color = previous;
    }
}
