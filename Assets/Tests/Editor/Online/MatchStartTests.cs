using System;
using System.Linq;
using NUnit.Framework;

namespace Monopoly.Tests
{
    public sealed class MatchStartTests
    {
        private const double StepSeconds = 15;
        private const double ReturnSeconds = 15;
        private static readonly LobbyRules Rules = new(2, 9, new[] { "red", "yellow", "green", "blue" });

        private SimulatedRoom room;
        private SimulatedPlayer host;
        private SimulatedPlayer alex;
        private SimulatedPlayer noa;
        private double now;

        [SetUp]
        public void FillTheLobby()
        {
            now = 0;
            room = new SimulatedRoom();
            host = new SimulatedPlayer(OnlineLobby.Host(room.Host, Rules, "host", "Dana", ReturnSeconds), room.Host, StepSeconds);
            host.Scene.State = new byte[] { 1, 2, 3 };
            alex = Join("a", "Alex");
            noa = Join("b", "Noa");
            Run(host, alex, noa);
            GetReady(alex);
            GetReady(noa);
            Run(host, alex, noa);
        }

        private SimulatedPlayer Join(string key, string name)
        {
            SimulatedTransport transport = room.Connect(key);
            return new SimulatedPlayer(OnlineLobby.Join(transport, key, name), transport, StepSeconds);
        }

        private static void GetReady(SimulatedPlayer player) => player.Lobby.Submit(LobbyRequest.SetReady(true));

        private void Run(params SimulatedPlayer[] players) => RunFor(0.2, players);

        private void RunFor(double seconds, params SimulatedPlayer[] players)
        {
            for (double end = now + seconds; now < end;)
            {
                now += 0.02;
                foreach (SimulatedPlayer player in players) player.Tick(now);
            }
        }

        [Test]
        public void EveryoneEndsUpPlayingTheHostsMatch()
        {
            host.Lobby.Start();
            Run(host, alex, noa);

            Guid match = host.Lobby.State.MatchId;
            Assert.That(match, Is.Not.EqualTo(Guid.Empty));
            foreach (SimulatedPlayer player in new[] { host, alex, noa })
            {
                Assert.That(player.Phase, Is.EqualTo(LobbyPhase.Playing));
                Assert.That(player.Scene.Opened, Is.EqualTo(match));
            }
            foreach (SimulatedPlayer guest in new[] { alex, noa })
            {
                Assert.That(guest.Scene.Shown, Is.EqualTo(host.Scene.State));
                Assert.That(guest.Scene.TimesShown, Is.EqualTo(1));
            }
        }

        [Test]
        public void NobodyPlaysBeforeTheSlowestPlayerIsReady()
        {
            noa.OpensScenes = false;
            host.Lobby.Start();
            RunFor(StepSeconds - 1, host, alex, noa);
            Assert.That(host.Phase, Is.EqualTo(LobbyPhase.Loading));
            Assert.That(alex.Scene.Shown, Is.Null, "The match is sent once everyone can show it.");
            Assert.That(alex.Lobby.State.Find("b").Step, Is.EqualTo(StartStep.PlayersKnown));

            noa.OpensScenes = true;
            Run(host, alex, noa);
            Assert.That(noa.Phase, Is.EqualTo(LobbyPhase.Playing));
        }

        [Test]
        public void AStepThatTakesTooLongReturnsEveryoneToTheLobby()
        {
            noa.OpensScenes = false;
            host.Lobby.Start();
            RunFor(StepSeconds + 1, host, alex, noa);
            foreach (SimulatedPlayer player in new[] { host, alex, noa })
            {
                Assert.That(player.Phase, Is.EqualTo(LobbyPhase.Open));
                Assert.That(player.Scene.Opened, Is.EqualTo(Guid.Empty));
            }

            noa.OpensScenes = true;
            host.Lobby.Start();
            Run(host, alex, noa);
            Assert.That(noa.Phase, Is.EqualTo(LobbyPhase.Playing), "Everyone is still ready, so the host can try again.");
        }

        [Test]
        public void APlayerWhoCannotShowTheMatchDoesNotLeaveTheOthersStuck()
        {
            noa.Scene.RefusesStates = true;
            host.Lobby.Start();
            RunFor(StepSeconds + 1, host, alex, noa);
            Assert.That(alex.Phase, Is.EqualTo(LobbyPhase.Open));
        }

