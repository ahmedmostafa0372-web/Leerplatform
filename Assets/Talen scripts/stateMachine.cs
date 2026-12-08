using UnityEngine;
using UnityEngine.UI;

public class stateMachine : MonoBehaviour
{

    public Canvas chooseListCanvas;
    public GraphicRaycaster chooseListCaster;
    public Canvas makeListCanvas;
    public GraphicRaycaster makeListCaster;
    public Canvas onListCanvas;
    public GraphicRaycaster onListCaster;
    public Canvas flashcardCanvas;
    public GraphicRaycaster flashcardCaster;
    public Canvas practiceCanvas;
    public GraphicRaycaster practiceCaster;
    public PracticeController practice;


    public ListOverview overview;
    public ListDetail detail;

    private void Start()
    {
        StateMachine("chooseList");
    }

    private void DisableAll()
    {
        chooseListCanvas.enabled = false;
        chooseListCaster.enabled = false;
        makeListCanvas.enabled = false;
        makeListCaster.enabled = false;
        onListCanvas.enabled = false;
        onListCaster.enabled = false;
        flashcardCanvas.enabled = false;
        flashcardCaster.enabled = false;
        practiceCanvas.enabled = false;
        practiceCaster.enabled = false;
    }

    public void StateMachine(string state)
    {
        Debug.Log("StateMachine called with: " + state + "\n" + System.Environment.StackTrace);
        switch (state)
        {
            case "chooseList":
                DisableAll();
                chooseListCanvas.enabled = true;
                chooseListCaster.enabled = true;
                overview.Refresh();
                break;

            case "makeList":
                DisableAll();
                makeListCanvas.enabled = true;
                makeListCaster.enabled = true;
                break;

            case "onList":
                DisableAll();
                onListCanvas.enabled = true;
                onListCaster.enabled = true;
                detail.Refresh();
                break;

            case "practice":
                DisableAll();
                practiceCanvas.enabled = true;
                practiceCaster.enabled = true;
                practice.StartSession();
                break;
        }


    }
}
