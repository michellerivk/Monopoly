using System.Collections.Generic;

internal sealed class LocalPawnMovement
{
    private readonly int spaceCount;
    private readonly LocalTurnPresentation presentation;

    public LocalPawnMovement(int spaceCount, LocalTurnPresentation presentation)
    {
        this.spaceCount = spaceCount;
        this.presentation = presentation;
    }

    public void MoveForward(PawnController pawn, int spaces)
    {
        IEnumerable<BoardMovementStep> steps = BoardMovement.Forward(pawn.CurrentSpaceIndex, spaces, spaceCount);
        foreach (BoardMovementStep step in steps) ApplyStep(pawn, step);
    }

    public void MoveDirect(PawnController pawn, int destination) =>
        ApplyStep(pawn, BoardMovement.Direct(destination, spaceCount));

    public void MoveBackward(PawnController pawn, int spaces) =>
        ApplyStep(pawn, BoardMovement.Backward(pawn.CurrentSpaceIndex, spaces, spaceCount));

    private void ApplyStep(PawnController pawn, BoardMovementStep step)
    {
        presentation.Play(pawn.PlayStep(step.SpaceIndex));
        pawn.PlayerState.MoveToSpace(step.SpaceIndex);
        if (!step.AwardsGo) return;

        pawn.PlayerState.AddMoney(pawn.PassGoReward);
        presentation.Show(pawn.ShowPassGo);
    }
}
