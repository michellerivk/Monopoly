using System;
using System.Linq;
using NUnit.Framework;

namespace Monopoly.Tests
{
    // A running match when the computer that decides everything disappears.
    public sealed class HostLossTests
    {
        private const double ReturnSeconds = 15;
        private static readonly LobbyRules Rules = new(2, 9, new[] { "red", "yellow", "green" });

        private SimulatedRoom room;
        private SimulatedPlayer dana;
        private SimulatedPlayer alex;
        private SimulatedPlayer noa;
        private Guid match;
        private double now;

        [SetUp]
        public void PlayAMove()
        {
            now = 0;
            room = new SimulatedRoom();
            dana = new SimulatedPlayer(OnlineLobby.Host(room.Host, Rules, "host", "Dana", ReturnSeconds), room.Host, 15);
            alex = Join("a", "Alex");
            noa = Join("b", "Noa");
            RunFor(0.2, dana, alex, noa);
            foreach (SimulatedPlayer guest in new[] { alex, noa }) guest.Lobby.Submit(LobbyRequest.SetReady(true));
            RunFor(0.2, dana, alex, noa);
            dana.Lobby.Start();
            RunFor(0.2, dana, alex, noa);
            Assert.That(Move(alex, GameCommandKind.RollDice).IsAccepted, Is.True);
            match = dana.Lobby.State.MatchId;
        }

        private SimulatedPlayer Join(string key, string name)
        {
            SimulatedTransport transport = room.Connect(key);
            return new SimulatedPlayer(OnlineLobby.Join(transport, key, name), transport, 15);
        }

        private void RunFor(double seconds, params SimulatedPlayer[] players)
        {
            for (double end = now + seconds; now < end;)
            {
                now += 0.02;
                foreach (SimulatedPlayer player in players) player.Tick(now);
            }
        }

        private GameCommandResult Move(SimulatedPlayer guest, GameCommandKind kind)
        {
            GameCommandResult answer = default;
            guest.Match.Send(new GameCommand(kind, Guid.NewGuid(), guest.Scene.Moves.Count, Guid.NewGuid()), result => answer = result);
            RunFor(0.2, new[] { dana, alex, noa }.Where(player => player != null).ToArray());
            return answer;
        }

        private void LoseDanaTo(SimulatedPlayer newHost, params SimulatedPlayer[] others)
        {
            dana = null;
            newHost.ContinueWith(room.Migrate(newHost.Transport.Key), Rules, ReturnSeconds);
            foreach (SimulatedPlayer other in others) other.ContinueWith(room.Connect(other.Transport.Key), Rules, ReturnSeconds);
            RunFor(0.2, others.Prepend(newHost).ToArray());
        }

        [Test]
        public void TheMatchGoesOnWithTheSameSeats()
        {
            LoseDanaTo(alex, noa);
            foreach (SimulatedPlayer player in new[] { alex, noa })
            {
                Assert.That(player.Phase, Is.EqualTo(LobbyPhase.Playing));
                Assert.That(player.Lobby.State.MatchId, Is.EqualTo(match));
                Assert.That(player.Scene.Opened, Is.EqualTo(match));
                Assert.That(player.Lobby.State.Seats.Select(seat => seat.Name), Is.EqualTo(new[] { "Dana", "Alex", "Noa" }));
                Assert.That(player.Lobby.State.Seats.Select(seat => seat.Presence), Is.EqualTo(new[]
                    { PlayerPresence.Away, PlayerPresence.Connected, PlayerPresence.Connected }));
            }
            Assert.That((alex.Match.LocalSeat, noa.Match.LocalSeat), Is.EqualTo((1, 2)));

            Assert.That(Move(noa, GameCommandKind.EndTurn).IsAccepted, Is.True);
            alex.Scene.Execute(1, new GameCommand(GameCommandKind.RollDice, Guid.NewGuid(), 2, Guid.NewGuid()));
            RunFor(0.2, alex, noa);
            Assert.That(noa.Scene.Moves, Is.EqualTo(new[]
                { (1, GameCommandKind.RollDice), (2, GameCommandKind.EndTurn), (1, GameCommandKind.RollDice) }));
        }

        [Test]
        public void AMoveTheNewHostNeverSawIsUndone()
        {
            noa.Transport.Enqueue(new RoomMessage(RoomPeer.Host, MatchMessages.Encode(match, new SharedMatchState(2,
                new[] { (byte)1, (byte)GameCommandKind.RollDice, (byte)1, (byte)GameCommandKind.EndTurn }))));
            noa.Tick(now);
            Assert.That(noa.Scene.Moves.Count, Is.EqualTo(2));

            LoseDanaTo(alex, noa);
            Assert.That(noa.Scene.Moves, Is.EqualTo(alex.Scene.Moves));
            Assert.That(noa.Scene.Moves.Count, Is.EqualTo(1));
            Assert.That(Move(noa, GameCommandKind.EndTurn).IsAccepted, Is.True);
        }

