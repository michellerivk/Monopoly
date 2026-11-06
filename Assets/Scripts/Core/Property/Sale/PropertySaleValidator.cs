using System;

public sealed class PropertySaleValidator
{
    private readonly PropertyOwnershipTransferService transferService;

    public PropertySaleValidator(PropertyOwnershipTransferService transferService)
    {
        this.transferService = transferService ??
            throw new ArgumentNullException(nameof(transferService));
    }

    public PropertySaleCheck Validate(
        PlayerState seller,
        PlayerState buyer,
        PropertyDefinitionSO property,
        int price)
    {
        if (seller == null)
        {
            throw new ArgumentNullException(nameof(seller));
        }

        if (buyer == null)
        {
            throw new ArgumentNullException(nameof(buyer));
        }

        if (property == null)
        {
            throw new ArgumentNullException(nameof(property));
        }

        if (seller.IsBankrupt)
        {
            return PropertySaleCheck.Denied(
                PropertySaleFailureReason.SellerIsBankrupt);
        }

        if (price < 0)
        {
            return PropertySaleCheck.Denied(
                PropertySaleFailureReason.PriceIsNegative);
        }

        if (buyer.Money < price)
        {
            return PropertySaleCheck.Denied(
                PropertySaleFailureReason.BuyerCannotAffordPrice);
        }

        if (seller.Money > int.MaxValue - price)
        {
            return PropertySaleCheck.Denied(
                PropertySaleFailureReason.SellerCannotReceivePrice);
        }

        PropertyOwnershipTransferCheck transferCheck =
            transferService.CanTransfer(seller, buyer, property);
        if (!transferCheck.IsAllowed)
        {
            return PropertySaleCheck.Denied(
                PropertySaleFailureReason.OwnershipTransferNotAllowed,
                transferCheck.FailureReason);
        }

        return PropertySaleCheck.Allowed();
    }
}
