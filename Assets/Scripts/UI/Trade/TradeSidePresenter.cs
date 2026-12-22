using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

/// <summary>Prepares what one player gives: cash and properties.</summary>
public sealed class TradeSidePresenter
{
    private readonly ITradePropertyRules rules;
    private readonly IMortgageStateReader mortgages;
    private readonly IPlayerColorProvider colors;

    public TradeSidePresenter(ITradePropertyRules rules, IMortgageStateReader mortgages, IPlayerColorProvider colors)
    {
        this.rules = rules ?? throw new ArgumentNullException(nameof(rules));
        this.mortgages = mortgages ?? throw new ArgumentNullException(nameof(mortgages));
        this.colors = colors ?? throw new ArgumentNullException(nameof(colors));
    }

    public TradeSideModel Present(TradeDraft draft, TradeOffer offer, bool proposerSide, bool editing)
    {
        PlayerState owner = proposerSide ? draft.Proposer : draft.Recipient;
        TradeSideModel side = new()
        {
            Title = $"{owner.DisplayName} gives",
            PlayerColor = colors.GetColor(owner)
        };
        if (editing) ShowChoices(side, draft, owner, proposerSide);
        else ShowOffer(side, offer, proposerSide);
        return side;
    }

    private void ShowChoices(TradeSideModel side, TradeDraft draft, PlayerState owner, bool proposerSide)
    {
        PlayerState recipient = proposerSide ? draft.Recipient : draft.Proposer;
        side.CashText = proposerSide ? draft.OfferedCashText : draft.RequestedCashText;
        side.BalanceText = $"of {MoneyText.Format(owner.Money)}";
        side.EmptyText = "No properties yet";
        foreach (PropertyDefinitionSO property in Sorted(owner.OwnedProperties))
        {
            TradeCheck check = rules.CanTransfer(owner, recipient, property);
            bool selected = draft.IsSelected(property, proposerSide);
            side.Properties.Add(new TradePropertyOptionModel(property)
            {
                Selected = selected,
                Interactable = check.IsAllowed || selected,
                IsUnavailable = !check.IsAllowed && !selected,
                Note = check.IsAllowed ? Describe(property) : check.Message,
                HasWarning = !check.IsAllowed || mortgages.IsMortgaged(property)
            });
        }

        int chosen = side.Properties.Count(property => property.Selected);
        side.ChosenText = side.Properties.Count == 0 ? string.Empty : chosen == 0 ? "none chosen" : $"{chosen} chosen";
    }

    private void ShowOffer(TradeSideModel side, TradeOffer offer, bool proposerSide)
    {
        int cash = proposerSide ? offer.OfferedCash : offer.RequestedCash;
        side.CashText = cash.ToString(CultureInfo.InvariantCulture);
        side.CashAmount = MoneyText.Format(cash);
        side.EmptyText = "No properties";
        foreach (PropertyDefinitionSO property in Sorted(proposerSide ? offer.OfferedProperties : offer.RequestedProperties))
        {
            side.Properties.Add(new TradePropertyOptionModel(property)
            {
                Selected = true,
                Note = Describe(property),
                HasWarning = mortgages.IsMortgaged(property)
            });
        }
    }

    private string Describe(PropertyDefinitionSO property)
    {
        if (mortgages.IsMortgaged(property))
            return $"Mortgaged · {MoneyText.Format(MortgageRepaymentCost.Calculate(property.MortgageValue))} to pay back";

        string place = string.IsNullOrWhiteSpace(property.CityName) ? property.Group.ToString() : property.CityName;
        return $"{place} · price {MoneyText.Format(property.PurchasePrice)}";
    }

    private static IEnumerable<PropertyDefinitionSO> Sorted(IEnumerable<PropertyDefinitionSO> properties) =>
        properties.OrderBy(property => property.Group).ThenBy(property => property.DisplayName);
}
