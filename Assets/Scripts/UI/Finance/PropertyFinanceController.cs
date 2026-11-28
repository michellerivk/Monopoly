using System;

public sealed class PropertyFinanceController : IDisposable
{
    private readonly PropertyFinanceView view;
    private readonly PropertyFinancePresenter presenter;
    private readonly RequiredPaymentService payments;
    private readonly MortgageService mortgages;
    private readonly PropertyDevelopmentSaleService sales;
    private readonly BoardState board;
    private readonly LocalGameSession session;
    private readonly TurnController turns;
    private readonly PropertyDetailsController details;
    private readonly FinanceInputGate input;
    private PlayerState actor;
    private int propertyIndex;
    private bool visible;

    public PropertyFinanceController(PropertyFinanceView view, PropertyFinancePresenter presenter,
        RequiredPaymentService payments, MortgageService mortgages, PropertyDevelopmentSaleService sales,
        BoardState board, LocalGameSession session, TurnController turns, PropertyDetailsController details,
        FinanceInputGate input)
    {
        this.view = view;
        this.presenter = presenter;
        this.payments = payments;
        this.mortgages = mortgages;
        this.sales = sales;
        this.board = board;
        this.session = session;
        this.turns = turns;
        this.details = details;
        this.input = input;
        view.ActionRequested += HandleAction;
        payments.DebtChanged += HandleDebt;
        details.FinanceRequested += OpenProperty;
        board.Mortgages.Changed += HandleMortgage;
        board.DevelopmentLevelChanged += HandleDevelopment;
        board.OwnershipChanged += HandleOwnership;
        turns.OnPhaseChanged += HandlePhase;
        HandleDebt();
    }

    private PropertyDefinitionSO Selected => actor != null && actor.OwnedProperties.Count > 0
        ? actor.OwnedProperties[propertyIndex % actor.OwnedProperties.Count] : null;

    private void OpenProperty(PropertyDefinitionSO property)
    {
        if (payments.CurrentDebt != null || session.IsGameOver ||
            (turns.Phase != TurnPhase.WaitingForRoll && turns.Phase != TurnPhase.WaitingForEndTurn) ||
            board.GetOwner(property) != session.CurrentPlayer) return;
        SetActor(session.CurrentPlayer);
        propertyIndex = 0;
        while (propertyIndex < actor.OwnedProperties.Count && actor.OwnedProperties[propertyIndex] != property) propertyIndex++;
        Show(true);
    }

    private void HandleDebt()
    {
        if (payments.CurrentDebt != null && turns.Phase != TurnPhase.ResolvingDebt) return;

        SetActor(payments.CurrentDebt?.Payment.Debtor);
        propertyIndex = 0;
        Show(payments.CurrentDebt != null);
    }

    private void SetActor(PlayerState player)
    {
        if (actor != null) actor.OnMoneyChanged -= Refresh;
        actor = player;
        if (actor != null) actor.OnMoneyChanged += Refresh;
    }

    private void HandleAction(FinanceAction action)
    {
        if (!visible || actor == null || session.IsGameOver) return;
        PropertyFinanceModel model = presenter.Present(actor, Selected);
        if (!model.Enabled[action]) return;
        switch (action)
        {
            case FinanceAction.Previous: propertyIndex = (propertyIndex + actor.OwnedProperties.Count - 1) % actor.OwnedProperties.Count; break;
            case FinanceAction.Next: propertyIndex++; break;
            case FinanceAction.Mortgage: mortgages.TryMortgage(actor, Selected); break;
            case FinanceAction.Unmortgage: mortgages.TryUnmortgage(actor, Selected); break;
            case FinanceAction.SellBuilding: sales.TrySellDevelopment(actor, Selected); break;
            case FinanceAction.PayDebt: payments.TryPayDebt(); break;
            case FinanceAction.DeclareBankruptcy: payments.TryDeclareBankruptcy(); break;
            case FinanceAction.Close: Show(false); SetActor(null); break;
        }
        Refresh();
    }

    private void HandleMortgage(PropertyDefinitionSO property, bool mortgaged) => Refresh();
    private void HandleDevelopment(PropertyDefinitionSO property, int level) => Refresh();
    private void HandleOwnership(PropertyDefinitionSO property, PlayerState owner) => Refresh();
    private void HandlePhase(TurnPhase phase)
    {
        if (phase == TurnPhase.ResolvingDebt)
        {
            HandleDebt();
            return;
        }

        if (session.IsGameOver || phase == TurnPhase.GameOver ||
            (visible && payments.CurrentDebt == null && phase != TurnPhase.WaitingForRoll &&
             phase != TurnPhase.WaitingForEndTurn)) { Show(false); SetActor(null); }
    }
    private void Refresh()
    {
        if (visible && actor != null) view.Render(presenter.Present(actor, Selected));
    }
    private void Show(bool show)
    {
        visible = show;
        input.SetBlocked(show, session.IsGameOver);
        view.SetVisible(show);
        Refresh();
    }

    public void Dispose()
    {
        view.ActionRequested -= HandleAction;
        payments.DebtChanged -= HandleDebt;
        details.FinanceRequested -= OpenProperty;
        board.Mortgages.Changed -= HandleMortgage;
        board.DevelopmentLevelChanged -= HandleDevelopment;
        board.OwnershipChanged -= HandleOwnership;
        turns.OnPhaseChanged -= HandlePhase;
        SetActor(null);
    }
}
