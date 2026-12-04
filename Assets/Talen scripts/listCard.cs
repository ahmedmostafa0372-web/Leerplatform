using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ListCard : MonoBehaviour
{
    public TMP_Text titleText;
    public Image flagFrom;
    public Image flagTo;
    public Button practiceButton;

    public void Setup(WordList list, Sprite from, Sprite to, Action onPractice)
    {
        titleText.text = string.IsNullOrEmpty(list.title) ? "Zonder titel" : list.title;
        flagFrom.sprite = from;
        flagTo.sprite = to;
        practiceButton.onClick.RemoveAllListeners();
        practiceButton.onClick.AddListener(() => onPractice());
    }
}