using System;
using System.Threading;
using System.Threading.Tasks;
using Fusion;
using Fusion.Photon.Realtime;
using Fusion.Sockets;
using UnityEngine;

// Lives on the authored root of the OnlineRoom scene and outlives scene changes until the room closes.
[DisallowMultipleComponent]
public sealed class NetworkGameSession : MonoBehaviour
{
    private const int MaxRoomCodeAttempts = 5;
    private const double GoodbyeSeconds = 1;
    private const double HostGoodbyeSeconds = 0.4;

    [SerializeField] private NetworkProjectConfigAsset networkProjectConfig;

    private LobbyRules rules;
    private SessionTimeouts timeouts;
    private FusionRunnerAttempt attempt;
    private FusionRoomTransport transport;
    private CancellationTokenSource pendingStart;
    private FusionAppSettings settings;
    private NetworkProjectConfig config;
    private MatchStart matchStart;
    private AbsentPlayers absentPlayers;
    private byte[] secret;
    private string localKey;
    private string localName;
    private string selectedRegionCode;
    private string connectedRegionCode;
    private SessionFailure connectionLoss;
    private bool canMigrate;
    private double deadline;
    private bool destroyed;

    public static bool IsAvailable => Application.isEditor || Debug.isDebugBuild;
    public NetworkConnectionState State { get; private set; }
    public SessionFailure Failure { get; private set; }
    public OnlineLobby Lobby { get; private set; }
    public OnlineMatch Match { get; private set; }
    public string Invite { get; private set; }
    // The room this computer was in last, so its player can find the way back.
    public string LastRoomCode { get; private set; }
    public PhotonRegion LastRegion { get; private set; }

    public IMatchScene MatchScene { private get; set; }
    public string RegionDisplayName => PhotonRegionCatalog.FromCode(connectedRegionCode ?? selectedRegionCode) is PhotonRegion region
        ? PhotonRegionCatalog.DisplayName(region)
        : connectedRegionCode;

    public event Action Changed;

    private bool CanStart => !destroyed && State == NetworkConnectionState.Idle;
    private static double Now => Time.realtimeSinceStartupAsDouble;

    public void Configure(LobbyRules lobbyRules, SessionTimeouts sessionTimeouts)
    {
        if (State != NetworkConnectionState.Idle) return;

        rules = lobbyRules ?? throw new ArgumentNullException(nameof(lobbyRules));
        timeouts = sessionTimeouts ?? throw new ArgumentNullException(nameof(sessionTimeouts));
    }

    public bool TrySelectRegion(PhotonRegion region)
    {
        if (!CanStart || !PhotonRegionCatalog.TryGetCode(region, out string code)) return false;

        selectedRegionCode = code;
        Changed?.Invoke();
        return true;
    }

    public Task HostAsync(string playerName) => StartAsync(GameMode.Host, null, playerName);

    public Task JoinAsync(string roomCode, string playerName)
    {
        if (!CanStart) return Task.CompletedTask;
        if (RoomCode.TryNormalize(roomCode, out string room)) return StartAsync(GameMode.Client, room, playerName);

        SetState(NetworkConnectionState.Idle, SessionFailure.InvalidRoomCode);
        return Task.CompletedTask;
    }

    // Goes back to a running match, also after the game was closed.
    public Task RejoinAsync(SavedSeat seat)
    {
        if (!CanStart || seat == null) return Task.CompletedTask;

        secret = seat.Secret;
        selectedRegionCode = seat.Region;
        LastRoomCode = seat.RoomCode;
        return JoinAsync(seat.RoomCode, null);
    }

    public SavedSeat DescribeSeat() => State == NetworkConnectionState.Connected
        ? new SavedSeat(Invite, connectedRegionCode, secret, DateTime.UtcNow)
        : null;

    public async Task LeaveAsync()
    {
        if (State != NetworkConnectionState.Connected) return;

        await SayGoodbyeAsync();
        if (State == NetworkConnectionState.Connected) await StopAsync(SessionFailure.None);
    }

