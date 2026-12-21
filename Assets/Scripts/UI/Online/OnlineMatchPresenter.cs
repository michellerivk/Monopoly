using System.Linq;

// Decides what the panel over an online match says. It changes nothing.
internal static class OnlineMatchPresenter
{
    public static OnlineMatchPanelModel Present(NetworkConnectionState connection, LobbyState lobby, LobbySeat local)
    {
        bool migrating = connection == NetworkConnectionState.Migrating;
        bool running = lobby?.Phase == LobbyPhase.Playing;
        bool playing = running && local?.Step == StartStep.MatchShown && !migrating;
        return new OnlineMatchPanelModel
        {
            IsWaiting = !playing,
            Heading = migrating ? "THE HOST LEFT" : running ? "ONE MOMENT" : "WAITING FOR PLAYERS",
            Players = lobby == null || running ? string.Empty : string.Join("\n", lobby.Seats.Select(Describe)),
            Status = migrating ? running ? "Finding a new host. The match goes on in a moment."
                    : "Finding a new host. Everyone returns to the lobby."
                : running ? "Connecting you with the running match."
                : "The match starts when everyone is ready.",
            CanLeave = connection == NetworkConnectionState.Connected,
            CanEndMatch = playing && local.IsHost
        };
    }

    private static string Describe(LobbySeat seat) =>
        $"{seat.Name} · {(seat.Step >= StartStep.SceneReady ? "READY" : "LOADING")}";
}
