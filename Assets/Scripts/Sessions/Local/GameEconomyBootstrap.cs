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

    private void Awake()
    {
        if (resolver == null || session == null || turns == null || boardView == null || cards == null ||
            details == null || canvasParent == null || boardInteraction == null || gameplayCanvases == null)
            throw new InvalidOperationException($"{name}'s economy references are incomplete.");
        resolver.InitializePayments(new RequiredPaymentService(new BankruptcySettlementService(resolver.BoardState, cards)));
        debtTurns = new DebtTurnCoordinator(resolver.Payments, turns, session);
    }

    private void Start()
    {
        BoardState board = resolver.BoardState;
        MortgageService mortgages = new(board, new PropertyGroupCatalog(boardView.Definition));
        PropertyDevelopmentSaleService sales = PropertyDevelopmentSaleServiceFactory.Create(boardView.Definition, board);
        PropertyFinanceView view = new PropertyFinanceViewFactory().Create(canvasParent);
        finance = new PropertyFinanceController(view, new PropertyFinancePresenter(board, mortgages, sales, resolver.Payments),
            resolver.Payments, mortgages, sales, board, session, turns, details,
            new FinanceInputGate(gameplayCanvases, boardInteraction));
        boardMortgages = new BoardMortgagePresenter(boardView, board.Mortgages);
    }

    private void OnDestroy()
    {
        finance?.Dispose();
        boardMortgages?.Dispose();
        debtTurns?.Dispose();
    }
}
