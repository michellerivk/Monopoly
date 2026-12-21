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
        public IEnumerator EveryoneSeesWhoIsAway()
        {
            Guid match = Guid.NewGuid();
            var link = new RecordingMatchLink { IsHost = true };
            MatchLaunchInput.Stage(MatchLaunch.Online(match, Players, link));
            yield return GameplayFlowScene.Load(3);
            PlayerState active = Game.CurrentPlayer, other = Player((active.PlayerId + 1) % 3);

            link.AwaySeat = active.PlayerId;
            yield return WaitFor(() => ActivityText() == $"{active.DisplayName} is away. The game plays for them.");
            link.AwaySeat = other.PlayerId;
            yield return WaitFor(() => ActivityText() == $"Away: {other.DisplayName}");
            link.AwaySeat = null;
            yield return WaitFor(() => ActivityText() == null);
        }

        [UnityTest]
        public IEnumerator AGuestsBoardGoesOnAsTheHost()
        {
            yield return Load(3);
            int active = Game.ActivePlayerIndex;
            Turns.RollDice(new DiceRoll(1, 2));
            yield return WaitFor(() => Turns.Phase == TurnPhase.ResolvingSpace);
            MatchSnapshot offered = Game.CaptureSnapshot();

            var guest = new RecordingMatchLink { LocalSeat = active };
            var players = new PlayerSetupData(offered.Players.Select(player => new PlayerSetupEntry(player.DisplayName, player.PawnId)));
            MatchLaunchInput.Stage(MatchLaunch.Online(offered.MatchId, players, guest));
            yield return GameplayFlowScene.ReplaceScene();
            yield return null;
            Show(JsonMatchStateCodec.Write(offered));
            Object.FindAnyObjectByType<PropertyUIController>().Buy();
            Assert.That(guest.Sent.Count, Is.EqualTo(1));
            Assert.That(Board.BoardState.GetOwner(PropertyAt(3)), Is.Null, "The host was lost before it answered.");

            MatchUpdate shared = null;
            Game.Updated += update => shared = update;
            Game.ContinueWith(new RecordingMatchLink { IsHost = true, LocalSeat = active });
            Object.FindAnyObjectByType<PropertyUIController>().Buy();
            Assert.That(Board.BoardState.GetOwner(PropertyAt(3)), Is.SameAs(Player(active)));
            Assert.That(shared?.Revision, Is.EqualTo(offered.Revision + 1), "The others have to hear about it.");
            Turns.EndTurn();
            Assert.That(Game.ActivePlayerIndex, Is.EqualTo((active + 1) % 3));
        }

        // Three players who are all away: the rules must accept every simple move, whatever happens.
        [UnityTest]
        public IEnumerator SimpleMovesKeepARealMatchGoing()
        {
            yield return Load(3);
            TradeFlowTestDriver.Choose(TradeAction.Open);
            TradeFlowTestDriver.Cash(true).text = "75";
            TradeFlowTestDriver.Choose(TradeAction.Propose);
            MakeSimpleMove(GameCommandKind.DeclineTrade);
            TradeFlowTestDriver.Choose(TradeAction.Close);
            TradeFlowTestDriver.Choose(TradeAction.Open);
            MakeSimpleMove(GameCommandKind.CancelTrade);

            var kinds = new System.Collections.Generic.HashSet<GameCommandKind>();
            for (int move = 0; move < 240 && !Game.IsGameOver; move++)
            {
                kinds.Add(MakeSimpleMove());
                if (move % 40 == 0) yield return null;
            }
            Assert.That(kinds, Is.SupersetOf(new[]
            {
                GameCommandKind.RollDice, GameCommandKind.EndTurn, GameCommandKind.DeclinePurchase,
                GameCommandKind.WithdrawAuction, GameCommandKind.AcknowledgeCard
            }));
        }

        [UnityTest]
        public IEnumerator ALocalGameNeverShowsTheOnlinePanel()
        {
            yield return Load(2);
            Assert.That(Object.FindAnyObjectByType<OnlineMatchPanel>(FindObjectsInactive.Include), Is.Not.Null);
            Assert.That(Object.FindAnyObjectByType<OnlineMatchPanel>(), Is.Null);
        }

        private static GameCommandKind MakeSimpleMove(GameCommandKind? expected = null)
        {
            MatchSnapshot match = Game.CaptureSnapshot();
            (int seat, GameCommand move) = Enumerable.Range(0, match.Players.Count)
                .Select(player => (player, SimpleMoves.Choose(match, player, Player(player).CurrentSpaceIndex)))
                .Single(choice => choice.Item2 != null);
            if (expected != null) Assert.That(move.Kind, Is.EqualTo(expected));
            GameCommandResult result = LocalCommandFlowTests.DispatcherFor(Game).Dispatch(new GameCommandActor(seat), move);
            Assert.That(result.IsAccepted, Is.True, $"{move.Kind} by seat {seat} in {match.Turn.Phase}: {result.Status}");
            return move.Kind;
        }

        private static string ActivityText()
        {
            using UnityEditor.SerializedObject label = new(Object.FindAnyObjectByType<MatchActivityLabel>());
            var box = (GameObject)label.FindProperty("box").objectReferenceValue;
            return box.activeSelf ? ((TMPro.TMP_Text)label.FindProperty("label").objectReferenceValue).text : null;
        }

        private static void Show(byte[] content)
        {
            Assert.That(JsonMatchStateCodec.TryRead(content, out MatchSnapshot snapshot, out MatchUpdate update), Is.True);
            Game.ApplySnapshot(snapshot, update);
        }
    }
}
