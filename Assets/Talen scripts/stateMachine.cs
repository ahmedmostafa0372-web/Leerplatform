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
    public Canvas testCanvas;
    public GraphicRaycaster testCaster;
    public Canvas memoryCanvas;
    public GraphicRaycaster memoryCaster;
    public MemoryController memory;
    public ListCreator creator;
    public TestController test;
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
        testCanvas.enabled = false;
        testCaster.enabled = false;
        memoryCanvas.enabled = false;
        memoryCaster.enabled = false;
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
                creator.StartNew();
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

            case "test":
                DisableAll();
                testCanvas.enabled = true;
                testCaster.enabled = true;
                test.StartTest();
                break;

            case "memory":
                DisableAll();
                memoryCanvas.enabled = true;
                memoryCaster.enabled = true;
                memory.StartGame();
                break;

            case "editList":
                DisableAll();
                makeListCanvas.enabled = true;
                makeListCaster.enabled = true;
                creator.StartEdit();
                break;
        }


    }
}
