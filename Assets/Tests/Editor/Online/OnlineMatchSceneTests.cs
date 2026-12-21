using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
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
            MatchLaunchInput.Stage(MatchLaunch.Online(match, Players, new RecordingMatchLink { IsHost = true }));
            yield return GameplayFlowScene.Load(3);
            MatchSnapshot hosted = Game.CaptureSnapshot();
            Assert.That(hosted.MatchId, Is.EqualTo(match));

            MatchLaunchInput.Stage(MatchLaunch.Online(match, Players, new RecordingMatchLink()));
            yield return GameplayFlowScene.ReplaceScene();
            for (int frame = 0; frame < 3; frame++) yield return null;
            Assert.That(Game.CurrentPlayer, Is.Null, "A guest must not start a match of its own.");
            Assert.That(Turns.Phase, Is.EqualTo(TurnPhase.Idle));

            Show(JsonMatchStateCodec.Write(hosted));
            Assert.That(RecordedMatch.Encode(Game.CaptureSnapshot()), Is.EqualTo(RecordedMatch.Encode(hosted)));
            Assert.That(Game.CurrentPlayer.PlayerId, Is.EqualTo(hosted.ActiveSeatId));
            Assert.That(Turns.Phase, Is.EqualTo(TurnPhase.WaitingForRoll));
        }

        [UnityTest]
        public IEnumerator OnlyTheActingPlayerGetsControlsAndAGuestAsksTheHost()
        {
            Guid match = Guid.NewGuid();
            var hostLink = new RecordingMatchLink { IsHost = true };
            MatchLaunchInput.Stage(MatchLaunch.Online(match, Players, hostLink));
            yield return GameplayFlowScene.Load(3);
            MatchSnapshot start = Game.CaptureSnapshot();
            int active = start.ActiveSeatId;

            foreach (int seat in new[] { (active + 1) % 3, active })
            {
                var link = new RecordingMatchLink { LocalSeat = seat };
                MatchLaunchInput.Stage(MatchLaunch.Online(match, Players, link));
                yield return GameplayFlowScene.ReplaceScene();
                yield return null;
                Show(JsonMatchStateCodec.Write(start));

                bool isActing = seat == active;
                Button roll = Object.FindAnyObjectByType<RollDiceButtonController>().GetComponent<Button>();
                Assert.That(roll.interactable, Is.EqualTo(isActing));
                Turns.RollDice();
                Assert.That(link.Sent.Select(move => move.Kind),
                    Is.EqualTo(isActing ? new[] { GameCommandKind.RollDice } : Array.Empty<GameCommandKind>()));
                Assert.That(Game.CaptureSnapshot().Revision, Is.Zero, "A guest never decides a move itself.");
                Assert.That(Turns.Phase, Is.EqualTo(TurnPhase.WaitingForRoll));
            }
        }

        [UnityTest]
        public IEnumerator ALocalGameNeverShowsTheOnlinePanel()
        {
            yield return Load(2);
            Assert.That(Object.FindAnyObjectByType<OnlineMatchPanel>(FindObjectsInactive.Include), Is.Not.Null);
            Assert.That(Object.FindAnyObjectByType<OnlineMatchPanel>(), Is.Null);
        }

        private static void Show(byte[] content)
        {
            Assert.That(JsonMatchStateCodec.TryRead(content, out MatchSnapshot snapshot, out MatchUpdate update), Is.True);
            Game.ApplySnapshot(snapshot, update);
        }
    }
}
