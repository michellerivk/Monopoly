using System;
using System.Collections.Generic;
using System.Linq;

public sealed class MatchSnapshotValidator
{
    private readonly IMatchContentCatalog content;

    public MatchSnapshotValidator(IMatchContentCatalog content) =>
        this.content = content ?? throw new ArgumentNullException(nameof(content));

    public string Validate(MatchSnapshot snapshot)
    {
        if (snapshot == null || snapshot.SchemaVersion != MatchSnapshot.CurrentSchema)
            return "Unsupported snapshot schema.";
        if (snapshot.ContentVersion != content.Version) return "The match uses different board or card content.";
        if (snapshot.MatchId == Guid.Empty || snapshot.Revision < 0) return "Invalid match identity or revision.";
        if (!HasValidRoster(snapshot)) return "Invalid player roster or turn owner.";
        if (!HasValidProperties(snapshot)) return "Invalid ownership, development or portfolio order.";
        if (!HasValidDecks(snapshot)) return "Invalid active, held or queued cards.";
        if (!HasValidTurn(snapshot)) return "The turn and pending operations are inconsistent.";
        if (!HasValidAuction(snapshot)) return "Invalid auction state.";
        if (!HasValidTrade(snapshot)) return "Invalid trade state.";
        if (!HasValidReceipts(snapshot)) return "Invalid command receipt history.";
        return null;
    }

    private bool HasValidRoster(MatchSnapshot match)
    {
        if (match.Players.Count < 2 || match.Players.Any(player => player == null)) return false;
        for (int index = 0; index < match.Players.Count; index++)
        {
            PlayerSnapshot player = match.Players[index];
            if (player.SeatId != index || player.PlayerId != index || string.IsNullOrWhiteSpace(player.DisplayName) ||
                player.DisplayName != player.DisplayName.Trim() ||
                !content.HasPawn(player.PawnId) || !content.HasSpace(player.SpaceId) ||
                player.Money < 0 || player.RentCollected < 0 || player.JailTurns < 0 || player.JailTurns > 3 ||
                (!player.IsInJail && player.JailTurns != 0)) return false;
        }

        if (!HasPlayer(match, match.ActiveSeatId) ||
            match.Players.Select(player => player.PawnId).Distinct(StringComparer.OrdinalIgnoreCase).Count() != match.Players.Count)
            return false;

        if (!match.IsGameOver) return !match.WinnerId.HasValue;
        PlayerSnapshot[] solvent = match.Players.Where(player => !player.IsBankrupt).ToArray();
        return solvent.Length <= 1 && match.WinnerId == solvent.FirstOrDefault()?.PlayerId;
    }

    private bool HasValidProperties(MatchSnapshot match)
    {
        if (match.Properties.Any(property => property == null) ||
            !SameUniqueIds(match.Properties.Select(property => property.SpaceId), content.PropertyIds)) return false;

        foreach (PropertySnapshot property in match.Properties)
        {
            if (property.DevelopmentLevel < 0 || property.DevelopmentLevel > 5 ||
                (property.IsMortgaged && property.DevelopmentLevel > 0)) return false;
            if (property.OwnerId is int owner)
            {
                if (!HasPlayer(match, owner) || match.Players[owner].IsBankrupt || property.PortfolioIndex < 0) return false;
            }
            else if (property.PortfolioIndex != -1 || property.DevelopmentLevel != 0 || property.IsMortgaged)
                return false;
        }
        return match.Properties.Where(property => property.OwnerId.HasValue).GroupBy(property => property.OwnerId)
            .All(group => group.Select(property => property.PortfolioIndex).OrderBy(index => index)
                .SequenceEqual(Enumerable.Range(0, group.Count())));
    }

    private bool HasValidDecks(MatchSnapshot match)
    {
        if (match.Decks.Count != 2 || match.Decks.Any(deck => deck == null) ||
            match.HeldCards.Any(held => held == null || !HasPlayer(match, held.PlayerId) ||
                match.Players[held.PlayerId].IsBankrupt || !Enum.IsDefined(typeof(CardDeckType), held.Deck) ||
                !content.CanHoldCard(held.CardId))) return false;
        if (match.Card != null && (!Enum.IsDefined(typeof(CardDeckType), match.Card.Deck) ||
            !HasPlayer(match, match.Card.PlayerId))) return false;

        foreach (CardDeckType kind in new[] { CardDeckType.Chance, CardDeckType.CommunityChest })
        {
            DeckSnapshot[] decks = match.Decks.Where(deck => deck.Deck == kind).ToArray();
            if (decks.Length != 1) return false;

            IEnumerable<string> cards = decks[0].Cards.Concat(match.HeldCards
                .Where(held => held.Deck == kind).Select(held => held.CardId));
            if (match.Card?.Deck == kind) cards = cards.Append(match.Card.CardId);
            if (!SameUniqueIds(cards, content.Cards(kind))) return false;
        }
        return true;
    }

