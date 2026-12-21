using System.Threading;
using System.Threading.Tasks;
using Fusion;
using UnityEngine;
using UnityEngine.SceneManagement;

// Fusion runners are single use, so each connection attempt owns one authored runner from load to shutdown.
internal sealed class FusionRunnerAttempt
{
    private const string SceneName = "OnlineRunner";

    private readonly FusionRunnerScene authored;
    private readonly FusionRunnerCallbacks callbacks;
    private readonly NetworkRunner.CloudConnectionLostMode previousRecoveryMode;
    private bool closed;

    private FusionRunnerAttempt(FusionRunnerScene authored, FusionRunnerCallbacks callbacks)
    {
        this.authored = authored;
        this.callbacks = callbacks;
        Runner = authored.Runner;

        // Photon can publish a replacement room during automatic recovery.
        previousRecoveryMode = NetworkRunner.CloudConnectionLostCurrentMode;
        NetworkRunner.CloudConnectionLostCurrentMode = NetworkRunner.CloudConnectionLostMode.Disabled;
        Runner.AddCallbacks(callbacks);
    }

    public NetworkRunner Runner { get; }

    public static async Task<FusionRunnerAttempt> LoadAsync(FusionRunnerCallbacks callbacks,
        CancellationToken cancellation = default) =>
        new(await PersistentSceneObject.LoadAsync<FusionRunnerScene>(SceneName, cancellation), callbacks);

    public Task<StartGameResult> StartAsync(StartGameArgs arguments)
    {
        arguments.SceneManager = authored.SceneManager;
        return Runner.StartGame(arguments);
    }

    public bool TryLoadSceneForEveryone(string sceneName)
    {
        if (closed || !Runner.IsRunning || !Runner.IsSceneAuthority || Runner.IsSceneManagerBusy) return false;

        Runner.LoadScene(sceneName, LoadSceneMode.Single);
        return true;
    }

    public async Task CloseAsync(ShutdownReason reason = ShutdownReason.Ok)
    {
        if (closed) return;

        closed = true;
        try
        {
            if (Runner == null) return;
            Runner.RemoveCallbacks(callbacks);
            if (!Runner.IsShutdown) await Runner.Shutdown(destroyGameObject: false, shutdownReason: reason);
        }
        finally
        {
            NetworkRunner.CloudConnectionLostCurrentMode = previousRecoveryMode;
            if (authored != null) Object.Destroy(authored.gameObject);
        }
    }
}
