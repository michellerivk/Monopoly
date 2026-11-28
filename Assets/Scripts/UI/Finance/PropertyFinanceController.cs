using System;

public sealed class PropertyFinanceController : IDisposable
{
    private readonly PropertyFinanceView view;
    private readonly PropertyFinancePresenter presenter;
    private readonly RequiredPaymentService payments;
    private readonly LocalCommandInput commands;
    private readonly BoardState board;
    private readonly LocalGameSession session;
    private readonly TurnController turns;
    private readonly PropertyDetailsController details;
    private readonly FinanceInputGate input;
    private PlayerState actor;
    private LocalCommandBinding binding;
    private int propertyIndex;
    private bool visible;

    internal PropertyFinanceController(PropertyFinanceView view, PropertyFinancePresenter presenter,
        RequiredPaymentService payments, LocalCommandInput commands,
        BoardState board, LocalGameSession session, TurnController turns, PropertyDetailsController details,
        FinanceInputGate input)
    {
        this.view = view;
        this.presenter = presenter;
        this.payments = payments;
        this.commands = commands;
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
        SetActor(session.CurrentPlayer, turns.DisplayedTurnBinding);
        propertyIndex = 0;
        while (propertyIndex < actor.OwnedProperties.Count && actor.OwnedProperties[propertyIndex] != property) propertyIndex++;
        Show(true);
    }

    private void HandleDebt()
    {
        if (payments.CurrentDebt != null && turns.Phase != TurnPhase.ResolvingDebt) return;

        PendingDebt debt = payments.CurrentDebt;
        SetActor(debt?.Payment.Debtor, debt == null ? null : commands.Bind(debt.Payment.Debtor, debt.DecisionId));
        propertyIndex = 0;
        Show(payments.CurrentDebt != null);
    }

    private void SetActor(PlayerState player, LocalCommandBinding commandBinding = null)
    {
        if (actor != null) actor.OnMoneyChanged -= Refresh;
        actor = player;
        binding = commandBinding;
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
            case FinanceAction.Mortgage: SubmitProperty(GameCommandKind.MortgageProperty); break;
            case FinanceAction.Unmortgage: SubmitProperty(GameCommandKind.RedeemMortgage); break;
            case FinanceAction.SellBuilding: SubmitProperty(GameCommandKind.SellDevelopment); break;
            case FinanceAction.PayDebt: binding?.Submit(GameCommandKind.PayDebt); break;
            case FinanceAction.DeclareBankruptcy: binding?.Submit(GameCommandKind.DeclareBankruptcy); break;
            case FinanceAction.Close: Show(false); SetActor(null); break;
        }
        Refresh();
    }

    private void SubmitProperty(GameCommandKind kind) => binding?.Submit(kind, commands.Catalog.IndexOf(Selected));

    private void HandleMortgage(PropertyDefinitionSO property, bool mortgaged) => Refresh();
    private void HandleDevelopment(PropertyDefinitionSO property, int level) => Refresh();
    private void HandleOwnership(PropertyDefinitionSO property, PlayerState owner) => Refresh();
    private void HandlePhase(TurnPhase phase)
    {
        if (phase == TurnPhase.ResolvingDebt)
        {
            // Let other phase subscribers release their modal input before finance acquires it.
            turns.Presentation.Show(HandleDebt);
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
