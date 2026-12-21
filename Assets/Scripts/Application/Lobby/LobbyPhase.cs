public enum LobbyPhase : byte
{
    // Players can join and change their seat.
    Open,
    // Everyone confirms the final list of players.
    Confirming,
    // Everyone opens the match and shows the host's state.
    Loading,
    Playing
}
