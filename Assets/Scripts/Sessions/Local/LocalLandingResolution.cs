using System;

internal sealed class LocalLandingResolution : IDisposable
{
    private readonly BoardSpaceResolver resolver;
    private readonly TurnController turns;
    private readonly LocalCommandCatalog roster;
    private readonly LocalMatchContentCatalog content;
    private readonly MatchProgress progress;
    private readonly LocalCardResolution cards;
    private readonly LocalAuctionCommandHandler auctions;
    private readonly IMatchEventRecorder events;

    public LocalLandingResolution(BoardSpaceResolver resolver, TurnController turns, LocalCommandCatalog roster,
        LocalMatchContentCatalog content, MatchProgress progress, LocalCardResolution cards,
        LocalAuctionCommandHandler auctions, IMatchEventRecorder events)
    {
        this.resolver = resolver;
        this.turns = turns;
        this.roster = roster;
        this.content = content;
        this.progress = progress;
        this.cards = cards;
        this.auctions = auctions;
        this.events = events;
        resolver.Payments.PaymentResolvedForRules += ResumePayment;
        auctions.LandingCompleted += Complete;
    }

    public string IdOf(PropertyDefinitionSO property) => content.IdOf(property);
    public PropertyDefinitionSO FindProperty(string spaceId) => content.Find<PropertyDefinitionSO>(spaceId);

