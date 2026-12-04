using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Fusion;
using Fusion.Photon.Realtime;
using Fusion.Sockets;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class NetworkGameSession : MonoBehaviour
{
    public const int RoomCapacity = 9;
    public const int MaximumPlayerNameLength = RoomPlayerNames.MaximumLength;
    private const int MaxRoomCodeAttempts = 5;

    [SerializeField] private NetworkProjectConfigAsset networkProjectConfig;

    private NetworkRunner runner;
    private FusionRunnerCallbacks callbacks;
    private FusionRoomRoster roster;
    private CancellationTokenSource pendingStart;
    private NetworkRunner.CloudConnectionLostMode? previousRecoveryMode;
    private string selectedRegionCode;
    private string connectedRegionCode;
    private string disconnectMessage;
    private bool peersChanged;
    private bool destroyed;

    public static bool IsAvailable => Application.isEditor || Debug.isDebugBuild;
    public NetworkConnectionState State { get; private set; }
    public string Message { get; private set; } = "Host a private room or enter a room code to join.";
    public string Invite { get; private set; }
    public PhotonRegion? SelectedRegion => PhotonRegionCatalog.FromCode(selectedRegionCode);
    public string RegionDisplayName => PhotonRegionCatalog.FromCode(connectedRegionCode ?? selectedRegionCode) is PhotonRegion region
        ? PhotonRegionCatalog.DisplayName(region)
        : connectedRegionCode;
    public IReadOnlyList<string> PlayerNames => roster?.PlayerNames ?? Array.Empty<string>();
    public int PeerCount => State == NetworkConnectionState.Connected && runner != null
        ? runner.CommittedPlayers.Count()
        : 0;

    public event Action Changed;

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
        if (!RoomCode.TryNormalize(roomCode, out string room))
        {
            SetState(NetworkConnectionState.Failed, "Enter a six-character room code using letters or digits.");
            return Task.CompletedTask;
        }

        return StartAsync(GameMode.Client, room, playerName);
    }

    public Task LeaveAsync() => State == NetworkConnectionState.Connected
        ? StopAsync(runner, NetworkConnectionState.Idle, "Left the room.")
        : Task.CompletedTask;

    private bool CanStart => !destroyed && State is NetworkConnectionState.Idle or NetworkConnectionState.Failed;

    private async Task StartAsync(GameMode mode, string room, string playerName)
    {
        if (!CanStart) return;
        if (!IsAvailable)
        {
            SetState(NetworkConnectionState.Failed, "Online rooms are available in development builds.");
            return;
        }

        if (!PhotonAppSettings.TryGetGlobal(out PhotonAppSettings photonSettings) ||
            string.IsNullOrWhiteSpace(photonSettings.AppSettings?.AppIdFusion))
        {
            SetState(NetworkConnectionState.Failed, "Configure the Fusion App ID before connecting.");
            return;
        }

        NetworkProjectConfigAsset configAsset = networkProjectConfig;
        if (configAsset == null) NetworkProjectConfigAsset.TryGetGlobal(out configAsset);
        if (configAsset == null || configAsset.Config == null)
        {
            SetState(NetworkConnectionState.Failed, "Fusion project settings could not be loaded in this Unity session.");
            return;
        }

        Invite = null;
        bool hosting = mode == GameMode.Host;
        byte[] connectionToken = hosting ? null : RoomPlayerNames.EncodeToken(playerName);
        using CancellationTokenSource cancellation = new();
        pendingStart = cancellation;
        GameObject runnerObject = null;
        NetworkRunner attempt = null;
        try
        {
            SetState(NetworkConnectionState.Connecting, hosting ? "Creating room..." : "Joining room...");
            FusionAppSettings settings = photonSettings.AppSettings.GetCopy();
            // Fusion lowercases FixedRegion during startup. An empty string enables automatic selection.
            settings.FixedRegion = selectedRegionCode ?? string.Empty;

            for (int attemptNumber = 1; ; attemptNumber++)
            {
                cancellation.Token.ThrowIfCancellationRequested();
                string code = hosting ? RoomCode.Generate() : room;
                runnerObject = new GameObject("Online Network Runner");
                attempt = CreateRunner(runnerObject);
                roster = new FusionRoomRoster(attempt, playerName, RoomCapacity);
                StartGameResult result = await attempt.StartGame(new StartGameArgs
                {
                    GameMode = mode,
                    Config = configAsset.Config,
                    SessionName = code,
                    PlayerCount = hosting ? RoomCapacity : null,
                    IsOpen = hosting ? true : null,
                    IsVisible = hosting ? false : null,
                    EnableClientSessionCreation = false,
                    ConnectionToken = connectionToken,
                    CustomPhotonAppSettings = settings,
                    SceneManager = runnerObject.AddComponent<NetworkSceneManagerDefault>(),
                    StartGameCancellationToken = cancellation.Token
                });

                if (destroyed)
                {
                    await StopAsync(attempt, NetworkConnectionState.Idle, null);
                    return;
                }

                if (hosting && !result.Ok && result.ShutdownReason == ShutdownReason.GameIdAlreadyExists &&
                    attemptNumber < MaxRoomCodeAttempts)
                {
                    await ShutdownRunnerAsync(attempt);
                    attempt = null;
                    runnerObject = null;
                    continue;
                }

                await CompleteStartAsync(attempt, result, code, hosting);
                return;
            }
        }
        catch (OperationCanceledException) when (destroyed)
        {
            if (attempt is not null) await StopAsync(attempt, NetworkConnectionState.Idle, null);
        }
        catch (Exception error)
        {
            Debug.LogException(error);
            if (runner is not null)
                await StopAsync(runner, NetworkConnectionState.Failed, "Could not start the connection.");
            else
            {
                Destroy(runnerObject);
                SetState(NetworkConnectionState.Failed, "Could not start the connection.");
            }
        }
        finally
        {
            pendingStart = null;
        }
    }

    private NetworkRunner CreateRunner(GameObject runnerObject)
    {
        runner = runnerObject.AddComponent<NetworkRunner>();
        // Photon can publish a replacement room during automatic recovery.
        previousRecoveryMode = NetworkRunner.CloudConnectionLostCurrentMode;
        NetworkRunner.CloudConnectionLostCurrentMode = NetworkRunner.CloudConnectionLostMode.Disabled;
        callbacks = new FusionRunnerCallbacks(this);
        runner.AddCallbacks(callbacks);
        return runner;
    }

    private async Task CompleteStartAsync(NetworkRunner attempt, StartGameResult result, string code, bool hosting)
    {
        if (!result.Ok || !attempt.IsRunning)
        {
            string message = result.Ok ? "The connection closed during startup." : DescribeFailure(result.ShutdownReason);
            await StopAsync(attempt, NetworkConnectionState.Failed, message);
            return;
        }

        string connectedRegion = attempt.SessionInfo.Region;
        if (string.IsNullOrWhiteSpace(connectedRegion))
        {
            await StopAsync(attempt, NetworkConnectionState.Failed, "Photon did not provide a usable room region.");
            return;
        }

        connectedRegionCode = connectedRegion.Trim();
        Invite = code;
        if (hosting) roster.RefreshHost();
        SetState(NetworkConnectionState.Connected, hosting ? "Room ready. Share the code and region." : "Joined the room.");
    }

    private async Task StopAsync(NetworkRunner attempt, NetworkConnectionState next, string message)
    {
        if (!ReferenceEquals(runner, attempt) || State == NetworkConnectionState.Leaving) return;

        SetState(NetworkConnectionState.Leaving, "Leaving room...");
        try
        {
            await ShutdownRunnerAsync(attempt);
        }
        catch (Exception error)
        {
            Debug.LogException(error);
            next = NetworkConnectionState.Failed;
            message = "The connection could not shut down cleanly.";
        }
        finally
        {
            SetState(next, message);
        }
    }

    private async Task ShutdownRunnerAsync(NetworkRunner attempt)
    {
        try
        {
            DetachCallbacks(attempt);
            if (attempt != null && !attempt.IsShutdown) await attempt.Shutdown(destroyGameObject: false);
        }
        finally
        {
            ReleaseRunner(attempt);
        }
    }

    internal void PeersChanged(NetworkRunner source)
    {
        if (ReferenceEquals(runner, source)) peersChanged = true;
    }

    internal void ReceiveRoster(NetworkRunner source, ReliableKey key, ReadOnlySpan<byte> data)
    {
        if (ReferenceEquals(runner, source) && !source.IsServer && roster != null && roster.Receive(key, data))
            peersChanged = true;
    }

    internal void RunnerDisconnected(NetworkRunner source, NetDisconnectReason reason)
    {
        if (!destroyed && ReferenceEquals(runner, source) && State == NetworkConnectionState.Connected)
            disconnectMessage ??= $"Disconnected from the room ({reason}).";
    }

    internal void RunnerShutdown(NetworkRunner source, ShutdownReason reason)
    {
        if (destroyed || !ReferenceEquals(runner, source) || State != NetworkConnectionState.Connected) return;
        if (reason != ShutdownReason.Ok || disconnectMessage == null)
            disconnectMessage = DescribeFailure(reason);
    }

    private void LateUpdate()
    {
        if (State != NetworkConnectionState.Connected) return;

        // Let Fusion finish invoking its callbacks before detaching them or stopping the runner.
        if (disconnectMessage != null)
        {
            _ = StopAsync(runner, NetworkConnectionState.Failed, disconnectMessage);
            return;
        }

        // Fusion can invoke a player callback before CommittedPlayers reflects the change.
        bool rosterChanged = runner.IsServer && roster.RefreshHost();
        if (!peersChanged && !rosterChanged) return;

        peersChanged = false;
        Changed?.Invoke();
    }

    private void OnDestroy()
    {
        destroyed = true;
        if (pendingStart != null) pendingStart.Cancel();
        if (State == NetworkConnectionState.Connected) _ = StopAsync(runner, NetworkConnectionState.Idle, null);
    }

    private void DetachCallbacks(NetworkRunner attempt)
    {
        if (attempt != null && callbacks != null) attempt.RemoveCallbacks(callbacks);
        callbacks = null;
    }

    private void ReleaseRunner(NetworkRunner attempt)
    {
        runner = null;
        roster = null;
        Invite = null;
        connectedRegionCode = null;
        disconnectMessage = null;
        peersChanged = false;
        if (previousRecoveryMode.HasValue)
        {
            NetworkRunner.CloudConnectionLostCurrentMode = previousRecoveryMode.Value;
            previousRecoveryMode = null;
        }

        if (attempt != null) Destroy(attempt.gameObject);
    }

    private void SetState(NetworkConnectionState state, string message)
    {
        State = state;
        Message = message;
        if (!destroyed) Changed?.Invoke();
    }

    private static string DescribeFailure(ShutdownReason reason) => reason switch
    {
        ShutdownReason.GameIdAlreadyExists => "Could not reserve a room code. Try hosting again.",
        ShutdownReason.GameNotFound => "Room not found. Check the room code and the host's region.",
        ShutdownReason.GameIsFull => "The room is full.",
        ShutdownReason.GameClosed => "The room has closed.",
        ShutdownReason.InvalidRegion => "The room region is unavailable.",
        ShutdownReason.InvalidAuthentication or ShutdownReason.CustomAuthenticationFailed =>
            "Photon rejected the connection. Check the Fusion App ID configuration.",
        ShutdownReason.IncompatibleConfiguration => "The two builds have incompatible Fusion settings.",
        ShutdownReason.ConnectionTimeout or ShutdownReason.PhotonCloudTimeout or ShutdownReason.OperationTimeout =>
            "The connection timed out. Try again.",
        ShutdownReason.Ok => "Disconnected from the room.",
        _ => $"The connection ended ({reason})."
    };
}
