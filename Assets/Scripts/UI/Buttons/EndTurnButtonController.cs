using UnityEngine;

[DisallowMultipleComponent]
public sealed class EndTurnButtonController : TurnPhaseButtonController
{
    protected override TurnPhase InteractablePhase => TurnPhase.WaitingForEndTurn;

    protected override void ExecuteCommand()
    {
        TurnController.EndTurn();
    }
}
