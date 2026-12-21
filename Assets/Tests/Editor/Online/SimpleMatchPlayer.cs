using System;

namespace Monopoly.Tests
{
    // Finds a legal move for any state, for both players. It buys what it can and never bids or trades.
    internal static class SimpleMatchPlayer
    {
        public static (int Seat, GameCommand Move) Choose(MatchSnapshot match, Func<int, int> spaceOf)
        {
            if (match.Debt is DebtSnapshot debt)
                return Move(match, debt.DebtorId, debt.DecisionId, match.Players[debt.DebtorId].Money >= debt.Amount
                    ? GameCommandKind.PayDebt
                    : GameCommandKind.DeclareBankruptcy);
            if (match.Auction is { Settled: false } auction)
                return Move(match, auction.CurrentBidderId.Value, auction.DecisionId, GameCommandKind.WithdrawAuction);
            if (match.Purchase is PurchaseDecision purchase)
                return Move(match, purchase.BuyerId, purchase.DecisionId, GameCommandKind.BuyProperty, spaceOf(purchase.BuyerId));
            if (match.Card?.Stage == CardProgressStage.AwaitingAcknowledgement)
                return Move(match, match.Card.PlayerId, match.Card.Id, GameCommandKind.AcknowledgeCard);

            return Move(match, match.ActiveSeatId, match.Turn.DecisionId, match.Turn.Phase switch
            {
                LogicalTurnPhase.WaitingForRoll => GameCommandKind.RollDice,
                LogicalTurnPhase.WaitingForJailChoice => GameCommandKind.JailRoll,
                LogicalTurnPhase.WaitingForEndTurn => GameCommandKind.EndTurn,
                _ => throw new InvalidOperationException($"No move is known for {match.Turn.Phase}.")
            });
        }

        private static (int, GameCommand) Move(MatchSnapshot match, int seat, Guid decision, GameCommandKind kind,
            int? property = null) => (seat, new GameCommand(kind, Guid.NewGuid(), match.Revision, decision, property));
    }
}
