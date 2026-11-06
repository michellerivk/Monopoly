using UnityEngine;

[DisallowMultipleComponent]
[AddComponentMenu("Debug/Forced Dice Roll Button")]
public sealed class ForcedDiceRollDebugButton : TurnPhaseButtonController
{
    [Tooltip("The exact number of spaces the active pawn should move. " +
             "Because this is represented by two real dice, the allowed total is 2 through 12. " +
             "Totals 2 and 12 are doubles and will trigger the normal doubles rules.")]
    [SerializeField, Range(2, 12)] private int forcedTotal = 7;

    protected override TurnPhase InteractablePhase => TurnPhase.WaitingForRoll;

    protected override void ExecuteCommand()
    {
        TurnController.RollDice(CreateRollWithTotal(forcedTotal));
    }

    private static DiceRoll CreateRollWithTotal(int total)
    {
        int dieA = Mathf.Max(1, total - 6);
        int dieB = total - dieA;

        return new DiceRoll(dieA, dieB);
    }
}
