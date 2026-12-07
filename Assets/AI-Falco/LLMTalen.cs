using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using LLMUnity;
using UnityEngine;

public class LLMTalen : MonoBehaviour
{
    [SerializeField] private LLMAgent agent;
    public TextAsset lessonMaterial;

    [SerializeField] private RectTransform chatGebied;
    private readonly Vector3[] chatHoeken = new Vector3[4];

    [SerializeField] private string brontaal = "Nederlands";
    [SerializeField] private string doeltaal = "Engels";

    private class Woord
    {
        public string bron;
        public string vertaling;
        public string context;
    }

    private readonly List<Woord> woorden = new List<Woord>();
    private readonly List<string> opties = new List<string>();

    private int index;
    private int score;
    private bool klaarVoorGeneratie;
    private bool bezig;
    private bool beantwoord;
    private string status = "Woordenlijst laden...";
    private Vector2 scroll;

    private async void Start()
    {
        try
        {
            if (agent == null)
                throw new Exception("Koppel de LLM Agent in de Inspector.");

            if (lessonMaterial == null)
                throw new Exception("Koppel de woordenlijst aan Lesson Material.");

            if (string.IsNullOrWhiteSpace(brontaal) ||
                string.IsNullOrWhiteSpace(doeltaal))
            {
                throw new Exception("Vul de brontaal en de doeltaal in.");
            }

            LeesWoordenlijst();
            Schud(woorden);

            agent.systemPrompt =
                "Create three incorrect answer options for a vocabulary translation quiz. " +
                "The quiz must have exactly one defensible answer: the supplied correct translation. " +
                "Choose common, existing single words in the target language. " +
                "Match the correct answer's part of speech and grammatical form. " +
                "Choose words from the same broad category that express clearly different meanings. " +
                "For example, if the source is Dutch 'blij' and the answer is English 'happy', " +
                "good distractors are 'sad', 'angry' and 'afraid'. " +
                "Reject 'glad', 'pleased' and 'cheerful' because a learner could defend them. " +
                "Before returning each word, check whether it could translate the source word. " +
                "Refrain from using synonyms. make absolutely sure the user wouldn't be stuck choosing between two words that have the same meaning." +
                "Use the context sentence if supplied. Without context, consider all common meanings. " +
                "If the word could be correct, even with a difference in intensity, replace it. " +
                "Return exactly three words, one per line, without numbering or explanations.";

            status = "De AI wordt geladen...";
            await LLM.WaitUntilModelSetup();
            if (this == null) return;

            await agent.Warmup();
            if (this == null) return;

            await agent.ClearHistory();
            if (this == null) return;

            klaarVoorGeneratie = true;
            await MaakOpties();
        }
        catch (Exception e)
        {
            if (this == null) return;

            status = e.Message;
            Debug.LogException(e, this);
        }
    }

    private void LeesWoordenlijst()
    {
        woorden.Clear();
        string[] regels = lessonMaterial.text.Split('\n');

        for (int i = 0; i < regels.Length; i++)
        {
            string regel = regels[i].TrimStart('\uFEFF').Trim();
            if (regel.Length == 0) continue;

            // Eén woordpaar per regel: woord;vertaling of woord;vertaling;contextzin
            string[] velden = regel.Split(new[] { ';' }, 3);

            if (velden.Length < 2 ||
                string.IsNullOrWhiteSpace(velden[0]) ||
                string.IsNullOrWhiteSpace(velden[1]))
            {
                throw new Exception(
                    $"Controleer regel {i + 1} van de woordenlijst. " +
                    "Gebruik woord;vertaling of woord;vertaling;contextzin.");
            }

            woorden.Add(new Woord
            {
                bron = velden[0].Trim(),
                vertaling = velden[1].Trim().Normalize(),
                context = velden.Length == 3 ? velden[2].Trim() : ""
            });
        }

        if (woorden.Count == 0)
            throw new Exception("De woordenlijst is leeg.");
    }

    // Dezelfde methode schudt de vragen bij de start en de opties per vraag.
    private static void Schud<T>(List<T> lijst)
    {
        for (int i = lijst.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            T tijdelijk = lijst[i];
            lijst[i] = lijst[j];
            lijst[j] = tijdelijk;
        }
    }