        [Test]
        public void TheFormerHostIsPlayedForAndCanComeBackAsAGuest()
        {
            alex.Scene.AwaitedSeat = 0;
            LoseDanaTo(alex, noa);
            RunFor(29, alex, noa);
            Assert.That(alex.Scene.Moves.Count, Is.EqualTo(1));
            RunFor(2, alex, noa);
            Assert.That(alex.Scene.Moves.Last(), Is.EqualTo((0, GameCommandKind.RollDice)));

            dana = Join("host", null);
            RunFor(0.2, dana, alex, noa);
            Assert.That(dana.Lobby.IsHost, Is.False);
            Assert.That(dana.Match.LocalSeat, Is.EqualTo(0));
            Assert.That(dana.Scene.Moves, Is.EqualTo(alex.Scene.Moves));
            Assert.That(alex.Lobby.State.Seats.Select(seat => seat.Presence), Has.All.EqualTo(PlayerPresence.Connected));
        }

        [Test]
        public void NobodyWaitsForAHostWhoSaidGoodbye()
        {
            alex.Scene.AwaitedSeat = 0;
            dana.Lobby.SayGoodbye();
            RunFor(0.2, dana, alex, noa);
            Assert.That(alex.Lobby.State.Seats[0].Presence, Is.EqualTo(PlayerPresence.Left));

            LoseDanaTo(alex, noa);
            RunFor(1, alex, noa);
            Assert.That(alex.Scene.Moves.Last(), Is.EqualTo((0, GameCommandKind.RollDice)));
        }

        [Test]
        public void ASecondHostCanBeLostToo()
        {
            LoseDanaTo(alex, noa);
            Assert.That(Move(noa, GameCommandKind.EndTurn).IsAccepted, Is.True);

            noa.ContinueWith(room.Migrate("b"), Rules, ReturnSeconds);
            RunFor(0.2, noa);
            Assert.That(noa.Lobby.IsHost, Is.True);
            Assert.That(noa.Phase, Is.EqualTo(LobbyPhase.Playing));
            Assert.That(noa.Lobby.State.Epoch, Is.EqualTo(3));
            Assert.That(noa.Lobby.State.Seats.Count, Is.EqualTo(3));

            alex = Join("a", null);
            RunFor(0.2, alex, noa);
            Assert.That(alex.Scene.Moves, Is.EqualTo(noa.Scene.Moves));
            Assert.That(alex.Scene.Moves.Count, Is.EqualTo(2));
        }

        [Test]
        public void AHostLostBeforeItsFirstWordDoesNotCostTheMatch()
        {
            dana = null;
            alex.ContinueWith(room.Migrate("a"), Rules, ReturnSeconds);
            noa.ContinueWith(room.Connect("b"), Rules, ReturnSeconds);
            Assert.That(noa.Match.IsShown, Is.False);

            noa.ContinueWith(room.Migrate("b"), Rules, ReturnSeconds);
            alex = Join("a", null);
            RunFor(0.2, alex, noa);
            Assert.That(noa.Phase, Is.EqualTo(LobbyPhase.Playing));
            Assert.That(alex.Scene.Moves, Is.EqualTo(noa.Scene.Moves));
            Assert.That(alex.Scene.Moves.Count, Is.EqualTo(1));
        }

        // The board looks for the buttons of its player as soon as the new connection exists.
        [Test]
        public void ANewConnectionKnowsItsSeatAtOnce()
        {
            alex.ContinueWith(room.Migrate("a"), Rules, ReturnSeconds);
            noa.ContinueWith(room.Connect("b"), Rules, ReturnSeconds);
            Assert.That((alex.Match.LocalSeat, noa.Match.LocalSeat), Is.EqualTo((1, 2)));
        }

        // Two guests can count the same number of lost hosts and still know different states.
        [Test]
        public void TheFirstWordOfANewHostCountsEvenIfItKnowsLess()
        {
            LoseDanaTo(alex, noa);
            LobbyState known = noa.Lobby.State;
            noa.ContinueWith(room.Connect("b"), Rules, ReturnSeconds);
            noa.Transport.Enqueue(new RoomMessage(RoomPeer.Host, LobbyMessages.Encode(
                new LobbyState(known.Epoch, known.Revision - 1, LobbyPhase.Playing, match, known.Seats))));
            noa.Tick(now);
            Assert.That(noa.Lobby.State.Revision, Is.EqualTo(known.Revision - 1));
        }

        [Test]
        public void ANewHostWithoutTheMatchBringsEveryoneToTheLobby()
        {
            room.Disconnect(alex.Transport);
            RunFor(0.2, dana, noa);
            alex = Join("a", null);
            alex.OpensScenes = false;
            RunFor(0.2, dana, alex, noa);
            Assert.That(alex.Match.IsShown, Is.False);

            LoseDanaTo(alex, noa);
            foreach (SimulatedPlayer player in new[] { alex, noa }) Assert.That(player.Phase, Is.EqualTo(LobbyPhase.Open));
        }

        [Test]
        public void AMessageFromTheOldHostCannotOverruleTheNewOne()
        {
            LobbyState old = noa.Lobby.State;
            LoseDanaTo(alex, noa);
            noa.Transport.Enqueue(new RoomMessage(RoomPeer.Host, LobbyMessages.Encode(
                new LobbyState(old.Epoch, old.Revision + 50, LobbyPhase.Open, Guid.Empty, old.Seats))));
            RunFor(0.1, alex, noa);
            Assert.That(noa.Phase, Is.EqualTo(LobbyPhase.Playing));
        }
    }
}
