using System.Collections.Generic;

internal sealed class LocalEconomyCommandHandler : IGameCommandHandler
{
    private readonly TurnController turns;
    private readonly RequiredPaymentService payments;
    private readonly LocalCommandCatalog catalog;
    private readonly MortgageService mortgages;
    private readonly PropertyDevelopmentService development;
    private readonly PropertyDevelopmentSaleService sales;

    public LocalEconomyCommandHandler(TurnController turns, RequiredPaymentService payments,
        LocalCommandCatalog catalog, MortgageService mortgages, PropertyDevelopmentService development,
        PropertyDevelopmentSaleService sales)
    {
        this.turns = turns;
        this.payments = payments;
        this.catalog = catalog;
        this.mortgages = mortgages;
        this.development = development;
        this.sales = sales;
    }

    public IReadOnlyList<GameCommandKind> Kinds { get; } = new[]
    {
        GameCommandKind.MortgageProperty, GameCommandKind.RedeemMortgage, GameCommandKind.BuyDevelopment,
        GameCommandKind.SellDevelopment, GameCommandKind.PayDebt, GameCommandKind.DeclareBankruptcy
    };

    public GameCommandStatus Execute(GameCommandActor actor, GameCommand command)
    {
        PendingDebt debt = payments.CurrentDebt;
        PlayerState player = debt != null ? debt.Payment.Debtor : turns.ActivePlayer;
        if (!Allows(command.Kind, debt != null)) return GameCommandStatus.WrongPhase;
        if (command.DecisionId != (debt?.DecisionId ?? turns.CommandWindow)) return GameCommandStatus.InvalidDecision;
        if (player == null || player.PlayerId != actor.SeatId || player.IsBankrupt) return GameCommandStatus.WrongActor;

        PropertyDefinitionSO property = null;
        if (command.PropertyIndex is int index)
        {
            property = catalog.FindProperty(index);
            if (property == null) return GameCommandStatus.InvalidTarget;
        }

        bool accepted = command.Kind switch
        {
            GameCommandKind.MortgageProperty => mortgages.TryMortgage(player, property),
            GameCommandKind.RedeemMortgage => mortgages.TryUnmortgage(player, property),
            GameCommandKind.BuyDevelopment => development.TryBuyDevelopment(player, property).IsAllowed,
            GameCommandKind.SellDevelopment => sales.TrySellDevelopment(player, property).IsAllowed,
            GameCommandKind.PayDebt => payments.TryPayDebt(),
            GameCommandKind.DeclareBankruptcy => payments.TryDeclareBankruptcy(),
            _ => false
        };
        return accepted ? GameCommandStatus.Accepted : GameCommandStatus.RuleRejected;
    }

    private bool Allows(GameCommandKind kind, bool hasDebt)
    {
        LogicalTurnPhase phase = turns.LogicalPhase;
        if (hasDebt)
            return phase == LogicalTurnPhase.ResolvingDebt && kind is (GameCommandKind.MortgageProperty
                or GameCommandKind.SellDevelopment or GameCommandKind.PayDebt or GameCommandKind.DeclareBankruptcy);

        if (kind == GameCommandKind.BuyDevelopment) return phase == LogicalTurnPhase.WaitingForEndTurn;
        return phase is (LogicalTurnPhase.WaitingForRoll or LogicalTurnPhase.WaitingForEndTurn) &&
            kind is (GameCommandKind.MortgageProperty or GameCommandKind.RedeemMortgage or GameCommandKind.SellDevelopment);
    }
}
