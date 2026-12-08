using TMPro;
using UnityEngine;

public class ListDetail : MonoBehaviour
{
    public TMP_Text titleText;
    public Transform content;        // Content of the Scroll View
    public GameObject rowPrefab;     // WordRowView prefab

    public void Refresh()
    {
        WordList list = WordManager.Instance.SelectedList;

        titleText.text = string.IsNullOrEmpty(list.title) ? "Zonder titel" : list.title;

        foreach (Transform child in content)
            Destroy(child.gameObject);

        foreach (WordPair pair in list.words)
        {
            var row = Instantiate(rowPrefab, content).GetComponent<WordRowView>();
            row.Setup(pair);
        }
    }
}