    private bool HasValidTurn(MatchSnapshot match)
    {
        TurnSnapshot turn = match.Turn;
        if (turn == null || !Enum.IsDefined(typeof(LogicalTurnPhase), turn.Phase) ||
            !Enum.IsDefined(typeof(LogicalTurnPhase), turn.PhaseBeforeDebt) ||
            !Enum.IsDefined(typeof(LogicalTurnPhase), turn.PhaseBeforeTrade) ||
            !Enum.IsDefined(typeof(DoublesRollOutcome), turn.DoublesOutcome) ||
            turn.ConsecutiveDoubles is < 0 or > 3 || (turn.Roll is DiceRoll roll && (roll.DieA < 1 || roll.DieB < 1)) ||
            (turn.ResolvedSpaceId != null && !content.HasSpace(turn.ResolvedSpaceId))) return false;

        LogicalTurnPhase phase = turn.Phase;
        if (phase == LogicalTurnPhase.Idle || (phase == LogicalTurnPhase.GameOver) != match.IsGameOver) return false;
        bool ready = phase is LogicalTurnPhase.WaitingForRoll or LogicalTurnPhase.WaitingForEndTurn
            or LogicalTurnPhase.WaitingForJailChoice;
        if ((turn.DecisionId != Guid.Empty) != ready || (ready && match.Players[match.ActiveSeatId].IsBankrupt) ||
            ((phase == LogicalTurnPhase.ResolvingDebt) != (match.Debt != null))) return false;
        if (ready && (phase == LogicalTurnPhase.WaitingForJailChoice) != match.Players[match.ActiveSeatId].IsInJail &&
            phase != LogicalTurnPhase.WaitingForEndTurn) return false;
        if (match.Landing != null && phase is not (LogicalTurnPhase.ResolvingLanding or LogicalTurnPhase.ResolvingDebt))
            return false;
        if (phase == LogicalTurnPhase.ResolvingLanding && match.Landing == null) return false;
        if (match.BankruptcyPending && (match.Players.All(player => !player.IsBankrupt) ||
            phase is not (LogicalTurnPhase.ResolvingLanding or LogicalTurnPhase.ResolvingDebt))) return false;

        return HasValidLanding(match) && HasValidDebt(match);
    }

    private bool HasValidLanding(MatchSnapshot match)
    {
        LandingProgress landing = match.Landing;
        if (landing == null) return match.Purchase == null && match.Card == null;
        if (landing.Id == Guid.Empty || landing.PlayerId != match.ActiveSeatId ||
            !content.HasSpace(landing.SpaceId) || landing.DiceTotal is < 0 or > 12 ||
            landing.RentMultiplier < 1 || landing.UtilityDiceMultiplier < 0) return false;

        if ((landing.Stage == LandingProgressStage.AwaitingPurchase) != (match.Purchase != null) ||
            (landing.Stage == LandingProgressStage.AwaitingCard) != (match.Card != null)) return false;
        if (match.Purchase is PurchaseDecision purchase &&
            (purchase.DecisionId == Guid.Empty || purchase.LandingId != landing.Id ||
            purchase.BuyerId != landing.PlayerId || purchase.SpaceId != landing.SpaceId ||
            !match.Properties.Any(property => property.SpaceId == purchase.SpaceId && !property.OwnerId.HasValue)))
            return false;

        if (match.Card is CardProgress card &&
            (card.Id == Guid.Empty || card.LandingId != landing.Id || card.PlayerId != landing.PlayerId ||
            card.RentMultiplier < 1 || card.UtilityDiceMultiplier < 0 ||
            !Enum.IsDefined(typeof(CardProgressStage), card.Stage) || card.Stage == CardProgressStage.Resolving ||
            ((card.Stage == CardProgressStage.PaymentBatch) != (card.Batch != null)) ||
            ((card.Stage == CardProgressStage.AwaitingAcknowledgement) != (match.Debt == null)))) return false;
        if (match.Card?.Batch is CardPaymentProgress batch &&
            (batch.Amount < 0 || batch.NextSeatIndex < 1 || batch.NextSeatIndex > match.Players.Count ||
            !Enum.IsDefined(typeof(PlayerPaymentDirection), batch.Direction))) return false;

        return landing.Stage switch
        {
            LandingProgressStage.AwaitingPurchase => match.Debt == null,
            LandingProgressStage.AwaitingAuction => match.Debt == null && match.Auction?.Settled == false,
            LandingProgressStage.AwaitingCard => true,
            LandingProgressStage.AwaitingPayment => match.Debt != null,
            _ => false
        };
    }

