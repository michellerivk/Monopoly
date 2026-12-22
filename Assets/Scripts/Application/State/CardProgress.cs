using System;

public sealed class CardProgress
{
    public CardProgress(
        Guid id, Guid landingId, int playerId, string cardId, CardDeckType deck, CardProgressStage stage,
        int rentMultiplier, int utilityDiceMultiplier, CardPaymentProgress batch)
    {
        Id = id;
        LandingId = landingId;
        PlayerId = playerId;
        CardId = cardId;
        Deck = deck;
        Stage = stage;
        RentMultiplier = rentMultiplier;
        UtilityDiceMultiplier = utilityDiceMultiplier;
        Batch = batch;
    }

    public Guid Id { get; }
    public Guid LandingId { get; }
    public int PlayerId { get; }
    public string CardId { get; }
    public CardDeckType Deck { get; }
    public CardProgressStage Stage { get; }
    public int RentMultiplier { get; }
    public int UtilityDiceMultiplier { get; }
    public CardPaymentProgress Batch { get; }

    public CardProgress At(CardProgressStage stage, int rentMultiplier, int utilityDiceMultiplier,
        CardPaymentProgress batch = null) =>
        new(Id, LandingId, PlayerId, CardId, Deck, stage, rentMultiplier, utilityDiceMultiplier, batch);
}
