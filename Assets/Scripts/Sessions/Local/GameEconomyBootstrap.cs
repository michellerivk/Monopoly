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
    private MortgageService mortgages;
    private PropertyDevelopmentSaleService sales;
    private LocalAuctionCommandHandler auctionCommands;

    private void Awake()
    {
        if (resolver == null || session == null || turns == null || boardView == null || cards == null ||
            details == null || canvasParent == null || boardInteraction == null || gameplayCanvases == null)
            throw new InvalidOperationException($"{name}'s economy references are incomplete.");
        resolver.InitializePayments(new RequiredPaymentService(new BankruptcySettlementService(resolver.BoardState, cards)));
        InitializeCommands();
    }

    private void InitializeCommands()
    {
        BoardState board = resolver.BoardState;
        BoardDefinitionSO definition = boardView.Definition;
        LocalCommandCatalog catalog = new(definition, session.PawnControllers);
        mortgages = new MortgageService(board, new PropertyGroupCatalog(definition));
        sales = PropertyDevelopmentSaleServiceFactory.Create(definition, board);
        PropertyDevelopmentService development = PropertyDevelopmentServiceFactory.Create(definition, board);

        ITradePropertyRules tradeRules = new TradePropertyRules(
            PropertyOwnershipTransferServiceFactory.Create(definition, board));
        ITradeService tradeService = new TradeService(new TradeOfferValidator(tradeRules), new TradeSettlementService(board));
        LocalTradeCommandHandler trade = new(turns, catalog, tradeRules, tradeService);
        LocalTurnCommandHandler turn = new(turns);
        LocalLandingCommandHandler landing = new(turns, catalog);
        LocalEconomyCommandHandler economy = new(turns, resolver.Payments, catalog, mortgages, development, sales);
        auctionCommands = new LocalAuctionCommandHandler(session, turns, board);

        GameCommandDispatcher dispatcher = new(catalog.ContainsSeat, turn, landing, auctionCommands, trade, economy);
        LocalCommandInput input = new(dispatcher, resolver.Presentation, catalog);
        session.InitializeCommands(input, trade);
        turns.InitializeCommands(input, turn);
        resolver.InitializeCommands(input, landing, auctionCommands);
        debtTurns = new DebtTurnCoordinator(resolver.Payments, turns, session, trade.CancelForDebt);
    }

    private void Start()
    {
        BoardState board = resolver.BoardState;
        PropertyFinanceView view = new PropertyFinanceViewFactory().Create(canvasParent);
        finance = new PropertyFinanceController(view, new PropertyFinancePresenter(board, mortgages, sales, resolver.Payments),
            resolver.Payments, session.CommandInput, board, session, turns, details,
            new FinanceInputGate(gameplayCanvases, boardInteraction));
        boardMortgages = new BoardMortgagePresenter(boardView, board.Mortgages);
    }

    private void OnDestroy()
    {
        finance?.Dispose();
        boardMortgages?.Dispose();
        debtTurns?.Dispose();
        auctionCommands?.Dispose();
    }
}
