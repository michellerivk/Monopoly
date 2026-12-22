using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Monopoly.Tests
{
    public sealed class TurnPresentationFlowTests : PlayModeFlowFixture
    {
        private TurnController turns;
        private PawnController pawn;
        private DicePairView dice;
        private BoardView board;
        private BoardSpaceResolver resolver;

        [UnitySetUp]
        public IEnumerator LoadGameplay()
        {
            PlayerSetupDataStore.Set(new PlayerSetupData(new[]
            {
                new PlayerSetupEntry("First player", "red"),
                new PlayerSetupEntry("Second player", "blue")
            }));
            yield return GameplayFlowScene.Load(2);
            LocalGameSession session = Object.FindAnyObjectByType<LocalGameSession>();
            turns = Object.FindAnyObjectByType<TurnController>();
            dice = Object.FindAnyObjectByType<DicePairView>();
            board = Object.FindAnyObjectByType<BoardView>();
            resolver = Object.FindAnyObjectByType<BoardSpaceResolver>();
            pawn = session.GetPawnForPlayer(turns.ActivePlayer);
        }

        [UnityTest]
        public IEnumerator LandingCommitsBeforeDiceOrPawnPlaybackUnlocksInput()
        {
            pawn.PlayerState.MoveToSpace(17);
            int landings = 0;
            resolver.HandleBoardSpaceResolved += _ => landings++;
            Button endTurn = Object.FindAnyObjectByType<EndTurnButtonController>().GetComponent<Button>();

            LogAssert.Expect(LogType.Log, "Landed on: FreeParking");
            turns.RollDice(new DiceRoll(1, 2));

            Assert.That(dice.IsRolling, Is.True);
            Assert.That(pawn.CurrentSpaceIndex, Is.EqualTo(20));
            Assert.That(landings, Is.EqualTo(1));
            Assert.That(turns.LogicalPhase, Is.EqualTo(LogicalTurnPhase.WaitingForEndTurn));
            Assert.That(turns.Phase, Is.EqualTo(TurnPhase.RollingDice));
            Assert.That(endTurn.interactable, Is.False);
            LogAssert.Expect(LogType.Warning, "The turn cannot end before board-space resolution is complete.");
            turns.EndTurn();

            yield return WaitForPhase(TurnPhase.WaitingForEndTurn);
            Assert.That(ReadPawnView().transform.position, Is.EqualTo(board.GetSpaceViewAt(20).PawnAnchor.position));
            Assert.That(endTurn.interactable, Is.True);
            Assert.That(landings, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator InterruptedPlaybackStillShowsGoOnceAndUnlocksTheTurn()
        {
            PlayerState player = pawn.PlayerState;
            player.MoveToSpace(37);
            int originalMoney = player.Money;
            int goNotices = 0;
            pawn.PassedGo += (_, _) => goNotices++;
            using SerializedObject serializedPawn = new(pawn);
            int goReward = serializedPawn.FindProperty("passGoReward").intValue;
            PawnView pawnView = ReadPawnView();

            LogAssert.Expect(LogType.Log, "Landed on: Go");
            turns.RollDice(new DiceRoll(1, 2));
            Assert.That(player.Money, Is.EqualTo(originalMoney + goReward));
            Assert.That(player.CurrentSpaceIndex, Is.Zero);
            Assert.That(goNotices, Is.Zero);
            Assert.That(turns.LogicalPhase, Is.EqualTo(LogicalTurnPhase.WaitingForEndTurn));

            dice.enabled = false;
            pawnView.enabled = false;

            yield return WaitForPhase(TurnPhase.WaitingForEndTurn);
            Assert.That(dice.IsRolling, Is.False);
            Assert.That(pawn.IsMoving, Is.False);
            // The other pawn is still on GO, so both stand next to the middle.
            Vector3 fromMiddle = pawnView.transform.position - board.GetSpaceViewAt(0).PawnAnchor.position;
            Assert.That(fromMiddle.magnitude, Is.EqualTo(PawnSpot.Of(0, 2).Offset.magnitude).Within(0.001f));
            Assert.That(goNotices, Is.EqualTo(1));
            Assert.That(player.Money, Is.EqualTo(originalMoney + goReward));
        }

        [UnityTest]
        public IEnumerator ThirdDoubleJailsBeforeTheDirectHopAndDoesNotAwardGo()
        {
            DiceRoll doubleRoll = new(2, 2);
            PlayerState player = pawn.PlayerState;
            player.MoveToSpace(16);
            LogAssert.Expect(LogType.Log, "Landed on: FreeParking");
            turns.RollDice(doubleRoll);
            yield return WaitForPhase(TurnPhase.WaitingForRoll);

            player.MoveToSpace(36);
            LogAssert.Expect(LogType.Log, "Landed on: Go");
            turns.RollDice(doubleRoll);
            yield return WaitForPhase(TurnPhase.WaitingForRoll);

            int money = player.Money;
            int jail = board.Definition.FindSpaceIndex(BoardSpaceType.Jail);
            turns.RollDice(doubleRoll);

            Assert.That(player.IsInJail, Is.True);
            Assert.That(player.CurrentSpaceIndex, Is.EqualTo(jail));
            Assert.That(player.Money, Is.EqualTo(money));
            Assert.That(turns.LogicalPhase, Is.EqualTo(LogicalTurnPhase.WaitingForEndTurn));
            Assert.That(turns.Phase, Is.EqualTo(TurnPhase.RollingDice));

            yield return WaitForPhase(TurnPhase.WaitingForEndTurn);
            Assert.That(ReadPawnView().transform.position, Is.EqualTo(board.GetSpaceViewAt(jail).PawnAnchor.position));
        }

        private PawnView ReadPawnView()
        {
            using SerializedObject serializedPawn = new(pawn);
            return (PawnView)serializedPawn.FindProperty("pawnView").objectReferenceValue;
        }

        private IEnumerator WaitForPhase(TurnPhase phase)
        {
            float deadline = Time.realtimeSinceStartup + 20f;
            while (turns.Phase != phase && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(turns.Phase, Is.EqualTo(phase));
        }
    }
}
