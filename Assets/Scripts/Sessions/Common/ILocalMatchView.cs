using System;
using System.Collections.Generic;

internal interface ILocalMatchView
{
    PlayerState CurrentPlayer { get; }
    IEnumerable<PlayerState> PlayersInSeatOrder { get; }
    bool IsGameOver { get; }
    PlayerState Winner { get; }
    event Action<PlayerState> TurnStarted;
    event Action<PlayerState> GameEnded;
}
