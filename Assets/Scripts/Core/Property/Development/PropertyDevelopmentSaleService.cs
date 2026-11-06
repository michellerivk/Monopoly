using System;

public sealed class PropertyDevelopmentSaleService
{
    private readonly BoardState boardState;
    private readonly PropertyDevelopmentSaleValidator validator;

    public PropertyDevelopmentSaleService(BoardState boardState, PropertyDevelopmentSaleValidator validator)
    {
        this.boardState = boardState ??
            throw new ArgumentNullException(nameof(boardState));
        this.validator = validator ??
            throw new ArgumentNullException(nameof(validator));
    }

    public PropertyDevelopmentSaleCheck CanSellDevelopment(PlayerState player,  PropertyDefinitionSO property)
    {
        return validator.Validate(player, property);
    }

    public PropertyDevelopmentSaleCheck TrySellDevelopment(PlayerState player, PropertyDefinitionSO property)
    {
        PropertyDevelopmentSaleCheck check = validator.Validate(player, property);
        if (!check.IsAllowed)
        {
            return check;
        }

        int nextLevel = boardState.GetDevelopmentLevel(property) - 1;
        boardState.SetDevelopmentLevel(property, nextLevel);
        player.AddMoney(GetRefund(property));

        return PropertyDevelopmentSaleCheck.Allowed();
    }

    public int GetRefund(PropertyDefinitionSO property)
    {
        if (property == null)
        {
            throw new ArgumentNullException(nameof(property));
        }

        return property.DevelopmentCost / 2;
    }
}
