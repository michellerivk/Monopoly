using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Assert = NUnit.Framework.Assert;
using static Monopoly.Tests.MatchSnapshotTestDriver;

namespace Monopoly.Tests
{
    // Connects two players through Photon inside this one Unity. It needs internet, so Run All leaves it out.
    [Explicit("Connects to Photon. Select it to run it."), Category("Photon")]
    public sealed class RealConnectionTests : PlayModeFlowFixture
    {
        private const int MovesToPlay = 24;

        private readonly List<string> ownErrors = new();
        private NetworkGameSession host;
        private NetworkGameSession guest;
        private RemoteMatchScene guestScene;

        [UnityTest, Timeout(280000)]
        public IEnumerator TwoPlayersStartPlayLeaveReturnAndSurviveTheHost()
        {
            // Photon writes its own warnings and errors while connections close. Only ours count here.
            LogAssert.ignoreFailingMessages = true;
            Application.logMessageReceived += KeepOwnErrors;
            yield return SceneManager.LoadSceneAsync("MainMenu");

            Task<NetworkGameSession> loading = PersistentSceneObject.LoadAsync<NetworkGameSession>("OnlineRoom");
            yield return Complete(loading, "The host's room did not load.");
            host = loading.Result;
            loading = PersistentSceneObject.LoadAsync<NetworkGameSession>("OnlineRoom");
            yield return Complete(loading, "The guest's room did not load.");
            guest = loading.Result;
            // One Unity has one Gameplay scene, and it belongs to the host.
            guest.GetComponent<OnlineMatchDirector>().enabled = false;
            guest.MatchScene = guestScene = new RemoteMatchScene(guest);
            var settings = AssetDatabase.LoadAssetAtPath<OnlineLobbySettingsSO>("Assets/Data/Online/OnlineLobbySettings.asset");
            foreach (NetworkGameSession room in new[] { host, guest })
            {
                room.Configure(settings.CreateRules(), settings.CreateTimeouts());
                Assert.That(room.TrySelectRegion(PhotonRegion.Europe), Is.True);
            }

            float startedAt = Time.realtimeSinceStartup;
            yield return Complete(host.HostAsync("Dana"), "The host did not connect.");
            Assert.That(host.State, Is.EqualTo(NetworkConnectionState.Connected), $"Hosting failed: {host.Failure}");
            string code = host.Invite;
            yield return Join(code);
            Report($"Both connected after {Time.realtimeSinceStartup - startedAt:F1} s.");

            yield return StartMatch();
            yield return PlayMoves();

            yield return Complete(guest.LeaveAsync(), "The guest did not leave.");
            yield return Until(() => host.Lobby.State.Phase == LobbyPhase.Open, "The host did not return to the lobby.");
            yield return Until(() => SceneManager.GetActiveScene().name == "MainMenu", "The host's menu did not open.");
            Assert.That(host.Lobby.State.Seats.Count, Is.EqualTo(2), "The seat must be kept for a while.");

            yield return Join(code);
            Assert.That(host.Lobby.State.Seats.Count, Is.EqualTo(2), "The guest must get the old seat back.");
            Report("The guest left and got the seat back.");

            yield return StartMatch();
            float lostAt = Time.realtimeSinceStartup;
            yield return Complete(host.LeaveAsync(), "The host did not leave.");
            yield return Until(() => guest.State == NetworkConnectionState.Connected && guest.Lobby?.IsHost == true,
                "The guest did not become the new host.", 60f);
            Assert.That(guest.Lobby.State.Phase, Is.EqualTo(LobbyPhase.Open));
            Assert.That(guest.Lobby.LocalSeat.Name, Is.EqualTo("Noa"));
            Report($"The guest took over the room after {Time.realtimeSinceStartup - lostAt:F1} s.");
            Assert.That(ownErrors, Is.Empty);
        }

        [UnityTearDown]
        public IEnumerator CloseTheRooms()
        {
            Application.logMessageReceived -= KeepOwnErrors;
            foreach (NetworkGameSession room in new[] { guest, host })
                if (room != null) yield return Complete(room.CloseAsync(), "A room did not close.");
            LogAssert.ignoreFailingMessages = false;
        }

