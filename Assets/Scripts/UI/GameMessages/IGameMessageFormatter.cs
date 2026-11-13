public interface IGameMessageFormatter
{
    string PropertyPurchased(PlayerState buyer, PropertyDefinitionSO property);
    string RentResolved(
        PlayerState payer,
        PlayerState owner,
        PropertyDefinitionSO property,
        int amount,
        bool paid);
    string TaxResolved(PlayerState player, int amount, bool paid);
    string SentToJail(PlayerState player);
    string LeftJailByDoubles(PlayerState player);
    string JailRollFailed(PlayerState player, int turnsRemaining);
    string JailFineResolved(PlayerState player, int amount, bool paid);
    string JailCardUsed(PlayerState player);
    string PassedGo(PlayerState player, int amount);
}
