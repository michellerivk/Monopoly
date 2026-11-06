using System;

public static class PropertySaleServiceFactory
{
    public static PropertySaleService Create(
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

        PropertyOwnershipTransferService transferService =
            PropertyOwnershipTransferServiceFactory.Create(
                boardDefinition,
                boardState);
        PropertySaleValidator validator =
            new PropertySaleValidator(transferService);

        return new PropertySaleService(transferService, validator);
    }
}
