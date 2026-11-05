using UnityEngine;

[DisallowMultipleComponent]
public sealed class RollDiceButtonController : TurnPhaseButtonController
{
    protected override TurnPhase InteractablePhase => TurnPhase.WaitingForRoll;

    protected override void ExecuteCommand()
    {
        TurnController.RollDice();
    }
}
