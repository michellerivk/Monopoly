using System;

public sealed class PropertyDevelopmentValidator
{
    public const int HotelDevelopmentLevel = 5;

    private readonly BoardState boardState;
    private readonly CompletePropertyGroupOwnershipRule completeGroupRule;
    private readonly EvenPropertyDevelopmentRule evenDevelopmentRule;

    public PropertyDevelopmentValidator(BoardState boardState, CompletePropertyGroupOwnershipRule completeGroupRule, EvenPropertyDevelopmentRule evenDevelopmentRule)
    {
        this.boardState = boardState ??
            throw new ArgumentNullException(nameof(boardState));
        this.completeGroupRule = completeGroupRule ??
            throw new ArgumentNullException(nameof(completeGroupRule));
        this.evenDevelopmentRule = evenDevelopmentRule ??
            throw new ArgumentNullException(nameof(evenDevelopmentRule));
    }

    public PropertyDevelopmentCheck Validate(PlayerState player, PropertyDefinitionSO property)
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
            return PropertyDevelopmentCheck.Denied(
                PropertyDevelopmentFailureReason.PlayerIsBankrupt);
        }

        if (property.SpaceType != BoardSpaceType.Property ||
            property.RentCalculation != RentCalculation.FixedByDevelopment)
        {
            return PropertyDevelopmentCheck.Denied(
                PropertyDevelopmentFailureReason.PropertyIsNotAStreet);
        }

        if (boardState.GetOwner(property) != player)
        {
            return PropertyDevelopmentCheck.Denied(
                PropertyDevelopmentFailureReason.PropertyIsNotOwnedByPlayer);
        }

        if (boardState.GetDevelopmentLevel(property) >= HotelDevelopmentLevel)
        {
            return PropertyDevelopmentCheck.Denied(
                PropertyDevelopmentFailureReason.PropertyAlreadyHasHotel);
        }

        if (!completeGroupRule.IsSatisfied(player, property))
        {
            return PropertyDevelopmentCheck.Denied(
                PropertyDevelopmentFailureReason.CompleteColorGroupIsNotOwned);
        }

        if (!evenDevelopmentRule.IsSatisfied(property))
        {
            return PropertyDevelopmentCheck.Denied(
                PropertyDevelopmentFailureReason.DevelopmentMustBeEven);
        }

        foreach (PropertyDefinitionSO member in player.OwnedProperties)
        {
            if (member.Group == property.Group && boardState.Mortgages.IsMortgaged(member))
                return PropertyDevelopmentCheck.Denied(PropertyDevelopmentFailureReason.ColorGroupIsMortgaged);
        }

        if (property.DevelopmentCost <= 0)
        {
            return PropertyDevelopmentCheck.Denied(
                PropertyDevelopmentFailureReason.DevelopmentCostIsNotConfigured);
        }

        if (player.Money < property.DevelopmentCost)
        {
            return PropertyDevelopmentCheck.Denied(
                PropertyDevelopmentFailureReason.InsufficientFunds);
        }

        return PropertyDevelopmentCheck.Allowed();
    }
}
