using System;
using System.Linq;

public sealed class TradeController : IDisposable
{
    private readonly ITradeView view;
    private readonly TradePresenter presenter;
    private readonly ITradeService trades;
    private readonly ITradePropertyRules properties;
    private readonly LocalGameSession game;
    private readonly TurnController turns;
    private readonly BoardSpaceResolver resolver;
    private readonly IGameplayModalInput input;
    private readonly Func<bool> canOpenModal;
    private TradeDraft draft;
    private TradeOfferSession session;
    private bool visible;
    private bool handlingCommand;

    public TradeController(ITradeView view, TradePresenter presenter, ITradeService trades,
        ITradePropertyRules properties, LocalGameSession game, TurnController turns, BoardSpaceResolver resolver,
        IGameplayModalInput input, Func<bool> canOpenModal)
    {
        this.view = view;
        this.presenter = presenter;
        this.trades = trades;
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
        view.SetVisible(false);
        Refresh();
    }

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
                case TradeAction.Propose:
                    if (draft.CreateOffer(out TradeOffer offer).IsAllowed) session.Propose(offer);
                    break;
                case TradeAction.Accept: session.Accept(draft.Recipient); break;
                case TradeAction.Decline: session.Decline(draft.Recipient); break;
                case TradeAction.Edit: session.Edit(); break;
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
        session = new TradeOfferSession(trades);
        WatchMoney(true);
        visible = true;
        if (!turns.TryBeginTrade()) { Close(); return; }
        input.SetBlocked(true, false);
        view.SetVisible(true);
    }

    private void ChangePartner(int direction)
    {
        if (session.Stage != TradeStage.Draft) return;
        PlayerState[] partners = Partners(draft.Proposer);
        if (partners.Length == 0) { Close(); return; }
        int index = Array.IndexOf(partners, draft.Recipient);
        WatchMoney(false);
        draft.SetRecipient(partners[(index + direction + partners.Length) % partners.Length]);
        WatchMoney(true);
    }

    private void HandleCash(bool proposerSide, string text)
    {
        if (!visible || handlingCommand || session.Stage != TradeStage.Draft) return;
        if (proposerSide) draft.OfferedCashText = text;
        else draft.RequestedCashText = text;
        Refresh();
    }

    private void HandleProperty(PropertyDefinitionSO property, bool proposerSide, bool selected)
    {
        if (!visible || handlingCommand || session.Stage != TradeStage.Draft) return;
        PlayerState owner = proposerSide ? draft.Proposer : draft.Recipient;
        PlayerState recipient = proposerSide ? draft.Recipient : draft.Proposer;
        if (!selected || properties.CanTransfer(owner, recipient, property).IsAllowed)
            draft.Select(property, proposerSide, selected);
        Refresh();
    }

    private void HandlePhase(TurnPhase phase)
    {
        if (visible && !IsTradingTurn) Close();
        Refresh();
    }
    private void HandleTurn(PlayerState player)
    {
        if (visible && player != draft.Proposer) Close();
        Refresh();
    }
    private void HandleDebt() { if (visible && resolver.Payments.CurrentDebt != null) Close(); Refresh(); }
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
        if (visible && !handlingCommand) view.Render(presenter.Present(draft, session, Partners(draft.Proposer).Length));
    }
    public void RefreshAvailability() => view.SetEntryInteractable(!visible && IsTradingTurn && canOpenModal());
    private void Close()
    {
        WatchMoney(false);
        visible = false;
        draft = null;
        session = null;
        view.SetVisible(false);
        input.SetBlocked(false, game.IsGameOver);
        turns.EndTrade();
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
    }
}
