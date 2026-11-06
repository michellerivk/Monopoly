using System;

public sealed class PropertySaleService
{
    private readonly PropertyOwnershipTransferService transferService;
    private readonly PropertySaleValidator validator;

    public PropertySaleService(PropertyOwnershipTransferService transferService, PropertySaleValidator validator)
    {
        this.transferService = transferService ??
            throw new ArgumentNullException(nameof(transferService));
        this.validator = validator ??
            throw new ArgumentNullException(nameof(validator));
    }

    public PropertySaleCheck CanSell(PlayerState seller, PlayerState buyer, PropertyDefinitionSO property, int price)
    {
        return validator.Validate(seller, buyer, property, price);
    }

    public PropertySaleCheck TrySell(PlayerState seller, PlayerState buyer, PropertyDefinitionSO property, int price)
    {
        PropertySaleCheck check =
            validator.Validate(seller, buyer, property, price);
        if (!check.IsAllowed)
        {
            return check;
        }

        if (!buyer.TrySpendMoney(price))
        {
            return PropertySaleCheck.Denied(
                PropertySaleFailureReason.BuyerCannotAffordPrice);
        }

        PropertyOwnershipTransferCheck transferCheck =
            transferService.TryTransfer(seller, buyer, property);
        if (!transferCheck.IsAllowed)
        {
            buyer.AddMoney(price);
            return PropertySaleCheck.Denied(
                PropertySaleFailureReason.OwnershipTransferNotAllowed,
                transferCheck.FailureReason);
        }

        seller.AddMoney(price);
        return PropertySaleCheck.Allowed();
    }
}
