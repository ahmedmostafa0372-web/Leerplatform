using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class LanguageFlag
{
    public string language;   // must match the dropdown text exactly, e.g. "Nederlands"
    public Sprite flag;
}

public class ListOverview : MonoBehaviour
{
    public Transform content;
    public GameObject cardPrefab;
    public List<LanguageFlag> flags;
    public stateMachine stateMachine;

    Sprite GetFlag(string language)
    {
        foreach (var f in flags)
            if (string.Equals(f.language, language, StringComparison.OrdinalIgnoreCase))
                return f.flag;
        return null;
    }

    public void Refresh()
    {
        foreach (Transform child in content)
            Destroy(child.gameObject);

        var lists = WordManager.Instance.collection.lists;
        for (int i = 0; i < lists.Count; i++)
        {
            int index = i;   // copy for the button callback
            var card = Instantiate(cardPrefab, content).GetComponent<ListCard>();
            card.Setup(lists[i], GetFlag(lists[i].languageFrom), GetFlag(lists[i].languageTo), () =>
            {
                WordManager.Instance.selectedIndex = index;
                stateMachine.StateMachine("onList");
            });
        }
    }
}