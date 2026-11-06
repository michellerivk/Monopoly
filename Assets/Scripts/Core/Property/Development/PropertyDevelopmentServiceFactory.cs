using System;

public static class PropertyDevelopmentServiceFactory
{
    public static PropertyDevelopmentService Create(BoardDefinitionSO boardDefinition, BoardState boardState)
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
        CompletePropertyGroupOwnershipRule completeGroupRule = new(groupCatalog, boardState);
        EvenPropertyDevelopmentRule evenDevelopmentRule = new(groupCatalog, boardState);
        PropertyDevelopmentValidator validator = new(boardState, completeGroupRule, evenDevelopmentRule);

        return new PropertyDevelopmentService(boardState, validator);
    }
}
