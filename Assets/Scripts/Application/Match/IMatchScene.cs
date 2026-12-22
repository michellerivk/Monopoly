using System;

// This computer's copy of the match.
public interface IMatchScene
{
    bool IsReady(Guid matchId);
    SharedMatchState Capture();
    bool TryShow(SharedMatchState state);

    // Decides a move with the rules of the game. Only the host does this.
    GameCommandResult Execute(int seat, GameCommand move);

    // A simple move for a player who is away, or nothing if the match is not waiting for them.
    GameCommand ChooseMoveFor(int seat);
}
