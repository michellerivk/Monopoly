using System;
using System.Linq;

public sealed class TradeController : IDisposable
{
    private readonly ITradeView view;
    private readonly TradePresenter presenter;
    private readonly LocalTradeCommandHandler authority;
    private readonly ITradePropertyRules properties;
    private readonly LocalGameSession game;
    private readonly TurnController turns;
    private readonly BoardSpaceResolver resolver;
    private readonly IGameplayModalInput input;
    private readonly Func<bool> canOpenModal;
    private TradeDraft draft;
    private LocalCommandBinding proposerBinding;
    private LocalCommandBinding recipientBinding;
    private Action releaseResult;
    private bool visible;
    private bool handlingCommand;

    internal TradeController(ITradeView view, TradePresenter presenter, LocalTradeCommandHandler authority,
        ITradePropertyRules properties, LocalGameSession game, TurnController turns, BoardSpaceResolver resolver,
        IGameplayModalInput input, Func<bool> canOpenModal)
    {
        this.view = view;
        this.presenter = presenter;
        this.authority = authority;
        this.properties = properties;
        this.game = game;
        this.turns = turns;
        this.resolver = resolver;
        this.input = input;
        this.canOpenModal = canOpenModal;
        view.ActionRequested += HandleAction;
        view.CashChanged += HandleCash;
        view.PropertySelected += HandleProperty;
        turns.OnPhaseChanged += HandlePhase;
        game.TurnStarted += HandleTurn;
        resolver.Payments.DebtChanged += HandleDebt;
        resolver.BoardState.OwnershipChanged += HandleOwnership;
        resolver.BoardState.DevelopmentLevelChanged += HandleDevelopment;
        resolver.BoardState.Mortgages.Changed += HandleMortgage;
        authority.ResultReady += HoldResult;
        view.SetVisible(false);
        RestoreVisibleTrade();
        Refresh();
    }

    private void RestoreVisibleTrade()
    {
        if (turns.LogicalPhase != LogicalTurnPhase.Trading || Offer == null) return;
        PlayerState proposer = authority.Proposer;
        PlayerState recipient = Offer.Offer?.Recipient ?? Partners(proposer).FirstOrDefault();
        if (recipient == null) return;
        draft = new TradeDraft(proposer, recipient);
        if (Offer.Offer is TradeOffer offer)
        {
            draft.OfferedCashText = offer.OfferedCash.ToString(System.Globalization.CultureInfo.InvariantCulture);
            draft.RequestedCashText = offer.RequestedCash.ToString(System.Globalization.CultureInfo.InvariantCulture);
            foreach (PropertyDefinitionSO property in offer.OfferedProperties) draft.Select(property, true, true);
            foreach (PropertyDefinitionSO property in offer.RequestedProperties) draft.Select(property, false, true);
        }
        WatchMoney(true);
        visible = true;
        input.SetBlocked(true, false);
        view.SetVisible(true);
    }

    private ITradeOfferReader Offer => authority.Current;

    private bool IsTradingTurn => !game.IsGameOver && game.CurrentPlayer != null && !game.CurrentPlayer.IsBankrupt &&
        resolver.Payments.CurrentDebt == null &&
        (turns.Phase == TurnPhase.WaitingForRoll || turns.Phase == TurnPhase.WaitingForEndTurn ||
         (visible && turns.Phase == TurnPhase.Trading));

    private PlayerState[] Partners(PlayerState proposer) => game.PawnControllers.Select(pawn => pawn.PlayerState)
        .Where(player => player != proposer && !player.IsBankrupt).ToArray();

    private void HandleAction(TradeAction action)
    {
        if (handlingCommand) return;
        handlingCommand = true;
        try
        {
            if (action == TradeAction.Open) { Open(); return; }
            if (!visible || !IsTradingTurn || game.CurrentPlayer != draft.Proposer) return;
            switch (action)
            {
                case TradeAction.Close: Close(); break;
                case TradeAction.PreviousPartner: ChangePartner(-1); break;
                case TradeAction.NextPartner: ChangePartner(1); break;
                case TradeAction.Propose: Propose(); break;
                case TradeAction.Accept: recipientBinding?.Submit(GameCommandKind.AcceptTrade); break;
                case TradeAction.Decline: recipientBinding?.Submit(GameCommandKind.DeclineTrade); break;
                case TradeAction.Edit: proposerBinding?.Submit(GameCommandKind.EditTrade); break;
            }
        }
        finally { handlingCommand = false; Refresh(); }
    }

    private void Open()
    {
        if (visible || !IsTradingTurn || !canOpenModal()) return;
        PlayerState[] partners = Partners(game.CurrentPlayer);
        if (partners.Length == 0) return;
        draft = new TradeDraft(game.CurrentPlayer, partners[0]);
        WatchMoney(true);
        visible = true;
        if (turns.DisplayedTurnBinding?.Submit(GameCommandKind.OpenTrade).IsAccepted != true)
        {
            Hide();
            return;
        }
        input.SetBlocked(true, false);
        view.SetVisible(true);
    }

