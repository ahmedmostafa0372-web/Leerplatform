using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class FlashcardView : MonoBehaviour
{
    public TMP_Text cardText;      // the big "Apple" text on the card
    public Button cardButton;      // the card background (click to flip)
    public Button nextButton;      // "Ga door"

    string front;
    string back;
    bool showingFront;
    Action onNext;

    void Awake()
    {
        cardButton.onClick.AddListener(Flip);
        nextButton.onClick.AddListener(() => onNext?.Invoke());
    }

    public void Show(string frontText, string backText, Action onNextClicked)
    {
        front = frontText;
        back = backText;
        onNext = onNextClicked;
        showingFront = true;
        cardText.text = front;
    }

    void Flip()
    {
        showingFront = !showingFront;
        cardText.text = showingFront ? front : back;
    }
}
