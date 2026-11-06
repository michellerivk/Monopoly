using System;

public sealed class PropertyOwnershipTransferValidator
{
    private readonly BoardState boardState;
    private readonly UndevelopedPropertyGroupRule undevelopedGroupRule;

    public PropertyOwnershipTransferValidator(
        BoardState boardState,
        UndevelopedPropertyGroupRule undevelopedGroupRule)
    {
        this.boardState = boardState ??
            throw new ArgumentNullException(nameof(boardState));
        this.undevelopedGroupRule = undevelopedGroupRule ??
            throw new ArgumentNullException(nameof(undevelopedGroupRule));
    }

    public PropertyOwnershipTransferCheck Validate(
        PlayerState seller,
        PlayerState recipient,
        PropertyDefinitionSO property)
    {
        if (seller == null)
        {
            throw new ArgumentNullException(nameof(seller));
        }

        if (recipient == null)
        {
            throw new ArgumentNullException(nameof(recipient));
        }

        if (property == null)
        {
            throw new ArgumentNullException(nameof(property));
        }

        if (seller == recipient)
        {
            return PropertyOwnershipTransferCheck.Denied(
                PropertyOwnershipTransferFailureReason.SellerAndRecipientAreTheSame);
        }

        if (boardState.GetOwner(property) != seller)
        {
            return PropertyOwnershipTransferCheck.Denied(
                PropertyOwnershipTransferFailureReason.PropertyIsNotOwnedBySeller);
        }

        if (recipient.IsBankrupt)
        {
            return PropertyOwnershipTransferCheck.Denied(
                PropertyOwnershipTransferFailureReason.RecipientIsBankrupt);
        }

        if (!undevelopedGroupRule.IsSatisfied(property))
        {
            return PropertyOwnershipTransferCheck.Denied(
                PropertyOwnershipTransferFailureReason.ColorGroupHasDevelopment);
        }

        return PropertyOwnershipTransferCheck.Allowed();
    }
}
