using System;

// Connects the player on this computer to an online match.
public interface IMatchLink
{
    bool IsHost { get; }
    int LocalSeat { get; }
    bool IsAway(int seat);

    // Only a guest sends moves. The host decides its own at once, like in a local game.
    void Send(GameCommand move, Action<GameCommandResult> completed);
}
