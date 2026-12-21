using System;
using System.Linq;

public sealed class TradeController : IDisposable
{
    private readonly ITradeView view;
    private readonly TradePresenter presenter;
    private readonly ITradeDecisionView trade;
    private readonly ITradePropertyRules properties;
    private readonly ILocalMatchView game;
    private readonly ITurnPresentationState turns;
    private readonly IRequiredPaymentReader payments;
    private readonly IBoardChangeReader board;
    private readonly IGameplayPresentationQueue presentation;
    private readonly IGameplayModalInput input;
    private readonly Func<bool> canOpenModal;
    private readonly ResultCountdown resultCountdown;
    private TradeDraft draft;
    private IGameCommandBinding proposerBinding;
    private IGameCommandBinding recipientBinding;
    private Action releaseResult;
    private bool visible;
    private bool handlingCommand;

    internal TradeController(ITradeView view, TradePresenter presenter, ITradeDecisionView trade,
        ITradePropertyRules properties, ILocalMatchView game, ITurnPresentationState turns,
        IRequiredPaymentReader payments, IBoardChangeReader board, IGameplayPresentationQueue presentation,
        IGameplayModalInput input, Func<bool> canOpenModal, ResultCountdown resultCountdown = null)
    {
        this.view = view;
        this.presenter = presenter;
        this.trade = trade;
        this.properties = properties;
        this.game = game;
        this.turns = turns;
        this.payments = payments;
        this.board = board;
        this.presentation = presentation;
        this.input = input;
        this.canOpenModal = canOpenModal;
        this.resultCountdown = resultCountdown;
        view.ActionRequested += HandleAction;
        view.CashChanged += HandleCash;
        view.PropertySelected += HandleProperty;
        turns.OnPhaseChanged += HandlePhase;
        game.TurnStarted += HandleTurn;
        payments.DebtChanged += HandleDebt;
        board.OwnershipChanged += HandleOwnership;
        board.DevelopmentLevelChanged += HandleDevelopment;
        board.MortgageChanged += HandleMortgage;
        trade.ResultReady += HoldResult;
        trade.Restored += QueueCurrentTrade;
        view.SetVisible(false);
        ShowCurrentTrade();
    }

    private void QueueCurrentTrade() => presentation.Show(ShowCurrentTrade);

    private void ShowCurrentTrade()
    {
        if (!trade.IsTrading || Offer == null || IsWrittenElsewhere)
        {
            if (visible) Hide();
        }
        // An offer that is still being written lives only in this panel, so it is kept.
        else if (!visible || draft.Proposer != trade.Proposer || Offer.Stage != TradeStage.Draft) LoadCurrentTrade();
        Refresh();
    }

    private void LoadCurrentTrade()
    {
        PlayerState proposer = trade.Proposer;
        PlayerState recipient = Offer.Offer?.Recipient ?? Partners(proposer).FirstOrDefault();
        if (recipient == null) return;
        WatchMoney(false);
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

    private ITradeOfferReader Offer => trade.Current;

    // Online, the others see an offer once it has been sent.
    private bool IsWrittenElsewhere => Offer.Stage == TradeStage.Draft && trade.BindProposer() == null;

    private bool IsTradingTurn => !game.IsGameOver && game.CurrentPlayer != null && !game.CurrentPlayer.IsBankrupt &&
        payments.CurrentDebt == null &&
        (turns.Phase == TurnPhase.WaitingForRoll || turns.Phase == TurnPhase.WaitingForEndTurn ||
         (visible && turns.Phase == TurnPhase.Trading));

    private PlayerState[] Partners(PlayerState proposer) => game.PlayersInSeatOrder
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
        if (visible || !IsTradingTurn || !canOpenModal() || Partners(game.CurrentPlayer).Length == 0) return;

        turns.DisplayedTurnBinding?.Submit(GameCommandKind.OpenTrade, completed: _ => ShowCurrentTrade());
    }

    private void Propose()
    {
        if (!draft.CreateOffer(out TradeOffer offer).IsAllowed) return;

        proposerBinding?.Submit(GameCommandKind.ProposeTrade, trade: trade.CreateTerms(offer));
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
    private void HandleDebt() { if (visible && payments.CurrentDebt != null) Hide(); Refresh(); }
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

        proposerBinding = trade.BindProposer();
        recipientBinding = trade.BindRecipient();
        view.Render(presenter.Present(draft, Offer, Partners(draft.Proposer).Length,
            proposerBinding != null, recipientBinding != null));
    }

    public void Tick(float now)
    {
        RefreshAvailability();
        if (resultCountdown?.HasEnded(now) == true) Hide();
    }

    private void RefreshAvailability() => view.SetEntryInteractable(!visible && IsTradingTurn &&
        turns.DisplayedTurnBinding != null && canOpenModal());

    private void HoldResult()
    {
        if (!visible) return;
        releaseResult = presentation.HoldAfterQueuedCues();
        resultCountdown?.Start(UnityEngine.Time.unscaledTime);
        Refresh();
    }

    private void Close()
    {
        if (Offer?.Stage is TradeStage.Accepted or TradeStage.Declined)
        {
            Hide();
            return;
        }

        proposerBinding?.Submit(GameCommandKind.CancelTrade, completed: result =>
        {
            if (result.IsAccepted && visible) Hide();
        });
    }

    private void Hide()
    {
        WatchMoney(false);
        resultCountdown?.Stop();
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
        payments.DebtChanged -= HandleDebt;
        board.OwnershipChanged -= HandleOwnership;
        board.DevelopmentLevelChanged -= HandleDevelopment;
        board.MortgageChanged -= HandleMortgage;
        trade.ResultReady -= HoldResult;
        trade.Restored -= QueueCurrentTrade;
    }
}
