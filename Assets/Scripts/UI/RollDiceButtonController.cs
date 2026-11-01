using UnityEngine;
using UnityEngine.UI;

public class RollDiceButtonController : MonoBehaviour
{
    [SerializeField] private Button button;
    [SerializeField] private TurnController turnController;

    void OnEnable()
    {
        turnController.OnPhaseChanged += ActivateButton;
    }

    private void ActivateButton(TurnPhase phase)
    {
        button.interactable = phase == TurnPhase.WaitingForRoll;
    }
}
