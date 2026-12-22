using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

public sealed class PropertyRentFormatter : IPropertyRentFormatter
{
    private readonly IReadOnlyDictionary<RentCalculation, IPropertyRentFormattingStrategy> strategies;

    public PropertyRentFormatter(IEnumerable<IPropertyRentFormattingStrategy> strategies)
    {
        Dictionary<RentCalculation, IPropertyRentFormattingStrategy> strategyMap = new();
        foreach (IPropertyRentFormattingStrategy strategy in strategies)
        {
            strategyMap.Add(strategy.SupportedCalculation, strategy);
        }

        this.strategies = strategyMap;
    }

    public string Format(PropertyDefinitionSO property)
    {
        if (!strategies.TryGetValue(property.RentCalculation, out IPropertyRentFormattingStrategy strategy))
        {
            throw new InvalidOperationException(
                $"No rent formatting strategy supports {property.RentCalculation}.");
        }

        return strategy.Format(property);
    }
}

public sealed class StreetRentFormattingStrategy : IPropertyRentFormattingStrategy
{
    public RentCalculation SupportedCalculation => RentCalculation.FixedByDevelopment;

    public string Format(PropertyDefinitionSO property)
    {
        string[] labels =
        {
            "Empty property", "One house", "Two houses",
            "Three houses", "Four houses", "Hotel"
        };
        StringBuilder rows = new();
        int count = Mathf.Min(labels.Length, property.RentTierCount);
        for (int index = 0; index < count; index++)
        {
            RentRowText.Append(rows, labels[index], MoneyText.Format(property.GetRent(index)));
            if (index == 0)
                RentRowText.Append(rows, "Full color group",
                    MoneyText.Format(property.GetRent(0) * PropertyRentCalculator.CompleteGroupMultiplier));
        }

        return rows.ToString().TrimEnd();
    }
}

public sealed class RailroadRentFormattingStrategy : IPropertyRentFormattingStrategy
{
    public RentCalculation SupportedCalculation => RentCalculation.RailroadOwnedCount;

    public string Format(PropertyDefinitionSO property)
    {
        StringBuilder rows = new();
        for (int index = 0; index < property.RentTierCount; index++)
        {
            string label = index == 0 ? "1 railroad" : $"{index + 1} railroads";
            RentRowText.Append(rows, label, MoneyText.Format(property.GetRent(index)));
        }

        return rows.ToString().TrimEnd();
    }
}

public sealed class UtilityRentFormattingStrategy : IPropertyRentFormattingStrategy
{
    public RentCalculation SupportedCalculation => RentCalculation.UtilityDiceMultiplier;

    public string Format(PropertyDefinitionSO property)
    {
        StringBuilder rows = new();
        for (int index = 0; index < property.RentTierCount; index++)
        {
            string label = index == 0 ? "One utility" : "Two utilities";
            RentRowText.Append(rows, label, $"{property.GetRent(index)} x dice total");
        }

        return rows.ToString().TrimEnd();
    }
}

internal static class RentRowText
{
    public static void Append(StringBuilder rows, string label, string value)
    {
        rows.Append(TwoColumnText.Row(label, value)).Append('\n');
    }
}
