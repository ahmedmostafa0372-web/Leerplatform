using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ListCreator : MonoBehaviour
{
    [Header("Screen")]
    public Transform content;               // Content of the Scroll View
    public GameObject rowPrefab;            // the row with two input fields
    public TMP_InputField titleInput;
    public TMP_Dropdown languageFromDropdown;
    public TMP_Dropdown languageToDropdown;
    public TMP_Text headerText;             // optional: "Nieuwe lijst maken" / "Lijst aanpassen"

    [Header("Other")]
    public stateMachine stateMachine;

    readonly List<(TMP_InputField word, TMP_InputField translation)> rows =
        new List<(TMP_InputField word, TMP_InputField translation)>();

    bool editing;

    // ---------- Starting the screen ----------

    // Called by the stateMachine for the "makeList" state: an empty form.
    public void StartNew()
    {
        editing = false;
        if (headerText != null) headerText.text = "Nieuwe lijst maken";

        titleInput.text = "";
        languageFromDropdown.value = 0;
        languageToDropdown.value = 0;
        languageFromDropdown.RefreshShownValue();
        languageToDropdown.RefreshShownValue();

        ClearRows();
        for (int i = 0; i < 4; i++)
            AddRow();

        FinishLayout();
    }

    // Called by the stateMachine for the "editList" state: the selected list, ready to change.
    public void StartEdit()
    {
        WordList list = WordManager.Instance.SelectedList;

        editing = true;
        if (headerText != null) headerText.text = "Lijst aanpassen";

        titleInput.text = list.title;
        SetDropdown(languageFromDropdown, list.languageFrom);
        SetDropdown(languageToDropdown, list.languageTo);

        ClearRows();
        foreach (WordPair pair in list.words)
            AddRowWithText(pair.word, pair.translation);

        // Two empty rows at the end for adding new words.
        AddRow();
        AddRow();

        FinishLayout();
    }

    // ---------- Rows ----------

    // Public without parameters, so a "+" button can still call it.
    public void AddRow()
    {
        AddRowWithText("", "");
    }

    void AddRowWithText(string word, string translation)
    {
        GameObject row = Instantiate(rowPrefab, content);
        TMP_InputField[] inputs = row.GetComponentsInChildren<TMP_InputField>();
        TMP_InputField wordInput = inputs[0];
        TMP_InputField translationInput = inputs[1];

        // Fill in the text BEFORE adding the listeners, so this doesn't add extra rows.
        wordInput.text = word;
        translationInput.text = translation;

        rows.Add((wordInput, translationInput));

        // Auto-add: typing in the last row adds a new empty row.
        void CheckAddRow(string _)
        {
            if (rows[rows.Count - 1].word == wordInput)
                AddRow();
        }

        wordInput.onValueChanged.AddListener(CheckAddRow);
        translationInput.onValueChanged.AddListener(CheckAddRow);
    }

    void ClearRows()
    {
        rows.Clear();
        for (int i = content.childCount - 1; i >= 0; i--)
        {
            GameObject old = content.GetChild(i).gameObject;
            old.SetActive(false);
            Destroy(old);
        }
    }

    void FinishLayout()
    {
        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)content);

        ScrollRect scroll = content.GetComponentInParent<ScrollRect>();
        if (scroll != null) scroll.verticalNormalizedPosition = 1f;
    }

    void SetDropdown(TMP_Dropdown dropdown, string language)
    {
        for (int i = 0; i < dropdown.options.Count; i++)
        {
            if (string.Equals(dropdown.options[i].text, language, System.StringComparison.OrdinalIgnoreCase))
            {
                dropdown.value = i;
                dropdown.RefreshShownValue();
                return;
            }
        }

        dropdown.value = 0;
        dropdown.RefreshShownValue();
    }

    // ---------- Saving ----------

    public void Save()
    {
        string title = titleInput.text.Trim();

        // Rows where both fields are filled in. Clearing both fields of a row removes that word.
        List<WordPair> pairs = new List<WordPair>();
        foreach (var r in rows)
        {
            if (string.IsNullOrWhiteSpace(r.word.text) || string.IsNullOrWhiteSpace(r.translation.text))
                continue;

            pairs.Add(new WordPair
            {
                word = r.word.text.Trim(),
                translation = r.translation.text.Trim()
            });
        }

        if (string.IsNullOrEmpty(title) || pairs.Count == 0)
        {
            Debug.Log("Give the list a title and at least one word pair.");
            return;
        }

        string from = languageFromDropdown.options[languageFromDropdown.value].text;
        string to = languageToDropdown.options[languageToDropdown.value].text;

        if (editing)
        {
            // Change the existing list in place.
            WordList list = WordManager.Instance.SelectedList;
            list.title = title;
            list.languageFrom = from;
            list.languageTo = to;
            list.words = pairs;

            WordManager.Instance.Save();
            stateMachine.StateMachine("onList");       // back to the list screen
        }
        else
        {
            WordList list = new WordList
            {
                title = title,
                languageFrom = from,
                languageTo = to,
                words = pairs
            };

            WordManager.Instance.AddList(list);
            stateMachine.StateMachine("chooseList");   // back to the overview
        }
    }
}