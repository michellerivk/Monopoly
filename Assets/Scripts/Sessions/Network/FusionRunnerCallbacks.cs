using System;
using System.Collections.Generic;
using Fusion;
using Fusion.Sockets;

internal sealed class FusionRunnerCallbacks : INetworkRunnerCallbacks
{
    private readonly NetworkGameSession session;

    public FusionRunnerCallbacks(NetworkGameSession session) => this.session = session;

    public void OnPlayerJoined(NetworkRunner runner, PlayerRef player) => session.PeersChanged(runner);

    public void OnPlayerLeft(NetworkRunner runner, PlayerRef player) => session.PeersChanged(runner);

    public void OnShutdown(NetworkRunner runner, ShutdownReason reason) => session.RunnerShutdown(runner, reason);

    public void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason) =>
        session.RunnerDisconnected(runner, reason);

    public void OnHostMigration(NetworkRunner runner, HostMigrationToken hostMigrationToken) =>
        session.HostMigrationOffered(runner, hostMigrationToken);

    public void OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
    public void OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
    public void OnInput(NetworkRunner runner, NetworkInput input) { }
    public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input) { }
    public void OnConnectedToServer(NetworkRunner runner) { }
    public void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token) { }
    public void OnConnectFailed(NetworkRunner runner, NetAddress remoteAddress, NetConnectFailedReason reason) { }
    public void OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessionList) { }
    public void OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data) { }
    public void OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ReliableKey key, ReadOnlySpan<byte> data) =>
        session.ReceiveMessage(runner, player, key, data);
    public void OnReliableDataProgress(NetworkRunner runner, PlayerRef player, ReliableKey key, float progress) { }
    public void OnSceneLoadDone(NetworkRunner runner) { }
    public void OnSceneLoadStart(NetworkRunner runner) { }
}
