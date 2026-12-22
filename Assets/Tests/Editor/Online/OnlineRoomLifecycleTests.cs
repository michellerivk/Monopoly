using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Fusion;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Assert = NUnit.Framework.Assert;

namespace Monopoly.Tests
{
    // These flows never call StartGame, so they need no Photon connection.
    public sealed class OnlineRoomLifecycleTests : PlayModeFlowFixture
    {
        [UnityTest]
        public IEnumerator RoomSurvivesASceneChangeAndClosesCleanly()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            Task<NetworkGameSession> loading = OnlineRoomLoader.GetOrLoadAsync();
            yield return Complete(loading);
            NetworkGameSession room = loading.Result;
            Assert.That(LoadedScenes(), Is.EqualTo(new[] { "MainMenu" }));

            yield return SceneManager.LoadSceneAsync("Gameplay");
            Assert.That(room != null, Is.True, "The room was destroyed by a scene change.");
            Task<NetworkGameSession> again = OnlineRoomLoader.GetOrLoadAsync();
            yield return Complete(again);
            Assert.That(again.Result, Is.SameAs(room));

            yield return Complete(room.CloseAsync());
            yield return null;
            Assert.That(Count<NetworkGameSession>(), Is.Zero);

            Task<NetworkGameSession> reopened = OnlineRoomLoader.GetOrLoadAsync();
            yield return Complete(reopened);
            Assert.That(reopened.Result.State, Is.EqualTo(NetworkConnectionState.Idle));
            Assert.That(reopened.Result.Failure, Is.EqualTo(SessionFailure.None));
            Assert.That(Count<NetworkGameSession>(), Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator EachAttemptGetsAFreshRunnerAndReleasesIt()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            NetworkRunner.CloudConnectionLostMode recovery = NetworkRunner.CloudConnectionLostCurrentMode;
            NetworkRunner previous = null;
            for (int attemptNumber = 0; attemptNumber < 2; attemptNumber++)
            {
                Task<FusionRunnerAttempt> loading = FusionRunnerAttempt.LoadAsync(new FusionRunnerCallbacks(null));
                yield return Complete(loading);
                NetworkRunner runner = loading.Result.Runner;
                Assert.That(runner != null, Is.True);
                Assert.That(ReferenceEquals(runner, previous), Is.False);
                Assert.That(Count<NetworkRunner>(), Is.EqualTo(1));
                Assert.That(LoadedScenes(), Is.EqualTo(new[] { "MainMenu" }));

                yield return Complete(loading.Result.CloseAsync());
                yield return null;
                Assert.That(Count<NetworkRunner>(), Is.Zero);
                Assert.That(NetworkRunner.CloudConnectionLostCurrentMode, Is.EqualTo(recovery));
                previous = runner;
            }
        }

        [UnityTest]
        public IEnumerator InvalidCodeReportsAFailureWithoutARunner()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            Task<NetworkGameSession> loading = OnlineRoomLoader.GetOrLoadAsync();
            yield return Complete(loading);

            yield return Complete(loading.Result.JoinAsync("nope", "Dana"));
            Assert.That(loading.Result.State, Is.EqualTo(NetworkConnectionState.Idle));
            Assert.That(loading.Result.Failure, Is.EqualTo(SessionFailure.InvalidRoomCode));
            Assert.That(Count<NetworkRunner>(), Is.Zero);
        }

        [UnityTest]
        public IEnumerator HotseatLoadsNothingOnline()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return GameplayFlowScene.Load(4);

            Assert.That(Count<NetworkGameSession>(), Is.Zero);
            Assert.That(Count<NetworkRunner>(), Is.Zero);
            Assert.That(LoadedScenes(), Is.EqualTo(new[] { "Gameplay" }));
        }

        private static IEnumerator Complete(Task task)
        {
            double deadline = EditorApplication.timeSinceStartup + 15d;
            while (!task.IsCompleted && EditorApplication.timeSinceStartup < deadline) yield return null;
            Assert.That(task.IsCompleted, Is.True, "The operation did not finish in time.");
            if (task.IsFaulted) throw task.Exception;
        }

        private static int Count<T>() where T : Object =>
            Object.FindObjectsByType<T>(FindObjectsInactive.Include).Length;

        private static IEnumerable<string> LoadedScenes() =>
            Enumerable.Range(0, SceneManager.sceneCount).Select(index => SceneManager.GetSceneAt(index).name);
    }
}
