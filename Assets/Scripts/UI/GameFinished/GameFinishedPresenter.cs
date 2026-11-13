using System;
using System.Globalization;
using UnityEngine;

public sealed class GameFinishedPresenter
{
    private readonly IPropertyDevelopmentReader development;
    private readonly IPlayerColorProvider playerColors;

    public GameFinishedPresenter(
        IPropertyDevelopmentReader development,
        IPlayerColorProvider playerColors)
    {
        this.development = development ?? throw new ArgumentNullException(nameof(development));
        this.playerColors = playerColors ?? throw new ArgumentNullException(nameof(playerColors));
    }

    public GameFinishedModel Present(PlayerState winner, string pawnId)
    {
        if (winner == null)
        {
            return new GameFinishedModel(
                "No solvent players remain.", "No winner", "", Color.gray,
                "$0", "0", "0 / 0", "0 / 0", "$0");
        }

        int railroads = 0;
        int utilities = 0;
        int houses = 0;
        int hotels = 0;

        foreach (PropertyDefinitionSO property in winner.OwnedProperties)
        {
            if (property.Group == PropertyGroup.Railroad)
            {
                railroads++;
            }
            else if (property.Group == PropertyGroup.Utility)
            {
                utilities++;
            }

            int level = development.GetDevelopmentLevel(property);
            if (level == 5)
            {
                hotels++;
            }
            else
            {
                houses += level;
            }
        }

        string pawnLabel = string.IsNullOrWhiteSpace(pawnId)
            ? "WINNING PAWN"
            : $"{pawnId.ToUpperInvariant()} PAWN";

        return new GameFinishedModel(
            "Congratulations!",
            winner.DisplayName,
            pawnLabel,
            playerColors.GetColor(winner),
            FormatMoney(winner.Money),
            winner.OwnedProperties.Count.ToString(CultureInfo.InvariantCulture),
            $"{railroads} / {utilities}",
            $"{houses} / {hotels}",
            FormatMoney(winner.MatchStatistics.RentCollected));
    }

    private static string FormatMoney(long amount)
    {
        return "$" + amount.ToString("N0", CultureInfo.InvariantCulture);
    }
}
