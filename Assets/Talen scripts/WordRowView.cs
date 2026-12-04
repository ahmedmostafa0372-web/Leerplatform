using TMPro;
using UnityEngine;

public class WordRowView : MonoBehaviour
{
    public TMP_Text wordText;
    public TMP_Text translationText;

    public void Setup(WordPair pair)
    {
        wordText.text = pair.word;
        translationText.text = pair.translation;
    }
}