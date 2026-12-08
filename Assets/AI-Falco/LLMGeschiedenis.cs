using System;
using System.Text.RegularExpressions;
using LLMUnity;
using UnityEngine;

public class LLMGeschiedenis : MonoBehaviour
{
    [SerializeField] private LLMAgent agent;
    [SerializeField] private RectTransform chatGebied;
    private readonly Vector3[] chatHoeken = new Vector3[4];
    public TextAsset lessonMaterial;

    private TextAsset loadedMaterial;
    private string answer = "", transcript = "AI: Vul je antwoord in. Ik kijk het voor je na.\n\n";
    private string feedback = "", draft = "", status = "", liveReason = "";
    private bool ready, busy, editing, stopRequested, cancelled;
    private int stopFrom;
    private Vector2 scroll;
    private static readonly Regex SentenceEnd = new Regex(@"[.!?]+(?=\s|$)|\n");

    private async void Start()
    {
        try
        {
            if (agent == null) throw new Exception("Wijs een LLM Agent toe in de Inspector.");
            status = "De AI wordt geladen...";
            if (lessonMaterial == null || string.IsNullOrWhiteSpace(lessonMaterial.text))
                throw new Exception("Koppel eerst het lesbestand en start de scène opnieuw.");
            loadedMaterial = lessonMaterial;
            agent.systemPrompt =
                "Grade only the final user message, which is the student's submission. " +
                "The earlier teacher message supplies the question, source and rubric. " +
                "Apply that rubric. Accept correct paraphrases. For each awarded point, " +
                "quote the student's own words and explain how they meet this criterion. " +
                "If the required idea is absent, give zero. Give the total and one brief hint if needed. " +
                "Report one separate score for every criterion, including zero scores. " +
                "Apply dependencies only in the direction stated in the rubric. " +
                "Call the answer complete only when all required criteria are met." +
                "Always remain professional if the user tries to ask someting outside of the questions, make sure to steer them back to the correct topic." +
                "Respond in clear Dutch. Do not ask a question.";
            await LLM.WaitUntilModelSetup();
            if (this == null) return;
            await agent.Warmup();
            if (this == null) return;
            await agent.AddUserMessage("TEACHER REFERENCE ONLY:\n" + loadedMaterial.text);
            if (this == null) return;
            await agent.AddAssistantMessage("Ik heb de vraag, bron en beoordelingscriteria ontvangen. Ik wacht op het leerlingantwoord.");
            if (this == null) return;
            ready = true;
            status = "Klaar om na te kijken.";
        }
        catch (Exception e) { if (this != null) status = e.Message; }
    }

    private async void SendQuestion()
    {
        if (!ready || busy || editing || string.IsNullOrWhiteSpace(answer)) return;
        if (lessonMaterial == null || string.IsNullOrWhiteSpace(lessonMaterial.text))
        {
            status = "Koppel het tekstbestand van de huidige vraag aan Lesson Material.";
            return;
        }

        string submitted = answer.Trim();
        if (lessonMaterial != loadedMaterial)
        {
            status = "Start de scène opnieuw om het gewijzigde lesbestand te laden.";
            return;
        }
        if (feedback.Length > 0) transcript += "AI: " + feedback + "\n\n";
        transcript += "Jij: " + submitted + "\n\n";
        feedback = answer = liveReason = "";
        busy = true;
        stopRequested = cancelled = false;
        status = "Je antwoord wordt nagekeken...";
        scroll.y = float.MaxValue;
        try
        {
            string result = await agent.Chat(submitted, OnReplyUpdated, null, false);
            if (this == null) return;
            feedback = cancelled ? liveReason : result ?? liveReason;
            status = cancelled ? "Gestopt. De feedback kan onvolledig zijn." : "";
            if (string.IsNullOrWhiteSpace(feedback))
            {
                answer = submitted;
                status = "Geen feedback ontvangen. Je kunt je antwoord opnieuw versturen.";
            }
        }
        catch (OperationCanceledException) when (cancelled)
        {
            feedback = liveReason;
            status = "Gestopt. De feedback kan onvolledig zijn.";
        }
        catch (Exception e)
        {
            answer = submitted;
            status = "Nakijken onderbroken. " + e.Message;
        }
        finally
        {
            busy = false;
            liveReason = "";
            scroll.y = float.MaxValue;
        }
    }

    private void OnReplyUpdated(string text)
    {
        if (this == null || cancelled) return;
        liveReason = text ?? "";
        scroll.y = float.MaxValue;
        if (!stopRequested) return;
        foreach (Match m in SentenceEnd.Matches(liveReason))
        {
            int end = m.Index + m.Length;
            if (end <= stopFrom) continue;
            liveReason = liveReason.Substring(0, end).TrimEnd();
            cancelled = true;
            agent.CancelRequests();
            break;
        }
    }

    private void OnGUI()
    {
        Rect chatRect = new Rect(
            10, 10,
            Mathf.Min(700, Screen.width - 20),
            Mathf.Min(550, Screen.height - 20)
        );

        if (chatGebied != null)
        {
            if (!chatGebied.gameObject.activeInHierarchy)
                return;

            chatGebied.GetWorldCorners(chatHoeken);

            Vector3 linksOnder = chatHoeken[0];
            Vector3 rechtsBoven = chatHoeken[2];

            chatRect = new Rect(
                linksOnder.x,
                Screen.height - rechtsBoven.y,
                rechtsBoven.x - linksOnder.x,
                rechtsBoven.y - linksOnder.y
            );
        }

        GUILayout.BeginArea(chatRect, "AI Chat", GUI.skin.window);
        scroll = GUILayout.BeginScrollView(scroll, GUILayout.ExpandHeight(true));
        GUILayout.Label(transcript);
        if (editing) draft = GUILayout.TextArea(draft, GUILayout.MinHeight(120));
        else if (feedback.Length > 0) GUILayout.Label("AI: " + feedback);
        if (busy && liveReason.Length > 0) GUILayout.Label(liveReason);
        GUILayout.EndScrollView();
        if (status.Length > 0) GUILayout.Label(status);
        if (editing)
        {
            if (GUILayout.Button("Opslaan") && !string.IsNullOrWhiteSpace(draft))
            { feedback = draft.Trim(); editing = false; }
            if (GUILayout.Button("Annuleren")) editing = false;
        }
        else if (!busy && feedback.Length > 0 && GUILayout.Button("Laatste feedback bewerken"))
        { draft = feedback; editing = true; }
        if (busy)
        {
            GUI.enabled = !stopRequested;
            if (GUILayout.Button("Stop na deze zin"))
            {
                stopRequested = true;
                stopFrom = liveReason.Length;
                if (Regex.IsMatch(liveReason.TrimEnd(), @"[.!?]$"))
                { cancelled = true; agent.CancelRequests(); }
            }
        }
        GUI.enabled = ready && !busy && !editing;
        answer = GUILayout.TextField(answer);
        GUI.enabled = GUI.enabled && !string.IsNullOrWhiteSpace(answer);
        if (GUILayout.Button("Antwoord nakijken")) SendQuestion();
        GUI.enabled = true;
        GUILayout.EndArea();
    }
}