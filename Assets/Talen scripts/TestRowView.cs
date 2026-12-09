using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TestRowView : MonoBehaviour
{
    public TMP_Text promptText;          // the given word
    public TMP_InputField answerInput;   // where the user types the answer
    public TMP_Text correctText;         // optional: shows the right answer when wrong

    string expected;
    Image inputImage;
    Color normalColor = Color.white;

    void Awake()
    {
        inputImage = answerInput.GetComponent<Image>();
        if (inputImage != null) normalColor = inputImage.color;
    }

    public void Setup(string prompt, string expectedAnswer, Action onChanged)
    {
        promptText.text = prompt;
        expected = expectedAnswer;

        answerInput.text = "";
        answerInput.readOnly = false;
        if (inputImage != null) inputImage.color = normalColor;
        if (correctText != null) correctText.text = "";

        answerInput.onValueChanged.AddListener(_ => onChanged?.Invoke());
    }

    public bool IsFilled
    {
        get { return !string.IsNullOrWhiteSpace(answerInput.text); }
    }

    // Checks the answer, colors the row, returns true if correct.
    public bool Check(Color correctColor, Color wrongColor)
    {
        bool correct = Normalize(answerInput.text) == Normalize(expected);

        answerInput.readOnly = true;
        if (inputImage != null) inputImage.color = correct ? correctColor : wrongColor;
        if (correctText != null) correctText.text = correct ? "" : expected;

        return correct;
    }

    static string Normalize(string s)
    {
        return (s ?? "").Trim().ToLowerInvariant();
    }
}