        private IEnumerator Join(string code)
        {
            yield return Complete(guest.JoinAsync(code, "Noa"), "The guest did not connect.");
            Assert.That(guest.State, Is.EqualTo(NetworkConnectionState.Connected), $"Joining failed: {guest.Failure}");
            yield return Until(() => Names(host) == "Dana, Noa" && Names(guest) == "Dana, Noa",
                "The lobbies do not agree on the players.");
        }

        private IEnumerator StartMatch()
        {
            guest.Lobby.Submit(LobbyRequest.SetReady(true));
            yield return Until(() => host.Lobby.CanStart == LobbyResult.Accepted, "The guest's Ready did not arrive.");
            host.Lobby.Start();
            yield return Until(() => host.Lobby.State.Phase == LobbyPhase.Playing && guest.Lobby.State.Phase == LobbyPhase.Playing,
                "The match did not start.", 45f);
            Assert.That(Game.MatchId, Is.EqualTo(guest.Lobby.State.MatchId));
            AssertSameMatch();
        }

        // Every move goes the real way: the host decides at once, the guest asks and waits for the answer.
        private IEnumerator PlayMoves()
        {
            var movesPerSeat = new int[2];
            float waited = 0f;
            for (int move = 0; move < MovesToPlay; move++)
            {
                MatchSnapshot now = guestScene.Snapshot;
                (int seat, GameCommand command) = SimpleMatchPlayer.Choose(now, player => Player(player).CurrentSpaceIndex);
                movesPerSeat[seat]++;
                float sentAt = Time.realtimeSinceStartup;
                GameCommandResult? answer = null;
                if (seat == 0) answer = LocalCommandFlowTests.DispatcherFor(Game).Dispatch(new GameCommandActor(0), command);
                else guest.Match.Send(command, result => answer = result);

                yield return Until(() => answer.HasValue && guestScene.Snapshot.Revision > now.Revision,
                    $"Move {move + 1} ({command.Kind} by seat {seat}) got no result.");
                Assert.That(answer.Value.IsAccepted, Is.True, $"{command.Kind} by seat {seat}: {answer.Value.Status}");
                waited += Time.realtimeSinceStartup - sentAt;
                AssertSameMatch();
            }

            Assert.That(movesPerSeat, Has.All.GreaterThan(2), "Both players must have moved.");
            Assert.That(guestScene.EventsPlayed, Is.GreaterThan(MovesToPlay));
            Report($"{MovesToPlay} moves ({movesPerSeat[0]} by the host, {movesPerSeat[1]} by the guest), " +
                $"{waited / MovesToPlay * 1000f:F0} ms each on average, largest state {guestScene.LargestState} bytes.");
        }

        private void AssertSameMatch() => Assert.That(RecordedMatch.Encode(guestScene.Snapshot),
            Is.EqualTo(RecordedMatch.Encode(Game.CaptureSnapshot())), "The two players see different matches.");

        private static string Names(NetworkGameSession room) => room.Lobby?.State == null ? string.Empty
            : string.Join(", ", room.Lobby.State.Seats.Select(seat => seat.Name));

        private void KeepOwnErrors(string message, string stack, LogType type)
        {
            if (type == LogType.Exception && stack.Contains("Assets/Scripts")) ownErrors.Add($"{message}\n{stack}");
        }

        private static void Report(string text) => TestContext.WriteLine(text);

        private IEnumerator Until(Func<bool> reached, string failure, float seconds = 25f)
        {
            float deadline = Time.realtimeSinceStartup + seconds;
            while (!reached() && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(reached(), Is.True, $"{failure} Host: {Describe(host)}. Guest: {Describe(guest)}.");
        }

        private static string Describe(NetworkGameSession room) => room == null ? "gone"
            : $"{room.State}, {room.Failure}, phase {room.Lobby?.State?.Phase.ToString() ?? "none"}, " +
              $"steps {string.Join("/", room.Lobby?.State?.Seats.Select(seat => seat.Step.ToString()) ?? Array.Empty<string>())}";

        private static IEnumerator Complete(Task task, string failure)
        {
            float deadline = Time.realtimeSinceStartup + 45f;
            while (!task.IsCompleted && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(task.IsCompleted, Is.True, failure);
            if (task.IsFaulted) throw task.Exception;
        }
    }
}
