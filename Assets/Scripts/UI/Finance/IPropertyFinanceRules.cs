internal interface IPropertyFinanceRules
{
    bool CanMortgage(PlayerState player, PropertyDefinitionSO property);
    bool CanUnmortgage(PlayerState player, PropertyDefinitionSO property);
    bool CanSellDevelopment(PlayerState player, PropertyDefinitionSO property);
    int GetSaleRefund(PropertyDefinitionSO property);
}
