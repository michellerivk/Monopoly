using System;
using System.Collections.Generic;
using System.Linq;

internal sealed class LocalCardResolution
{
    private readonly LocalGameSession game;
    private readonly BoardSpaceResolver resolver;
    private readonly BoardDefinitionSO board;
    private readonly LocalCommandCatalog roster;
    private readonly LocalMatchContentCatalog content;
    private readonly MatchProgress progress;
    private readonly PlayerState[] players;
    private readonly CyclingCardDeck chanceCards;
    private readonly CyclingCardDeck communityChestCards;
    private readonly GetOutOfJailCardStore heldCards = new();

    public LocalCardResolution(LocalGameSession game, BoardSpaceResolver resolver, BoardDefinitionSO board,
        LocalCommandCatalog roster, LocalMatchContentCatalog content, MatchProgress progress,
        CardDeckSO chance, CardDeckSO chest, Random random, MatchSnapshot restore)
    {
        this.game = game;
        this.resolver = resolver;
        this.board = board;
        this.roster = roster;
        this.content = content;
        this.progress = progress;
        players = game.PawnControllers.Select(pawn => pawn.PlayerState).ToArray();
        chanceCards = CreateDeck(chance, CardDeckType.Chance, random, restore);
        communityChestCards = CreateDeck(chest, CardDeckType.CommunityChest, random, restore);
    }

    public CardProgress Pending => progress.Card;
    public event Action Changed;

    public PlayerState ResolvePlayer(int playerId) => roster.FindPlayer(playerId);
    public CardDefinitionSO ResolveCard(string cardId) => content.Find<CardDefinitionSO>(cardId);
    public CyclingCardDeck GetDeck(CardDeckType kind) => kind == CardDeckType.Chance ? chanceCards : communityChestCards;

    public void Draw(LandingProgress landing, CardDeckType kind)
    {
        if (Pending != null) throw new InvalidOperationException("A card is already being resolved.");
        CardDefinitionSO card = GetDeck(kind).DrawNext();
        progress.Card = new CardProgress(Guid.NewGuid(), landing.Id, landing.PlayerId, content.IdOf(card), kind,
            CardProgressStage.AwaitingAcknowledgement, 1, 0, null);
        resolver.Presentation.Notifications.Record(new CardDrawnEvent(landing.PlayerId, progress.Card.CardId));
        Publish();
    }

    public void Acknowledge()
    {
        CardProgress card = Pending;
        if (card?.Stage != CardProgressStage.AwaitingAcknowledgement)
            throw new InvalidOperationException("There is no card to acknowledge.");

        PlayerState player = ResolvePlayer(card.PlayerId);
        CardEffectSO effect = ResolveCard(card.CardId).Effect;
        CardEffectContext context = new(game.GetPawnForPlayer(player), resolver, board, players, progress.Landing.DiceTotal);
        progress.Card = card.At(CardProgressStage.Resolving, card.RentMultiplier, card.UtilityDiceMultiplier);
        resolver.Presentation.Notifications.Record(new CardAcknowledgedEvent(card.PlayerId, card.CardId));
        try { effect.Resolve(context); }
        catch
        {
            GetDeck(card.Deck).ReturnToBottom(ResolveCard(card.CardId));
            progress.Card = null;
            throw;
        }

        if (context.Batch != null)
        {
            progress.Card = card.At(CardProgressStage.PaymentBatch, context.RentMultiplier,
                context.UtilityDiceMultiplier, context.Batch);
            ContinuePayments();
        }
        else if (context.Payment != null)
        {
            progress.Card = card.At(CardProgressStage.AwaitingPayment, context.RentMultiplier, context.UtilityDiceMultiplier);
            resolver.Payments.Request(context.Payment, new PaymentContinuation(PaymentContinuationKind.FinishCardEffect, card.Id));
        }
        else
        {
            progress.Card = card.At(CardProgressStage.Resolving, context.RentMultiplier, context.UtilityDiceMultiplier);
            Finish();
        }
    }

    public void ResumePayment(PaymentContinuation continuation)
    {
        if (Pending == null || Pending.Id != continuation.SourceId)
            throw new InvalidOperationException("The card payment no longer belongs to an active card.");
        if (continuation.Kind == PaymentContinuationKind.ContinueCardPayments) ContinuePayments();
        else Finish();
    }

    private void ContinuePayments()
    {
        CardProgress card = Pending;
        CardPaymentProgress batch = card.Batch;
        int cursor = batch.NextSeatIndex;
        PaymentRequest payment = CardPaymentBatch.TakeNext(players, ResolvePlayer(card.PlayerId),
            batch.Direction, batch.Amount, ref cursor);
        if (payment == null)
        {
            Finish();
            return;
        }

        progress.Card = card.At(CardProgressStage.PaymentBatch, card.RentMultiplier, card.UtilityDiceMultiplier,
            new CardPaymentProgress(batch.Direction, batch.Amount, cursor));
        resolver.Payments.Request(payment, new PaymentContinuation(PaymentContinuationKind.ContinueCardPayments, card.Id));
    }

    private void Finish()
    {
        CardProgress card = Pending;
        CardDefinitionSO definition = ResolveCard(card.CardId);
        CyclingCardDeck deck = GetDeck(card.Deck);
        PlayerState player = ResolvePlayer(card.PlayerId);
        if (definition.Effect.RetainCardAfterResolution) heldCards.Hold(player, definition, deck);
        else deck.ReturnToBottom(definition);

        progress.Card = null;
        if (definition.Effect.ResolveDestinationSpace)
            resolver.ResolveCardDestination(game.GetPawnForPlayer(player), board.GetSpaceAt(player.CurrentSpaceIndex),
                progress.Landing.DiceTotal, card.RentMultiplier, card.UtilityDiceMultiplier);
        else
            resolver.CompleteCardResolution();
    }

    public void Publish() => resolver.Presentation.Notifications.Notify(Changed);

    public void SettleCards(PlayerState debtor, PlayerState creditor) => heldCards.SettleCards(debtor, creditor);
    public bool TryUseGetOutOfJailCard(PlayerState player)
    {
        if (player == null) throw new ArgumentNullException(nameof(player));
        return player.IsInJail && !player.IsBankrupt && heldCards.TryUse(player);
    }

    public IEnumerable<DeckSnapshot> CaptureDecks()
    {
        yield return new DeckSnapshot(CardDeckType.Chance, chanceCards.ReadCards().Select(content.IdOf));
        yield return new DeckSnapshot(CardDeckType.CommunityChest, communityChestCards.ReadCards().Select(content.IdOf));
    }

    public IEnumerable<HeldCardSnapshot> CaptureHeldCards() => heldCards.Capture(players, content.IdOf);

    public void RestoreHeldCards(IEnumerable<HeldCardSnapshot> cards)
    {
        heldCards.ClearForRestore();
        foreach (HeldCardSnapshot held in cards)
            heldCards.Hold(ResolvePlayer(held.PlayerId), ResolveCard(held.CardId), GetDeck(held.Deck));
    }

    public void RestoreDecks(IEnumerable<DeckSnapshot> decks)
    {
        foreach (DeckSnapshot deck in decks)
            GetDeck(deck.Deck).Restore(deck.Cards.Select(ResolveCard));
    }

    private CyclingCardDeck CreateDeck(CardDeckSO authored, CardDeckType kind, Random random, MatchSnapshot restore) =>
        restore == null
            ? new CyclingCardDeck(authored, kind, random)
            : new CyclingCardDeck(restore.Decks.Single(deck => deck.Deck == kind).Cards.Select(ResolveCard));
}
