using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TestController : MonoBehaviour
{
    [Header("Screen")]
    public TMP_Text titleText;           // optional: shows the list title
    public Transform content;            // Content of the Scroll View
    public GameObject rowPrefab;         // the TestRow prefab

    [Header("Check button and score")]
    public Button checkButton;           // "Nakijken" / "Opnieuw"
    public TMP_Text checkButtonText;     // optional: the text on that button
    public TMP_Text scoreText;           // optional: "Score: 7 / 10"

    [Header("Settings")]
    public bool askTranslation = true;   // true: show the word, type the translation. false: the other way around
    public Color correctColor = new Color(0.20f, 0.80f, 0.30f);
    public Color wrongColor = new Color(0.90f, 0.30f, 0.30f);

    readonly List<TestRowView> rows = new List<TestRowView>();
    bool answersChecked;

    void Awake()
    {
        checkButton.onClick.AddListener(OnButtonClicked);
    }

    // Called by the stateMachine when the "test" state starts.
    public void StartTest()
    {
        WordList list = WordManager.Instance.SelectedList;

        if (titleText != null)
            titleText.text = string.IsNullOrEmpty(list.title) ? "Zonder titel" : list.title;

        // Remove old rows.
        rows.Clear();
        for (int i = content.childCount - 1; i >= 0; i--)
        {
            GameObject old = content.GetChild(i).gameObject;
            old.SetActive(false);
            Destroy(old);
        }

        // Valid words in random order.
        List<WordPair> words = new List<WordPair>();
        foreach (WordPair p in list.words)
        {
            if (p != null && !string.IsNullOrWhiteSpace(p.word) && !string.IsNullOrWhiteSpace(p.translation))
                words.Add(p);
        }
        Shuffle(words);

        // One row per word.
        foreach (WordPair p in words)
        {
            TestRowView row = Instantiate(rowPrefab, content).GetComponent<TestRowView>();
            string prompt = askTranslation ? p.word : p.translation;
            string expected = askTranslation ? p.translation : p.word;
            row.Setup(prompt, expected, UpdateButton);
            rows.Add(row);
        }

        answersChecked = false;
        if (scoreText != null)
            scoreText.text = rows.Count == 0 ? "Deze lijst heeft nog geen woorden." : "";
        if (checkButtonText != null) checkButtonText.text = "Nakijken";
        UpdateButton();
    }

    void OnButtonClicked()
    {
        if (!answersChecked)
            CheckAll();
        else
            StartTest();   // "Opnieuw": new random order, empty fields
    }

    void CheckAll()
    {
        int correct = 0;
        foreach (TestRowView row in rows)
        {
            if (row.Check(correctColor, wrongColor))
                correct++;
        }

        answersChecked = true;
        if (scoreText != null) scoreText.text = "Score: " + correct + " / " + rows.Count;
        if (checkButtonText != null) checkButtonText.text = "Opnieuw";
        UpdateButton();
    }

    // The check button only works when every field is filled in.
    void UpdateButton()
    {
        if (answersChecked)
        {
            checkButton.interactable = true;
            return;
        }

        bool allFilled = rows.Count > 0;
        foreach (TestRowView row in rows)
        {
            if (!row.IsFilled) { allFilled = false; break; }
        }
        checkButton.interactable = allFilled;
    }

    void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            T temp = list[i];
            list[i] = list[j];
            list[j] = temp;
        }
    }
}
