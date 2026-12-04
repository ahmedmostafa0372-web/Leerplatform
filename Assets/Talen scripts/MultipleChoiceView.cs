using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MultipleChoiceView : MonoBehaviour
{
    public TMP_Text wordText;            // the word at the top ("Apple")
    public Button[] optionButtons;       // the 4 answer buttons
    public Button nextButton;            // "Ga door"

    public Color correctColor = new Color(0.20f, 0.80f, 0.30f);
    public Color wrongColor = new Color(0.90f, 0.30f, 0.30f);

    Color[] normalColors;
    string correctAnswer;
    bool answered;
    Action onNext;

    void Awake()
    {
        normalColors = new Color[optionButtons.Length];

        for (int i = 0; i < optionButtons.Length; i++)
        {
            int index = i;   // copy for the callback
            normalColors[i] = optionButtons[i].GetComponent<Image>().color;
            optionButtons[i].onClick.AddListener(() => OnOptionClicked(index));
        }

        nextButton.onClick.AddListener(() =>
        {
            if (answered) onNext?.Invoke();
        });
    }

    public void Show(string word, List<string> options, string correct, Action onNextClicked)
    {
        wordText.text = word;
        correctAnswer = correct;
        onNext = onNextClicked;
        answered = false;
        nextButton.interactable = false;

        for (int i = 0; i < optionButtons.Length; i++)
        {
            bool used = i < options.Count;
            optionButtons[i].gameObject.SetActive(used);
            if (!used) continue;

            optionButtons[i].GetComponent<Image>().color = normalColors[i];
            optionButtons[i].GetComponentInChildren<TMP_Text>().text = options[i];
        }
    }

    void OnOptionClicked(int index)
    {
        if (answered) return;
        answered = true;

        for (int i = 0; i < optionButtons.Length; i++)
        {
            if (!optionButtons[i].gameObject.activeSelf) continue;

            string text = optionButtons[i].GetComponentInChildren<TMP_Text>().text;
            Image image = optionButtons[i].GetComponent<Image>();

            if (text == correctAnswer)
                image.color = correctColor;       // always show the right answer
            else if (i == index)
                image.color = wrongColor;         // the wrong one the user picked
        }

        nextButton.interactable = true;
    }
}
