public interface IPropertyAuctionSettlement
{
    bool TryAward(PropertyDefinitionSO property, PlayerState winner, int price);
}
