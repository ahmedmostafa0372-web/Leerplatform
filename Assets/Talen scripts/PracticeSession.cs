using System;
using System.Collections.Generic;
using System.Linq;

public enum StepType { Flashcard, MultipleChoice, OpenQuestion, Finished }

public class PracticeStep
{
    public StepType type;
    public WordPair word;

    // What the screen shows as the question.
    public string prompt;

    // Flashcard: the back of the card. Multiple choice / open: the right answer.
    public string correctAnswer;

    // Multiple choice only: the answer options (already shuffled).
    public List<string> options;

    // Open question only: false = translation -> word (easy), true = word -> translation (hard).
    public bool isHard;
}

public class PracticeSession
{
    class OpenWord
    {
        public WordPair pair;
        public bool hard;
    }

    const int GroupSize = 3;
    const int MaxOptions = 4;

    readonly System.Random rng = new System.Random();
    readonly List<WordPair> allWords = new List<WordPair>();
    readonly List<List<WordPair>> groups = new List<List<WordPair>>();
    readonly Queue<PracticeStep> learnQueue = new Queue<PracticeStep>();

    readonly List<OpenWord> pool = new List<OpenWord>();
    readonly Queue<OpenWord> roundQueue = new Queue<OpenWord>();

    int nextGroup = 0;
    bool openPhase = false;
    int learnedCount = 0;
    OpenWord currentOpen;
    OpenWord lastAsked;

    public int TotalWords => allWords.Count;

    // 0 to 1: learned words / total words
    public float Progress => allWords.Count == 0 ? 0f : (float)learnedCount / allWords.Count;

    public PracticeSession(WordList list)
    {
        foreach (WordPair p in list.words)
        {
            if (p != null && !string.IsNullOrWhiteSpace(p.word) && !string.IsNullOrWhiteSpace(p.translation))
                allWords.Add(p);
        }

        // Shuffle once, then cut into groups of 3 for the learn phase.
        List<WordPair> shuffled = new List<WordPair>(allWords);
        Shuffle(shuffled);
        for (int i = 0; i < shuffled.Count; i += GroupSize)
            groups.Add(shuffled.GetRange(i, Math.Min(GroupSize, shuffled.Count - i)));
    }

    // ---------- Public API ----------

    public PracticeStep GetNextStep()
    {
        // Learn phase: flashcards + multiple choice, group by group.
        if (!openPhase)
        {
            if (learnQueue.Count == 0 && nextGroup < groups.Count)
                FillLearnQueue(groups[nextGroup++]);

            if (learnQueue.Count > 0)
                return learnQueue.Dequeue();

            StartOpenPhase();
        }

        // Open phase.
        if (pool.Count == 0)
            return new PracticeStep { type = StepType.Finished };

        if (roundQueue.Count == 0)
            FillRound();

        currentOpen = roundQueue.Dequeue();

        return new PracticeStep
        {
            type = StepType.OpenQuestion,
            word = currentOpen.pair,
            isHard = currentOpen.hard,
            prompt = currentOpen.hard ? currentOpen.pair.word : currentOpen.pair.translation,
            correctAnswer = currentOpen.hard ? currentOpen.pair.translation : currentOpen.pair.word
        };
    }

    // Call this after the user answers an open question. Returns true if correct.
    public bool SubmitOpenAnswer(string answer)
    {
        if (currentOpen == null) return false;

        string expected = currentOpen.hard ? currentOpen.pair.translation : currentOpen.pair.word;
        bool correct = Normalize(answer) == Normalize(expected);
        lastAsked = currentOpen;

        if (correct)
        {
            if (!currentOpen.hard)
            {
                currentOpen.hard = true;            // next time: the harder version
            }
            else
            {
                pool.Remove(currentOpen);           // learned: out of the pool
                learnedCount++;
            }
        }
        // Wrong: nothing changes, so the same level is asked again next round.

        return correct;
    }

    // ---------- Learn phase ----------

    void FillLearnQueue(List<WordPair> group)
    {
        // 1) Flashcards, one step per word.
        foreach (WordPair p in group)
        {
            learnQueue.Enqueue(new PracticeStep
            {
                type = StepType.Flashcard,
                word = p,
                prompt = p.word,
                correctAnswer = p.translation
            });
        }

        // 2) Multiple choice for the same words, in random order.
        List<WordPair> mcOrder = new List<WordPair>(group);
        Shuffle(mcOrder);
        foreach (WordPair p in mcOrder)
        {
            learnQueue.Enqueue(new PracticeStep
            {
                type = StepType.MultipleChoice,
                word = p,
                prompt = p.word,
                correctAnswer = p.translation,
                options = MakeOptions(p)
            });
        }
    }

    List<string> MakeOptions(WordPair correct)
    {
        List<string> options = new List<string> { correct.translation };

        List<string> others = allWords
            .Where(w => w != correct && Normalize(w.translation) != Normalize(correct.translation))
            .Select(w => w.translation)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        Shuffle(others);
        for (int i = 0; i < others.Count && options.Count < MaxOptions; i++)
            options.Add(others[i]);

        Shuffle(options);
        return options;
    }

    void StartOpenPhase()
    {
        openPhase = true;
        foreach (WordPair p in allWords)
            pool.Add(new OpenWord { pair = p, hard = false });
    }

    void FillRound()
    {
        List<OpenWord> round = new List<OpenWord>(pool);
        Shuffle(round);

        // Don't start a new round with the word that was just asked.
        if (round.Count > 1 && round[0] == lastAsked)
        {
            int swap = rng.Next(1, round.Count);
            OpenWord temp = round[0];
            round[0] = round[swap];
            round[swap] = temp;
        }

        foreach (OpenWord w in round)
            roundQueue.Enqueue(w);
    }

    // ---------- Helpers ----------

    static string Normalize(string s)
    {
        return (s ?? "").Trim().ToLowerInvariant();
    }

    void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            T temp = list[i];
            list[i] = list[j];
            list[j] = temp;
        }
    }
}
