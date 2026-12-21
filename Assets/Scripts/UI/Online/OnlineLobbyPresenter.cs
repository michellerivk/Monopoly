using System.Linq;

// Decides what the lobby screen shows. It changes nothing.
internal sealed class OnlineLobbyPresenter
{
    private readonly PawnCatalogSO pawns;

    public OnlineLobbyPresenter(PawnCatalogSO pawns) => this.pawns = pawns;

    public OnlineLobbyModel Present(NetworkGameSession session, bool hosting, bool opening)
    {
        NetworkConnectionState state = session != null ? session.State : NetworkConnectionState.Idle;
        return state is NetworkConnectionState.Connected or NetworkConnectionState.Migrating && session.Lobby?.State != null
            ? PresentRoom(session, state == NetworkConnectionState.Migrating)
            : PresentForm(session, state, hosting, opening);
    }

    public PawnChoiceStatus[] PresentPawns(LobbyState lobby, LobbySeat local) => pawns.Pawns.Select(pawn =>
    {
        LobbySeat owner = lobby.Seats.FirstOrDefault(seat => seat.PawnId == pawn.PawnId);
        return owner == null ? new PawnChoiceStatus("AVAILABLE", true)
            : owner.Key == local.Key ? new PawnChoiceStatus("SELECTED", true)
            : new PawnChoiceStatus($"TAKEN BY {owner.Name}", false);
    }).ToArray();

    private static OnlineLobbyModel PresentForm(NetworkGameSession session, NetworkConnectionState state, bool hosting,
        bool opening)
    {
        bool idle = state == NetworkConnectionState.Idle;
        string status = state switch
        {
            NetworkConnectionState.Connecting => hosting ? "Creating room..." : "Joining room...",
            NetworkConnectionState.Connected => "Joining the lobby...",
            NetworkConnectionState.Migrating => "The host left. Finding a new host...",
            NetworkConnectionState.Leaving => "Leaving room...",
            _ => IdleStatus(session, hosting, opening)
        };
        return new OnlineLobbyModel
        {
            Joining = !hosting,
            Busy = opening || !idle,
            Heading = hosting ? "HOST GAME" : "JOIN GAME",
            Status = status,
            PrimaryText = hosting ? "CREATE ROOM" : "JOIN ROOM",
            CanUsePrimary = !opening && idle && session != null && NetworkGameSession.IsAvailable
        };
    }

    private static string IdleStatus(NetworkGameSession session, bool hosting, bool opening)
    {
        if (!NetworkGameSession.IsAvailable) return OnlineFailureMessages.For(SessionFailure.OnlineUnavailable);
        if (opening) return string.Empty;
        if (session == null) return OnlineFailureMessages.For(SessionFailure.ConfigurationMissing);
        if (session.Failure != SessionFailure.None) return OnlineFailureMessages.For(session.Failure);
        return hosting ? string.Empty : "Use the region shown in the host’s room.";
    }

    private OnlineLobbyModel PresentRoom(NetworkGameSession session, bool migrating)
    {
        OnlineLobby lobby = session.Lobby;
        LobbyState state = lobby.State;
        LobbySeat local = lobby.LocalSeat;
        bool isOpen = state.Phase == LobbyPhase.Open;
        bool canEdit = !migrating && isOpen && local != null;
        return new OnlineLobbyModel
        {
            InRoom = true,
            Busy = migrating,
            CanEditName = canEdit,
            Heading = "ONLINE ROOM",
            Status = migrating ? "The host left. Finding a new host..." : RoomStatus(lobby, state, local),
            PrimaryText = lobby.IsHost ? isOpen ? "START GAME" : "CANCEL START"
                : local?.IsReady == true ? "CANCEL READY" : "READY",
            CanUsePrimary = !migrating && (lobby.IsHost
                ? !isOpen || lobby.CanStart == LobbyResult.Accepted
                : canEdit),
            Code = session.Invite,
            RegionName = session.RegionDisplayName,
            LocalName = local?.Name ?? string.Empty,
            Rows = state.Seats.Select(seat => new OnlineLobbyRowModel
            {
                Key = seat.Key,
                Name = seat.Name,
                Pawn = pawns.Find(seat.PawnId),
                // A tick replaces the text once a guest is ready.
                Status = seat.IsHost ? "HOST" : seat.IsReady ? string.Empty : "NOT READY",
                IsReady = seat.IsReady && !seat.IsHost,
                CanChoosePawn = canEdit && seat.Key == local.Key,
                CanKick = !migrating && lobby.IsHost && !seat.IsHost
            }).ToArray()
        };
    }

    private static string RoomStatus(OnlineLobby lobby, LobbyState state, LobbySeat local)
    {
        if (state.Phase != LobbyPhase.Open) return "Everyone is ready. Starting...";
        if (lobby.LastResult == LobbyResult.PawnUnavailable) return "That pawn was just taken. Choose another one.";
        if (lobby.LastResult == LobbyResult.InvalidName) return "Enter a name with at least one letter.";
        if (!lobby.IsHost)
            return local?.IsReady == true ? "Waiting for the host to start." : "Choose your pawn, then press Ready.";

        return lobby.CanStart switch
        {
            LobbyResult.NotEnoughPlayers => "Share the code and region. You need another player.",
            LobbyResult.PlayersNotReady => "Waiting for everyone to be ready.",
            _ => "Everyone is ready."
        };
    }
}