    private static bool HasValidDebt(MatchSnapshot match)
    {
        DebtSnapshot debt = match.Debt;
        if (debt == null) return true;
        if (debt.DecisionId == Guid.Empty || !HasPlayer(match, debt.DebtorId) ||
            match.Players[debt.DebtorId].IsBankrupt || debt.Amount <= 0 || debt.Continuation == null ||
            !Enum.IsDefined(typeof(PaymentReason), debt.Reason) ||
            match.Turn.PhaseBeforeDebt is LogicalTurnPhase.ResolvingDebt or LogicalTurnPhase.GameOver ||
            (debt.CreditorId is int creditor && (!HasPlayer(match, creditor) ||
                match.Players[creditor].IsBankrupt || creditor == debt.DebtorId))) return false;

        PaymentContinuation continuation = debt.Continuation;
        return continuation.Kind switch
        {
            PaymentContinuationKind.None => continuation.SourceId == Guid.Empty && match.Landing == null,
            PaymentContinuationKind.FinishTaxLanding => IsLandingDebt(match, debt, PaymentReason.Tax),
            PaymentContinuationKind.FinishRentLanding => IsLandingDebt(match, debt, PaymentReason.Rent),
            PaymentContinuationKind.ResumeJailFine => debt.Reason == PaymentReason.JailFine && match.Landing == null &&
                debt.DebtorId == match.ActiveSeatId && match.Turn.Roll.HasValue &&
                continuation.SourceId != Guid.Empty && match.Players[debt.DebtorId].IsInJail &&
                match.Turn.PhaseBeforeDebt == LogicalTurnPhase.ResolvingLanding,
            PaymentContinuationKind.FinishCardEffect => match.Card?.Id == continuation.SourceId &&
                match.Card.Stage == CardProgressStage.AwaitingPayment && debt.DebtorId == match.Card.PlayerId &&
                debt.CreditorId == null && debt.Reason is (PaymentReason.Card or PaymentReason.Repairs) &&
                match.Turn.PhaseBeforeDebt == LogicalTurnPhase.ResolvingLanding,
            PaymentContinuationKind.ContinueCardPayments => IsCardBatchDebt(match, debt),
            _ => false
        };
    }

    private static bool IsLandingDebt(MatchSnapshot match, DebtSnapshot debt, PaymentReason reason) =>
        debt.Reason == reason && match.Landing?.Id == debt.Continuation.SourceId &&
        match.Landing.Stage == LandingProgressStage.AwaitingPayment && debt.DebtorId == match.Landing.PlayerId &&
        ((reason == PaymentReason.Rent) == debt.CreditorId.HasValue) &&
        match.Turn.PhaseBeforeDebt == LogicalTurnPhase.ResolvingLanding;

    private static bool IsCardBatchDebt(MatchSnapshot match, DebtSnapshot debt)
    {
        CardProgress card = match.Card;
        if (card?.Batch is not CardPaymentProgress batch || card.Id != debt.Continuation.SourceId ||
            card.Stage != CardProgressStage.PaymentBatch || debt.Reason != PaymentReason.Card ||
            debt.Amount != batch.Amount || match.Turn.PhaseBeforeDebt != LogicalTurnPhase.ResolvingLanding)
            return false;

        int opposingSeat = batch.NextSeatIndex - 1;
        bool collecting = batch.Direction == PlayerPaymentDirection.CollectFromEachOtherPlayer;
        return debt.DebtorId == (collecting ? opposingSeat : card.PlayerId) &&
            debt.CreditorId == (collecting ? card.PlayerId : opposingSeat);
    }

