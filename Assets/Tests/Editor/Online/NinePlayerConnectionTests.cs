using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Assert = NUnit.Framework.Assert;
using Object = UnityEngine.Object;
using static Monopoly.Tests.MatchSnapshotTestDriver;
using static Monopoly.Tests.RoomTestDriver;

namespace Monopoly.Tests
{
    // A full room through Photon inside this one Unity. The host's window closes in the middle of the match.
    [Explicit("Connects nine players to Photon. Select it to run it."), Category("Photon")]
    public sealed class NinePlayerConnectionTests : PlayModeFlowFixture
    {
        private const int PlayerCount = 9;

        private readonly List<string> ownErrors = new();
        // By seat. The first one is the host, and the only one with the real Gameplay scene.
        private readonly List<NetworkGameSession> rooms = new();
        private readonly Dictionary<NetworkGameSession, RemoteMatchScene> scenes = new();
        private int automaticMoves;

        [UnityTest, Timeout(280000)]
        public IEnumerator NinePlayersPlayOnAfterTheHostsWindowCloses()
        {
            // Photon writes its own warnings and errors while connections close. Only ours count here.
            LogAssert.ignoreFailingMessages = true;
            Application.logMessageReceived += KeepOwnErrors;
            yield return SceneManager.LoadSceneAsync("MainMenu");

            yield return FillTheRoom();
            yield return StartMatch();
            yield return PlayMoves(36, "with the first host");

            yield return CloseTheHostsWindow();
            for (int round = 0; round < 6 && automaticMoves == 0; round++) yield return PlayMoves(12, "with the new host");
            Assert.That(automaticMoves, Is.Positive, "The game never played for the player whose window closed.");
            Assert.That(ownErrors, Is.Empty);
        }

        [UnityTearDown]
        public IEnumerator CloseTheRooms()
        {
            Application.logMessageReceived -= KeepOwnErrors;
            // The host last, so the room does not look for a new one again and again.
            foreach (NetworkGameSession room in rooms.Where(room => room != null).OrderBy(room => room.Lobby?.IsHost == true).ToArray())
                yield return Complete(room.CloseAsync(), "A room did not close.");
            rooms.Clear();
            scenes.Clear();
            LogAssert.ignoreFailingMessages = false;
        }

        private IEnumerable<NetworkGameSession> Guests => rooms.Where(room => room != null && room.Lobby?.IsHost == false);

        private IEnumerator FillTheRoom()
        {
            float startedAt = Time.realtimeSinceStartup;
            for (int seat = 0; seat < PlayerCount; seat++)
            {
                bool isHost = seat == 0;
                yield return OpenRoom(rooms.Add, showsGameplay: isHost);
                NetworkGameSession room = rooms[seat];
                if (!isHost) room.MatchScene = scenes[room] = new RemoteMatchScene(room);
                yield return Complete(isHost ? room.HostAsync("Player 1") : room.JoinAsync(rooms[0].Invite, $"Player {seat + 1}"),
                    $"Player {seat + 1} did not connect.");
                Assert.That(room.State, Is.EqualTo(NetworkConnectionState.Connected), $"Player {seat + 1}: {room.Failure}");
            }

            string everyone = string.Join(", ", Enumerable.Range(1, PlayerCount).Select(player => $"Player {player}"));
            yield return Until(() => rooms.All(room => Names(room) == everyone), "The lobbies do not agree on the players.");
            Assert.That(rooms[0].Lobby.State.Seats.Select(seat => seat.PawnId), Is.Unique);
            Report($"Nine players were in the room after {Time.realtimeSinceStartup - startedAt:F1} s.");
        }

        private IEnumerator StartMatch()
        {
            float startedAt = Time.realtimeSinceStartup;
            foreach (NetworkGameSession guest in Guests) guest.Lobby.Submit(LobbyRequest.SetReady(true));
            yield return Until(() => rooms[0].Lobby.CanStart == LobbyResult.Accepted, "Not everyone is ready.");
            rooms[0].Lobby.Start();
            yield return Until(() => rooms.All(room => room.Lobby.State.Phase == LobbyPhase.Playing), "The match did not start.", 60f);
            yield return Until(EveryoneIsUpToDate, "Not everyone sees the match.");
            Report($"Everyone was in the match {Time.realtimeSinceStartup - startedAt:F1} s after Start.");
        }

