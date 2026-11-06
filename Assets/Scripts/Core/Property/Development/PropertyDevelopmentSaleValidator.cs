using System;

public sealed class PropertyDevelopmentSaleValidator
{
    private readonly BoardState boardState;
    private readonly EvenPropertyDevelopmentSaleRule evenSaleRule;

    public PropertyDevelopmentSaleValidator(
        BoardState boardState,
        EvenPropertyDevelopmentSaleRule evenSaleRule)
    {
        this.boardState = boardState ??
            throw new ArgumentNullException(nameof(boardState));
        this.evenSaleRule = evenSaleRule ??
            throw new ArgumentNullException(nameof(evenSaleRule));
    }

    public PropertyDevelopmentSaleCheck Validate(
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

        if (player.IsBankrupt)
        {
            return PropertyDevelopmentSaleCheck.Denied(
                PropertyDevelopmentSaleFailureReason.PlayerIsBankrupt);
        }

        if (property.SpaceType != BoardSpaceType.Property ||
            property.RentCalculation != RentCalculation.FixedByDevelopment)
        {
            return PropertyDevelopmentSaleCheck.Denied(
                PropertyDevelopmentSaleFailureReason.PropertyIsNotAStreet);
        }

        if (boardState.GetOwner(property) != player)
        {
            return PropertyDevelopmentSaleCheck.Denied(
                PropertyDevelopmentSaleFailureReason.PropertyIsNotOwnedByPlayer);
        }

        if (boardState.GetDevelopmentLevel(property) == 0)
        {
            return PropertyDevelopmentSaleCheck.Denied(
                PropertyDevelopmentSaleFailureReason.PropertyHasNoDevelopment);
        }

        if (!evenSaleRule.IsSatisfied(property))
        {
            return PropertyDevelopmentSaleCheck.Denied(
                PropertyDevelopmentSaleFailureReason.DevelopmentMustBeSoldEvenly);
        }

        if (property.DevelopmentCost <= 0)
        {
            return PropertyDevelopmentSaleCheck.Denied(
                PropertyDevelopmentSaleFailureReason.DevelopmentCostIsNotConfigured);
        }

        return PropertyDevelopmentSaleCheck.Allowed();
    }
}
