using System;

public sealed class UndevelopedPropertyGroupRule
{
    private readonly PropertyGroupCatalog groupCatalog;
    private readonly BoardState boardState;

    public UndevelopedPropertyGroupRule(
        PropertyGroupCatalog groupCatalog,
        BoardState boardState)
    {
        this.groupCatalog = groupCatalog ??
            throw new ArgumentNullException(nameof(groupCatalog));
        this.boardState = boardState ??
            throw new ArgumentNullException(nameof(boardState));
    }

    public bool IsSatisfied(PropertyDefinitionSO property)
    {
        if (property.RentCalculation != RentCalculation.FixedByDevelopment)
        {
            return true;
        }

        foreach (PropertyDefinitionSO groupProperty in
                 groupCatalog.GetProperties(property.Group))
        {
            if (boardState.GetDevelopmentLevel(groupProperty) > 0)
            {
                return false;
            }
        }

        return true;
    }
}