    // Tells the others that this is no lost connection, so they do not wait for nothing.
    private async Task SayGoodbyeAsync()
    {
        if (Lobby?.State?.Phase != LobbyPhase.Playing) return;

        // A guest waits for the answer. Nobody answers the host, so its message just gets time to go out.
        bool isHost = Lobby.IsHost;
        Lobby.SayGoodbye();
        double until = Now + (isHost ? HostGoodbyeSeconds : GoodbyeSeconds);
        while (!destroyed && Now < until && (isHost || Lobby?.LocalSeat?.Presence == PlayerPresence.Connected))
            await Awaitable.NextFrameAsync();
    }

    // Leaves the room if needed and removes this session. Opening online play again loads a fresh one.
    public async Task CloseAsync()
    {
        await LeaveAsync();
        if (this != null) Destroy(gameObject);
    }

    private async Task StartAsync(GameMode mode, string room, string playerName)
    {
        if (!CanStart) return;

        SessionFailure failure = ReadConfiguration();
        if (failure != SessionFailure.None)
        {
            SetState(NetworkConnectionState.Idle, failure);
            return;
        }

        // Coming back to the same room keeps the identity, and with it the seat.
        if (room == null || room != LastRoomCode) secret = ConnectionSecret.Create();
        localKey = ConnectionSecret.Hash(secret);
        localName = playerName;
        SetState(NetworkConnectionState.Connecting);
        failure = await RunAsync(cancellation => ConnectAsync(mode, room, cancellation), SessionFailure.ConnectionFailed);
        if (failure == SessionFailure.None)
            OpenLobby(attempt.Runner.IsServer
                ? OnlineLobby.Host(transport, rules, localKey, localName, timeouts.LobbyReturn)
                : OnlineLobby.Join(transport, localKey, localName));
        await FinishStartAsync(failure);
    }

    private async Task MigrateAsync(HostMigrationToken migration)
    {
        LobbyState last = Lobby?.State;
        Guid shownMatch = Match?.ShownMatch ?? Guid.Empty;
        FusionRunnerAttempt lostAttempt = attempt;
        attempt = null;
        transport = null;
        connectionLoss = SessionFailure.None;
        deadline = double.PositiveInfinity;
        SetState(NetworkConnectionState.Migrating);

        SessionFailure failure = await RunAsync(async cancellation =>
        {
            await lostAttempt.CloseAsync(ShutdownReason.HostMigration);
            StartGameResult result = await StartRunnerAsync(new StartGameArgs
            {
                HostMigrationToken = migration,
                // The lobby continues from its own copy, so Fusion has no objects to restore.
                HostMigrationResume = _ => { }
            }, cancellation);
            return result.Ok && attempt.Runner.IsRunning ? SessionFailure.None : SessionFailure.HostMigrationFailed;
        }, SessionFailure.HostMigrationFailed, TimeSpan.FromSeconds(timeouts.Migration));

        if (failure == SessionFailure.None)
            OpenLobby(last != null ? OnlineLobby.Resume(transport, rules, localKey, last, timeouts.LobbyReturn, shownMatch)
                : attempt.Runner.IsServer ? OnlineLobby.Host(transport, rules, localKey, localName, timeouts.LobbyReturn)
                : OnlineLobby.Join(transport, localKey, localName), shownMatch);
        await FinishStartAsync(failure);
    }

    // Runs one connection attempt and turns every way it can end into a failure code.
    private async Task<SessionFailure> RunAsync(Func<CancellationToken, Task<SessionFailure>> connect,
        SessionFailure unexpected, TimeSpan? limit = null)
    {
        using CancellationTokenSource cancellation = limit is TimeSpan time ? new(time) : new();
        pendingStart = cancellation;
        try
        {
            SessionFailure failure = await connect(cancellation.Token);
            return destroyed ? SessionFailure.ConnectionLost : failure;
        }
        catch (OperationCanceledException)
        {
            return unexpected;
        }
        catch (Exception error)
        {
            Debug.LogException(error);
            return unexpected;
        }
        finally
        {
            pendingStart = null;
        }
    }

