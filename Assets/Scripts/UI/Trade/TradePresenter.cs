using System;

public sealed class TradePresenter
{
    private readonly ITradeService trades;
    private readonly TradeSidePresenter sides;

    public TradePresenter(ITradeService trades, TradeSidePresenter sides)
    {
        this.trades = trades ?? throw new ArgumentNullException(nameof(trades));
        this.sides = sides ?? throw new ArgumentNullException(nameof(sides));
    }

    // In a local game one screen belongs to both sides, so everything is allowed there.
    public TradeModel Present(TradeDraft draft, ITradeOfferReader session, int partnerCount,
        bool canEdit = true, bool canAnswer = true)
    {
        bool editing = session.Stage == TradeStage.Draft;
        TradeCheck input = draft.CreateOffer(out TradeOffer draftOffer);
        TradeOffer offer = editing ? draftOffer : session.Offer;
        TradeCheck check = input.IsAllowed || !editing ? trades.Validate(offer) : input;
        bool isOpen = session.Stage is TradeStage.Draft or TradeStage.Review;
        return new TradeModel
        {
            Stage = session.Stage,
            Heading = Heading(session.Stage),
            Summary = TradeSummaryText.Describe(offer),
            Status = Status(session.Stage, check, draft.Recipient.DisplayName, canEdit, canAnswer),
            // An offer that nobody has filled in yet is not a mistake.
            HasProblem = isOpen && !check.IsAllowed && !(input.IsAllowed && TradeSummaryText.IsEmpty(offer)),
            CanChangePartner = editing && partnerCount > 1,
            CanPropose = editing && check.IsAllowed,
            CanAccept = session.Stage == TradeStage.Review && check.IsAllowed,
            CanAnswer = canAnswer,
            CanEdit = canEdit,
            Offered = sides.Present(draft, offer, true, editing),
            Requested = sides.Present(draft, offer, false, editing)
        };
    }

    private static string Heading(TradeStage stage) => stage switch
    {
        TradeStage.Draft => "TRADE",
        TradeStage.Review => "TRADE OFFER",
        TradeStage.Accepted => "TRADE COMPLETED",
        _ => "OFFER DECLINED"
    };

    private static string Status(TradeStage stage, TradeCheck check, string recipient, bool canEdit, bool canAnswer) => stage switch
    {
        TradeStage.Accepted => "The cash and the properties have changed hands.",
        TradeStage.Declined => "The offer was declined. Nothing has changed.",
        _ when !check.IsAllowed => check.Message,
        TradeStage.Draft => $"Nothing changes until {recipient} accepts.",
        _ when !canAnswer => $"Waiting for {recipient} to answer.",
        _ when canEdit => $"Pass the controls to {recipient}. Do you accept this trade?",
        _ => $"{recipient}, do you accept this trade?"
    };
}
