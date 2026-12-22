using System;

public static class PropertyRentCalculatorFactory
{
    public static PropertyRentCalculator Create(BoardDefinitionSO boardDefinition, BoardState boardState)
    {
        if (boardDefinition == null) throw new ArgumentNullException(nameof(boardDefinition));
        if (boardState == null) throw new ArgumentNullException(nameof(boardState));

        return new PropertyRentCalculator(boardState,
            new CompletePropertyGroupOwnershipRule(new PropertyGroupCatalog(boardDefinition), boardState));
    }
}
