using System;

public static class PropertyOwnershipTransferServiceFactory
{
    public static PropertyOwnershipTransferService Create(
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
        UndevelopedPropertyGroupRule undevelopedGroupRule =
            new(groupCatalog, boardState);
        PropertyOwnershipTransferValidator validator =
            new(boardState, undevelopedGroupRule);

        return new PropertyOwnershipTransferService(boardState, validator);
    }
}
