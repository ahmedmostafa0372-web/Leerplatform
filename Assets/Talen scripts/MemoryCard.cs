using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MemoryCard : MonoBehaviour
{
    public TMP_Text label;          // the text on the card (word or translation)
    public Button button;           // the card itself
    public Image background;        // the card's background image

    public Color faceDownColor = new Color(0.36f, 0.55f, 0.93f);
    public Color faceUpColor = Color.white;
    public Color matchedColor = new Color(0.72f, 0.93f, 0.76f);

    public int PairId { get; private set; }
    public bool IsFaceUp { get; private set; }
    public bool IsMatched { get; private set; }

    public void Setup(int pairId, string text, Action<MemoryCard> onClicked)
    {
        PairId = pairId;
        label.text = text;
        IsMatched = false;
        SetFaceUp(false);

        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(() => onClicked(this));
    }

    public void FlipUp()
    {
        SetFaceUp(true);
    }

    public void FlipDown()
    {
        SetFaceUp(false);
    }

    public void SetMatched()
    {
        IsMatched = true;
        IsFaceUp = true;
        label.enabled = true;
        background.color = matchedColor;
    }

    void SetFaceUp(bool up)
    {
        IsFaceUp = up;
        label.enabled = up;
        background.color = up ? faceUpColor : faceDownColor;
    }
}
