using System;

public static class PropertyDevelopmentSaleServiceFactory
{
    public static PropertyDevelopmentSaleService Create(
        BoardDefinitionSO boardDefinition,
        BoardState boardState)
    {
        if (boardDefinition == null)
        {
            throw new ArgumentNullException(nameof(boardDefinition));
        }

        if (boardState == null)
        {
            throw new ArgumentNullException(nameof(boardState));
        }

        PropertyGroupCatalog groupCatalog = new(boardDefinition);
        EvenPropertyDevelopmentSaleRule evenSaleRule =
            new(groupCatalog, boardState);
        PropertyDevelopmentSaleValidator validator =
            new(boardState, evenSaleRule);

        return new PropertyDevelopmentSaleService(boardState, validator);
    }
}
