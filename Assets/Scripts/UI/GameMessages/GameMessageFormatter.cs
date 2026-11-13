public sealed class GameMessageFormatter : IGameMessageFormatter
{
    public string PropertyPurchased(PlayerState buyer, PropertyDefinitionSO property)
    {
        return $"{buyer.DisplayName} bought {property.DisplayName} for ${property.PurchasePrice}.";
    }

    public string RentResolved(
        PlayerState payer,
        PlayerState owner,
        PropertyDefinitionSO property,
        int amount,
        bool paid)
    {
        return paid
            ? $"{payer.DisplayName} paid {owner.DisplayName} ${amount} rent for {property.DisplayName}."
            : $"{payer.DisplayName} could not pay ${amount} rent for {property.DisplayName} and went bankrupt.";
    }

    public string TaxResolved(PlayerState player, int amount, bool paid)
    {
        return paid
            ? $"{player.DisplayName} paid ${amount} tax."
            : $"{player.DisplayName} could not pay ${amount} tax and went bankrupt.";
    }

    public string SentToJail(PlayerState player)
    {
        return $"{player.DisplayName} was sent to jail.";
    }

    public string LeftJailByDoubles(PlayerState player)
    {
        return $"{player.DisplayName} rolled doubles and left jail!";
    }

    public string JailRollFailed(PlayerState player, int turnsRemaining)
    {
        string turnWord = turnsRemaining == 1 ? "turn" : "turns";
        return $"{player.DisplayName} did not roll doubles. {turnsRemaining} jail {turnWord} remaining.";
    }

    public string JailFineResolved(PlayerState player, int amount, bool paid)
    {
        return paid
            ? $"{player.DisplayName} paid ${amount} and left jail."
            : $"{player.DisplayName} could not pay the ${amount} jail fine and went bankrupt.";
    }

    public string PassedGo(PlayerState player, int amount)
    {
        return $"{player.DisplayName} passed GO and collected ${amount}.";
    }

    public string JailCardUsed(PlayerState player)
    {
        return $"{player.DisplayName} used a Get Out of Jail Free card and left jail.";
    }
}
