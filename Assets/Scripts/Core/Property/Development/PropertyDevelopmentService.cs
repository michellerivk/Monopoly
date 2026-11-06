using System;

public sealed class PropertyDevelopmentService
{
    private readonly BoardState boardState;
    private readonly PropertyDevelopmentValidator validator;

    public PropertyDevelopmentService(BoardState boardState, PropertyDevelopmentValidator validator)
    {
        this.boardState = boardState ??
            throw new ArgumentNullException(nameof(boardState));
        this.validator = validator ??
            throw new ArgumentNullException(nameof(validator));
    }

    public PropertyDevelopmentCheck CanBuyDevelopment(PlayerState player, PropertyDefinitionSO property)
    {
        return validator.Validate(player, property);
    }

    public PropertyDevelopmentCheck TryBuyDevelopment(PlayerState player, PropertyDefinitionSO property)
    {
        PropertyDevelopmentCheck check = validator.Validate(player, property);
        if (!check.IsAllowed)
        {
            return check;
        }

        if (!player.TrySpendMoney(property.DevelopmentCost))
        {
            return PropertyDevelopmentCheck.Denied(PropertyDevelopmentFailureReason.InsufficientFunds);
        }

        int nextLevel = boardState.GetDevelopmentLevel(property) + 1;
        boardState.SetDevelopmentLevel(property, nextLevel);

        return PropertyDevelopmentCheck.Allowed();
    }
}
