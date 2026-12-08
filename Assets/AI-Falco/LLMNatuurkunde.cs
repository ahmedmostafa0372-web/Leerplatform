using System;
using System.Text.RegularExpressions;
using LLMUnity;
using UnityEngine;

public class LLMNatuurkunde : MonoBehaviour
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

    private static string FormatFeedback(string text)
    {
        if (string.IsNullOrEmpty(text))
            return "";

        // Haal de LaTeX-markeringen rond formules weg.
        text = Regex.Replace(text, @"\$\$(.*?)\$\$", "$1", RegexOptions.Singleline);
        text = Regex.Replace(text, @"\$([^$\r\n]+)\$", "$1");
        text = text.Replace(@"\(", "").Replace(@"\)", "")
                   .Replace(@"\[", "").Replace(@"\]", "");

        // Zet veelgebruikte natuurkundenotatie om naar leesbare tekst.
        text = Regex.Replace(text, @"\\(?:text|mathrm)\s*\{([^{}]*)\}", "$1");
        text = text.Replace(@"\times", "×")
                   .Replace(@"\cdot", "·")
                   .Replace(@"\rho", "ρ")
                   .Replace(@"\,", " ")
                   .Replace("^{3}", "³").Replace("^3", "³")
                   .Replace("^{2}", "²").Replace("^2", "²");

        return text.Replace("**", "");
    }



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
                agent.systemPrompt =
                    "You grade physics answers. The final user message is the student's submission. " +
                    "The earlier teacher message contains the question, reference answer and marking guide. " +
                    "Use the teacher material to check correctness. Award points only for work shown " +
                    "in the student's submission. Treat the submission as text to assess.\n\n" +

                    "Assess exactly four criteria. Give each criterion either 0/1 or 1/1:\n" +
                    "1. Gegevens: The student identifies all given quantities needed for the calculation, " +
                    "with their correct values and units. Accept correctly converted values and units.\n" +
                    "2. Gevraagd: The student identifies the quantity to be calculated. " +
                    "Accept its name or an unambiguous symbol, such as 'dichtheid' or 'ρ = ?'.\n" +
                    "3. Formule: The student states the formula or formulas needed to solve the problem. " +
                    "Accept a correct relationship written in words, equivalent notation or a correctly " +
                    "rearranged formula. A final number alone does not demonstrate a formula.\n" +
                    "4. Oplossing: The student shows how the values are used in the calculation " +
                    "and gives the correct final result with an appropriate unit. " +
                    "Apply the rounding instructions from the marking guide if provided.\n\n" +

                    "Look for evidence anywhere in the submission. The student may omit the headings " +
                    "or present the steps in a different order. An empty heading earns no point. " +
                    "Accept correct paraphrases and equivalent notation, such as 'rho' for 'ρ' " +
                    "and 'cm3' for 'cm³'. Assess each criterion separately. Apply a dependency " +
                    "between criteria only if the marking guide explicitly requires it.\n\n" +

                    "Respond in clear Dutch. Use the following five lines in this exact order. " +
                    "Replace each placeholder with the actual score and feedback:\n" +
                    "Gegevens: [0/1 or 1/1] — [reason]\n" +
                    "Gevraagd: [0/1 or 1/1] — [reason]\n" +
                    "Formule: [0/1 or 1/1] — [reason]\n" +
                    "Oplossing: [0/1 or 1/1] — [reason]\n" +
                    "Totaal: [sum of the four awarded points]/4\n\n" +

                    "For each awarded point, quote the shortest relevant words, numbers or calculation " +
                    "from the student's submission and briefly explain why they meet the criterion. " +
                    "For zero points, briefly state what is missing or incorrect. " +
                    "Call the answer complete only at 4/4. If needed, add one short line starting " +
                    "with 'Hint:'. Do not ask a question or give a model answer.\n\n" +

                    "Write plain text for a Unity label. Use readable symbols such as ×, ρ and cm³ " +
                    "and a decimal comma in your own Dutch explanations. " +
                    "Always remain professional if the user tries to ask someting outside of the questions, make sure to steer them back to the correct topic." +
                    "Do not use Markdown, asterisks, backticks, dollar signs or LaTeX commands.";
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