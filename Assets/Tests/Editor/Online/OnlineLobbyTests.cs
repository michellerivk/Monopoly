using System;
using System.Linq;
using NUnit.Framework;

namespace Monopoly.Tests
{
    public sealed class OnlineLobbyTests
    {
        private static readonly LobbyRules Rules = new(2, 9, new[] { "red", "yellow", "green", "blue" });

        private SimulatedRoom room;
        private OnlineLobby host;
        private double now;

        [SetUp]
        public void CreateRoom()
        {
            now = 0;
            room = new SimulatedRoom();
            host = OnlineLobby.Host(room.Host, Rules, "host", "Dana", 10);
        }

        // Two rounds carry a request to the host and its effect back to every guest.
        private void Run(params OnlineLobby[] lobbies)
        {
            for (int round = 0; round < 3; round++)
            {
                now += 0.02;
                foreach (OnlineLobby lobby in lobbies) lobby.Tick(now);
            }
        }

        private OnlineLobby Join(string key, string name, out SimulatedTransport transport)
        {
            transport = room.Connect(key);
            return OnlineLobby.Join(transport, key, name);
        }

        [Test]
        public void EveryoneSeesTheSamePlayersWithTheirNames()
        {
            OnlineLobby alex = Join("a", "Alex", out _), noa = Join("b", "Noa", out _);
            Run(host, alex, noa);

            string[] expected = { "Dana", "Alex", "Noa" };
            foreach (OnlineLobby lobby in new[] { host, alex, noa })
                Assert.That(lobby.State.Seats.Select(seat => seat.Name), Is.EqualTo(expected));
            Assert.That(alex.LocalSeat.Name, Is.EqualTo("Alex"));
        }

        [Test]
        public void WhenTwoGuestsWantOnePawnOnlyTheFirstGetsIt()
        {
            OnlineLobby alex = Join("a", "Alex", out _), noa = Join("b", "Noa", out _);
            Run(host, alex, noa);

            noa.Submit(LobbyRequest.ChoosePawn("blue"));
            alex.Submit(LobbyRequest.ChoosePawn("blue"));
            Run(host, alex, noa);

            Assert.That(host.State.Find("b").PawnId, Is.EqualTo("blue"));
            Assert.That(alex.LastResult, Is.EqualTo(LobbyResult.PawnUnavailable));
            Assert.That(host.State.Seats.Select(seat => seat.PawnId), Is.Unique);
        }

        [Test]
        public void GuestsCannotUseHostControls()
        {
            OnlineLobby alex = Join("a", "Alex", out _);
            Run(host, alex);
            alex.Kick("host");
            alex.Start();
            Run(host, alex);

            Assert.That(host.State.Seats.Count, Is.EqualTo(2));
            Assert.That(host.State.IsStarting, Is.False);
            Assert.That(alex.CanStart, Is.EqualTo(LobbyResult.HostOnly));
        }

        [Test]
        public void KickedGuestsLearnWhyAndCannotReconnectWithTheSameKey()
        {
            OnlineLobby alex = Join("a", "Alex", out SimulatedTransport connection);
            Run(host, alex);
            host.Kick("a");
            Run(host);
            Assert.That(connection.RemovedBecause, Is.EqualTo(SessionFailure.Kicked));
            Assert.That(host.State.Seats.Count, Is.EqualTo(1));

            Join("a", "Alex", out connection);
            Run(host);
            Assert.That(connection.RemovedBecause, Is.EqualTo(SessionFailure.Kicked));
        }

        [Test]
        public void ExtraGuestsAreToldTheRoomIsFull()
        {
            Join("a", "A", out _);
            Join("b", "B", out _);
            Join("c", "C", out _);
            Join("d", "D", out SimulatedTransport extra);
            Run(host);
            Assert.That(extra.RemovedBecause, Is.EqualTo(SessionFailure.RoomFull));
            Assert.That(host.State.Seats.Count, Is.EqualTo(4));
        }

        [Test]
        public void LeavingAnOpenLobbyFreesTheSeatAtOnce()
        {
            OnlineLobby alex = Join("a", "Alex", out SimulatedTransport connection), noa = Join("b", "Noa", out _);
            Run(host, alex, noa);
            noa.Submit(LobbyRequest.SetReady(true));
            Run(host, alex, noa);

            room.Disconnect(connection);
            Run(host, noa);
            Assert.That(noa.State.Find("a"), Is.Null);
            Assert.That(noa.State.Find("b").IsReady, Is.True);
        }

