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
    [SerializeField] private PropertyFinanceView financeView;
    [SerializeField] private LocalSaveStatus saveStatus;
    [SerializeField] private CanvasGroup[] gameplayCanvases;
    [SerializeField] private BoardSpaceInteractionRouter boardInteraction;
    private DebtTurnCoordinator debtTurns;
    private MatchEventPresenter eventPresenter;
    private PropertyFinanceController finance;
    private BoardMortgagePresenter boardMortgages;
    private IPropertyFinanceRules financeRules;
    private LocalAuctionCommandHandler auctionCommands;
    private LocalLandingResolution landingResolution;
    private CheckpointAutosave autosave;

    internal IGameCommandDispatcher CommandDispatcher { get; private set; }

    // A match without autosave is never saved.
    internal MatchSaveState SaveState => autosave?.State ?? MatchSaveState.NotSaved;

    private void Awake()
    {
        if (resolver == null || session == null || turns == null || boardView == null || cards == null ||
            details == null || financeView == null || boardInteraction == null || gameplayCanvases == null)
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
        if (session.AutosaveEnabled)
        {
            LocalCheckpointCoordinator checkpoints = new(LocalCheckpointStoreFactory.Create(content));
            autosave = new CheckpointAutosave(session.RestoreCandidate?.Revision ?? 0,
                () => checkpoints.Save(session.CaptureSnapshot));
        }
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
        LocalEconomyCommandHandler economy = new(turns, resolver.Payments, catalog, mortgages, development, sales,
            content, notifications);
        auctionCommands = new LocalAuctionCommandHandler(session, turns, board, notifications);
        landingResolution = new LocalLandingResolution(resolver, turns, catalog, content, progress, cards.Authority,
            auctionCommands, notifications);
        LocalLandingCommandHandler landing = new(turns, catalog, landingResolution, cards.Authority, progress);

        LocalMatchSnapshotAdapter snapshots = new(session, turns, resolver, catalog, content, progress,
            cards.Authority, auctionCommands, trade);
        LocalCommandTransaction transaction = new(snapshots.CaptureMemento, snapshots.Rollback, resolver.Presentation);
        GameCommandDispatcher dispatcher = new(catalog.ContainsSeat, transaction, turn, landing, auctionCommands, trade, economy);
        snapshots.Connect(dispatcher);
        CommandDispatcher = dispatcher;
        transaction.Published += events => session.ReportUpdate(new MatchUpdate(dispatcher.Revision, events));
        LocalCommandInput input = new(dispatcher, resolver.Presentation, catalog, () => session.Link);
        session.InitializeCommands(input);
        eventPresenter = new MatchEventPresenter(resolver.Presentation, turns.PresentedTurn, session, input);
        turns.InitializeCommands(turn);
        resolver.InitializeCommands(input, landing,
            new LocalAuctionDecisionView(auctionCommands, input, notifications), landingResolution);
        debtTurns = new DebtTurnCoordinator(resolver.Payments, turns, session, trade.CancelForDebt, progress, notifications);
        session.InitializeSnapshots(snapshots, new MatchStateUpdater(session, turns, resolver, snapshots, dispatcher,
            eventPresenter, content, landingResolution, cards.Authority, auctionCommands, trade));
        tradeBootstrap.Initialize(new LocalTradeDecisionView(trade, input, notifications),
            new TradePresenter(tradeService,
                new TradeSidePresenter(tradeRules, board.Mortgages, new PawnPlayerColorProvider(session))), tradeRules);
    }

    private void Start()
    {
        eventPresenter.ShowPawns();
        BoardState board = resolver.BoardState;
        finance = new PropertyFinanceController(financeView,
            new PropertyFinancePresenter(board, board.Mortgages, financeRules, resolver.Payments),
            resolver.Payments, resolver.BindCurrentDebt, resolver.GetPropertyCommandIndex, board, session,
            turns, resolver.Presentation, details,
            new FinanceInputGate(gameplayCanvases, boardInteraction));
        boardMortgages = new BoardMortgagePresenter(boardView, board.Mortgages);
        if (saveStatus != null) saveStatus.Show(session.RestoreNotice);
    }

    private void LateUpdate() => SaveProgress();

    private void OnApplicationQuit() => SaveProgress();

    private void OnApplicationPause(bool paused)
    {
        if (paused) SaveProgress();
    }

    private void SaveProgress()
    {
        CheckpointSaveResult result = autosave?.SaveIfChanged(CommandDispatcher.Revision);
        if (result != null && saveStatus != null) saveStatus.Show(result.Succeeded ? string.Empty : result.Message);
    }

    private void OnDestroy()
    {
        finance?.Dispose();
        boardMortgages?.Dispose();
        debtTurns?.Dispose();
        eventPresenter?.Dispose();
        landingResolution?.Dispose();
        auctionCommands?.Dispose();
    }
}
