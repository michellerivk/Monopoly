using System;
using System.Linq;
using NUnit.Framework;

namespace Monopoly.Tests
{
    public sealed class OnlineMatchTests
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
            alex = Join("a", "Alex");
            noa = Join("b", "Noa");
            Run();
            alex.Lobby.Submit(LobbyRequest.SetReady(true));
            noa.Lobby.Submit(LobbyRequest.SetReady(true));
            Run();
            host.Lobby.Start();
            Run();
            Assert.That(noa.Phase, Is.EqualTo(LobbyPhase.Playing));
        }

        private SimulatedPlayer Join(string key, string name)
        {
            SimulatedTransport transport = room.Connect(key);
            return new SimulatedPlayer(OnlineLobby.Join(transport, key, name), transport, 15);
        }

        private void Run()
        {
            for (int round = 0; round < 10; round++)
            {
                now += 0.02;
                foreach (SimulatedPlayer player in new[] { host, alex, noa }) player.Tick(now);
            }
        }

        private static GameCommand Move(GameCommandKind kind, long revision) =>
            new(kind, Guid.NewGuid(), revision, Guid.NewGuid());

        [Test]
        public void EveryoneSeesTheMovesOfEveryoneInTheSameOrder()
        {
            Assert.That(new[] { host, alex, noa }.Select(player => player.Match.LocalSeat), Is.EqualTo(new[] { 0, 1, 2 }));

            GameCommandResult answer = default;
            noa.Match.Send(Move(GameCommandKind.RollDice, 0), result => answer = result);
            Run();
            host.Scene.Execute(0, Move(GameCommandKind.EndTurn, 1));
            alex.Match.Send(Move(GameCommandKind.BuyProperty, 1), null);
            Run();
            alex.Match.Send(Move(GameCommandKind.BuyProperty, 2), null);
            Run();

            Assert.That((answer.IsAccepted, answer.Revision), Is.EqualTo((true, 1L)));
            var expected = new[] { (2, GameCommandKind.RollDice), (0, GameCommandKind.EndTurn), (1, GameCommandKind.BuyProperty) };
            foreach (SimulatedPlayer player in new[] { host, alex, noa }) Assert.That(player.Scene.Moves, Is.EqualTo(expected));
        }

        [Test]
        public void ARefusedMoveIsAnsweredToItsSenderAndSharedWithNobody()
        {
            host.Scene.RefusedMove = GameCommandKind.PayDebt;
            GameCommandResult answer = default;
            int shownBefore = noa.Scene.TimesShown;
            alex.Match.Send(Move(GameCommandKind.PayDebt, 0), result => answer = result);
            Run();
            Assert.That(answer.Status, Is.EqualTo(GameCommandStatus.RuleRejected));
            Assert.That(noa.Scene.TimesShown, Is.EqualTo(shownBefore));

            alex.Match.Send(Move(GameCommandKind.RollDice, 0), result => answer = result);
            Run();
            Assert.That(answer.IsAccepted, Is.True, "A refused move must not block the next one.");
        }

        [Test]
        public void OnlyOneMoveIsOnItsWayAtATime()
        {
            GameCommandResult first = default, second = default;
            alex.Match.Send(Move(GameCommandKind.RollDice, 0), result => first = result);
            alex.Match.Send(Move(GameCommandKind.RollDice, 0), result => second = result);
            Assert.That(second.Status, Is.EqualTo(GameCommandStatus.Busy));
            Run();
            Assert.That(first.IsAccepted, Is.True);
            Assert.That(host.Scene.Moves.Count, Is.EqualTo(1));
        }

        [Test]
        public void AnAnswerWaitsForTheStateItBelongsTo()
        {
            GameCommand move = Move(GameCommandKind.RollDice, 0);
            bool answered = false;
            alex.Match.Send(move, _ => answered = true);
            byte[] accepted = MatchMessages.Encode(new MoveAnswer(move.CommandId, new GameCommandResult(GameCommandStatus.Accepted, 1)));
            alex.Transport.Enqueue(new RoomMessage(RoomPeer.Host, accepted));
            alex.Tick(now);
            Assert.That(answered, Is.False);

            Deliver(alex, 1, 1, (byte)GameCommandKind.RollDice);
            alex.Tick(now);
            Assert.That(answered, Is.True);
        }

        [Test]
        public void RepeatedAndLateStatesAreSkippedAndAMissingOneIsJumpedOver()
        {
            int shown = alex.Scene.TimesShown;
            byte roll = (byte)GameCommandKind.RollDice, end = (byte)GameCommandKind.EndTurn;
            Deliver(alex, 2, 0, roll, 0, end);
            Deliver(alex, 1, 0, roll);
            Deliver(alex, 2, 0, roll, 0, end);
            alex.Tick(now);
            Assert.That(alex.Scene.TimesShown, Is.EqualTo(shown + 1));
            Assert.That(alex.Scene.Moves.Count, Is.EqualTo(2));
        }

        [Test]
        public void MovesForAnotherMatchAndDamagedMessagesAreIgnored()
        {
            alex.Transport.Send(RoomPeer.Host, MatchMessages.Encode(Guid.NewGuid(), Move(GameCommandKind.RollDice, 0)));
            byte[] damaged = MatchMessages.Encode(host.Lobby.State.MatchId, Move(GameCommandKind.RollDice, 0));
            alex.Transport.Send(RoomPeer.Host, damaged.Take(damaged.Length - 1).ToArray());
            Run();
            Assert.That(host.Scene.Moves, Is.Empty);
            Assert.That(host.Phase, Is.EqualTo(LobbyPhase.Playing));
        }

        private void Deliver(SimulatedPlayer guest, long revision, params byte[] moves) =>
            guest.Transport.Enqueue(new RoomMessage(RoomPeer.Host,
                MatchMessages.Encode(host.Lobby.State.MatchId, new SharedMatchState(revision, moves))));
    }
}