    private async Task FinishStartAsync(SessionFailure failure)
    {
        if (!destroyed && failure == SessionFailure.None)
        {
            SetState(NetworkConnectionState.Connected);
            return;
        }

        await CloseAttemptAsync();
        SetState(NetworkConnectionState.Idle, failure);
    }

    private SessionFailure ReadConfiguration()
    {
        if (!IsAvailable) return SessionFailure.OnlineUnavailable;
        if (rules == null || !PhotonAppSettings.TryGetGlobal(out PhotonAppSettings photon) ||
            string.IsNullOrWhiteSpace(photon.AppSettings?.AppIdFusion))
            return SessionFailure.ConfigurationMissing;

        NetworkProjectConfigAsset asset = networkProjectConfig;
        if (asset == null) NetworkProjectConfigAsset.TryGetGlobal(out asset);
        if (asset == null || asset.Config == null) return SessionFailure.ConfigurationMissing;

        config = asset.Config;
        settings = photon.AppSettings.GetCopy();
        // Fusion lowercases FixedRegion during startup. An empty string enables automatic selection.
        settings.FixedRegion = selectedRegionCode ?? string.Empty;
        return SessionFailure.None;
    }

    private async Task<SessionFailure> ConnectAsync(GameMode mode, string room, CancellationToken cancellation)
    {
        bool hosting = mode == GameMode.Host;
        for (int attemptNumber = 1; ; attemptNumber++)
        {
            string code = hosting ? RoomCode.Generate() : room;
            StartGameResult result = await StartRunnerAsync(new StartGameArgs
            {
                GameMode = mode,
                SessionName = code,
                PlayerCount = hosting ? rules.Capacity : null,
                IsOpen = hosting ? true : null,
                IsVisible = hosting ? false : null,
                EnableClientSessionCreation = false
            }, cancellation);

            if (hosting && !result.Ok && result.ShutdownReason == ShutdownReason.GameIdAlreadyExists &&
                attemptNumber < MaxRoomCodeAttempts)
            {
                await CloseAttemptAsync();
                continue;
            }

            if (!result.Ok)
            {
                Debug.LogWarning($"Fusion could not start the room: {result.ShutdownReason}.");
                return FusionFailureMapper.Map(result.ShutdownReason, SessionFailure.ConnectionFailed);
            }

            if (!attempt.Runner.IsRunning) return SessionFailure.ConnectionLost;

            string region = attempt.Runner.SessionInfo.Region;
            if (string.IsNullOrWhiteSpace(region)) return SessionFailure.RegionUnavailable;

            connectedRegionCode = region.Trim();
            LastRegion = PhotonRegionCatalog.FromCode(connectedRegionCode) ?? PhotonRegion.Automatic;
            Invite = LastRoomCode = code;
            return SessionFailure.None;
        }
    }

    private async Task<StartGameResult> StartRunnerAsync(StartGameArgs arguments, CancellationToken cancellation)
    {
        attempt = await FusionRunnerAttempt.LoadAsync(new FusionRunnerCallbacks(this), cancellation);
        transport = new FusionRoomTransport(attempt.Runner);
        arguments.Config = config;
        arguments.ConnectionToken = secret;
        arguments.CustomPhotonAppSettings = settings;
        arguments.StartGameCancellationToken = cancellation;
        StartGameResult result = await attempt.StartAsync(arguments);
        cancellation.ThrowIfCancellationRequested();
        return result;
    }

    private void OpenLobby(OnlineLobby lobby, Guid shownMatch = default)
    {
        CloseLobby();
        Lobby = lobby;
        Lobby.Changed += NotifyChanged;
        Match = new OnlineMatch(lobby, shownMatch);
        matchStart = new MatchStart(lobby, Match, timeouts.StartStep);
        absentPlayers = new AbsentPlayers(lobby, timeouts.Absence);
        connectionLoss = SessionFailure.None;
        deadline = Now + timeouts.FirstState;
    }

    private void CloseLobby()
    {
        if (Lobby != null) Lobby.Changed -= NotifyChanged;
        Lobby = null;
        Match = null;
        matchStart = null;
        absentPlayers = null;
    }

