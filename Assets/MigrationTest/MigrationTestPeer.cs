using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Fusion;
using Fusion.Sockets;
using UnityEngine;

namespace Monopoly.MigrationTest
{
    // One process of the three-peer test. Started by Tools/run-migration-test.ps1.
    [DisallowMultipleComponent]
    public sealed class MigrationTestPeer : MonoBehaviour, INetworkRunnerCallbacks
    {
        private const int ExpectedPeers = 3;
        private const int PushRevision = 8;
        private const int LossRevision = 16;
        private const int PartialTransferSize = 4 * 1024 * 1024;
        private const float CommitSeconds = 0.5f;
        private const float JoinSeconds = 40f;
        private const float FormerHostWaitSeconds = 5f;
        private const float GuestObserveSeconds = 15f;
        // The new host stays longest, so its own exit does not start another migration.
        private const float HostObserveSeconds = 30f;
        private const float OldHostObserveSeconds = 40f;
        private const float TimeoutSeconds = 100f;

        private readonly byte[] token = new byte[32];
        private MigrationTestOptions options;
        private MigrationTestLog log;
        private MigrationTestConnection connection;
        private MigrationTestSnapshot state;
        private float nextCommit;
        private float finishAt = float.PositiveInfinity;
        private bool migrating;
        private bool lost;

        private NetworkRunner Runner => connection?.Runner;
        private bool IsAuthority => !migrating && Runner != null && Runner.IsRunning && Runner.IsServer;
        private int Players => Runner != null && Runner.IsRunning ? Runner.ActivePlayers.Count() : 0;

        private async void Start()
        {
            options = MigrationTestOptions.FromCommandLine();
            if (options == null)
            {
                UnityEngine.Debug.LogWarning("Start this build with Tools/run-migration-test.ps1.");
                return;
            }

            Application.targetFrameRate = 60;
            log = new MigrationTestLog(options);
            using (RandomNumberGenerator random = RandomNumberGenerator.Create()) random.GetBytes(token);
            connection = new MigrationTestConnection(options, this, token);
            try
            {
                if (options.IsFirstHost) Report("host-started", (await connection.StartAsync(GameMode.Host)).ShutdownReason);
                else await JoinAsync("joined");
            }
            catch (Exception error) { Fail(error); }
        }

        private async Task JoinAsync(string step)
        {
            float deadline = Time.realtimeSinceStartup + JoinSeconds;
            while (Time.realtimeSinceStartup < deadline)
            {
                StartGameResult result = await connection.StartAsync(GameMode.Client);
                if (result.Ok)
                {
                    Report(step, $"{Runner.SessionInfo.Name} {Runner.SessionInfo.Region} {Runner.LocalPlayer}");
                    return;
                }

                Report("join-retry", result.ShutdownReason);
                await connection.CloseAsync();
                await Awaitable.WaitForSecondsAsync(1f);
            }

            Report("join-failed");
        }

        private void Update()
        {
            if (log == null) return;
            if (Time.realtimeSinceStartup > TimeoutSeconds || Time.realtimeSinceStartup > finishAt)
            {
                Report(Time.realtimeSinceStartup > finishAt ? "finished" : "timeout");
                log.Dispose();
                log = null;
                Application.Quit();
                return;
            }

            if (!IsAuthority || Time.realtimeSinceStartup < nextCommit) return;
            // The first host waits for everyone. A migrated host continues as soon as another player returns.
            if (Players < (state == null ? ExpectedPeers : 2) && !lost) return;

            nextCommit = Time.realtimeSinceStartup + CommitSeconds;
            try { Commit(); }
            catch (Exception error) { Fail(error); }
        }

        private void Commit()
        {
            state = new MigrationTestSnapshot(state?.Epoch ?? 1, (state?.Revision ?? 0) + 1, state?.Seats ?? ReadSeats());
            Send(state.Encode());
            if (options.UsesNetworkObject && FindAnyObjectByType<MigrationStateObject>() is { IsReady: true } shared)
            {
                shared.Epoch = state.Epoch;
                shared.Revision = state.Revision;
            }

            Report("committed");
            if (!options.IsFirstHost || state.Epoch != 1) return;
            if (state.Revision == PushRevision) _ = PushAsync();
            if (state.Revision == LossRevision && !lost) _ = LoseHostAsync();
        }

        private string[] ReadSeats() => Runner.ActivePlayers
            .Select(player => player == Runner.LocalPlayer ? token : Runner.GetPlayerConnectionToken(player))
            .Select(MigrationTestSnapshot.HashToken).ToArray();

        private void Send(byte[] data)
        {
            ReliableKey key = ReliableKey.FromInts(state.Epoch, state.Revision, 0, 0);
            foreach (PlayerRef player in Runner.ActivePlayers)
                if (player != Runner.LocalPlayer) Runner.SendReliableDataToPlayer(player, key, data);
        }

        private async Task PushAsync()
        {
            try { Report("manual-push", await Runner.PushHostMigrationSnapshot()); }
            catch (Exception error) { Fail(error); }
        }

