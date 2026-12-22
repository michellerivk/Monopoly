using System;

public sealed class PurchaseDecision
{
    public PurchaseDecision(
        Guid decisionId, Guid landingId, int buyerId, string spaceId)
    {
        DecisionId = decisionId;
        LandingId = landingId;
        BuyerId = buyerId;
        SpaceId = spaceId;
    }

    public Guid DecisionId { get; }
    public Guid LandingId { get; }
    public int BuyerId { get; }
    public string SpaceId { get; }
}
