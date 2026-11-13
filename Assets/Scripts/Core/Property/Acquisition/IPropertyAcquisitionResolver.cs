using System;

public interface IPropertyAcquisitionResolver
{
    event Action<PlayerState, PropertyDefinitionSO, Action<bool>> PurchaseOffered;
    event Action<PlayerState, PropertyDefinitionSO> PropertyPurchased;
    event Action<PlayerState, PropertyDefinitionSO, Action> AuctionRequested;

    void Resolve(PlayerState player, PropertyDefinitionSO property, Action completed);
}
