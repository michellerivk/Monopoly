using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;
using static Monopoly.Tests.MatchSnapshotTestDriver;

namespace Monopoly.Tests
{
    // Gameplay with up to nine players: everyone has to stay visible, on the board and in the overview.
    public sealed class FullTableTests : PlayModeFlowFixture
    {
        private const float PawnWidth = 0.58f;

        [UnityTest]
        public IEnumerator PawnsMakeRoomForEachOther()
        {
            yield return Load(3);
            int first = Game.ActivePlayerIndex, second = (first + 1) % 3, third = (first + 2) % 3;
            Assert.That(Range(0, 3).Select(SizeOf), Has.All.EqualTo(PawnSpot.Of(0, 3).Size).Within(0.001f));
            AssertNobodyIsHidden();

            Turns.RollDice(new DiceRoll(1, 2));
            yield return WaitFor(() => Turns.Phase == TurnPhase.ResolvingSpace);
            Assert.That(SizeOf(first), Is.EqualTo(1f).Within(0.001f), "Alone on a space, a pawn has its full size.");
            Assert.That(DistanceFromMiddle(first, 3), Is.Zero.Within(0.001f));
            Assert.That(SizeOf(second), Is.EqualTo(PawnSpot.Of(0, 2).Size).Within(0.001f));
            AssertNobodyIsHidden();

            Buy(Player(first), 3);
            yield return WaitFor(() => Turns.Phase == TurnPhase.WaitingForEndTurn);
            Turns.EndTurn();
            yield return WaitFor(() => Turns.Phase == TurnPhase.WaitingForRoll);
            Turns.RollDice(new DiceRoll(1, 2));
            yield return WaitFor(() => Turns.Phase == TurnPhase.WaitingForEndTurn);
            foreach (int pawn in new[] { first, second })
                Assert.That(DistanceFromMiddle(pawn, 3), Is.EqualTo(PawnSpot.Of(0, 2).Offset.magnitude).Within(0.001f));
            Assert.That(SizeOf(third), Is.EqualTo(1f).Within(0.001f));
            AssertNobodyIsHidden();
        }

        [UnityTest]
        public IEnumerator TheOverviewShowsEveryone()
        {
            var link = new RecordingMatchLink { IsHost = true };
            PlayerSetupData players = Everyone();
            MatchLaunchInput.Stage(MatchLaunch.Online(Guid.NewGuid(), players, link));
            yield return GameplayFlowScene.Load(9);
            Assert.That(Rows().Select(row => Text(row, "Name")), Is.EqualTo(players.Players.Select(player => player.DisplayName)));
            Assert.That(Rows().Select(row => Text(row, "Money")), Has.All.EqualTo($"${1500:N0}"));
            Assert.That(Rows().Select(row => row.transform.Find("Turn Marker").gameObject.activeSelf),
                Is.EqualTo(Range(0, 9).Select(seat => seat == Game.ActivePlayerIndex)));

            // Chance decides who starts, and online only that player's own computer can roll.
            int active = Game.ActivePlayerIndex;
            link.LocalSeat = active;
            Game.ApplySnapshot(Game.CaptureSnapshot());
            Turns.RollDice(new DiceRoll(1, 2));
            yield return WaitFor(() => Turns.Phase == TurnPhase.ResolvingSpace);
            LocalCommandFlowTests.DispatcherFor(Game).Dispatch(new GameCommandActor(active),
                SimpleMatchPlayer.Choose(Game.CaptureSnapshot(), seat => Player(seat).CurrentSpaceIndex).Move);
            yield return WaitFor(() => Text(Rows()[active], "Money") == $"${1500 - PropertyAt(3).PurchasePrice:N0}");

            int away = (active + 1) % 9;
            link.AwaySeat = away;
            yield return WaitFor(() => Text(Rows()[away], "Status") == "AWAY");
            Assert.That(Rows().Count(row => Text(row, "Status").Length > 0), Is.EqualTo(1));
            link.AwaySeat = null;
            yield return WaitFor(() => Text(Rows()[away], "Status").Length == 0);
        }

