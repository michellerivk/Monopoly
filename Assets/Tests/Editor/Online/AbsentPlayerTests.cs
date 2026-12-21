using System;
using System.Linq;
using NUnit.Framework;

namespace Monopoly.Tests
{
    // What happens to a running match when a player disappears and comes back.
    public sealed class AbsentPlayerTests
    {
        private static readonly LobbyRules Rules = new(2, 9, new[] { "red", "yellow", "green" });

        private SimulatedRoom room;
        private SimulatedPlayer host;
        private SimulatedPlayer alex;
        private SimulatedPlayer noa;
        private double now;

        [SetUp]
        public void StartAMatch()
        {
            now = 0;
            room = new SimulatedRoom();
            host = new SimulatedPlayer(OnlineLobby.Host(room.Host, Rules, "host", "Dana", 15), room.Host, 15);
            alex = Join("a");
            noa = Join("b");
            RunFor(0.2, host, alex, noa);
            foreach (SimulatedPlayer guest in new[] { alex, noa }) guest.Lobby.Submit(LobbyRequest.SetReady(true));
            RunFor(0.2, host, alex, noa);
            host.Lobby.Start();
            RunFor(0.2, host, alex, noa);
            Assert.That(noa.Phase, Is.EqualTo(LobbyPhase.Playing));
        }

        private SimulatedPlayer Join(string key)
        {
            SimulatedTransport transport = room.Connect(key);
            return new SimulatedPlayer(OnlineLobby.Join(transport, key, null), transport, 15);
        }

        private void RunFor(double seconds, params SimulatedPlayer[] players)
        {
            for (double end = now + seconds; now < end;)
            {
                now += 0.02;
                foreach (SimulatedPlayer player in players) player.Tick(now);
            }
        }

        private PlayerPresence PresenceOfNoa(SimulatedPlayer seenBy) => seenBy.Lobby.State.Find("b").Presence;

        [Test]
        public void TheMatchGoesOnAndTheReturningPlayerSeesWhatHappened()
        {
            room.Disconnect(noa.Transport);
            RunFor(20, host, alex);
            Assert.That(alex.Phase, Is.EqualTo(LobbyPhase.Playing));
            Assert.That(PresenceOfNoa(alex), Is.EqualTo(PlayerPresence.Away));
            Assert.That(alex.Match.IsAway(2), Is.True);
            alex.Match.Send(new GameCommand(GameCommandKind.RollDice, Guid.NewGuid(), 0, Guid.NewGuid()), null);
            RunFor(0.2, host, alex);

            noa = Join("b");
            RunFor(0.2, host, alex, noa);
            Assert.That(noa.Scene.Opened, Is.EqualTo(host.Lobby.State.MatchId));
            Assert.That(noa.Scene.Moves, Is.EqualTo(host.Scene.Moves));
            Assert.That(noa.Scene.Moves.Count, Is.EqualTo(1));
            Assert.That(PresenceOfNoa(alex), Is.EqualTo(PlayerPresence.Connected));
            Assert.That(alex.Scene.Opened, Is.EqualTo(host.Lobby.State.MatchId), "Nobody else may notice the return.");

            GameCommandResult answer = default;
            noa.Match.Send(new GameCommand(GameCommandKind.EndTurn, Guid.NewGuid(), 1, Guid.NewGuid()), result => answer = result);
            RunFor(0.2, host, alex, noa);
            Assert.That(answer.IsAccepted, Is.True);
            Assert.That(host.Scene.Moves.Last(), Is.EqualTo((2, GameCommandKind.EndTurn)));
        }

        [Test]
        public void AQuickReconnectAlsoReceivesTheMatchAgain()
        {
            // The host has not noticed yet that the old connection is gone.
            noa = Join("b");
            RunFor(0.2, host, alex, noa);
            Assert.That(noa.Phase, Is.EqualTo(LobbyPhase.Playing));
            Assert.That(noa.Scene.IsShown, Is.True);
            Assert.That(PresenceOfNoa(host), Is.EqualTo(PlayerPresence.Connected));
        }

        [Test]
        public void TheHostPlaysForALostPlayerOnlyAfterTheWait()
        {
            host.Scene.AwaitedSeat = 2;
            RunFor(60, host, alex, noa);
            Assert.That(host.Scene.Moves, Is.Empty, "A connected player is never rushed.");

            room.Disconnect(noa.Transport);
            RunFor(29, host, alex);
            Assert.That(host.Scene.Moves, Is.Empty);
            RunFor(2, host, alex);
            Assert.That(host.Scene.Moves, Is.EqualTo(new[] { (2, GameCommandKind.RollDice) }));
            RunFor(3, host, alex);
            Assert.That(host.Scene.Moves.Count, Is.EqualTo(3), "Later moves follow at a pace everyone can watch.");
            Assert.That(alex.Scene.Moves, Is.EqualTo(host.Scene.Moves));

            noa = Join("b");
            RunFor(0.2, host, alex, noa);
            int moves = host.Scene.Moves.Count;
            RunFor(60, host, alex, noa);
            Assert.That(host.Scene.Moves.Count, Is.EqualTo(moves), "The player is back and decides again.");
        }

        [Test]
        public void NobodyWaitsForAPlayerWhoLeftOnPurpose()
        {
            host.Scene.AwaitedSeat = 2;
            noa.Lobby.Submit(LobbyRequest.LeaveMatch());
            RunFor(0.1, host, alex, noa);
            Assert.That(noa.Lobby.LocalSeat.Presence, Is.EqualTo(PlayerPresence.Left), "The goodbye has to be answered.");
            room.Disconnect(noa.Transport);
            RunFor(0.2, host, alex);
            Assert.That(PresenceOfNoa(alex), Is.EqualTo(PlayerPresence.Left));
            Assert.That(host.Scene.Moves.Count, Is.EqualTo(1));

            noa = Join("b");
            RunFor(0.2, host, alex, noa);
            Assert.That(PresenceOfNoa(alex), Is.EqualTo(PlayerPresence.Connected), "Leaving does not close the door.");
        }

        [Test]
        public void ADebtNobodyCanSettleEndsTheMatchAfterTheExtraTime()
        {
            host.Scene.AwaitedSeat = 2;
            host.Scene.SimpleMove = GameCommandKind.DeclareBankruptcy;
            host.Scene.RefusedMove = GameCommandKind.DeclareBankruptcy;
            room.Disconnect(noa.Transport);
            RunFor(30 + 175, host, alex);
            Assert.That(alex.Phase, Is.EqualTo(LobbyPhase.Playing));
            RunFor(10, host, alex);
            Assert.That(alex.Phase, Is.EqualTo(LobbyPhase.Open));
            Assert.That(alex.Lobby.State.Find("b"), Is.Null, "After the match the seat is free again.");
        }

        [Test]
        public void TheHostCanEndTheMatchForEveryone()
        {
            host.Lobby.CancelStart();
            RunFor(0.2, host, alex, noa);
            foreach (SimulatedPlayer player in new[] { host, alex, noa })
            {
                Assert.That(player.Phase, Is.EqualTo(LobbyPhase.Open));
                Assert.That(player.Lobby.State.Seats.Count, Is.EqualTo(3));
            }
        }
    }
}
