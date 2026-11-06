using System;

public sealed class PropertyOwnershipTransferService
{
    private readonly BoardState boardState;
    private readonly PropertyOwnershipTransferValidator validator;

    public PropertyOwnershipTransferService(
        BoardState boardState,
        PropertyOwnershipTransferValidator validator)
    {
        this.boardState = boardState ??
            throw new ArgumentNullException(nameof(boardState));
        this.validator = validator ??
            throw new ArgumentNullException(nameof(validator));
    }

    public PropertyOwnershipTransferCheck CanTransfer(
        PlayerState seller,
        PlayerState recipient,
        PropertyDefinitionSO property)
    {
        return validator.Validate(seller, recipient, property);
    }

    public PropertyOwnershipTransferCheck TryTransfer(
        PlayerState seller,
        PlayerState recipient,
        PropertyDefinitionSO property)
    {
        PropertyOwnershipTransferCheck check =
            validator.Validate(seller, recipient, property);
        if (!check.IsAllowed)
        {
            return check;
        }

        if (!boardState.TryTransferOwner(property, seller, recipient))
        {
            return PropertyOwnershipTransferCheck.Denied(
                PropertyOwnershipTransferFailureReason.PropertyIsNotOwnedBySeller);
        }

        return PropertyOwnershipTransferCheck.Allowed();
    }
}