        private async Task LoseHostAsync()
        {
            lost = true;
            Report("host-loss", options.Loss);
            try
            {
                switch (options.Loss)
                {
                    case HostLoss.Quit:
                        await connection.CloseAsync();
                        await Awaitable.WaitForSecondsAsync(FormerHostWaitSeconds);
                        await JoinAsync("former-host-rejoined");
                        break;
                    case HostLoss.Crash:
                        Process.GetCurrentProcess().Kill();
                        break;
                    case HostLoss.Transfer:
                        state = new MigrationTestSnapshot(state.Epoch, state.Revision + 1, state.Seats);
                        Send(state.Encode(PartialTransferSize));
                        Report("partial-transfer-started");
                        await Awaitable.NextFrameAsync();
                        await Awaitable.NextFrameAsync();
                        Process.GetCurrentProcess().Kill();
                        break;
                    case HostLoss.Cloud:
                        // Fusion has no public call for losing only Photon Cloud. Test code may use the private one.
                        MethodInfo disconnect = typeof(NetworkRunner).GetMethod("DisconnectFromCloud",
                            BindingFlags.Instance | BindingFlags.NonPublic);
                        await (Task)disconnect.Invoke(Runner, null);
                        finishAt = Time.realtimeSinceStartup + OldHostObserveSeconds;
                        Report("cloud-disconnected", $"cloud={Runner != null && Runner.IsCloudReady}");
                        break;
                }
            }
            catch (Exception error) { Fail(error); }
        }

        private async Task MigrateAsync(HostMigrationToken migration)
        {
            migrating = true;
            Report("migration-callback", migration.GameMode);
            try
            {
                await connection.CloseAsync(ShutdownReason.HostMigration);
                StartGameResult result = await connection.ResumeAsync(migration, Resume);
                if (!result.Ok)
                {
                    Report("migration-failed", result.ShutdownReason);
                    return;
                }

                Report("migrated", $"{migration.GameMode} {Runner.SessionInfo.Name} {Runner.SessionInfo.Region} {Runner.LocalPlayer}");
                if (!Runner.IsServer) return;

                state = new MigrationTestSnapshot((state?.Epoch ?? 0) + 1, state?.Revision ?? 0,
                    state?.Seats ?? Enumerable.Empty<string>());
                Report("recovered");
                finishAt = Time.realtimeSinceStartup + HostObserveSeconds;
            }
            catch (Exception error) { Fail(error); }
            finally { migrating = false; }
        }

        private void Resume(NetworkRunner runner)
        {
            try
            {
                int spawned = runner.GetResumeSnapshotNetworkObjects().Count();
                int authored = 0;
                string shared = "none";
                foreach ((NetworkObject target, NetworkObjectHeaderPtr source) in runner.GetResumeSnapshotNetworkSceneObjects())
                {
                    authored++;
                    target.CopyStateFrom(source);
                    if (target.TryGetComponent(out MigrationStateObject value)) shared = $"{value.Epoch}/{value.Revision}";
                }

                Report("resume", $"spawned={spawned} authored={authored} shared={shared}");
            }
            catch (Exception error) { Fail(error); }
        }

        public void OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ReliableKey key, ReadOnlySpan<byte> data)
        {
            if (runner != Runner || runner.IsServer) return;
            if (!MigrationTestSnapshot.TryDecode(data.ToArray(), out MigrationTestSnapshot received))
            {
                Report("rejected-data", data.Length);
                return;
            }

            if (!received.IsNewerThan(state)) return;
            bool recovered = received.Epoch > (state?.Epoch ?? 1);
            state = received;
            Report(recovered ? "recovered" : "applied", data.Length);
            if (recovered && float.IsPositiveInfinity(finishAt)) finishAt = Time.realtimeSinceStartup + GuestObserveSeconds;
        }

        public void OnPlayerJoined(NetworkRunner runner, PlayerRef player)
        {
            if (runner != Runner || !runner.IsServer) return;
            string hash = MigrationTestSnapshot.HashToken(player == runner.LocalPlayer ? token : runner.GetPlayerConnectionToken(player));
            int seat = state == null || hash == null ? -1 : state.Seats.ToList().IndexOf(hash);
            Report("player-joined", $"{player} token={hash != null} seat={seat}");
        }

        public void OnPlayerLeft(NetworkRunner runner, PlayerRef player) => Report("player-left", player);
        public void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason) => Report("disconnected", reason);
        public void OnShutdown(NetworkRunner runner, ShutdownReason reason) => Report("runner-shutdown", reason);
        public void OnHostMigration(NetworkRunner runner, HostMigrationToken migration) => _ = MigrateAsync(migration);

        private void Report(string step, object info = null) => log?.Write(step, state, Players, info?.ToString() ?? string.Empty);

        private void Fail(Exception error)
        {
            UnityEngine.Debug.LogException(error);
            Report("error", $"{error.GetType().Name}: {error.Message}");
        }

        public void OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
        public void OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
        public void OnInput(NetworkRunner runner, NetworkInput input) { }
        public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input) { }
        public void OnConnectedToServer(NetworkRunner runner) { }
        public void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] data) { }
        public void OnConnectFailed(NetworkRunner runner, NetAddress address, NetConnectFailedReason reason) =>
            Report("connect-failed", reason);
        public void OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessions) { }
        public void OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data) { }
        public void OnReliableDataProgress(NetworkRunner runner, PlayerRef player, ReliableKey key, float progress) { }
        public void OnSceneLoadDone(NetworkRunner runner) { }
        public void OnSceneLoadStart(NetworkRunner runner) { }
    }
}
