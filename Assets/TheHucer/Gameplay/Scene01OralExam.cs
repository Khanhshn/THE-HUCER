using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public sealed class Scene01OralExam : MonoBehaviour
{
    [Serializable] public sealed class Question
    {
        public string prompt, promptEn;
        public string[] choices, choicesEn;
        public int correctIndex;
    }
    [Serializable] sealed class Bank { public string id; public Question[] questions; }
    [Serializable] public sealed class Progress { public string bankId; public int[] answers; }
    public Scene01Story story;
    public TextAsset questionsFile;
    public bool Ready => bank != null;
    public bool ChoicesVisible { get; private set; }
    public int AnsweredCount => answers.Count;
    public int WrongCount => bank == null ? 0 : answers.Where((answer, i) => answer != bank.questions[i].correctIndex).Count();
    public string CurrentPrompt => Ready && answers.Count < 5 ? Prompt(bank.questions[answers.Count]) : HucerSettings.Text("Phần hỏi đáp đang chờ nội dung.", "The questions are not available yet.");
    Bank bank;
    readonly List<int> answers = new List<int>();
    string bankId;
    int shownFrame;
    GUIStyle titleStyle, questionStyle, choiceStyle, noteStyle;

    void Awake() { LoadQuestions(); }
    internal bool LoadQuestions()
    {
        bank = null;
        if (!questionsFile) return false;
        try
        {
            var parsed = JsonUtility.FromJson<Bank>(questionsFile.text);
            if (parsed == null || parsed.questions == null || parsed.questions.Length == 0) return false;
            if (string.IsNullOrWhiteSpace(parsed.id) || parsed.questions.Length != 5 || parsed.questions.Any(q => q == null ||
                string.IsNullOrWhiteSpace(q.prompt) || q.choices == null || q.choices.Length != 4 || q.choices.Any(string.IsNullOrWhiteSpace) ||
                q.correctIndex < 0 || q.correctIndex > 3 || (q.choicesEn != null && q.choicesEn.Length != 0 &&
                (q.choicesEn.Length != 4 || q.choicesEn.Any(string.IsNullOrWhiteSpace)))))
                throw new ArgumentException("Expected exactly five questions, four choices per question and correctIndex 0..3.");
            bank = parsed; return true;
        }
        catch (Exception e) { Debug.LogWarning("Scene 1 question file: " + e.Message); return false; }
    }
    public Progress CaptureProgress() => new Progress { bankId = bankId, answers = answers.ToArray() };
    public void RestoreProgress(Progress progress)
    {
        answers.Clear(); bankId = progress?.bankId; ChoicesVisible = false;
        if (progress?.answers != null) answers.AddRange(progress.answers);
    }
    internal static bool ValidProgress(Progress progress) => progress == null || progress.answers == null ||
        (progress.answers.Length <= 5 && progress.answers.All(a => a >= 0 && a < 4) &&
         (progress.answers.Length == 0 || !string.IsNullOrWhiteSpace(progress.bankId)));
    static string Prompt(Question q) => HucerSettings.English && !string.IsNullOrWhiteSpace(q.promptEn) ? q.promptEn : q.prompt;
    public IEnumerator Run(bool resumeChoices)
    {
        if (!Ready)
        {
            ChoicesVisible = true; story.EnterExamPhase(Scene01Story.Phase.AwaitingQuestions);
            while (!Ready) yield return null;
        }
        ChoicesVisible = false;
        if (bankId != bank.id) { answers.Clear(); bankId = bank.id; resumeChoices = false; }
        while (answers.Count < 5)
        {
            if (!resumeChoices)
            {
                story.EnterExamPhase(Scene01Story.Phase.QuestionReading);
                yield return story.Say(HucerSettings.Text("Thầy An", "Professor An"), CurrentPrompt, true);
            }
            resumeChoices = false;
            int before = answers.Count;
            story.EnterExamPhase(Scene01Story.Phase.Answering);
            shownFrame = Time.frameCount; ChoicesVisible = true;
            while (answers.Count == before) yield return null;
        }
        ChoicesVisible = false;
    }
    public bool Choose(int index)
    {
        if (!Ready || !ChoicesVisible || story.CurrentPhase != Scene01Story.Phase.Answering || index < 0 || index > 3 ||
            story.player.IsPaused || HucerMainMenu.BlocksInput || Time.frameCount <= shownFrame) return false;
        answers.Add(index); ChoicesVisible = false;
        Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
        return true;
    }
    void OnGUI()
    {
        if (!ChoicesVisible || story.player.IsPaused || HucerMainMenu.Visible) return;
        GUI.depth = -30;
        var color = GUI.color; var matrix = GUI.matrix; bool enabled = GUI.enabled;
        GUI.color = new Color(0, 0, 0, .62f); GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture); GUI.color = color;
        if (titleStyle == null)
        {
            var font = Resources.Load<Font>("BackpackHUD/BeVietnamPro-Regular");
            titleStyle = new GUIStyle(GUI.skin.label) { font = font, fontSize = 24, alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(1, .9f, .7f) } };
            questionStyle = new GUIStyle(titleStyle) { fontSize = 31, wordWrap = true, normal = { textColor = Color.white } };
            choiceStyle = new GUIStyle(GUI.skin.button) { font = font, fontSize = 25, wordWrap = true, alignment = TextAnchor.MiddleLeft, padding = new RectOffset(24, 24, 16, 16) };
            noteStyle = new GUIStyle(titleStyle) { fontSize = 20, normal = { textColor = new Color(.8f, .8f, .75f) } };
        }
        float scale = Mathf.Min(Screen.width / 1920f, Screen.height / 1080f);
        GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 1920 * scale) / 2, (Screen.height - 1080 * scale) / 2), Quaternion.identity, Vector3.one * scale);
        GUI.Label(new Rect(210, 200, 1500, 50), Ready ? HucerSettings.Text("CÂU HỎI ", "QUESTION ") + (answers.Count + 1) + " / 5" : HucerSettings.Text("HỎI ĐÁP", "ORAL EXAM"), titleStyle);
        GUI.Label(new Rect(250, 285, 1420, 180), CurrentPrompt, questionStyle);
        GUI.enabled = Ready;
        var current = Ready ? bank.questions[answers.Count] : null;
        for (int i = 0; i < 4; i++)
        {
            string choice = "...";
            if (Ready)
            {
                choice = HucerSettings.English && current.choicesEn?.Length == 4 ? current.choicesEn[i] : current.choices[i];
            }
            if (GUI.Button(new Rect(250 + (i % 2) * 730, 515 + (i / 2) * 155, 690, 125), ((char)('A' + i)) + "  ·  " + choice, choiceStyle)) Choose(i);
        }
        GUI.enabled = enabled;
        GUI.Label(new Rect(250, 875, 1420, 55), Ready ? HucerSettings.Text("Chọn một đáp án", "Choose one answer") : HucerSettings.Text("Nội dung sẽ được bổ sung sau.", "The content will be added later."), noteStyle);
        GUI.matrix = matrix; GUI.color = color;
    }
}
