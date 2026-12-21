using System.Collections.Generic;
using System.Globalization;
using System.Linq;

public sealed class TradePresenter
{
    private readonly ITradeService trades;
    private readonly ITradePropertyRules properties;
    private readonly IMortgageStateReader mortgages;
    public TradePresenter(ITradeService trades, ITradePropertyRules properties, IMortgageStateReader mortgages)
    {
        this.trades = trades;
        this.properties = properties;
        this.mortgages = mortgages;
    }

    // In a local game one screen belongs to both sides, so everything is allowed there.
    public TradeModel Present(TradeDraft draft, ITradeOfferReader session, int partnerCount,
        bool canEdit = true, bool canAnswer = true)
    {
        bool editing = session.Stage == TradeStage.Draft;
        TradeCheck input = draft.CreateOffer(out TradeOffer draftOffer);
        TradeOffer offer = editing ? draftOffer : session.Offer;
        TradeCheck check = input.IsAllowed || !editing ? trades.Validate(offer) : input;
        TradeModel model = new()
        {
            Stage = session.Stage,
            Heading = session.Stage switch
            {
                TradeStage.Draft => $"CREATE TRADE — {draft.Proposer.DisplayName}",
                TradeStage.Review => $"REVIEW OFFER — {draft.Recipient.DisplayName}",
                TradeStage.Accepted => "TRADE COMPLETED",
                _ => "OFFER DECLINED"
            },
            PartnerText = $"Trade with {draft.Recipient.DisplayName}",
            CanChangePartner = editing && partnerCount > 1,
            CanPropose = editing && check.IsAllowed,
            CanAccept = session.Stage == TradeStage.Review && check.IsAllowed,
            CanAnswer = canAnswer,
            CanEdit = canEdit,
            Status = session.Stage switch
            {
                TradeStage.Accepted => "Cash and properties have been exchanged. Mortgages stay with their properties.",
                TradeStage.Declined => "The offer was declined. Cash and properties have not changed.",
                TradeStage.Review when !canAnswer => $"Waiting for {draft.Recipient.DisplayName} to answer.",
                TradeStage.Review when check.IsAllowed && !canEdit => "Review both sides, then accept or decline.",
                TradeStage.Review when check.IsAllowed =>
                    $"Pass the controls to {draft.Recipient.DisplayName}. Review both sides, then accept or decline.",
                _ => check.IsAllowed ? "Ready to send. Nothing changes until the other player accepts." : check.Message
            }
        };
        model.Offered = PresentSide(draft, offer, true, editing);
        model.Requested = PresentSide(draft, offer, false, editing);
        return model;
    }

    private TradeSideModel PresentSide(TradeDraft draft, TradeOffer offer, bool proposerSide, bool editing)
    {
        PlayerState owner = proposerSide ? draft.Proposer : draft.Recipient;
        PlayerState recipient = proposerSide ? draft.Recipient : draft.Proposer;
        TradeSideModel side = new()
        {
            PlayerName = owner.DisplayName,
            CashText = editing ? proposerSide ? draft.OfferedCashText : draft.RequestedCashText :
                (proposerSide ? offer.OfferedCash : offer.RequestedCash).ToString(CultureInfo.InvariantCulture),
            BalanceText = $"Available cash: ${owner.Money:N0}"
        };
        IEnumerable<PropertyDefinitionSO> list = editing ? owner.OwnedProperties :
            proposerSide ? offer.OfferedProperties : offer.RequestedProperties;
        foreach (PropertyDefinitionSO property in list.OrderBy(property => property.Group).ThenBy(property => property.DisplayName))
        {
            TradeCheck check = properties.CanTransfer(owner, recipient, property);
            bool selected = !editing || draft.IsSelected(property, proposerSide);
            string mortgage = mortgages.IsMortgaged(property)
                ? $"MORTGAGED | Repay ${MortgageRepaymentCost.Calculate(property.MortgageValue)}" : "Unmortgaged";
            string note = editing && !check.IsAllowed ? check.Message : mortgage;
            side.Properties.Add(new TradePropertyOptionModel(property, $"{property.DisplayName}\n{note}",
                selected, editing && (check.IsAllowed || selected)));
        }
        return side;
    }
}