    private void Propose()
    {
        if (!draft.CreateOffer(out TradeOffer offer).IsAllowed) return;

        LocalCommandCatalog catalog = game.CommandInput.Catalog;
        TradeCommandTerms terms = new(offer.Recipient.PlayerId, offer.OfferedCash, offer.RequestedCash,
            offer.OfferedProperties.Select(catalog.IndexOf), offer.RequestedProperties.Select(catalog.IndexOf));
        proposerBinding?.Submit(GameCommandKind.ProposeTrade, trade: terms);
    }

    private void ChangePartner(int direction)
    {
        if (Offer?.Stage != TradeStage.Draft) return;
        PlayerState[] partners = Partners(draft.Proposer);
        if (partners.Length == 0) { Close(); return; }
        int index = Array.IndexOf(partners, draft.Recipient);
        WatchMoney(false);
        draft.SetRecipient(partners[(index + direction + partners.Length) % partners.Length]);
        WatchMoney(true);
    }

    private void HandleCash(bool proposerSide, string text)
    {
        if (!visible || handlingCommand || Offer?.Stage != TradeStage.Draft) return;
        if (proposerSide) draft.OfferedCashText = text;
        else draft.RequestedCashText = text;
        Refresh();
    }

    private void HandleProperty(PropertyDefinitionSO property, bool proposerSide, bool selected)
    {
        if (!visible || handlingCommand || Offer?.Stage != TradeStage.Draft) return;
        PlayerState owner = proposerSide ? draft.Proposer : draft.Recipient;
        PlayerState recipient = proposerSide ? draft.Recipient : draft.Proposer;
        if (!selected || properties.CanTransfer(owner, recipient, property).IsAllowed)
            draft.Select(property, proposerSide, selected);
        Refresh();
    }

    private void HandlePhase(TurnPhase phase)
    {
        if (visible && !IsTradingTurn) Hide();
        Refresh();
    }
    private void HandleTurn(PlayerState player)
    {
        if (visible && player != draft.Proposer) Hide();
        Refresh();
    }
    private void HandleDebt() { if (visible && resolver.Payments.CurrentDebt != null) Hide(); Refresh(); }
    private void HandleOwnership(PropertyDefinitionSO property, PlayerState owner)
    {
        if (draft != null)
        {
            if (owner != draft.Proposer) draft.Select(property, true, false);
            if (owner != draft.Recipient) draft.Select(property, false, false);
        }
        Refresh();
    }
    private void HandleDevelopment(PropertyDefinitionSO property, int level) => Refresh();
    private void HandleMortgage(PropertyDefinitionSO property, bool mortgaged) => Refresh();
    private void WatchMoney(bool watch)
    {
        if (draft == null) return;
        if (watch) { draft.Proposer.OnMoneyChanged += Refresh; draft.Recipient.OnMoneyChanged += Refresh; }
        else { draft.Proposer.OnMoneyChanged -= Refresh; draft.Recipient.OnMoneyChanged -= Refresh; }
    }
    private void Refresh()
    {
        RefreshAvailability();
        if (!visible || handlingCommand || Offer == null) return;

        proposerBinding = game.CommandInput.Bind(authority.Proposer, authority.DecisionId);
        recipientBinding = Offer.Stage == TradeStage.Review
            ? game.CommandInput.Bind(Offer.Offer.Recipient, authority.DecisionId)
            : null;
        view.Render(presenter.Present(draft, Offer, Partners(draft.Proposer).Length));
    }
    public void RefreshAvailability() => view.SetEntryInteractable(!visible && IsTradingTurn && canOpenModal());

    private void HoldResult()
    {
        if (visible) releaseResult = turns.Presentation.HoldAfterQueuedCues();
    }

    private void Close()
    {
        if (Offer?.Stage is TradeStage.Accepted or TradeStage.Declined ||
            proposerBinding?.Submit(GameCommandKind.CancelTrade).IsAccepted == true)
            Hide();
    }

    private void Hide()
    {
        WatchMoney(false);
        visible = false;
        draft = null;
        proposerBinding = null;
        recipientBinding = null;
        view.SetVisible(false);
        input.SetBlocked(false, game.IsGameOver);
        Action release = releaseResult;
        releaseResult = null;
        release?.Invoke();
    }
    public void Dispose()
    {
        WatchMoney(false);
        view.ActionRequested -= HandleAction;
        view.CashChanged -= HandleCash;
        view.PropertySelected -= HandleProperty;
        turns.OnPhaseChanged -= HandlePhase;
        game.TurnStarted -= HandleTurn;
        resolver.Payments.DebtChanged -= HandleDebt;
        resolver.BoardState.OwnershipChanged -= HandleOwnership;
        resolver.BoardState.DevelopmentLevelChanged -= HandleDevelopment;
        resolver.BoardState.Mortgages.Changed -= HandleMortgage;
        authority.ResultReady -= HoldResult;
    }
}
