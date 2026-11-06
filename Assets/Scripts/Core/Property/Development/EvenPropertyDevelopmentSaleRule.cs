using System;

public sealed class EvenPropertyDevelopmentSaleRule
{
    private readonly PropertyGroupCatalog groupCatalog;
    private readonly BoardState boardState;

    public EvenPropertyDevelopmentSaleRule(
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
        int propertyLevel = boardState.GetDevelopmentLevel(property);

        foreach (PropertyDefinitionSO groupProperty in
                 groupCatalog.GetProperties(property.Group))
        {
            if (boardState.GetDevelopmentLevel(groupProperty) > propertyLevel)
            {
                return false;
            }
        }

        return true;
    }
}