    public void Resolve(PawnController pawn, BoardSpaceSO space, int diceTotal, int rentMultiplier, int utilityDiceMultiplier)
    {
        if (pawn == null) throw new ArgumentNullException(nameof(pawn));
        if (space == null) throw new ArgumentNullException(nameof(space));
        if (progress.Landing != null) throw new InvalidOperationException("A board space is already being resolved.");

        LandingProgress landing = new(Guid.NewGuid(), pawn.PlayerId, content.IdOf(space), diceTotal,
            rentMultiplier, utilityDiceMultiplier, LandingProgressStage.Resolving);
        progress.Landing = landing;
        switch (space.SpaceType)
        {
            case BoardSpaceType.Go:
            case BoardSpaceType.FreeParking:
            case BoardSpaceType.Jail:
                Complete(landing.Id);
                break;
            case BoardSpaceType.Chance:
            case BoardSpaceType.CommunityChest:
                progress.Landing = landing.At(LandingProgressStage.AwaitingCard);
                cards.Draw(progress.Landing, space.SpaceType == BoardSpaceType.Chance
                    ? CardDeckType.Chance : CardDeckType.CommunityChest);
                break;
            case BoardSpaceType.Property:
            case BoardSpaceType.Railroad:
            case BoardSpaceType.Utility:
                ResolveProperty(pawn.PlayerState, (PropertyDefinitionSO)space, landing);
                break;
            case BoardSpaceType.Tax:
                RequestLandingPayment(new PaymentRequest(pawn.PlayerState, null,
                    ((TaxSpaceDefinitionSO)space).TaxAmount, PaymentReason.Tax), PaymentContinuationKind.FinishTaxLanding);
                break;
            case BoardSpaceType.GoToJail:
                resolver.SendToJail(pawn);
                Complete(landing.Id);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(space), space.SpaceType, "Unsupported board space.");
        }
    }

    public void CompleteCardLanding()
    {
        LandingProgress landing = RequireCardLanding();
        Complete(landing.Id);
    }

    public void RedirectCardLanding(PawnController pawn, BoardSpaceSO destination, int diceTotal,
        int rentMultiplier, int utilityDiceMultiplier)
    {
        RequireCardLanding();
        progress.Landing = null;
        Resolve(pawn, destination, diceTotal, rentMultiplier, utilityDiceMultiplier);
    }

    public void DecidePurchase(bool shouldPurchase)
    {
        PurchaseDecision purchase = progress.Purchase;
        if (purchase == null) throw new InvalidOperationException("There is no outstanding purchase.");
        progress.Purchase = null;
        // On the host nobody clicked its card when a guest decided, so the card has to hear about it.
        resolver.AnnouncePurchaseClosed();
        PlayerState buyer = roster.FindPlayer(purchase.BuyerId);
        PropertyDefinitionSO property = FindProperty(purchase.SpaceId);
        if (!resolver.PropertyRules.Acquisition.ApplyDecision(buyer, property, shouldPurchase))
        {
            BeginAuction(buyer, property);
            return;
        }

        events.Record(new PropertyBoughtEvent(buyer.PlayerId, purchase.SpaceId, property.PurchasePrice));
        Complete(purchase.LandingId);
    }

    public bool TryReadPurchase(out PlayerState buyer, out PropertyDefinitionSO property, out Guid id)
    {
        PurchaseDecision purchase = progress.Purchase;
        buyer = purchase == null ? null : roster.FindPlayer(purchase.BuyerId);
        property = purchase == null ? null : FindProperty(purchase.SpaceId);
        id = purchase?.DecisionId ?? Guid.Empty;
        return purchase != null;
    }

    private void PublishPurchase()
    {
        if (progress.Purchase is PurchaseDecision purchase)
            resolver.AnnouncePurchase(roster.FindPlayer(purchase.BuyerId),
                FindProperty(purchase.SpaceId), purchase.DecisionId);
    }

    public void AnnounceRestored()
    {
        if (progress.Purchase != null) PublishPurchase();
        else resolver.AnnouncePurchaseClosed();
    }

    private void ResolveProperty(PlayerState player, PropertyDefinitionSO property, LandingProgress landing)
    {
        PropertyLandingAction action = resolver.PropertyRules.Evaluate(player, property, landing.DiceTotal,
            landing.RentMultiplier, landing.UtilityDiceMultiplier);
        if (action.NeedsAcquisition)
        {
            if (resolver.PropertyRules.Acquisition.CanOffer(player, property))
            {
                progress.Landing = landing.At(LandingProgressStage.AwaitingPurchase);
                progress.Purchase = new PurchaseDecision(Guid.NewGuid(), landing.Id, player.PlayerId, landing.SpaceId);
                PublishPurchase();
            }
            else BeginAuction(player, property);
        }
        else if (action.Payment != null)
            RequestLandingPayment(action.Payment, PaymentContinuationKind.FinishRentLanding);
        else
            Complete(landing.Id);
    }

    private void BeginAuction(PlayerState bidder, PropertyDefinitionSO property)
    {
        LandingProgress landing = progress.Landing;
        if (resolver.BoardState.GetOwner(property) != null)
        {
            Complete(landing.Id);
            return;
        }

        progress.Landing = landing.At(LandingProgressStage.AwaitingAuction);
        events.Record(new AuctionStartedEvent(content.IdOf(property)));
        auctions.Begin(bidder, property, landing.Id);
    }

    private void RequestLandingPayment(PaymentRequest payment, PaymentContinuationKind kind)
    {
        progress.Landing = progress.Landing.At(LandingProgressStage.AwaitingPayment);
        resolver.Payments.Request(payment, new PaymentContinuation(kind, progress.Landing.Id));
    }

    private void ResumePayment(PendingDebt debt, PaymentResult result)
    {
        PaymentContinuation continuation = debt.Continuation;
        switch (continuation.Kind)
        {
            case PaymentContinuationKind.ResumeJailFine:
                turns.ResumeJailFine(debt, result);
                break;
            case PaymentContinuationKind.FinishCardEffect:
            case PaymentContinuationKind.ContinueCardPayments:
                cards.ResumePayment(continuation);
                break;
            case PaymentContinuationKind.FinishTaxLanding:
                if (result.PaidInFull)
                    events.Record(new TaxPaidEvent(debt.Payment.Debtor.PlayerId, debt.Payment.Amount));
                Complete(continuation.SourceId);
                break;
            case PaymentContinuationKind.FinishRentLanding:
                string spaceId = progress.Landing.SpaceId;
                resolver.PropertyRules.PublishRentResult(FindProperty(spaceId), debt.Payment, result);
                if (result.PaidInFull)
                    events.Record(new RentPaidEvent(debt.Payment.Debtor.PlayerId, debt.Payment.Creditor.PlayerId,
                        spaceId, debt.Payment.Amount));
                Complete(continuation.SourceId);
                break;
        }
    }

    private LandingProgress RequireCardLanding()
    {
        if (progress.Landing?.Stage != LandingProgressStage.AwaitingCard)
            throw new InvalidOperationException("There is no card landing to complete.");
        return progress.Landing;
    }

    private void Complete(Guid id)
    {
        LandingProgress landing = progress.Landing;
        if (landing == null || landing.Id != id)
            throw new InvalidOperationException("The landing continuation is no longer active.");
        progress.Landing = null;
        resolver.AnnounceLanding(content.Find<BoardSpaceSO>(landing.SpaceId));
    }

    public void Dispose()
    {
        resolver.Payments.PaymentResolvedForRules -= ResumePayment;
        auctions.LandingCompleted -= Complete;
    }
}
