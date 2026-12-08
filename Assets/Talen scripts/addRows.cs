using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class ListCreator : MonoBehaviour
{
    public Transform content;          // the Content object of the Scroll View
    public GameObject rowPrefab;       // your WordRow prefab
    public TMP_InputField titleInput;
    public TMP_Dropdown languageFromDropdown;
    public TMP_Dropdown languageToDropdown;

    List<(TMP_InputField word, TMP_InputField translation)> rows = new();

    void Start()
    {
        for (int i = 0; i < 4; i++) AddRow();   // start with 4 empty rows
    }

    public void AddRow()
    {
        GameObject row = Instantiate(rowPrefab, content);
        var inputs = row.GetComponentsInChildren<TMP_InputField>();
        rows.Add((inputs[0], inputs[1]));

        // Auto-add: when the user types in the last row, add a new one
        inputs[1].onValueChanged.AddListener(_ =>
        {
            if (row.transform.GetSiblingIndex() == content.childCount - 1)
                AddRow();
        });
    }



    public void Save()
    {
        WordList list = new WordList();
        list.title = titleInput.text.Trim();
        list.languageFrom = languageFromDropdown.options[languageFromDropdown.value].text;
        list.languageTo = languageToDropdown.options[languageToDropdown.value].text;

        foreach (var r in rows)
        {
            // skip empty rows
            if (string.IsNullOrWhiteSpace(r.word.text) || string.IsNullOrWhiteSpace(r.translation.text))
                continue;

            list.words.Add(new WordPair
            {
                word = r.word.text.Trim(),
                translation = r.translation.text.Trim()
            });
        }

        if (string.IsNullOrEmpty(list.title) || list.words.Count == 0)
        {
            Debug.Log("Give the list a title and at least one word pair.");
            return;
        }

        WordManager.Instance.AddList(list);
        Debug.Log("Saved to: " + Application.persistentDataPath);
    }
}