using System;
using System.IO;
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
    private bool leaving;

    private void Awake()
    {
        if (session == null) throw new InvalidOperationException($"{name} has no online session assigned.");
        session.MatchScene = this;
    }

    private void Update()
    {
        if (leaving) return;

        FollowTheRoom();
        if (opened != Guid.Empty && panel == null) OpenPanel();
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
        return MatchLaunch.Online(lobby.MatchId, players, session.Lobby.IsHost);
    }

    private void OpenPanel()
    {
        if (!IsReady(opened)) return;

        panel = FindAnyObjectByType<OnlineMatchPanel>(FindObjectsInactive.Include);
        if (panel != null) panel.Open(session, Leave);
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

        if (game == null) game = FindAnyObjectByType<LocalGameSession>();
        return game != null && game.HasStarted && game.MatchId == matchId;
    }

    public byte[] CaptureState()
    {
        using var stream = new MemoryStream();
        JsonCheckpointCodec.Write(stream, game.CaptureSnapshot());
        return stream.ToArray();
    }

    public bool TryShowState(byte[] state)
    {
        using var stream = new MemoryStream(state);
        CheckpointLoadResult read = JsonCheckpointCodec.Read(stream);
        if (!read.Succeeded)
        {
            Debug.LogWarning($"The match from the host could not be read: {read.Message}");
            return false;
        }

        try
        {
            game.ApplySnapshot(read.Snapshot);
            return true;
        }
        catch (InvalidOperationException error)
        {
            Debug.LogWarning($"The match from the host could not be shown: {error.Message}");
            return false;
        }
    }
}
