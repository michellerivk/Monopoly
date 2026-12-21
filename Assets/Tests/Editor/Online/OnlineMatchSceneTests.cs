using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;
using static Monopoly.Tests.MatchSnapshotTestDriver;

namespace Monopoly.Tests
{
    // Opens Gameplay the way an online match does. No connection is needed.
    public sealed class OnlineMatchSceneTests : PlayModeFlowFixture
    {
        private static readonly PlayerSetupData Players = new(new[]
        {
            new PlayerSetupEntry("Dana", "white"),
            new PlayerSetupEntry("Alex", "cyan"),
            new PlayerSetupEntry("Noa", "black")
        });

        [UnityTest]
        public IEnumerator AGuestShowsExactlyTheHostsMatch()
        {
            Guid match = Guid.NewGuid();
            MatchLaunchInput.Stage(MatchLaunch.Online(match, Players, isHost: true));
            yield return GameplayFlowScene.Load(3);
            MatchSnapshot hosted = Game.CaptureSnapshot();
            Assert.That(hosted.MatchId, Is.EqualTo(match));
            AssertNobodyCanAct();

            MatchLaunchInput.Stage(MatchLaunch.Online(match, Players, isHost: false));
            yield return GameplayFlowScene.ReplaceScene();
            for (int frame = 0; frame < 3; frame++) yield return null;
            Assert.That(Game.CurrentPlayer, Is.Null, "A guest must not start a match of its own.");
            Assert.That(Turns.Phase, Is.EqualTo(TurnPhase.Idle));

            string state = RecordedMatch.Encode(hosted);
            Game.ApplySnapshot(RecordedMatch.Decode(state));
            Assert.That(RecordedMatch.Encode(Game.CaptureSnapshot()), Is.EqualTo(state));
            Assert.That(Game.CurrentPlayer.PlayerId, Is.EqualTo(hosted.ActiveSeatId));
            Assert.That(Turns.Phase, Is.EqualTo(TurnPhase.WaitingForRoll));
            AssertNobodyCanAct();
        }

        [UnityTest]
        public IEnumerator ALocalGameNeverShowsTheOnlinePanel()
        {
            yield return Load(2);
            Assert.That(Object.FindAnyObjectByType<OnlineMatchPanel>(FindObjectsInactive.Include), Is.Not.Null);
            Assert.That(Object.FindAnyObjectByType<OnlineMatchPanel>(), Is.Null);
        }

        private static void AssertNobodyCanAct()
        {
            long revision = Game.CaptureSnapshot().Revision;
            Turns.RollDice(new DiceRoll(1, 2));
            Assert.That(Turns.Phase, Is.EqualTo(TurnPhase.WaitingForRoll));
            Assert.That(Game.CaptureSnapshot().Revision, Is.EqualTo(revision));
        }
    }
}
