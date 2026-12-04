using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class OpenQuestionView : MonoBehaviour
{
    public TMP_Text titleText;           // "Open vraag: ..." (changes with the difficulty)
    public TMP_Text promptText;          // the given word ("Apple")
    public TMP_InputField answerInput;   // "Typ hier"
    public TMP_Text feedbackText;        // small text under the input field (optional)
    public Button nextButton;            // "Ga door"

    public Color correctColor = new Color(0.20f, 0.80f, 0.30f);
    public Color wrongColor = new Color(0.90f, 0.30f, 0.30f);

    const string EasyTitle = "Open vraag: geef het juiste woord bij deze vertaling";
    const string HardTitle = "Open vraag: geef de juiste vertaling van het gegeven woord";

    Image inputImage;
    Color normalColor = Color.white;
    string correctAnswer;
    Func<string, bool> check;
    Action onNext;
    bool answerChecked;

    void Awake()
    {
        inputImage = answerInput.GetComponent<Image>();
        if (inputImage != null) normalColor = inputImage.color;

        nextButton.onClick.AddListener(OnNextClicked);
        answerInput.onSubmit.AddListener(_ => OnNextClicked());   // Enter key does the same
    }

    // checkAnswer: gets the typed text, returns true if it was correct.
    public void Show(string prompt, string correct, bool isHard, Func<string, bool> checkAnswer, Action onNextClicked)
    {
        promptText.text = prompt;
        correctAnswer = correct;
        check = checkAnswer;
        onNext = onNextClicked;
        answerChecked = false;

        if (titleText != null) titleText.text = isHard ? HardTitle : EasyTitle;
        if (feedbackText != null) feedbackText.text = "";
        if (inputImage != null) inputImage.color = normalColor;

        answerInput.readOnly = false;
        answerInput.text = "";
        answerInput.Select();
        answerInput.ActivateInputField();
    }

    void OnNextClicked()
    {
        if (!answerChecked)
        {
            // First press: check the answer and show the result.
            bool correct = check(answerInput.text);
            answerChecked = true;
            answerInput.readOnly = true;

            if (inputImage != null)
                inputImage.color = correct ? correctColor : wrongColor;

            if (feedbackText != null)
                feedbackText.text = correct ? "Goed!" : "Helaas, het juiste antwoord is: " + correctAnswer;
        }
        else
        {
            // Second press: next question.
            onNext?.Invoke();
        }
    }
}
