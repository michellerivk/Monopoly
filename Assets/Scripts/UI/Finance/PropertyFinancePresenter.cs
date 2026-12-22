using System;

public sealed class PropertyFinancePresenter
{
    private readonly IPropertyDevelopmentReader development;
    private readonly IMortgageStateReader mortgages;
    private readonly IPropertyFinanceRules rules;
    private readonly IRequiredPaymentReader payments;

    internal PropertyFinancePresenter(IPropertyDevelopmentReader development, IMortgageStateReader mortgages,
        IPropertyFinanceRules rules, IRequiredPaymentReader payments)
    {
        this.development = development;
        this.mortgages = mortgages;
        this.rules = rules;
        this.payments = payments;
    }

    public PropertyFinanceModel Present(PlayerState player, PropertyDefinitionSO property)
    {
        PaymentRequest debt = payments.CurrentDebt?.Payment;
        PropertyFinanceModel model = new()
        {
            Heading = debt == null ? "MANAGE PROPERTY" : "RESOLVE DEBT",
            Summary = debt == null ? $"{player.DisplayName}  |  Cash: ${player.Money}" :
                $"{player.DisplayName} owes ${debt.Amount} to {debt.Creditor?.DisplayName ?? "the bank"} ({debt.Reason})\n" +
                $"Cash: ${player.Money}  |  Still needed: ${Math.Max(0, debt.Amount - player.Money)}",
            IsDebt = debt != null,
            Property = "No properties owned.",
            Status = debt == null ? "Mortgage property for cash; repay principal plus 10% to lift a mortgage." :
                payments.CanPay ? "You can now pay the debt and continue." :
                payments.CanDeclareBankruptcy ? "Your assets cannot cover this debt. You may declare bankruptcy." :
                "Sell buildings evenly, then mortgage properties to raise the amount owed."
        };
        foreach (FinanceAction action in Enum.GetValues(typeof(FinanceAction))) model.Enabled[action] = false;
        model.Enabled[FinanceAction.Close] = debt == null;
        model.Enabled[FinanceAction.PayDebt] = payments.CanPay;
        model.Enabled[FinanceAction.DeclareBankruptcy] = payments.CanDeclareBankruptcy;
        model.Enabled[FinanceAction.Previous] = model.Enabled[FinanceAction.Next] = player.OwnedProperties.Count > 1;
        if (property == null) return model;
        bool mortgaged = mortgages.IsMortgaged(property);
        int level = development.GetDevelopmentLevel(property);
        model.Property = $"{property.DisplayName}  ({player.OwnedProperties.Count} owned)\n" +
            (mortgaged ? "MORTGAGED - no rent" : "Unmortgaged") +
            $"  |  Buildings: {(level == 5 ? "1 hotel" : level + " houses")}\n" +
            $"Mortgage: +${property.MortgageValue}  |  Repay: ${MortgageRepaymentCost.Calculate(property.MortgageValue)}\n" +
            $"Sell one building level: +${rules.GetSaleRefund(property)}";
        model.Enabled[FinanceAction.Mortgage] = rules.CanMortgage(player, property);
        model.Enabled[FinanceAction.Unmortgage] = debt == null && rules.CanUnmortgage(player, property);
        model.Enabled[FinanceAction.SellBuilding] = rules.CanSellDevelopment(player, property);
        if (!mortgaged && !model.Enabled[FinanceAction.Mortgage] && level > 0)
            model.Status += "\nRemove every building in the color group before mortgaging.";
        return model;
    }
}
