using System.Collections.Generic;

internal sealed class LocalPawnMovement
{
    private readonly int spaceCount;
    private readonly IMatchEventRecorder events;

    public LocalPawnMovement(int spaceCount, IMatchEventRecorder events)
    {
        this.spaceCount = spaceCount;
        this.events = events;
    }

    public void MoveForward(PawnController pawn, int spaces) =>
        Move(pawn, BoardMovement.Forward(pawn.CurrentSpaceIndex, spaces, spaceCount));

    public void MoveDirect(PawnController pawn, int destination) =>
        Move(pawn, new[] { BoardMovement.Direct(destination, spaceCount) });

    public void MoveBackward(PawnController pawn, int spaces) =>
        Move(pawn, new[] { BoardMovement.Backward(pawn.CurrentSpaceIndex, spaces, spaceCount) });

    private void Move(PawnController pawn, IEnumerable<BoardMovementStep> steps)
    {
        List<int> path = new();
        foreach (BoardMovementStep step in steps)
        {
            pawn.PlayerState.MoveToSpace(step.SpaceIndex);
            path.Add(step.SpaceIndex);
            if (!step.AwardsGo) continue;

            // The reward shows when the pawn reaches Go, so the move is recorded in two parts.
            RecordMove(pawn, path);
            pawn.PlayerState.AddMoney(pawn.PassGoReward);
            events.Record(new GoPassedEvent(pawn.PlayerId, pawn.PassGoReward));
        }
        RecordMove(pawn, path);
    }

    private void RecordMove(PawnController pawn, List<int> path)
    {
        if (path.Count == 0) return;
        events.Record(new PawnMovedEvent(pawn.PlayerId, path));
        path.Clear();
    }
}