        [UnityTest]
        public IEnumerator ALocalGameOnlyShowsItsOwnPlayers()
        {
            yield return Load(2);
            Assert.That(Rows().Select(row => Text(row, "Name")), Is.EqualTo(new[] { "First", "Second" }));
        }

        [UnityTest]
        public IEnumerator ALongMatchWithNinePlayersStaysReadable()
        {
            PlayerSetupDataStore.Set(Everyone());
            yield return GameplayFlowScene.Load(9);
            AssertNobodyIsHidden();

            int largest = 0, moves = 0;
            for (; moves < 600 && !Game.IsGameOver; moves++)
            {
                (int seat, GameCommand move) = SimpleMatchPlayer.Choose(Game.CaptureSnapshot(), player => Player(player).CurrentSpaceIndex);
                GameCommandResult result = LocalCommandFlowTests.DispatcherFor(Game).Dispatch(new GameCommandActor(seat), move);
                Assert.That(result.IsAccepted, Is.True, $"Move {moves}, {move.Kind} by seat {seat}: {result.Status}");
                if (moves % 25 != 0) continue;

                MatchSnapshot snapshot = Game.CaptureSnapshot();
                byte[] state = JsonMatchStateCodec.Write(snapshot);
                largest = Math.Max(largest, state.Length);
                Assert.That(JsonMatchStateCodec.TryRead(state, out MatchSnapshot received, out _), Is.True);
                Assert.That(RecordedMatch.Encode(received), Is.EqualTo(RecordedMatch.Encode(snapshot)));
                yield return null;
            }

            Game.ApplySnapshot(Game.CaptureSnapshot());
            yield return null;
            AssertNobodyIsHidden();
            yield return WaitFor(() => Rows().Select((row, seat) => Text(row, "Status") == (Player(seat).IsBankrupt ? "OUT" : "")).All(right => right));
            Assert.That(Rows().Select(row => Text(row, "Money")), Is.EqualTo(Range(0, 9).Select(seat => $"${Player(seat).Money:N0}")));
            Assert.That(largest, Is.LessThan(20000), "A state has to stay small enough to be sent after every move.");
            TestContext.WriteLine($"{moves} moves, {Range(0, 9).Count(seat => Player(seat).IsBankrupt)} players out, largest state {largest} bytes.");
        }

        private static PlayerSetupData Everyone() => new(
            new[] { "red", "yellow", "green", "blue", "cyan", "pink", "purple", "black", "white" }
                .Select((pawn, seat) => new PlayerSetupEntry($"Player {seat + 1}", pawn)));

        private static System.Collections.Generic.IEnumerable<int> Range(int start, int count) => Enumerable.Range(start, count);

        private static PlayerOverviewRow[] Rows() => Object.FindAnyObjectByType<PlayerOverviewPanel>()
            .GetComponentsInChildren<PlayerOverviewRow>().OrderBy(row => row.transform.GetSiblingIndex()).ToArray();

        private static string Text(PlayerOverviewRow row, string label) => row.transform.Find(label).GetComponent<TMP_Text>().text;

        private static Transform Pawn(int seat) => Game.PawnControllers[seat].GetComponentInChildren<PawnView>().transform;

        private static float SizeOf(int seat) => Pawn(seat).localScale.x;

        private static float DistanceFromMiddle(int seat, int space) => Vector3.Distance(Pawn(seat).position,
            Object.FindAnyObjectByType<BoardView>().GetSpaceViewAt(space).PawnAnchor.position);

        private static void AssertNobodyIsHidden()
        {
            int[] visible = Range(0, Game.PlayerCount).Where(seat => Game.PawnControllers[seat].gameObject.activeSelf).ToArray();
            foreach (int one in visible)
                foreach (int other in visible.Where(seat => seat > one))
                    Assert.That(Vector3.Distance(Pawn(one).position, Pawn(other).position),
                        Is.GreaterThan(PawnWidth * Mathf.Min(SizeOf(one), SizeOf(other)) - 0.001f), $"The pawns of seats {one} and {other} overlap.");
        }
    }
}
