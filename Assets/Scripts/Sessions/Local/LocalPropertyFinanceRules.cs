internal sealed class LocalPropertyFinanceRules : IPropertyFinanceRules
{
    private readonly MortgageService mortgages;
    private readonly PropertyDevelopmentSaleService sales;

    public LocalPropertyFinanceRules(MortgageService mortgages, PropertyDevelopmentSaleService sales)
    {
        this.mortgages = mortgages;
        this.sales = sales;
    }

    public bool CanMortgage(PlayerState player, PropertyDefinitionSO property) =>
        mortgages.CanMortgage(player, property);

    public bool CanUnmortgage(PlayerState player, PropertyDefinitionSO property) =>
        mortgages.CanUnmortgage(player, property);

    public bool CanSellDevelopment(PlayerState player, PropertyDefinitionSO property) =>
        sales.CanSellDevelopment(player, property).IsAllowed;

    public int GetSaleRefund(PropertyDefinitionSO property) => sales.GetRefund(property);
}
