using System;

public sealed class PropertyDevelopmentPresenter
{
    private readonly BoardState boardState;
    private readonly PropertyDevelopmentService developmentService;

    public PropertyDevelopmentPresenter(
        BoardState boardState,
        PropertyDevelopmentService developmentService)
    {
        this.boardState = boardState ??
            throw new ArgumentNullException(nameof(boardState));
        this.developmentService = developmentService ??
            throw new ArgumentNullException(nameof(developmentService));
    }

    public PropertyDevelopmentModel Present(
        PlayerState player,
        PropertyDefinitionSO property)
    {
        if (player == null)
        {
            throw new ArgumentNullException(nameof(player));
        }

        if (property == null)
        {
            throw new ArgumentNullException(nameof(property));
        }

        int level = boardState.GetDevelopmentLevel(property);
        PropertyDevelopmentCheck check =
            developmentService.CanBuyDevelopment(player, property);

        return new PropertyDevelopmentModel(
            property.DisplayName,
            property.CityName,
            $"Cash: ${player.Money}",
            FormatLevel(level),
            level >= PropertyDevelopmentValidator.HotelDevelopmentLevel
                ? "Development complete"
                : $"Development cost: ${property.DevelopmentCost}",
            $"Current rent: ${property.GetRent(level)}",
            FormatNextRent(property, level),
            FormatStatus(check.FailureReason, property),
            FormatAction(property, level),
            level,
            check.IsAllowed,
            property.PropertyColor);
    }

    private static string FormatLevel(int level)
    {
        return level switch
        {
            0 => "Undeveloped",
            1 => "1 House",
            >= 2 and <= 4 => $"{level} Houses",
            5 => "Hotel",
            _ => throw new ArgumentOutOfRangeException(nameof(level))
        };
    }

    private static string FormatNextRent(
        PropertyDefinitionSO property,
        int level)
    {
        if (level >= PropertyDevelopmentValidator.HotelDevelopmentLevel)
        {
            return "Maximum rent reached";
        }

        return $"Rent after purchase: ${property.GetRent(level + 1)}";
    }

    private static string FormatAction(
        PropertyDefinitionSO property,
        int level)
    {
        return level switch
        {
            < 4 => $"BUY HOUSE  (${property.DevelopmentCost})",
            4 => $"BUY HOTEL  (${property.DevelopmentCost})",
            _ => "HOTEL BUILT"
        };
    }

    private static string FormatStatus(
        PropertyDevelopmentFailureReason reason,
        PropertyDefinitionSO property)
    {
        return reason switch
        {
            PropertyDevelopmentFailureReason.None =>
                "You can purchase the next development.",
            PropertyDevelopmentFailureReason.PlayerIsBankrupt =>
                "A bankrupt player cannot develop property.",
            PropertyDevelopmentFailureReason.PropertyIsNotAStreet =>
                "Only streets can be developed.",
            PropertyDevelopmentFailureReason.PropertyIsNotOwnedByPlayer =>
                "You do not own this property.",
            PropertyDevelopmentFailureReason.CompleteColorGroupIsNotOwned =>
                $"Own every street in {property.CityName} before building.",
            PropertyDevelopmentFailureReason.DevelopmentMustBeEven =>
                $"Build evenly across {property.CityName} first.",
            PropertyDevelopmentFailureReason.PropertyAlreadyHasHotel =>
                "This property already has a hotel.",
            PropertyDevelopmentFailureReason.DevelopmentCostIsNotConfigured =>
                "This property's development cost is not configured.",
            PropertyDevelopmentFailureReason.InsufficientFunds =>
                $"You need ${property.DevelopmentCost} to build here.",
            _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, null)
        };
    }
}
