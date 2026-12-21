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
        private SavedSeat formerSeat;

        [UnityTest, Timeout(280000)]
        public IEnumerator TwoPlayersPlayLeaveReturnAndSurviveTheHost()
        {
            // Photon writes its own warnings and errors while connections close. Only ours count here.
            LogAssert.ignoreFailingMessages = true;
            Application.logMessageReceived += KeepOwnErrors;
            yield return SceneManager.LoadSceneAsync("MainMenu");

            Task<NetworkGameSession> loading = PersistentSceneObject.LoadAsync<NetworkGameSession>("OnlineRoom");
            yield return Complete(loading, "The host's room did not load.");
            host = loading.Result;
            Configure(host);
            yield return OpenGuest();

            float startedAt = Time.realtimeSinceStartup;
            yield return Complete(host.HostAsync("Dana"), "The host did not connect.");
            Assert.That(host.State, Is.EqualTo(NetworkConnectionState.Connected), $"Hosting failed: {host.Failure}");
            string code = host.Invite;
            yield return Join(code);
            Report($"Both connected after {Time.realtimeSinceStartup - startedAt:F1} s.");

            yield return StartMatch();
            yield return PlayMoves(MovesToPlay);
            yield return LeaveAndComeBack();
            yield return PlayMoves(6);

            host.Lobby.CancelStart();
            yield return Until(() => guest.Lobby.State.Phase == LobbyPhase.Open, "The match did not end for the guest.");
            yield return Until(() => SceneManager.GetActiveScene().name == "MainMenu", "The host's menu did not open.");
            Report("The host ended the match for both.");

            yield return StartMatch();
            yield return PlayMoves(4);
            yield return LoseTheHostAndGoOn();
            yield return BringTheFormerHostBack();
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

        private IEnumerator OpenGuest()
        {
            Task<NetworkGameSession> loading = PersistentSceneObject.LoadAsync<NetworkGameSession>("OnlineRoom");
            yield return Complete(loading, "The guest's room did not load.");
            guest = loading.Result;
            // One Unity has one Gameplay scene, and it belongs to the host.
            guest.GetComponent<OnlineMatchDirector>().enabled = false;
            guest.MatchScene = guestScene = new RemoteMatchScene(guest);
            Configure(guest);
        }

        private static void Configure(NetworkGameSession room)
        {
            var settings = AssetDatabase.LoadAssetAtPath<OnlineLobbySettingsSO>("Assets/Data/Online/OnlineLobbySettings.asset");
            room.Configure(settings.CreateRules(), settings.CreateTimeouts());
            Assert.That(room.TrySelectRegion(PhotonRegion.Europe), Is.True);
        }

        // The guest closes the whole room, as if the game was closed, and comes back with nothing but the saved seat.
        private IEnumerator LeaveAndComeBack()
        {
            SavedSeat seat = guest.DescribeSeat();
            yield return Complete(guest.CloseAsync(), "The guest did not leave.");
            yield return Until(() => host.Lobby.State.Seats[1].Presence == PlayerPresence.Left, "The host did not hear the goodbye.");
            Assert.That(host.Lobby.State.Phase, Is.EqualTo(LobbyPhase.Playing), "The match must go on.");

            // Play until the match waits for the guest. From there the host has to continue alone.
            PlayUntilItIsUpTo(1);
            long waiting = Game.CaptureSnapshot().Revision;
            yield return Until(() => Game.CaptureSnapshot().Revision > waiting, "Nobody played for the missing guest.");

            float returnedAt = Time.realtimeSinceStartup;
            yield return OpenGuest();
            yield return Complete(guest.RejoinAsync(seat), "The guest did not reconnect.");
            Assert.That(guest.State, Is.EqualTo(NetworkConnectionState.Connected), $"Rejoining failed: {guest.Failure}");
            yield return Until(() => host.Lobby.State.Seats[1].Presence == PlayerPresence.Connected && guestScene.Snapshot != null,
                "The guest did not get back into the match.");
            Assert.That(Names(host), Is.EqualTo("Dana, Noa"), "The guest must get the old seat back.");
            yield return Until(() => guestScene.Snapshot.Revision == Game.CaptureSnapshot().Revision, "The guest is behind.");
            AssertSameMatch();
            Report($"The host played for the missing guest, who was back after {Time.realtimeSinceStartup - returnedAt:F1} s.");
        }

        // The board of this one Unity changes hands with the host. The host's director would close it.
        private IEnumerator LoseTheHostAndGoOn()
        {
            formerSeat = host.DescribeSeat();
            host.GetComponent<OnlineMatchDirector>().enabled = false;
            Guid match = guest.Lobby.State.MatchId;
            float lostAt = Time.realtimeSinceStartup;
            yield return Complete(host.LeaveAsync(), "The host did not leave.");
            yield return Until(() => guest.State == NetworkConnectionState.Connected && guest.Lobby?.IsHost == true,
                "The guest did not become the new host.", 60f);
            Assert.That(guest.Lobby.State.Phase, Is.EqualTo(LobbyPhase.Playing), "The match must go on.");
            Assert.That(guest.Lobby.State.MatchId, Is.EqualTo(match));
            Assert.That(Names(guest), Is.EqualTo("Dana, Noa"), "Every seat must stay where it was.");
            Assert.That(guest.Lobby.State.Seats[0].Presence, Is.EqualTo(PlayerPresence.Left));
            guest.MatchScene = new TakenOverBoard(Game, guest, guestScene.Snapshot);
            Report($"The guest took over the running match after {Time.realtimeSinceStartup - lostAt:F1} s.");

            PlayUntilItIsUpTo(0);
            long waiting = Game.CaptureSnapshot().Revision;
            yield return Until(() => Game.CaptureSnapshot().Revision > waiting, "Nobody played for the former host.");
        }

        private IEnumerator BringTheFormerHostBack()
        {
            var formerHostScene = new RemoteMatchScene(host);
            host.MatchScene = formerHostScene;
            yield return Complete(host.RejoinAsync(formerSeat), "The former host did not reconnect.");
            Assert.That(host.State, Is.EqualTo(NetworkConnectionState.Connected), $"Rejoining failed: {host.Failure}");
            yield return Until(() => guest.Lobby.State.Seats[0].Presence == PlayerPresence.Connected && formerHostScene.Snapshot != null,
                "The former host did not get back into the match.");
            Assert.That(host.Lobby.IsHost, Is.False);

            for (int move = 0; move < 3; move++)
            {
                PlayUntilItIsUpTo(0);
                MatchSnapshot now = Game.CaptureSnapshot();
                yield return Until(() => formerHostScene.Snapshot.Revision == now.Revision, "The former host is behind.");
                Assert.That(RecordedMatch.Encode(formerHostScene.Snapshot), Is.EqualTo(RecordedMatch.Encode(now)));
                GameCommandResult? answer = null;
                host.Match.Send(SimpleMatchPlayer.Choose(now, player => Player(player).CurrentSpaceIndex).Move, result => answer = result);
                yield return Until(() => answer.HasValue, "The former host got no answer.");
                Assert.That(answer.Value.IsAccepted, Is.True, $"Move of the former host: {answer.Value.Status}");
            }
            Report("The former host came back as a guest and played on.");
        }

        private static void PlayUntilItIsUpTo(int seat)
        {
            while (true)
            {
                (int player, GameCommand move) = SimpleMatchPlayer.Choose(Game.CaptureSnapshot(), other => Player(other).CurrentSpaceIndex);
                if (player == seat) return;
                GameCommandResult result = LocalCommandFlowTests.DispatcherFor(Game).Dispatch(new GameCommandActor(player), move);
                Assert.That(result.IsAccepted, Is.True, $"{move.Kind} by seat {player}: {result.Status}");
            }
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
        private IEnumerator PlayMoves(int count)
        {
            var movesPerSeat = new int[2];
            float waited = 0f;
            for (int move = 0; move < count; move++)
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

            Assert.That(guestScene.EventsPlayed, Is.GreaterThan(count));
            if (count == MovesToPlay) Assert.That(movesPerSeat, Has.All.GreaterThan(2), "Both players must have moved.");
            Report($"{count} moves ({movesPerSeat[0]} by the host, {movesPerSeat[1]} by the guest), " +
                $"{waited / count * 1000f:F0} ms each on average, largest state {guestScene.LargestState} bytes.");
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
