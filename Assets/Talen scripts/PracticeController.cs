using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PracticeController : MonoBehaviour
{
    [Header("Progress bar (fill in what your bar uses)")]
    public Slider progressSlider;
    public Image progressFill;        // only if your bar is an Image with Fill Method = Horizontal
    public TMP_Text progressText;     // the "33%" text

    [Header("Flashcard screen")]
    public GameObject flashcardPanel;
    public FlashcardView flashcardView;

    [Header("Multiple choice screen")]
    public GameObject multipleChoicePanel;
    public MultipleChoiceView multipleChoiceView;

    [Header("Open question screen")]
    public GameObject openQuestionPanel;
    public OpenQuestionView openQuestionView;

    [Header("Other")]
    public stateMachine states;       // the object with your stateMachine script

    PracticeSession session;

    // Called by the stateMachine when the "practice" state starts.
    public void StartSession()
    {
        session = new PracticeSession(WordManager.Instance.SelectedList);
        ShowNext();
    }

    void ShowNext()
    {
        PracticeStep step = session.GetNextStep();

        HideAllPanels();
        UpdateProgress();

        switch (step.type)
        {
            case StepType.Flashcard:
                flashcardPanel.SetActive(true);
                flashcardView.Show(step.prompt, step.correctAnswer, ShowNext);
                break;

            case StepType.MultipleChoice:
                multipleChoicePanel.SetActive(true);
                multipleChoiceView.Show(step.prompt, step.options, step.correctAnswer, ShowNext);
                break;

            case StepType.OpenQuestion:
                openQuestionPanel.SetActive(true);
                openQuestionView.Show(step.prompt, step.correctAnswer, step.isHard, CheckOpenAnswer, ShowNext);
                break;

            default:
                // Finished: all words learned. (A "Klaar!" screen can come later.)
                Debug.Log("Practice finished.");
                states.StateMachine("onList");
                break;
        }
    }

    // Called by the open question screen when the user presses "Ga door" the first time.
    bool CheckOpenAnswer(string answer)
    {
        bool correct = session.SubmitOpenAnswer(answer);
        UpdateProgress();   // the bar goes up right away when a word is learned
        return correct;
    }

    void HideAllPanels()
    {
        flashcardPanel.SetActive(false);
        multipleChoicePanel.SetActive(false);
        openQuestionPanel.SetActive(false);
    }

    void UpdateProgress()
    {
        float p = session.Progress;

        if (progressSlider != null) progressSlider.value = p;
        if (progressFill != null) progressFill.fillAmount = p;
        if (progressText != null) progressText.text = Mathf.RoundToInt(p * 100f) + "%";
    }
}