    private async Task MaakOpties()
    {
        if (!klaarVoorGeneratie || bezig || index >= woorden.Count)
            return;

        bezig = true;
        beantwoord = false;
        opties.Clear();

        try
        {
            Woord woord = woorden[index];
            var afleiders = new List<string>();

            // De juiste vertaling kan nooit als extra optie worden toegevoegd.
            var gezien = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                woord.vertaling
            };

            string verzoek =
                $"Source language: {brontaal}\n" +
                $"Target language: {doeltaal}\n" +
                $"Source word: {woord.bron}\n" +
                $"Correct translation: {woord.vertaling}\n" +
                $"Context sentence: {woord.context}";

            for (int poging = 1; poging <= 3; poging++)
            {
                status = $"Antwoordopties maken ({poging}/3)...";

                string prompt = verzoek;
                if (afleiders.Count > 0)
                {
                    prompt += "\nGenerate different words. Avoid these previous options: " +
                              string.Join(", ", afleiders) + ".";
                }

                string resultaat = await agent.Chat(prompt, null, null, false);
                if (this == null) return;

                Debug.Log(
                    $"[Woordenschat] {woord.bron} → {woord.vertaling}, " +
                    $"poging {poging}. Ruwe AI-uitvoer:\n{resultaat}", this);

                foreach (string kandidaat in LeesAfleiders(resultaat))
                {
                    if (gezien.Add(kandidaat))
                        afleiders.Add(kandidaat);

                    if (afleiders.Count == 3)
                        break;
                }

                if (afleiders.Count == 3)
                    break;
            }

            if (afleiders.Count < 3)
            {
                status = $"Bruikbare afleiders gevonden: {afleiders.Count}/3. Probeer opnieuw.";
                return;
            }

            opties.AddRange(afleiders);
            opties.Add(woord.vertaling);
            Schud(opties);

            status = "Kies één vertaling.";
        }
        catch (Exception e)
        {
            if (this == null) return;

            status = "Antwoordopties maken mislukt. " + e.Message;
            Debug.LogException(e, this);
        }
        finally
        {
            bezig = false;
        }
    }

    private static List<string> LeesAfleiders(string tekst)
    {
        var afleiders = new List<string>();

        if (string.IsNullOrWhiteSpace(tekst))
            return afleiders;

        tekst = Regex.Replace(
            tekst, @"<think>[\s\S]*?(?:</think>|$)", "", RegexOptions.IgnoreCase);

        foreach (string deel in Regex.Split(tekst, @"[\r\n,;]+"))
        {
            string woord = deel.Trim();

            // Accepteer ook lijstjes zoals "- chair", "1. chair" en "A) chair".
            woord = Regex.Replace(
                woord, @"^(?:[-*•]\s+|(?:\d+|[A-Da-d])[.)]\s*)", "");

            woord = woord.Trim(' ', '"', '“', '”', '`', '*').Normalize();

            if (Regex.IsMatch(woord, @"^\p{L}[\p{L}\p{M}]*(?:[-'’]\p{L}[\p{L}\p{M}]*)*$"))
                afleiders.Add(woord);
        }

        return afleiders;
    }

    private void OnGUI()
    {
        Rect gebied = new Rect(10, 10, Mathf.Min(700, Screen.width - 20),
            Mathf.Min(550, Screen.height - 20));
        if (chatGebied != null)
        {
            if (!chatGebied.gameObject.activeInHierarchy) return;

            Canvas canvas = chatGebied.GetComponentInParent<Canvas>();
            if (canvas != null) canvas = canvas.rootCanvas;
            if (canvas != null && !canvas.isActiveAndEnabled) return;
            Camera camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? canvas.worldCamera : null;
            if (canvas != null && canvas.renderMode == RenderMode.WorldSpace && camera == null)
                camera = Camera.main;

            chatGebied.GetWorldCorners(chatHoeken);
            Vector2 min = RectTransformUtility.WorldToScreenPoint(camera, chatHoeken[0]);
            Vector2 max = min;
            for (int i = 1; i < chatHoeken.Length; i++)
            {
                Vector2 punt = RectTransformUtility.WorldToScreenPoint(camera, chatHoeken[i]);
                min = Vector2.Min(min, punt);
                max = Vector2.Max(max, punt);
            }

            // OnGUI telt vanaf boven. De schermpunten van het Canvas tellen vanaf onder.
            gebied = Rect.MinMaxRect(min.x, Screen.height - max.y, max.x, Screen.height - min.y);
            if (gebied.width <= 0 || gebied.height <= 0) return;
        }

        GUILayout.BeginArea(gebied, "Woordenschat", GUI.skin.window);

        scroll = GUILayout.BeginScrollView(scroll);

        if (klaarVoorGeneratie && index < woorden.Count)
        {
            Woord woord = woorden[index];

            GUILayout.Label($"Vraag {index + 1} van {woorden.Count}");
            GUILayout.Label($"Wat is de vertaling van ‘{woord.bron}’ in het {doeltaal}?");

            if (woord.context.Length > 0)
                GUILayout.Label(woord.context);

            bool knoppenActief = GUI.enabled;

            for (int i = 0; i < opties.Count; i++)
            {
                GUI.enabled = knoppenActief && !beantwoord;
                string label = $"{(char)('A' + i)}. {opties[i]}";

                if (GUILayout.Button(label) && !beantwoord)
                {
                    beantwoord = true;

                    if (opties[i] == woord.vertaling)
                    {
                        score++;
                        status = "Goed!";
                    }
                    else
                    {
                        status = $"Helaas. De juiste vertaling is ‘{woord.vertaling}’.";
                    }
                }
            }

            GUI.enabled = knoppenActief;
        }

        GUILayout.Label(status);

        if (beantwoord)
        {
            bool laatsteVraag = index + 1 == woorden.Count;
            string knoptekst = laatsteVraag ? "Afronden" : "Volgende vraag";

            if (GUILayout.Button(knoptekst))
            {
                index++;
                beantwoord = false;
                opties.Clear();
                scroll = Vector2.zero;

                if (laatsteVraag)
                    status = $"Klaar! Je hebt {score} van de {woorden.Count} vragen goed.";
                else
                    _ = MaakOpties();
            }
        }
        else if (klaarVoorGeneratie && !bezig &&
                 index < woorden.Count && opties.Count == 0)
        {
            if (GUILayout.Button("Probeer opnieuw"))
                _ = MaakOpties();
        }

        GUILayout.EndScrollView();
        GUILayout.EndArea();
    }
}