        [TestCase(StartStep.None)]
        [TestCase(StartStep.PlayersKnown)]
        [TestCase(StartStep.SceneReady)]
        [TestCase(StartStep.MatchShown)]
        public void LosingAPlayerAtAnyPointReturnsEveryoneAndKeepsTheSeat(StartStep reached)
        {
            if (reached == StartStep.PlayersKnown) noa.OpensScenes = false;
            if (reached == StartStep.SceneReady) noa.Scene.RefusesStates = true;
            host.Lobby.Start();
            if (reached == StartStep.None) host.Tick(now += 0.02);
            else Run(host, alex, noa);
            Assert.That(host.Lobby.State.Find("b").Step, Is.EqualTo(reached));

            room.Disconnect(noa.Transport);
            Run(host, alex);
            Assert.That(alex.Phase, Is.EqualTo(LobbyPhase.Open));
            Assert.That(alex.Scene.Opened, Is.EqualTo(Guid.Empty));

            noa = Join("b", "Noa");
            Run(host, alex, noa);
            Assert.That(host.Lobby.State.Seats.Select(seat => seat.Name), Is.EqualTo(new[] { "Dana", "Alex", "Noa" }));
            Assert.That(host.Lobby.CanStart, Is.EqualTo(LobbyResult.PlayersNotReady));

            GetReady(noa);
            Run(host, alex, noa);
            host.Lobby.Start();
            Run(host, alex, noa);
            Assert.That(noa.Phase, Is.EqualTo(LobbyPhase.Playing));
        }

        [Test]
        public void AQuickReconnectAlsoReturnsEveryoneToTheLobby()
        {
            host.Lobby.Start();
            Run(host, alex, noa);

            // The host has not noticed yet that the old connection is gone.
            noa = Join("b", "Noa");
            Run(host, alex, noa);
            foreach (SimulatedPlayer player in new[] { host, alex, noa })
                Assert.That(player.Phase, Is.EqualTo(LobbyPhase.Open));
            Assert.That(host.Lobby.State.Seats.Count, Is.EqualTo(3));
        }

        [Test]
        public void StrangersCannotJoinAMatch()
        {
            host.Lobby.Start();
            Run(host, alex, noa);
            SimulatedPlayer late = Join("late", "Omer");
            Run(host, alex, noa, late);
            Assert.That(late.Transport.RemovedBecause, Is.EqualTo(SessionFailure.RoomClosed));
            Assert.That(host.Phase, Is.EqualTo(LobbyPhase.Playing));
        }

        [Test]
        public void RepeatedForeignAndEarlyConfirmationsChangeNothing()
        {
            noa.OpensScenes = false;
            host.Lobby.Start();
            Run(host, alex, noa);
            Guid match = host.Lobby.State.MatchId;

            noa.Lobby.Submit(LobbyRequest.Confirm(match, StartStep.PlayersKnown));
            noa.Lobby.Submit(LobbyRequest.Confirm(Guid.NewGuid(), StartStep.MatchShown));
            Run(host, alex, noa);
            Assert.That(host.Lobby.State.Find("b").Step, Is.EqualTo(StartStep.PlayersKnown));
            Assert.That(host.Phase, Is.EqualTo(LobbyPhase.Loading));

            room.Deliver(RoomPeer.Host, alex.Transport.Id, LobbyMessages.Encode(Guid.NewGuid(), new byte[] { 9 }));
            Run(host, alex, noa);
            Assert.That(alex.Scene.Shown, Is.Null, "The state of another match must be ignored.");
        }

        [Test]
        public void LosingTheHostDuringAMatchReopensTheLobby()
        {
            host.Lobby.Start();
            Run(host, alex, noa);

            SimulatedTransport newHost = room.Migrate("a");
            alex = new SimulatedPlayer(OnlineLobby.Resume(newHost, Rules, "a", alex.Lobby.State, ReturnSeconds), newHost, StepSeconds);
            SimulatedTransport returned = room.Connect("b");
            noa = new SimulatedPlayer(OnlineLobby.Resume(returned, Rules, "b", noa.Lobby.State, ReturnSeconds), returned, StepSeconds);
            Run(alex, noa);

            Assert.That(alex.Lobby.IsHost, Is.True);
            foreach (SimulatedPlayer player in new[] { alex, noa })
            {
                Assert.That(player.Phase, Is.EqualTo(LobbyPhase.Open));
                Assert.That(player.Scene.Opened, Is.EqualTo(Guid.Empty));
                Assert.That(player.Lobby.State.Seats.Count, Is.EqualTo(2));
            }
        }
    }
}
