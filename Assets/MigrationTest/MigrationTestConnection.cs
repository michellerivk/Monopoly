using System;
using System.Threading.Tasks;
using Fusion;
using Fusion.Photon.Realtime;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Monopoly.MigrationTest
{
    // Uses the game's authored OnlineRunner scene, one load per connection.
    internal sealed class MigrationTestConnection
    {
        private const string RunnerScene = "OnlineRunner";
        private const string StateScene = "MigrationState";
        private const string Region = "eu";
        private const int SnapshotIntervalSeconds = 2;

        private readonly MigrationTestOptions options;
        private readonly INetworkRunnerCallbacks callbacks;
        private readonly byte[] token;
        private Scene scene;

        public MigrationTestConnection(MigrationTestOptions options, INetworkRunnerCallbacks callbacks, byte[] token)
        {
            this.options = options;
            this.callbacks = callbacks;
            this.token = token;
        }

        public NetworkRunner Runner { get; private set; }

        public Task<StartGameResult> StartAsync(GameMode mode) => StartAsync(new StartGameArgs
        {
            GameMode = mode,
            SessionName = options.Room,
            PlayerCount = mode == GameMode.Host ? 4 : null,
            IsVisible = mode == GameMode.Host ? false : null,
            EnableClientSessionCreation = false
        });

        public Task<StartGameResult> ResumeAsync(HostMigrationToken migration, Action<NetworkRunner> resume) =>
            StartAsync(new StartGameArgs { HostMigrationToken = migration, HostMigrationResume = resume });

        public async Task CloseAsync(ShutdownReason reason = ShutdownReason.Ok)
        {
            NetworkRunner closing = Runner;
            Runner = null;
            if (closing != null)
            {
                closing.RemoveCallbacks(callbacks);
                if (!closing.IsShutdown) await closing.Shutdown(destroyGameObject: false, shutdownReason: reason);
            }

            await UnloadAsync(scene);
            for (int index = SceneManager.sceneCount - 1; index >= 0; index--)
                if (SceneManager.GetSceneAt(index).name == StateScene) await UnloadAsync(SceneManager.GetSceneAt(index));
        }

        private async Task<StartGameResult> StartAsync(StartGameArgs arguments)
        {
            AsyncOperation load = SceneManager.LoadSceneAsync(RunnerScene, LoadSceneMode.Additive);
            scene = SceneManager.GetSceneAt(SceneManager.sceneCount - 1);
            await Awaitable.FromAsyncOperation(load);

            GameObject root = scene.GetRootGameObjects()[0];
            Runner = root.GetComponent<NetworkRunner>();
            Runner.AddCallbacks(callbacks);
            // Matches the game, which disables Photon's own room replacement.
            NetworkRunner.CloudConnectionLostCurrentMode = NetworkRunner.CloudConnectionLostMode.Disabled;

            NetworkSceneManagerDefault scenes = root.GetComponent<NetworkSceneManagerDefault>();
            arguments.SceneManager = scenes;
            arguments.ConnectionToken = token;
            arguments.Config = CreateConfig();
            arguments.CustomPhotonAppSettings = CreateSettings();
            if (options.UsesNetworkObject)
            {
                NetworkSceneInfo startingScene = default;
                startingScene.AddSceneRef(scenes.GetSceneRef(StateScene), LoadSceneMode.Additive);
                arguments.Scene = startingScene;
            }

            return await Runner.StartGame(arguments);
        }

        // The project's own Fusion settings keep migration off until the game supports it.
        private static NetworkProjectConfig CreateConfig()
        {
            NetworkProjectConfig config = NetworkProjectConfig.Deserialize(NetworkProjectConfig.Serialize(NetworkProjectConfig.Global));
            config.HostMigration.EnableAutoUpdate = true;
            config.HostMigration.UpdateDelay = SnapshotIntervalSeconds;
            return config;
        }

        private static FusionAppSettings CreateSettings()
        {
            FusionAppSettings settings = PhotonAppSettings.Global.AppSettings.GetCopy();
            settings.FixedRegion = Region;
            return settings;
        }

        private static async Task UnloadAsync(Scene target)
        {
            if (target.IsValid() && target.isLoaded && SceneManager.UnloadSceneAsync(target) is AsyncOperation unload)
                await Awaitable.FromAsyncOperation(unload);
        }
    }
}
