using System.Collections.Generic;
using System.Linq;

/// <summary>Says in one line what each player gives.</summary>
public static class TradeSummaryText
{
    public const string Question = "What will each player give?";

    public static string Describe(TradeOffer offer) => IsEmpty(offer)
        ? Question
        : Sentence(offer.Proposer, offer.OfferedProperties, offer.OfferedCash) + "  " +
          Sentence(offer.Recipient, offer.RequestedProperties, offer.RequestedCash);

    public static bool IsEmpty(TradeOffer offer) => offer == null ||
        offer.OfferedCash == 0 && offer.RequestedCash == 0 &&
        offer.OfferedProperties.Count == 0 && offer.RequestedProperties.Count == 0;

    public static string Sentence(string player, IReadOnlyList<string> properties, int cash)
    {
        List<string> parts = new();
        if (properties.Count == 1) parts.Add(properties[0]);
        else if (properties.Count > 1) parts.Add($"{properties.Count} properties");
        if (cash != 0) parts.Add(MoneyText.Format(cash));

        return $"{player} gives {(parts.Count == 0 ? "nothing" : string.Join(" and ", parts))}.";
    }

    private static string Sentence(PlayerState player, IReadOnlyList<PropertyDefinitionSO> properties, int cash) =>
        Sentence(player.DisplayName, properties.Select(property => property.DisplayName).ToArray(), cash);
}
