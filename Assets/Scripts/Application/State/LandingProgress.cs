using System;

public sealed class LandingProgress
{
    public LandingProgress(
        Guid id, int playerId, string spaceId, int diceTotal, int rentMultiplier, int utilityDiceMultiplier,
        LandingProgressStage stage)
    {
        Id = id;
        PlayerId = playerId;
        SpaceId = spaceId;
        DiceTotal = diceTotal;
        RentMultiplier = rentMultiplier;
        UtilityDiceMultiplier = utilityDiceMultiplier;
        Stage = stage;
    }

    public Guid Id { get; }
    public int PlayerId { get; }
    public string SpaceId { get; }
    public int DiceTotal { get; }
    public int RentMultiplier { get; }
    public int UtilityDiceMultiplier { get; }
    public LandingProgressStage Stage { get; }

    public LandingProgress At(LandingProgressStage stage) =>
        new(Id, PlayerId, SpaceId, DiceTotal, RentMultiplier, UtilityDiceMultiplier, stage);
}
