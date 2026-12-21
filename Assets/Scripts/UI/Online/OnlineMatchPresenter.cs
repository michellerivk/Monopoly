using System.Linq;

// Decides what the panel over an online match says. It changes nothing.
internal static class OnlineMatchPresenter
{
    public static OnlineMatchPanelModel Present(NetworkConnectionState connection, LobbyState lobby)
    {
        bool migrating = connection == NetworkConnectionState.Migrating;
        bool playing = lobby?.Phase == LobbyPhase.Playing;
        return new OnlineMatchPanelModel
        {
            IsWaiting = !playing || migrating,
            Heading = migrating ? "THE HOST LEFT" : "WAITING FOR PLAYERS",
            Players = lobby == null ? string.Empty : string.Join("\n", lobby.Seats.Select(Describe)),
            Status = migrating ? "Finding a new host. Everyone returns to the lobby."
                // Milestone 7 replaces this text with the first online turn.
                : playing ? "Everyone is here. Online turns are not available yet."
                : "The match starts when everyone is ready.",
            CanLeave = connection == NetworkConnectionState.Connected
        };
    }

    private static string Describe(LobbySeat seat) =>
        $"{seat.Name} · {(seat.Step >= StartStep.SceneReady ? "READY" : "LOADING")}";
}
