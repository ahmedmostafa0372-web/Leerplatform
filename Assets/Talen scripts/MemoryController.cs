using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MemoryController : MonoBehaviour
{
    [Header("Screen")]
    public TMP_Text titleText;          // optional: shows the list title
    public TMP_Text statusText;         // optional: moves / pairs / win message
    public Transform cardsParent;       // the object with the Grid Layout Group
    public GameObject cardPrefab;       // the MemoryCard prefab
    public Button restartButton;        // optional: "Opnieuw"

    [Header("Settings")]
    public int pairCount = 10;          // 10 pairs = 20 cards
    public float mismatchDelay = 1f;    // seconds a wrong pair stays visible

    readonly List<MemoryCard> cards = new List<MemoryCard>();
    MemoryCard first;
    MemoryCard second;
    bool busy;
    int moves;
    int matchedPairs;
    int totalPairs;

    void Awake()
    {
        if (restartButton != null)
            restartButton.onClick.AddListener(StartGame);
    }

    // Called by the stateMachine when the "memory" state starts.
    public void StartGame()
    {
        StopAllCoroutines();

        WordList list = WordManager.Instance.SelectedList;
        if (titleText != null)
            titleText.text = string.IsNullOrEmpty(list.title) ? "Memory" : list.title;

        // Remove old cards.
        cards.Clear();
        for (int i = cardsParent.childCount - 1; i >= 0; i--)
        {
            GameObject old = cardsParent.GetChild(i).gameObject;
            old.SetActive(false);
            Destroy(old);
        }

        // Valid pairs, shuffled; take the first 10 (or fewer if the list is short).
        List<WordPair> valid = new List<WordPair>();
        foreach (WordPair p in list.words)
        {
            if (p != null && !string.IsNullOrWhiteSpace(p.word) && !string.IsNullOrWhiteSpace(p.translation))
                valid.Add(p);
        }
        Shuffle(valid);

        totalPairs = Mathf.Min(pairCount, valid.Count);
        first = null;
        second = null;
        busy = false;
        moves = 0;
        matchedPairs = 0;

        if (totalPairs < 2)
        {
            if (statusText != null)
                statusText.text = "Voeg minstens 2 woordparen toe om memory te spelen.";
            return;
        }

        // Two cards per pair: the word and its translation.
        List<(int id, string text)> cardData = new List<(int id, string text)>();
        for (int i = 0; i < totalPairs; i++)
        {
            cardData.Add((i, valid[i].word));
            cardData.Add((i, valid[i].translation));
        }
        Shuffle(cardData);

        foreach (var data in cardData)
        {
            MemoryCard card = Instantiate(cardPrefab, cardsParent).GetComponent<MemoryCard>();
            card.Setup(data.id, data.text, OnCardClicked);
            cards.Add(card);
        }

        UpdateStatus();
    }

    void OnCardClicked(MemoryCard card)
    {
        if (busy || card.IsFaceUp || card.IsMatched) return;

        card.FlipUp();

        if (first == null)
        {
            first = card;
            return;
        }

        second = card;
        moves++;

        if (first.PairId == second.PairId)
        {
            first.SetMatched();
            second.SetMatched();
            matchedPairs++;
            first = null;
            second = null;
            UpdateStatus();

            if (matchedPairs == totalPairs)
                Win();
        }
        else
        {
            UpdateStatus();
            StartCoroutine(FlipBack());
        }
    }

    IEnumerator FlipBack()
    {
        busy = true;
        yield return new WaitForSeconds(mismatchDelay);

        first.FlipDown();
        second.FlipDown();
        first = null;
        second = null;
        busy = false;
    }

    void Win()
    {
        if (statusText != null)
            statusText.text = "Gewonnen! Je had " + moves + " beurten nodig.";
    }

    void UpdateStatus()
    {
        if (statusText != null)
            statusText.text = "Beurten: " + moves + "   Paren: " + matchedPairs + " / " + totalPairs;
    }

    void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            T temp = list[i];
            list[i] = list[j];
            list[j] = temp;
        }
    }
}