    private async Task StopAsync(SessionFailure failure)
    {
        SetState(NetworkConnectionState.Leaving);
        bool closed = await CloseAttemptAsync();
        SetState(NetworkConnectionState.Idle,
            closed || failure != SessionFailure.None ? failure : SessionFailure.CleanupFailed);
    }

    private async Task<bool> CloseAttemptAsync()
    {
        FusionRunnerAttempt closing = attempt;
        attempt = null;
        transport = null;
        Invite = null;
        connectedRegionCode = null;
        connectionLoss = SessionFailure.None;
        CloseLobby();
        if (closing == null) return true;

        try
        {
            await closing.CloseAsync();
            return true;
        }
        catch (Exception error)
        {
            Debug.LogException(error);
            return false;
        }
    }

    private bool IsCurrent(NetworkRunner source) => attempt != null && ReferenceEquals(attempt.Runner, source);

    // A connection that is still starting reports its own outcome, so its callbacks do not count.
    private bool IsInRoom(NetworkRunner source) => !destroyed && pendingStart == null && IsCurrent(source) &&
        State is NetworkConnectionState.Connected or NetworkConnectionState.Migrating;

    internal void PeersChanged(NetworkRunner source)
    {
        if (IsCurrent(source)) transport.PlayersChanged();
    }

    internal void ReceiveMessage(NetworkRunner source, PlayerRef sender, ReliableKey key, ReadOnlySpan<byte> data)
    {
        if (IsCurrent(source)) transport.Enqueue(sender, key, data);
    }

    internal void RunnerDisconnected(NetworkRunner source, NetDisconnectReason reason)
    {
        if (!IsInRoom(source)) return;

        Debug.LogWarning($"Fusion disconnected from the room: {reason}.");
        SessionFailure removal = FusionRoomTransport.ReadRemoval(source);
        connectionLoss = removal == SessionFailure.None ? SessionFailure.ConnectionLost : removal;
        canMigrate = removal == SessionFailure.None;
    }

    internal void RunnerShutdown(NetworkRunner source, ShutdownReason reason)
    {
        if (!IsInRoom(source)) return;

        Debug.LogWarning($"Fusion shut down the room: {reason}.");
        if (reason != ShutdownReason.Ok || connectionLoss == SessionFailure.None)
            connectionLoss = FusionFailureMapper.Map(reason, SessionFailure.ConnectionLost);
        canMigrate = false;
    }

    internal void HostMigrationOffered(NetworkRunner source, HostMigrationToken migration)
    {
        if (IsInRoom(source)) _ = MigrateAsync(migration);
    }

    // Fusion finishes its callbacks before this runs, so stopping or replacing the runner is safe here.
    private void LateUpdate()
    {
        if (State is not (NetworkConnectionState.Connected or NetworkConnectionState.Migrating)) return;

        if (connectionLoss != SessionFailure.None)
        {
            WaitForNewHost();
            return;
        }

        if (State != NetworkConnectionState.Connected) return;

        Lobby.Tick(Now);
        Match.Tick(MatchScene);
        matchStart.Tick(Now, MatchScene);
        absentPlayers.Tick(Now, MatchScene);
        if (Lobby.Failure != SessionFailure.None) _ = StopAsync(Lobby.Failure);
        else if (Lobby.State == null && Now > deadline) _ = StopAsync(SessionFailure.TimedOut);
    }

    private void WaitForNewHost()
    {
        if (canMigrate && State == NetworkConnectionState.Connected)
        {
            deadline = Now + timeouts.HostLoss;
            SetState(NetworkConnectionState.Migrating);
        }
        else if (!canMigrate || Now > deadline) _ = StopAsync(connectionLoss);
    }

    private void OnDestroy()
    {
        destroyed = true;
        // A start in progress closes its own attempt once it observes the cancellation.
        if (pendingStart != null) pendingStart.Cancel();
        else _ = CloseAttemptAsync();
    }

    private void NotifyChanged() => Changed?.Invoke();

    private void SetState(NetworkConnectionState state, SessionFailure failure = SessionFailure.None)
    {
        State = state;
        Failure = failure;
        if (!destroyed) Changed?.Invoke();
    }
}
