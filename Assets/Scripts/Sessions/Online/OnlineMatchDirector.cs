using System;
using System.Linq;
using UnityEngine;

// Moves this computer between the menu and the online match, whenever the room says so. Lives with the room.
[DisallowMultipleComponent]
public sealed class OnlineMatchDirector : MonoBehaviour, IMatchScene
{
    [SerializeField] private NetworkGameSession session;

    private Guid opened;
    private LocalGameSession game;
    private OnlineMatchPanel panel;
    private OnlineMatch connection;
    private JsonSavedSeatStore savedSeat;
    private bool isSeatSaved;
    private bool leaving;

    private void Awake()
    {
        if (session == null) throw new InvalidOperationException($"{name} has no online session assigned.");
        session.MatchScene = this;
        savedSeat = SavedSeatFile.Open();
    }

    private void Update()
    {
        if (leaving) return;

        RememberTheSeat();
        FollowTheRoom();
        FollowTheHost();
        if (opened != Guid.Empty && panel == null) OpenPanel();
    }

    private void OnDestroy()
    {
        if (game != null) game.Updated -= Share;
    }

    // The way back is only worth keeping while a match runs and has no winner yet.
    private void RememberTheSeat()
    {
        if (session.State != NetworkConnectionState.Connected || session.Lobby?.State == null) return;

        bool isPlaying = session.Lobby.State.Phase == LobbyPhase.Playing && (game == null || !game.IsGameOver);
        if (isPlaying == isSeatSaved) return;

        isSeatSaved = isPlaying;
        if (isPlaying) savedSeat.TrySave(session.DescribeSeat());
        else savedSeat.Clear();
    }

    private void FollowTheRoom()
    {
        Guid wanted = MatchToShow();
        if (wanted == opened) return;

        // A scene change that is already running has to finish first.
        SceneSwitcher scenes = FindAnyObjectByType<SceneSwitcher>();
        if (scenes == null || scenes.IsLoading) return;

        if (opened == Guid.Empty)
        {
            opened = wanted;
            scenes.LoadMatch(DescribeMatch());
            return;
        }

        // The menu always comes between two matches.
        opened = Guid.Empty;
        game = null;
        panel = null;
        scenes.LoadMainMenu();
    }

    // After the host was lost the board stays open and goes on with the new connection.
    private void FollowTheHost()
    {
        if (game == null || session.Match == null || ReferenceEquals(session.Match, connection)) return;

        connection = session.Match;
        game.ContinueWith(connection);
        ConnectExits();
        if (connection.IsHost && session.Lobby.State.Phase == LobbyPhase.Playing)
            Announce("The host left. You are the host now.");
    }

    private void ConnectExits() => FindAnyObjectByType<GameFinishedController>(FindObjectsInactive.Include)
        ?.UseOnlineExits(session.Lobby?.IsHost == true ? EndMatch : null, Leave);

    private void EndMatch() => session.Lobby?.CancelStart();

    private void AnnounceNewHost(bool isUndone)
    {
        string name = session.Lobby?.State?.Seats.FirstOrDefault(seat => seat.IsHost)?.Name;
        Announce(isUndone
            ? $"The host left. {name} is the host now. The last move was undone."
            : $"The host left. {name} is the host now.");
    }

    private static void Announce(string message) => FindAnyObjectByType<GameMessageController>()?.ShowNotice(message);

    private Guid MatchToShow()
    {
        if (session.State is not (NetworkConnectionState.Connected or NetworkConnectionState.Migrating)) return Guid.Empty;

        LobbyState lobby = session.Lobby?.State;
        return lobby?.Phase is LobbyPhase.Loading or LobbyPhase.Playing ? lobby.MatchId : Guid.Empty;
    }

    private MatchLaunch DescribeMatch()
    {
        LobbyState lobby = session.Lobby.State;
        var players = new PlayerSetupData(lobby.Seats.Select(seat => new PlayerSetupEntry(seat.Name, seat.PawnId)));
        return MatchLaunch.Online(lobby.MatchId, players, session.Match);
    }

    private void OpenPanel()
    {
        if (!IsReady(opened)) return;

        panel = FindAnyObjectByType<OnlineMatchPanel>(FindObjectsInactive.Include);
        if (panel != null) panel.Open(session, Leave, EndMatch);
        ConnectExits();
    }

    private async void Leave()
    {
        if (leaving) return;

        leaving = true;
        SceneSwitcher scenes = FindAnyObjectByType<SceneSwitcher>();
        try { await session.CloseAsync(); }
        catch (Exception error) { Debug.LogException(error); }
        if (scenes != null) scenes.LoadMainMenu();
    }

    public bool IsReady(Guid matchId)
    {
        if (matchId == Guid.Empty || matchId != opened) return false;

        if (game == null) FindGame();
        return game != null && game.HasStarted && game.MatchId == matchId;
    }

    private void FindGame()
    {
        game = FindAnyObjectByType<LocalGameSession>();
        if (game == null) return;

        connection = session.Match;
        game.Updated += Share;
    }

    // Runs after every move this board has decided, whoever made it. A guest's board never decides one.
    private void Share(MatchUpdate update)
    {
        if (session.Match?.IsHost == true) session.Match.Share(Pack(update));
    }

    public SharedMatchState Capture() => Pack(null);

    private SharedMatchState Pack(MatchUpdate update)
    {
        MatchSnapshot snapshot = game.CaptureSnapshot();
        return new SharedMatchState(snapshot.Revision, JsonMatchStateCodec.Write(snapshot, update));
    }

    public GameCommandResult Execute(int seat, GameCommand move) => game.Execute(seat, move);

    public GameCommand ChooseMoveFor(int seat) =>
        game.StateReader.Read(new GameCommandActor(seat)).DecisionId == null
            ? null
            : SimpleMoves.Choose(game.CaptureSnapshot(), seat, game.PawnControllers[seat].CurrentSpaceIndex);

    public bool TryShow(SharedMatchState state)
    {
        if (!JsonMatchStateCodec.TryRead(state.Content, out MatchSnapshot snapshot, out MatchUpdate update))
        {
            Debug.LogWarning("The match from the host could not be read.");
            return false;
        }

        try
        {
            if (session.Match.IsShown)
            {
                game.ApplySnapshot(snapshot, update);
                return true;
            }

            // The first state from this host does not continue what is on screen, so it is shown at once.
            long before = game.CurrentPlayer == null ? -1 : game.CaptureSnapshot().Revision;
            game.ApplySnapshot(snapshot);
            if (before >= 0) AnnounceNewHost(isUndone: before > snapshot.Revision);
            return true;
        }
        catch (InvalidOperationException error)
        {
            Debug.LogWarning($"The match from the host could not be shown: {error.Message}");
            return false;
        }
    }
}
