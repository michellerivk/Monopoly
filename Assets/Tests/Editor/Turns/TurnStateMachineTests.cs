using NUnit.Framework;

namespace Monopoly.Tests
{
    public sealed class TurnStateMachineTests
    {
        private readonly DiceRoll doubles = new(2, 2);
        private readonly DiceRoll ordinary = new(1, 2);

        [Test]
        public void DiceAndLandingAdvanceWithoutPresentation()
        {
            TurnStateMachine turn = CreateTurn();
            Assert.That(turn.TryAcceptRoll(ordinary, false, false, 0, out TurnRollAction action), Is.True);
            Assert.That(action, Is.EqualTo(TurnRollAction.Advance));
            Assert.That(turn.Phase, Is.EqualTo(LogicalTurnPhase.ResolvingLanding));
            Assert.That(turn.CurrentRoll, Is.EqualTo(ordinary));
            Assert.That(turn.TryAcceptRoll(doubles, false, false, 0, out _), Is.False);
            Assert.That(turn.EndTurn(), Is.False);

            Assert.That(turn.CompleteLanding(false, false), Is.True);
            Assert.That(turn.Phase, Is.EqualTo(LogicalTurnPhase.WaitingForEndTurn));
            Assert.That(turn.CompleteLanding(false, false), Is.False);
            Assert.That(turn.EndTurn(), Is.True);
        }

        [Test]
        public void ThirdConsecutiveDoubleGoesDirectlyToJail()
        {
            TurnStateMachine turn = CreateTurn();
            for (int roll = 0; roll < 2; roll++)
            {
                Assert.That(turn.TryAcceptRoll(doubles, false, false, 0, out TurnRollAction action), Is.True);
                Assert.That(action, Is.EqualTo(TurnRollAction.Advance));
                Assert.That(turn.CompleteLanding(false, false), Is.True);
                Assert.That(turn.Phase, Is.EqualTo(LogicalTurnPhase.WaitingForRoll));
            }

            Assert.That(turn.TryAcceptRoll(doubles, false, false, 0, out TurnRollAction third), Is.True);
            Assert.That(third, Is.EqualTo(TurnRollAction.GoDirectlyToJail));
            Assert.That(turn.CompleteLanding(true, false), Is.True);
            Assert.That(turn.Phase, Is.EqualTo(LogicalTurnPhase.WaitingForEndTurn));
        }

        [Test]
        public void JailRollHasNoExtraRollAndCannotUseTheOrdinaryEntryPhase()
        {
            TurnStateMachine turn = CreateTurn(true);
            Assert.That(turn.TryAcceptRoll(doubles, false, false, 0, out _), Is.False);
            Assert.That(turn.TryAcceptRoll(doubles, true, false, 0, out TurnRollAction action), Is.True);
            Assert.That(action, Is.EqualTo(TurnRollAction.LeaveJailAndAdvance));

            Assert.That(turn.CompleteLanding(false, false), Is.True);
            Assert.That(turn.Phase, Is.EqualTo(LogicalTurnPhase.WaitingForEndTurn));
        }

        [TestCase(0, TurnRollAction.StayInJail)]
        [TestCase(1, TurnRollAction.StayInJail)]
        [TestCase(2, TurnRollAction.RequestJailFine)]
        public void JailFailedAttemptsSelectTheExistingFineThreshold(int attempts, TurnRollAction expected)
        {
            TurnStateMachine turn = CreateTurn(true);
            Assert.That(turn.TryAcceptRoll(ordinary, true, false, attempts, out TurnRollAction action), Is.True);
            Assert.That(action, Is.EqualTo(expected));
            if (action != TurnRollAction.RequestJailFine) return;

            turn.SuspendForDebt();
            Assert.That(turn.CompleteLanding(true, false), Is.False);
            turn.ResumeAfterDebt();
            Assert.That(turn.Phase, Is.EqualTo(LogicalTurnPhase.ResolvingLanding));
            Assert.That(turn.CurrentRoll, Is.EqualTo(ordinary));
        }

        [Test]
        public void CancellingTradeDuringDebtRestoresThePhaseBeforeTheTrade()
        {
            TurnStateMachine turn = CreateTurn();
            Assert.That(turn.TryAcceptRoll(ordinary, false, false, 0, out _), Is.True);
            turn.CompleteLanding(false, false);
            Assert.That(turn.TryBeginTrade(false, false), Is.True);
            turn.SuspendForDebt();
            turn.EndTrade();

            turn.ResumeAfterDebt();

            Assert.That(turn.Phase, Is.EqualTo(LogicalTurnPhase.WaitingForEndTurn));
        }

        [Test]
        public void GameOverRejectsRollsAndCannotResumeAnEarlierDebt()
        {
            TurnStateMachine turn = CreateTurn();
            turn.SuspendForDebt();
            turn.FinishGame();
            turn.ResumeAfterDebt();
            turn.SuspendForDebt();

            Assert.That(turn.Phase, Is.EqualTo(LogicalTurnPhase.GameOver));
            Assert.That(turn.TryAcceptRoll(ordinary, false, false, 0, out _), Is.False);
            Assert.That(turn.TryBeginTrade(false, false), Is.False);
        }

        private static TurnStateMachine CreateTurn(bool jailed = false)
        {
            TurnStateMachine turn = new(new MonopolyDoublesRule(), maximumJailTurns: 3);
            turn.BeginTurn(false, jailed);
            return turn;
        }
    }
}
