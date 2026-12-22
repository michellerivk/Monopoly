using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using static Monopoly.Tests.MatchSnapshotTestDriver;
using Object = UnityEngine.Object;

namespace Monopoly.Tests
{
    // Loading, reconnecting, losing the host and refused moves: nothing old is heard, and nothing is heard twice.
    public sealed class MatchSoundContinuityTests : PlayModeFlowFixture
    {
        private static readonly string[] RollOfThree = { "dieHit", "dieHit", "pawnStep", "pawnStep", "pawnStep" };

        private readonly MatchSoundListener listener = new();
        private MatchSnapshot moved;

        [TearDown]
        public void StopListening() => listener.Dispose();

        [UnityTest]
        public IEnumerator ALoadedMatchIsSilentUntilTheNextMove()
        {
            listener.ListenToTheNextScene();
            yield return Load(2);
            Assert.That(listener.Heard, Is.EqualTo(new[] { "turnStarted" }), "A new match announces its first turn.");
            Turns.RollDice(new DiceRoll(1, 2));
            yield return WaitFor(() => Turns.Phase == TurnPhase.ResolvingSpace);

            listener.ListenToTheNextScene();
            yield return Restore(Game.CaptureSnapshot(), TurnPhase.ResolvingSpace);
            yield return Wait(0.5f);
            Assert.That(listener.Heard, Is.Empty);

            Object.FindAnyObjectByType<PropertyUIController>().Buy();
            Assert.That(listener.Heard, Is.EqualTo(new[] { "propertyBought" }));
        }

        [UnityTest]
        public IEnumerator EveryMatchAfterTheFirstIsHeardOnceToo()
        {
            for (int match = 0; match < 2; match++)
            {
                yield return SceneManager.LoadSceneAsync("MainMenu");
                listener.ListenToTheNextScene();
                yield return Load(2);
                Turns.RollDice(new DiceRoll(1, 2));
                yield return WaitFor(() => Turns.Phase == TurnPhase.ResolvingSpace);
                Assert.That(listener.Heard, Is.EqualTo(RollOfThree.Append("turnStarted")));
            }
        }

        [UnityTest]
        public IEnumerator ARefusedMoveIsSilentAndARepeatedOneIsHeardOnce()
        {
            yield return Load(2);
            Board.BoardState.TrySetOwner(PropertyAt(1), Game.CurrentPlayer);
            var active = new GameCommandActor(Game.ActivePlayerIndex);
            var other = new GameCommandActor(1 - Game.ActivePlayerIndex);
            IGameCommandDispatcher dispatcher = LocalCommandFlowTests.DispatcherFor(Game);
            GameCommand Mortgage(int space) => new(GameCommandKind.MortgageProperty, Guid.NewGuid(), dispatcher.Revision,
                Game.StateReader.Read(active).DecisionId.Value, space);
            listener.Listen();

            Assert.That(dispatcher.Dispatch(active, Mortgage(3)).Status, Is.Not.EqualTo(GameCommandStatus.Accepted));
            Assert.That(dispatcher.Dispatch(other, Mortgage(1)).Status, Is.Not.EqualTo(GameCommandStatus.Accepted));
            Assert.That(listener.Heard, Is.Empty);

            GameCommand mortgage = Mortgage(1);
            Assert.That(dispatcher.Dispatch(active, mortgage).Status, Is.EqualTo(GameCommandStatus.Accepted));
            Assert.That(dispatcher.Dispatch(active, mortgage).Status, Is.EqualTo(GameCommandStatus.Accepted));
            Assert.That(listener.Heard, Is.EqualTo(new[] { "propertyMortgaged" }));
        }

        [UnityTest]
        public IEnumerator AGuestHearsAMoveOnceAndJoiningOrCatchingUpIsSilent()
        {
            yield return Load(2);
            MatchSnapshot start = Game.CaptureSnapshot();
            MatchUpdate roll = null;
            Game.Updated += update => roll ??= update;
            Turns.RollDice(new DiceRoll(1, 2));
            MatchSnapshot afterwards = Game.CaptureSnapshot();
            Assert.That(roll?.Revision, Is.EqualTo(afterwards.Revision));

            yield return OpenAsAGuest(start);
            listener.Listen();
            Receive(start);
            yield return Wait(0.5f);
            Assert.That(listener.Heard, Is.Empty, "Joining a running match must be silent.");

            Receive(afterwards, roll);
            yield return WaitFor(() => Turns.Phase == TurnPhase.ResolvingSpace);
            Assert.That(listener.Heard, Is.EqualTo(RollOfThree));

            Receive(afterwards);
            yield return Wait(0.5f);
            Assert.That(listener.Heard, Is.EqualTo(RollOfThree), "Catching up must be silent.");
        }

        [UnityTest]
        public IEnumerator AMissedMoveIsNotHeardLater()
        {
            yield return Load(2);
            Board.BoardState.TrySetOwner(PropertyAt(1), Game.CurrentPlayer);
            MatchSnapshot start = Game.CaptureSnapshot();
            MatchUpdate last = null;
            Game.Updated += update => last = update;
            Manage(GameCommandKind.MortgageProperty, 1);
            Manage(GameCommandKind.RedeemMortgage, 1);
            MatchSnapshot afterwards = Game.CaptureSnapshot();
            Assert.That(last?.Revision, Is.EqualTo(start.Revision + 2));

            yield return OpenAsAGuest(start);
            listener.Listen();
            Receive(start);
            Receive(afterwards, last);
            yield return Wait(0.5f);
            Assert.That(listener.Heard, Is.Empty);
        }

        [UnityTest]
        public IEnumerator AGuestWhoBecomesTheHostHearsNoMoreOfTheOldMove()
        {
            yield return WatchHalfAMove();
            string[] before = listener.Heard;
            Game.ContinueWith(new RecordingMatchLink { IsHost = true, LocalSeat = moved.ActiveSeatId });
            yield return Wait(1.5f);
            Assert.That(listener.Heard, Is.EqualTo(before));

            Object.FindAnyObjectByType<PropertyUIController>().Buy();
            Assert.That(listener.Heard, Is.EqualTo(before.Append("propertyBought")), "The match goes on with its sounds.");
        }

        [UnityTest]
        public IEnumerator AGuestWhoGetsANewHostHearsNoMoreOfTheOldMove()
        {
            yield return WatchHalfAMove();
            string[] before = listener.Heard;
            Game.ContinueWith(new RecordingMatchLink { LocalSeat = moved.ActiveSeatId });
            Receive(moved);
            yield return Wait(1.5f);
            Assert.That(listener.Heard, Is.EqualTo(before));
        }

        // The pawn has five spaces to go, which takes more than a second. This returns while it is on its way.
        private IEnumerator WatchHalfAMove()
        {
            yield return Load(2);
            MatchSnapshot start = Game.CaptureSnapshot();
            MatchUpdate roll = null;
            Game.Updated += update => roll ??= update;
            Turns.RollDice(new DiceRoll(2, 3));
            moved = Game.CaptureSnapshot();

            yield return OpenAsAGuest(start, start.ActiveSeatId);
            listener.Listen();
            Receive(start);
            Receive(moved, roll);
            yield return WaitFor(() => listener.Times("pawnStep") >= 2);
            Assert.That(listener.Times("pawnStep"), Is.LessThan(5), "The pawn has already arrived.");
        }

        private static IEnumerator Wait(float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end) yield return null;
        }
    }
}
