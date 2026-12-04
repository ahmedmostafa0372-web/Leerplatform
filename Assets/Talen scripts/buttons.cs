using UnityEngine;

public class Startmenu : MonoBehaviour
{
    public stateMachine stateMachine;
    public string targetState;
    public void ClickAction()
    {
        Debug.Log("ClickAction on: " + gameObject.name + " -> " + targetState, gameObject);
        stateMachine.StateMachine(targetState);
    }
}
