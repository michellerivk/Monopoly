using System;
using System.Linq;
using NUnit.Framework;

namespace Monopoly.Tests
{
    public sealed class LobbyRosterTests
    {
        private static readonly string[] Pawns = { "red", "yellow", "green", "blue" };

        private static LobbyRoster CreateRoster(int guests = 0, string[] pawns = null)
        {
            var roster = new LobbyRoster(new LobbyRules(2, 9, pawns ?? Pawns), "host", "Dana");
            for (int index = 1; index <= guests; index++) roster.Join("guest" + index);
            return roster;
        }

        [Test]
        public void CapacityFollowsTheAvailablePawnsUpToTheLimit()
        {
            Assert.That(new LobbyRules(2, 9, Pawns).Capacity, Is.EqualTo(4));
            Assert.That(new LobbyRules(2, 3, Pawns).Capacity, Is.EqualTo(3));
            Assert.That(() => new LobbyRules(2, 9, new[] { "red", "red" }), Throws.ArgumentException);
        }

        [Test]
        public void EveryPlayerGetsADifferentPawnUntilTheLobbyIsFull()
        {
            LobbyRoster roster = CreateRoster(3);
            Assert.That(roster.State.Seats.Select(seat => seat.PawnId), Is.EquivalentTo(Pawns));
            Assert.That(roster.Join("guest4"), Is.EqualTo(LobbyResult.LobbyFull));
            Assert.That(roster.Join("guest1"), Is.EqualTo(LobbyResult.Unchanged));
            Assert.That(roster.State.Seats.Count, Is.EqualTo(4));
        }

        [Test]
        public void TakenAndUnknownPawnsAreRefusedAndLeavingFreesOne()
        {
            LobbyRoster roster = CreateRoster(2);
            Assert.That(roster.Apply("guest1", LobbyRequest.ChoosePawn("red")), Is.EqualTo(LobbyResult.PawnUnavailable));
            Assert.That(roster.Apply("guest1", LobbyRequest.ChoosePawn("gold")), Is.EqualTo(LobbyResult.PawnUnavailable));

            string freed = roster.State.Find("guest2").PawnId;
            Assert.That(roster.Leave("guest2"), Is.EqualTo(LobbyResult.Accepted));
            Assert.That(roster.Apply("guest1", LobbyRequest.ChoosePawn(freed)), Is.EqualTo(LobbyResult.Accepted));
        }

        [Test]
        public void ChangingNameOrPawnClearsReadyButRepeatingThemDoesNot()
        {
            LobbyRoster roster = CreateRoster(1);
            roster.Apply("guest1", LobbyRequest.Rename("Alex"));
            roster.Apply("guest1", LobbyRequest.SetReady(true));
            Assert.That(roster.Apply("guest1", LobbyRequest.Rename("Alex")), Is.EqualTo(LobbyResult.Unchanged));
            Assert.That(roster.State.Find("guest1").IsReady, Is.True);

            roster.Apply("guest1", LobbyRequest.Rename("Noa"));
            Assert.That(roster.State.Find("guest1").IsReady, Is.False);

            roster.Apply("guest1", LobbyRequest.SetReady(true));
            roster.Apply("guest1", LobbyRequest.ChoosePawn("blue"));
            Assert.That(roster.State.Find("guest1").IsReady, Is.False);
        }

        [Test]
        public void NamesMayRepeatButMayNotBeEmpty()
        {
            LobbyRoster roster = CreateRoster(1);
            Assert.That(roster.Apply("guest1", LobbyRequest.Rename("Dana")), Is.EqualTo(LobbyResult.Accepted));
            Assert.That(roster.Apply("guest1", LobbyRequest.Rename("  \n")), Is.EqualTo(LobbyResult.InvalidName));
            Assert.That(roster.State.Seats.Select(seat => seat.Name), Is.EqualTo(new[] { "Dana", "Dana" }));
        }

        [Test]
        public void StartNeedsTwoPlayersAndEveryGuestReady()
        {
            LobbyRoster roster = CreateRoster();
            Assert.That(roster.Start(), Is.EqualTo(LobbyResult.NotEnoughPlayers));

            roster.Join("guest1");
            roster.Join("guest2");
            roster.Apply("guest1", LobbyRequest.SetReady(true));
            Assert.That(roster.Start(), Is.EqualTo(LobbyResult.PlayersNotReady));

            roster.Apply("guest2", LobbyRequest.SetReady(true));
            Assert.That(roster.Apply("host", LobbyRequest.SetReady(true)), Is.EqualTo(LobbyResult.Unchanged));
            Assert.That(roster.Start(), Is.EqualTo(LobbyResult.Accepted));
            Assert.That(roster.State.IsStarting, Is.True);
        }

        [Test]
        public void StartingLocksTheLobbyUntilItIsCancelledOrSomeoneLeaves()
        {
            LobbyRoster roster = CreateRoster(2);
            roster.Apply("guest1", LobbyRequest.SetReady(true));
            roster.Apply("guest2", LobbyRequest.SetReady(true));
            roster.Start();
            Assert.That(roster.Join("late"), Is.EqualTo(LobbyResult.AlreadyStarting));
            Assert.That(roster.Apply("guest1", LobbyRequest.SetReady(false)), Is.EqualTo(LobbyResult.AlreadyStarting));

            Assert.That(roster.CancelStart(), Is.EqualTo(LobbyResult.Accepted));
            Assert.That(roster.State.Seats.Count(seat => seat.IsReady), Is.EqualTo(2));

            roster.Start();
            roster.Leave("guest2");
            Assert.That(roster.State.IsStarting, Is.False);
        }

        [Test]
        public void KickedPlayersLoseTheirSeatAndCannotReturnWithTheSameKey()
        {
            LobbyRoster roster = CreateRoster(1);
            Assert.That(roster.Kick("host"), Is.EqualTo(LobbyResult.HostOnly));
            Assert.That(roster.Kick("guest1"), Is.EqualTo(LobbyResult.Accepted));
            Assert.That(roster.Join("guest1"), Is.EqualTo(LobbyResult.Kicked));
            Assert.That(roster.State.Seats.Count, Is.EqualTo(1));
        }

        [Test]
        public void ANewHostKeepsReadyFlagsDropsTheOldHostAndCancelsTheStart()
        {
            LobbyRoster roster = CreateRoster(2);
            roster.Apply("guest1", LobbyRequest.SetReady(true));
            roster.Apply("guest2", LobbyRequest.SetReady(true));
            roster.Start();
            LobbyState last = roster.State;

            LobbyRoster resumed = LobbyRoster.Resume(new LobbyRules(2, 9, Pawns), last, "guest1");
            Assert.That(resumed.State.IsNewerThan(last), Is.True);
            Assert.That(resumed.State.IsStarting, Is.False);
            Assert.That(resumed.State.Find("host"), Is.Null);
            Assert.That(resumed.State.Find("guest1").IsHost, Is.True);
            Assert.That(resumed.State.Find("guest2").IsReady, Is.True);

            Assert.That(resumed.Join("host"), Is.EqualTo(LobbyResult.Accepted));
            Assert.That(resumed.State.Find("host").IsHost, Is.False);
            Assert.That(() => LobbyRoster.Resume(new LobbyRules(2, 9, Pawns), last, "stranger"), Throws.ArgumentException);
        }
    }
}
