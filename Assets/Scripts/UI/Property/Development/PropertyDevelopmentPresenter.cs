using System;

public sealed class PropertyDevelopmentPresenter
{
    private readonly BoardState boardState;
    private readonly PropertyDevelopmentService developmentService;
    private readonly PropertyDevelopmentSaleService saleService;
    private readonly PropertyRentCalculator rents;

    public PropertyDevelopmentPresenter(
        BoardState boardState,
        PropertyDevelopmentService developmentService,
        PropertyDevelopmentSaleService saleService,
        PropertyRentCalculator rents)
    {
        this.boardState = boardState ??
            throw new ArgumentNullException(nameof(boardState));
        this.developmentService = developmentService ??
            throw new ArgumentNullException(nameof(developmentService));
        this.saleService = saleService ??
            throw new ArgumentNullException(nameof(saleService));
        this.rents = rents ??
            throw new ArgumentNullException(nameof(rents));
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
        PropertyDevelopmentSaleCheck saleCheck =
            saleService.CanSellDevelopment(player, property);

        return new PropertyDevelopmentModel(
            property.DisplayName,
            property.CityName,
            $"Cash: ${player.Money}",
            FormatLevel(level),
            level >= PropertyDevelopmentValidator.HotelDevelopmentLevel
                ? "Development complete"
                : $"Development cost: ${property.DevelopmentCost}",
            $"Current rent: ${rents.Calculate(property, diceTotal: 0)}",
            FormatNextRent(property, level),
            FormatStatus(check, saleCheck, property, level),
            FormatAction(property, level),
            FormatSellAction(property, level),
            level,
            check.IsAllowed,
            saleCheck.IsAllowed,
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

    private string FormatSellAction(
        PropertyDefinitionSO property,
        int level)
    {
        int refund = saleService.GetRefund(property);
        return level switch
        {
            0 => "NOTHING TO SELL",
            5 => $"SELL HOTEL  (+${refund})",
            _ => $"SELL HOUSE  (+${refund})"
        };
    }

    private string FormatStatus(
        PropertyDevelopmentCheck buyCheck,
        PropertyDevelopmentSaleCheck saleCheck,
        PropertyDefinitionSO property,
        int level)
    {
        if (buyCheck.IsAllowed && saleCheck.IsAllowed)
        {
            return "You can buy or sell one development here.";
        }

        if (buyCheck.IsAllowed)
        {
            return "You can purchase the next development.";
        }

        if (saleCheck.IsAllowed)
        {
            return $"You can sell one development for ${saleService.GetRefund(property)}.";
        }

        return level > 0
            ? FormatSaleStatus(saleCheck.FailureReason, property)
            : FormatPurchaseStatus(buyCheck.FailureReason, property);
    }

    private static string FormatPurchaseStatus(
        PropertyDevelopmentFailureReason reason,
        PropertyDefinitionSO property)
    {
        return reason switch
        {
            PropertyDevelopmentFailureReason.None =>
                "You can purchase the next development.",
            PropertyDevelopmentFailureReason.ColorGroupIsMortgaged =>
                "Unmortgage every street in this group before building.",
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

    private static string FormatSaleStatus(
        PropertyDevelopmentSaleFailureReason reason,
        PropertyDefinitionSO property)
    {
        return reason switch
        {
            PropertyDevelopmentSaleFailureReason.None =>
                "You can sell one development.",
            PropertyDevelopmentSaleFailureReason.PlayerIsBankrupt =>
                "A bankrupt player cannot sell development.",
            PropertyDevelopmentSaleFailureReason.PropertyIsNotAStreet =>
                "Only streets can have development.",
            PropertyDevelopmentSaleFailureReason.PropertyIsNotOwnedByPlayer =>
                "You do not own this property.",
            PropertyDevelopmentSaleFailureReason.PropertyHasNoDevelopment =>
                "This property has no development to sell.",
            PropertyDevelopmentSaleFailureReason.DevelopmentMustBeSoldEvenly =>
                $"Sell evenly across {property.CityName}.",
            PropertyDevelopmentSaleFailureReason.DevelopmentCostIsNotConfigured =>
                "This property's development cost is not configured.",
            _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, null)
        };
    }
}