        [Test]
        public void LeavingDuringAStartCancelsItAndKeepsTheSeatForAWhile()
        {
            OnlineLobby alex = Join("a", "Alex", out SimulatedTransport connection), noa = Join("b", "Noa", out _);
            Run(host, alex, noa);
            alex.Submit(LobbyRequest.SetReady(true));
            noa.Submit(LobbyRequest.SetReady(true));
            Run(host, alex, noa);
            host.Start();
            Run(host, alex, noa);
            Assert.That(noa.State.IsStarting, Is.True);

            room.Disconnect(connection);
            Run(host, noa);
            Assert.That(noa.State.IsStarting, Is.False);
            Assert.That(noa.State.Find("a").IsReady, Is.False);
            Assert.That(noa.State.Find("b").IsReady, Is.True);
            Assert.That(host.CanStart, Is.EqualTo(LobbyResult.PlayersNotReady));

            alex = Join("a", "Alex", out connection);
            Run(host, alex, noa);
            Assert.That(alex.LocalSeat.Name, Is.EqualTo("Alex"));
            Assert.That(host.State.Seats.Count, Is.EqualTo(3));

            alex.Submit(LobbyRequest.SetReady(true));
            Run(host, alex, noa);
            host.Start();
            Run(host, alex, noa);
            room.Disconnect(connection);
            Run(host, noa);
            now += 10;
            Run(host, noa);
            Assert.That(noa.State.Find("a"), Is.Null, "A player who never returns loses the seat.");
        }

        [Test]
        public void OldAndRepeatedStatesAreIgnored()
        {
            OnlineLobby alex = Join("a", "Alex", out SimulatedTransport connection);
            Run(host, alex);
            LobbyState current = alex.State;

            connection.Enqueue(new RoomMessage(RoomPeer.Host, LobbyMessages.Encode(
                new LobbyState(current.Epoch, current.Revision - 1, LobbyPhase.Confirming, Guid.NewGuid(), current.Seats))));
            connection.Enqueue(new RoomMessage(RoomPeer.Host, LobbyMessages.Encode(current)));
            alex.Tick(now);
            Assert.That(alex.State, Is.SameAs(current));
        }

        [Test]
        public void AnotherVersionIsReportedOnBothSides()
        {
            OnlineLobby alex = Join("a", "Alex", out SimulatedTransport connection);
            Run(host, alex);
            byte[] foreign = LobbyMessages.Encode(alex.State);
            foreign[0]++;

            connection.Enqueue(new RoomMessage(RoomPeer.Host, foreign));
            alex.Tick(now);
            Assert.That(alex.Failure, Is.EqualTo(SessionFailure.IncompatibleVersion));

            connection.Send(RoomPeer.Host, foreign);
            Run(host);
            Assert.That(connection.RemovedBecause, Is.EqualTo(SessionFailure.IncompatibleVersion));
        }

        [Test]
        public void ASecondConnectionWithTheSameKeyReplacesTheFirst()
        {
            Join("a", "Alex", out SimulatedTransport first);
            Run(host);
            Join("a", "Alex", out SimulatedTransport second);
            Run(host);
            Assert.That(first.RemovedBecause, Is.EqualTo(SessionFailure.ConnectionLost));
            Assert.That(second.RemovedBecause, Is.EqualTo(SessionFailure.None));
            Assert.That(host.State.Seats.Count, Is.EqualTo(2));
        }

        [Test]
        public void TheLobbyContinuesUnderANewHost()
        {
            OnlineLobby alex = Join("a", "Alex", out _), noa = Join("b", "Noa", out _), omer = Join("c", "Omer", out _);
            Run(host, alex, noa, omer);
            foreach (OnlineLobby guest in new[] { alex, noa, omer }) guest.Submit(LobbyRequest.SetReady(true));
            Run(host, alex, noa, omer);
            host.Start();
            Run(host, alex, noa, omer);

            SimulatedTransport newHost = room.Migrate("a");
            alex = OnlineLobby.Resume(newHost, Rules, "a", alex.State, 10);
            Run(alex);
            Assert.That(alex.IsHost, Is.True);
            Assert.That(alex.State.Seats.Count, Is.EqualTo(3), "Players must keep their seats while they reconnect.");

            noa = OnlineLobby.Resume(room.Connect("b"), Rules, "b", noa.State, 10);
            OnlineLobby formerHost = Join("host", "Dana", out _);
            Run(alex, noa, formerHost);
            Assert.That(noa.State.Epoch, Is.EqualTo(2));
            Assert.That(noa.State.IsStarting, Is.False);
            Assert.That(noa.LocalSeat.IsReady, Is.True);
            Assert.That(formerHost.LocalSeat.IsHost, Is.False);
            Assert.That(formerHost.LocalSeat.Name, Is.EqualTo("Dana"));

            now += 10;
            Run(alex, noa, formerHost);
            Assert.That(alex.State.Find("c"), Is.Null, "A player who never returns loses the seat.");
            Assert.That(noa.State.Seats.Count, Is.EqualTo(3));
        }
    }
}