    private bool HasValidAuction(MatchSnapshot match)
    {
        AuctionSnapshot auction = match.Auction;
        if (auction == null) return true;
        if (auction.LandingId == Guid.Empty || !content.PropertyIds.Contains(auction.SpaceId) ||
            !auction.Participants.SequenceEqual(match.Players.Select(player => player.PlayerId)) ||
            auction.Cursor < 0 || auction.Cursor >= auction.Participants.Count ||
            auction.Withdrawn.Distinct().Count() != auction.Withdrawn.Count ||
            auction.Withdrawn.Any(id => !auction.Participants.Contains(id)) ||
            auction.HighestBid < 0 || ((auction.HighestBid > 0) != auction.HighestBidderId.HasValue) ||
            (auction.HighestBidderId is int winner && (!auction.Participants.Contains(winner) || auction.Withdrawn.Contains(winner))))
            return false;
        if (auction.Settled) return auction.DecisionId == Guid.Empty && !auction.CurrentBidderId.HasValue &&
            (!auction.Awarded || auction.HighestBidderId.HasValue);

        return !auction.Awarded && auction.DecisionId != Guid.Empty &&
            match.Properties.Any(property => property.SpaceId == auction.SpaceId && !property.OwnerId.HasValue) &&
            match.Landing?.Stage == LandingProgressStage.AwaitingAuction && match.Landing.Id == auction.LandingId &&
            match.Landing.SpaceId == auction.SpaceId && auction.CurrentBidderId == auction.Participants[auction.Cursor] &&
            auction.CurrentBidderId != auction.HighestBidderId && !auction.Withdrawn.Contains(auction.CurrentBidderId.Value) &&
            !match.Players[auction.CurrentBidderId.Value].IsBankrupt &&
            match.Players[auction.CurrentBidderId.Value].Money > auction.HighestBid;
    }

    private bool HasValidTrade(MatchSnapshot match)
    {
        TradeSnapshot trade = match.Trade;
        bool trading = match.Turn.Phase == LogicalTurnPhase.Trading;
        if (trade == null) return !trading;
        if (!HasPlayer(match, trade.ProposerId) || !Enum.IsDefined(typeof(TradeStage), trade.Stage)) return false;

        bool pending = trade.Stage is TradeStage.Draft or TradeStage.Review;
        if (pending != trading || (trade.DecisionId != Guid.Empty) != pending ||
            (pending && trade.ProposerId != match.ActiveSeatId)) return false;
        if (trading && match.Turn.PhaseBeforeTrade is not (LogicalTurnPhase.WaitingForRoll or LogicalTurnPhase.WaitingForEndTurn))
            return false;
        if (trade.Stage == TradeStage.Draft) return trade.RecipientId == null && trade.OfferedCash == 0 &&
            trade.RequestedCash == 0 && trade.OfferedProperties.Count == 0 && trade.RequestedProperties.Count == 0;

        string[] properties = trade.OfferedProperties.Concat(trade.RequestedProperties).ToArray();
        return trade.RecipientId is int recipient && HasPlayer(match, recipient) && recipient != trade.ProposerId &&
            trade.OfferedCash >= 0 && trade.RequestedCash >= 0 &&
            properties.Distinct().Count() == properties.Length && properties.All(content.PropertyIds.Contains);
    }

    private static bool HasValidReceipts(MatchSnapshot match)
    {
        var seats = new HashSet<int>();
        long newest = 0;
        foreach (CommandReceiptSnapshot receipt in match.Receipts)
        {
            if (receipt == null || !HasPlayer(match, receipt.ActorSeatId) || !seats.Add(receipt.ActorSeatId) ||
                receipt.Command?.IsWellFormed != true || !Enum.IsDefined(typeof(GameCommandKind), receipt.Command.Kind) ||
                !receipt.Result.IsAccepted || receipt.Result.Revision != receipt.Command.ExpectedRevision + 1 ||
                receipt.Result.Revision <= newest) return false;
            newest = receipt.Result.Revision;
        }

        // Someone's latest command always produced the current revision.
        return newest == match.Revision;
    }

    private static bool HasPlayer(MatchSnapshot match, int id) => id >= 0 && id < match.Players.Count;

    private static bool SameUniqueIds(IEnumerable<string> actual, IReadOnlyList<string> expected)
    {
        string[] ids = actual.ToArray();
        var set = new HashSet<string>(ids);
        return ids.Length == expected.Count && set.Count == ids.Length && set.SetEquals(expected);
    }
}
