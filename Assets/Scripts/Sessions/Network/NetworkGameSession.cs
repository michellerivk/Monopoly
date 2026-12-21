using System;
using System.Collections.Generic;
using System.Linq;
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
    public const int RoomCapacity = 9;
    public const int MaximumPlayerNameLength = RoomPlayerNames.MaximumLength;
    private const int MaxRoomCodeAttempts = 5;
    private const string GameplayScene = "Gameplay";

    [SerializeField] private NetworkProjectConfigAsset networkProjectConfig;

    private FusionRunnerAttempt attempt;
    private FusionRoomRoster roster;
    private CancellationTokenSource pendingStart;
    private string selectedRegionCode;
    private string connectedRegionCode;
    private SessionFailure connectionLoss;
    private bool peersChanged;
    private bool destroyed;

    public static bool IsAvailable => Application.isEditor || Debug.isDebugBuild;
    public NetworkConnectionState State { get; private set; }
    public SessionFailure Failure { get; private set; }
    public string Invite { get; private set; }
    public PhotonRegion? SelectedRegion => PhotonRegionCatalog.FromCode(selectedRegionCode);
    public string RegionDisplayName => PhotonRegionCatalog.FromCode(connectedRegionCode ?? selectedRegionCode) is PhotonRegion region
        ? PhotonRegionCatalog.DisplayName(region)
        : connectedRegionCode;
    public IReadOnlyList<string> PlayerNames => roster?.PlayerNames ?? Array.Empty<string>();
    public int PeerCount => State == NetworkConnectionState.Connected && attempt.Runner != null
        ? attempt.Runner.CommittedPlayers.Count()
        : 0;

    public event Action Changed;

    private bool CanStart => !destroyed && State == NetworkConnectionState.Idle;

    public bool TrySelectRegion(PhotonRegion region)
    {
        if (!CanStart || !PhotonRegionCatalog.TryGetCode(region, out string code)) return false;

        selectedRegionCode = code;
        Changed?.Invoke();
        return true;
    }

    public Task HostAsync() => HostAsync(null);

    public Task HostAsync(string playerName) => StartAsync(GameMode.Host, null, playerName);

    public Task JoinAsync(string roomCode) => JoinAsync(roomCode, null);

    public Task JoinAsync(string roomCode, string playerName)
    {
        if (!CanStart) return Task.CompletedTask;
        if (RoomCode.TryNormalize(roomCode, out string room)) return StartAsync(GameMode.Client, room, playerName);

        SetState(NetworkConnectionState.Idle, SessionFailure.InvalidRoomCode);
        return Task.CompletedTask;
    }

    public Task LeaveAsync() => State == NetworkConnectionState.Connected
        ? StopAsync(SessionFailure.None)
        : Task.CompletedTask;

    // Leaves the room if needed and removes this session. Opening online play again loads a fresh one.
    public async Task CloseAsync()
    {
        await LeaveAsync();
        if (this != null) Destroy(gameObject);
    }

    // Only the host can move the room. Fusion then loads the same scene for every client.
    public bool TryLoadGameplay() =>
        State == NetworkConnectionState.Connected && attempt.TryLoadSceneForEveryone(GameplayScene);

    private async Task StartAsync(GameMode mode, string room, string playerName)
    {
        if (!CanStart) return;

        SessionFailure failure = ReadConfiguration(out FusionAppSettings settings, out NetworkProjectConfig config);
        if (failure != SessionFailure.None)
        {
            SetState(NetworkConnectionState.Idle, failure);
            return;
        }

        using CancellationTokenSource cancellation = new();
        pendingStart = cancellation;
        SetState(NetworkConnectionState.Connecting);
        try
        {
            failure = await ConnectAsync(mode, room, playerName, settings, config, cancellation.Token);
        }
        catch (OperationCanceledException) when (destroyed) { }
        catch (Exception error)
        {
            Debug.LogException(error);
            failure = SessionFailure.ConnectionFailed;
        }
        finally
        {
            pendingStart = null;
        }

        if (!destroyed && failure == SessionFailure.None)
        {
            SetState(NetworkConnectionState.Connected);
            return;
        }

        await CloseAttemptAsync();
        SetState(NetworkConnectionState.Idle, failure);
    }

    private SessionFailure ReadConfiguration(out FusionAppSettings settings, out NetworkProjectConfig config)
    {
        settings = null;
        config = null;
        if (!IsAvailable) return SessionFailure.OnlineUnavailable;
        if (!PhotonAppSettings.TryGetGlobal(out PhotonAppSettings photon) ||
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

    private async Task<SessionFailure> ConnectAsync(GameMode mode, string room, string playerName,
        FusionAppSettings settings, NetworkProjectConfig config, CancellationToken cancellation)
    {
        bool hosting = mode == GameMode.Host;
        for (int attemptNumber = 1; ; attemptNumber++)
        {
            string code = hosting ? RoomCode.Generate() : room;
            attempt = await FusionRunnerAttempt.LoadAsync(new FusionRunnerCallbacks(this), cancellation);
            roster = new FusionRoomRoster(attempt.Runner, playerName, RoomCapacity);
            StartGameResult result = await attempt.StartAsync(new StartGameArgs
            {
                GameMode = mode,
                Config = config,
                SessionName = code,
                PlayerCount = hosting ? RoomCapacity : null,
                IsOpen = hosting ? true : null,
                IsVisible = hosting ? false : null,
                EnableClientSessionCreation = false,
                ConnectionToken = hosting ? null : RoomPlayerNames.EncodeToken(playerName),
                CustomPhotonAppSettings = settings,
                StartGameCancellationToken = cancellation
            });
            cancellation.ThrowIfCancellationRequested();

            if (hosting && !result.Ok && result.ShutdownReason == ShutdownReason.GameIdAlreadyExists &&
                attemptNumber < MaxRoomCodeAttempts)
            {
                await CloseAttemptAsync();
                continue;
            }

            return CompleteStart(result, code, hosting);
        }
    }

    private SessionFailure CompleteStart(StartGameResult result, string code, bool hosting)
    {
        if (!result.Ok)
        {
            Debug.LogWarning($"Fusion could not start the room: {result.ShutdownReason}.");
            return FusionFailureMapper.Map(result.ShutdownReason, SessionFailure.ConnectionFailed);
        }

        if (!attempt.Runner.IsRunning) return SessionFailure.ConnectionLost;

        string region = attempt.Runner.SessionInfo.Region;
        if (string.IsNullOrWhiteSpace(region)) return SessionFailure.RegionUnavailable;

        connectedRegionCode = region.Trim();
        Invite = code;
        if (hosting) roster.RefreshHost();
        return SessionFailure.None;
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
        roster = null;
        Invite = null;
        connectedRegionCode = null;
        connectionLoss = SessionFailure.None;
        peersChanged = false;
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

    internal void PeersChanged(NetworkRunner source)
    {
        if (IsCurrent(source)) peersChanged = true;
    }

    internal void ReceiveRoster(NetworkRunner source, ReliableKey key, ReadOnlySpan<byte> data)
    {
        if (IsCurrent(source) && !source.IsServer && roster.Receive(key, data)) peersChanged = true;
    }

    internal void RunnerDisconnected(NetworkRunner source, NetDisconnectReason reason)
    {
        if (destroyed || !IsCurrent(source) || State != NetworkConnectionState.Connected) return;

        Debug.LogWarning($"Fusion disconnected from the room: {reason}.");
        if (connectionLoss == SessionFailure.None) connectionLoss = SessionFailure.ConnectionLost;
    }

    internal void RunnerShutdown(NetworkRunner source, ShutdownReason reason)
    {
        if (destroyed || !IsCurrent(source) || State != NetworkConnectionState.Connected) return;

        Debug.LogWarning($"Fusion shut down the room: {reason}.");
        if (reason != ShutdownReason.Ok || connectionLoss == SessionFailure.None)
            connectionLoss = FusionFailureMapper.Map(reason, SessionFailure.ConnectionLost);
    }

    private void LateUpdate()
    {
        if (State != NetworkConnectionState.Connected) return;

        // Let Fusion finish invoking its callbacks before detaching them or stopping the runner.
        if (connectionLoss != SessionFailure.None)
        {
            _ = StopAsync(connectionLoss);
            return;
        }

        // Fusion can invoke a player callback before CommittedPlayers reflects the change.
        bool rosterChanged = attempt.Runner.IsServer && roster.RefreshHost();
        if (!peersChanged && !rosterChanged) return;

        peersChanged = false;
        Changed?.Invoke();
    }

    private void OnDestroy()
    {
        destroyed = true;
        // A start in progress closes its own attempt once it observes the cancellation.
        if (pendingStart != null) pendingStart.Cancel();
        else _ = CloseAttemptAsync();
    }

    private void SetState(NetworkConnectionState state, SessionFailure failure = SessionFailure.None)
    {
        State = state;
        Failure = failure;
        if (!destroyed) Changed?.Invoke();
    }
}
