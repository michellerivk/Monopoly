using System;
using UnityEngine;

[DefaultExecutionOrder(-90)]
public sealed class GameEconomyBootstrap : MonoBehaviour
{
    [SerializeField] private BoardSpaceResolver resolver;
    [SerializeField] private LocalGameSession session;
    [SerializeField] private TurnController turns;
    [SerializeField] private BoardView boardView;
    [SerializeField] private CardResolutionController cards;
    [SerializeField] private PropertyDetailsController details;
    [SerializeField] private Transform canvasParent;
    [SerializeField] private CanvasGroup[] gameplayCanvases;
    [SerializeField] private BoardSpaceInteractionRouter boardInteraction;
    private DebtTurnCoordinator debtTurns;
    private PropertyFinanceController finance;
    private BoardMortgagePresenter boardMortgages;
    private IPropertyFinanceRules financeRules;
    private LocalAuctionCommandHandler auctionCommands;
    private LocalLandingResolution landingResolution;
    private LocalCheckpointCoordinator checkpoints;

    internal IGameCommandDispatcher CommandDispatcher { get; private set; }

    private void Awake()
    {
        if (resolver == null || session == null || turns == null || boardView == null || cards == null ||
            details == null || canvasParent == null || boardInteraction == null || gameplayCanvases == null)
            throw new InvalidOperationException($"{name}'s economy references are incomplete.");
        resolver.InitializePayments(new RequiredPaymentService(new BankruptcySettlementService(resolver.BoardState, cards)));
        TradeBootstrap tradeBootstrap = GetComponent<TradeBootstrap>();
        if (tradeBootstrap == null)
            throw new InvalidOperationException($"{name} has no TradeBootstrap.");

        InitializeCommands(tradeBootstrap);
    }

    private void InitializeCommands(TradeBootstrap tradeBootstrap)
    {
        BoardState board = resolver.BoardState;
        LocalMatchNotifications notifications = resolver.Presentation.Notifications;
        board.InitializeNotifications(notifications);
        resolver.Payments.Notifications = notifications;
        foreach (PawnController pawn in session.PawnControllers)
            pawn.PlayerState.Notifications = notifications;

        BoardDefinitionSO definition = boardView.Definition;
        LocalCommandCatalog catalog = new(definition, session.PawnControllers);
        LocalMatchContentCatalog content = new(definition, cards.ChanceDeck, cards.CommunityChestDeck,
            session.AvailablePawnIds);
        checkpoints = new LocalCheckpointCoordinator(LocalCheckpointStoreFactory.Create(content));
        MatchProgress progress = new();
        cards.Initialize(catalog, content, progress, session.RestoreCandidate);
        MortgageService mortgages = new(board, new PropertyGroupCatalog(definition));
        PropertyDevelopmentSaleService sales = PropertyDevelopmentSaleServiceFactory.Create(definition, board);
        financeRules = new LocalPropertyFinanceRules(mortgages, sales);
        PropertyDevelopmentService development = PropertyDevelopmentServiceFactory.Create(definition, board);

        ITradePropertyRules tradeRules = new TradePropertyRules(
            PropertyOwnershipTransferServiceFactory.Create(definition, board));
        ITradeService tradeService = new TradeService(new TradeOfferValidator(tradeRules), new TradeSettlementService(board));
        LocalTradeCommandHandler trade = new(turns, catalog, tradeService, notifications);
        LocalTurnCommandHandler turn = new(turns);
        LocalEconomyCommandHandler economy = new(turns, resolver.Payments, catalog, mortgages, development, sales);
        auctionCommands = new LocalAuctionCommandHandler(session, turns, board, notifications);
        landingResolution = new LocalLandingResolution(resolver, turns, catalog, content, progress, cards.Authority,
            auctionCommands);
        LocalLandingCommandHandler landing = new(turns, catalog, landingResolution, cards.Authority, progress);

        LocalMatchSnapshotAdapter snapshots = new(session, turns, resolver, catalog, content, progress,
            cards.Authority, landingResolution, auctionCommands, trade);
        LocalCommandTransaction transaction = new(snapshots.CaptureMemento, snapshots.Rollback, resolver.Presentation);
        GameCommandDispatcher dispatcher = new(catalog.ContainsSeat, transaction, turn, landing, auctionCommands, trade, economy);
        snapshots.Connect(dispatcher);
        CommandDispatcher = dispatcher;
        LocalCommandInput input = new(dispatcher, resolver.Presentation, catalog);
        turns.InitializeCommands(input, turn);
        resolver.InitializeCommands(input, landing, new LocalAuctionDecisionView(auctionCommands, input), landingResolution);
        debtTurns = new DebtTurnCoordinator(resolver.Payments, turns, session, trade.CancelForDebt, progress);
        session.InitializeSnapshots(snapshots);
        tradeBootstrap.Initialize(new LocalTradeDecisionView(trade, input),
            new TradePresenter(tradeService, tradeRules, board.Mortgages), tradeRules);
    }

    private void Start()
    {
        BoardState board = resolver.BoardState;
        PropertyFinanceView view = new PropertyFinanceViewFactory().Create(canvasParent);
        finance = new PropertyFinanceController(view,
            new PropertyFinancePresenter(board, board.Mortgages, financeRules, resolver.Payments),
            resolver.Payments, resolver.BindCurrentDebt, resolver.GetPropertyCommandIndex, board, session,
            turns, resolver.Presentation, details,
            new FinanceInputGate(gameplayCanvases, boardInteraction));
        boardMortgages = new BoardMortgagePresenter(boardView, board.Mortgages);
        LocalCheckpointControls.Create(canvasParent, session.CaptureSnapshot, session.RestoreNotice, checkpoints);
    }

    private void OnDestroy()
    {
        finance?.Dispose();
        boardMortgages?.Dispose();
        debtTurns?.Dispose();
        landingResolution?.Dispose();
        auctionCommands?.Dispose();
    }
}