        // The host decides at once, a guest asks and waits for the answer. Then everyone has to see the same match.
        private IEnumerator PlayMoves(int count, string when)
        {
            var movers = new HashSet<int>();
            var seconds = new List<float>();
            for (int played = 0; played < count; played++)
            {
                (int seat, GameCommand move) = NextMove();
                NetworkGameSession room = rooms[seat];
                if (room == null)
                {
                    yield return WaitForAnAutomaticMove();
                    continue;
                }

                movers.Add(seat);
                float sentAt = Time.realtimeSinceStartup;
                GameCommandResult? answer = null;
                if (room.Lobby.IsHost) answer = LocalCommandFlowTests.DispatcherFor(Game).Dispatch(new GameCommandActor(seat), move);
                else room.Match.Send(move, result => answer = result);
                yield return Until(() => answer.HasValue && EveryoneIsUpToDate(), $"{move.Kind} by seat {seat} did not reach everyone.");
                Assert.That(answer.Value.IsAccepted, Is.True, $"{move.Kind} by seat {seat}: {answer.Value.Status}");

                seconds.Add(Time.realtimeSinceStartup - sentAt);
            }

            AssertSameMatch();
            Report($"{seconds.Count} moves by {movers.Count} players {when}: {seconds.DefaultIfEmpty().Average() * 1000f:F0} ms each on average, " +
                $"{seconds.DefaultIfEmpty().Max() * 1000f:F0} ms at most, largest state {scenes.Values.Max(scene => scene.LargestState)} bytes.");
        }

        private IEnumerator CloseTheHostsWindow()
        {
            Guid match = rooms[0].Lobby.State.MatchId;
            string players = Names(rooms[0]);
            float lostAt = Time.realtimeSinceStartup;
            Object.Destroy(rooms[0].gameObject);
            rooms[0] = null;

            NetworkGameSession newHost = null;
            yield return Until(() => (newHost = rooms.SingleOrDefault(room => room != null &&
                room.State == NetworkConnectionState.Connected && room.Lobby.IsHost)) != null, "Nobody became the new host.", 60f);
            newHost.MatchScene = new TakenOverBoard(Game, newHost, scenes[newHost].Snapshot);
            float tookOverAfter = Time.realtimeSinceStartup - lostAt;

            yield return Until(() => newHost.Lobby.State.Seats.Count(seat => seat.Presence == PlayerPresence.Connected) == PlayerCount - 1 &&
                EveryoneIsUpToDate(), "Not everyone came along to the new host.", 60f);
            Assert.That(newHost.Lobby.State.Phase, Is.EqualTo(LobbyPhase.Playing));
            Assert.That(newHost.Lobby.State.MatchId, Is.EqualTo(match));
            Assert.That(rooms.Where(room => room != null).Select(Names), Has.All.EqualTo(players), "Every seat must stay where it was.");
            Assert.That(newHost.Lobby.State.Seats[0].Presence, Is.EqualTo(PlayerPresence.Away), "Nobody said goodbye.");
            Report($"Seat {rooms.IndexOf(newHost)} took over after {tookOverAfter:F1} s. " +
                $"All eight played on after {Time.realtimeSinceStartup - lostAt:F1} s.");
        }

        // It takes 30 seconds until the game plays for someone who did not say goodbye.
        private IEnumerator WaitForAnAutomaticMove()
        {
            long waiting = Game.CaptureSnapshot().Revision;
            yield return Until(() => Game.CaptureSnapshot().Revision > waiting, "Nobody played for the missing player.", 40f);
            yield return Until(EveryoneIsUpToDate, "The automatic move did not reach everyone.");
            automaticMoves++;
        }

        private static (int Seat, GameCommand Move) NextMove() =>
            SimpleMatchPlayer.Choose(Game.CaptureSnapshot(), player => Player(player).CurrentSpaceIndex);

        private bool EveryoneIsUpToDate()
        {
            long revision = Game.CaptureSnapshot().Revision;
            return Guests.All(room => room.State == NetworkConnectionState.Connected && scenes[room].Snapshot?.Revision == revision);
        }

        private void AssertSameMatch()
        {
            string hosted = RecordedMatch.Encode(Game.CaptureSnapshot());
            foreach (NetworkGameSession guest in Guests)
                Assert.That(RecordedMatch.Encode(scenes[guest].Snapshot), Is.EqualTo(hosted), $"Seat {rooms.IndexOf(guest)} sees a different match.");
        }

        private IEnumerator Until(Func<bool> reached, string failure, float seconds = 25f) => RoomTestDriver.Until(reached,
            () => $"{failure} {string.Join(" | ", rooms.Select((room, seat) => $"{seat}: {Describe(room)}"))}", seconds);

        private void KeepOwnErrors(string message, string stack, LogType type)
        {
            if (type == LogType.Exception && stack.Contains("Assets/Scripts")) ownErrors.Add($"{message}\n{stack}");
        }
    }
}
