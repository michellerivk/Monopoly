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
        if (opened != Guid.Empty && panel == null) OpenPanel();
    }

    // The way back is only worth keeping while a match runs and has no winner yet.
    // A host has none: until Milestone 9 the match ends when the host leaves.
    private void RememberTheSeat()
    {
        if (session.State != NetworkConnectionState.Connected || session.Lobby?.State == null) return;

        bool isPlaying = session.Lobby.State.Phase == LobbyPhase.Playing && !session.Lobby.IsHost &&
            (game == null || !game.IsGameOver);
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
        if (panel != null) panel.Open(session, Leave, session.Lobby.CancelStart);
        FindAnyObjectByType<GameFinishedController>(FindObjectsInactive.Include)
            ?.UseOnlineExits(session.Lobby.IsHost ? session.Lobby.CancelStart : null, Leave);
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
        if (game != null && session.Match.IsHost) game.Updated += Share;
    }

    // Runs after every move the host has accepted, whoever made it.
    private void Share(MatchUpdate update) => session.Match?.Share(Pack(update));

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
            // Someone who comes back has no earlier state on screen that a move could continue.
            game.ApplySnapshot(snapshot, session.Match.IsShown ? update : null);
            return true;
        }
        catch (InvalidOperationException error)
        {
            Debug.LogWarning($"The match from the host could not be shown: {error.Message}");
            return false;
        }
    }
}
