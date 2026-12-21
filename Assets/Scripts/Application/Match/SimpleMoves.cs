using System;

// The plainest legal move for a player who is away. It never spends money by choice.
public static class SimpleMoves
{
    // The space of the player is also the property that is offered to them.
    public static GameCommand Choose(MatchSnapshot match, int seat, int space)
    {
        if (match.IsGameOver) return null;
        if (match.Debt is DebtSnapshot debt)
            return debt.DebtorId != seat ? null : Move(match, debt.DecisionId, match.Players[seat].Money >= debt.Amount
                ? GameCommandKind.PayDebt
                : GameCommandKind.DeclareBankruptcy);
        if (match.Turn.Phase == LogicalTurnPhase.Trading) return AnswerTrade(match, seat);
        if (match.Auction is { Settled: false } auction)
            return auction.CurrentBidderId != seat ? null : Move(match, auction.DecisionId, GameCommandKind.WithdrawAuction);
        if (match.Purchase is PurchaseDecision purchase)
            return purchase.BuyerId != seat ? null : Move(match, purchase.DecisionId, GameCommandKind.DeclinePurchase, space);
        if (match.Card?.Stage == CardProgressStage.AwaitingAcknowledgement)
            return match.Card.PlayerId != seat ? null : Move(match, match.Card.Id, GameCommandKind.AcknowledgeCard);
        if (match.ActiveSeatId != seat) return null;

        return match.Turn.Phase switch
        {
            LogicalTurnPhase.WaitingForRoll => Move(match, match.Turn.DecisionId, GameCommandKind.RollDice),
            LogicalTurnPhase.WaitingForJailChoice => Move(match, match.Turn.DecisionId, GameCommandKind.JailRoll),
            LogicalTurnPhase.WaitingForEndTurn => Move(match, match.Turn.DecisionId, GameCommandKind.EndTurn),
            _ => null
        };
    }

    private static GameCommand AnswerTrade(MatchSnapshot match, int seat) => match.Trade?.Stage switch
    {
        TradeStage.Draft when match.Trade.ProposerId == seat =>
            Move(match, match.Trade.DecisionId, GameCommandKind.CancelTrade),
        TradeStage.Review when match.Trade.RecipientId == seat =>
            Move(match, match.Trade.DecisionId, GameCommandKind.DeclineTrade),
        _ => null
    };

    private static GameCommand Move(MatchSnapshot match, Guid decision, GameCommandKind kind, int? property = null) =>
        new(kind, Guid.NewGuid(), match.Revision, decision, property);
}
