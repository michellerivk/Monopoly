using System;
using UnityEngine;

public sealed class TradeBootstrap : MonoBehaviour
{
    [SerializeField] private LocalGameSession game;
    [SerializeField] private TurnController turns;
    [SerializeField] private BoardSpaceResolver resolver;
    [SerializeField] private BoardView boardView;
    [SerializeField] private Transform canvasParent;
    [SerializeField] private RectTransform hudCanvas;
    [SerializeField] private CanvasGroup[] gameplayCanvases;
    [SerializeField] private BoardSpaceInteractionRouter boardInteraction;
    private TradeController controller;

    private void Start()
    {
        if (game == null || turns == null || resolver == null || boardView == null || canvasParent == null ||
            hudCanvas == null || gameplayCanvases == null || boardInteraction == null)
            throw new InvalidOperationException($"{name}'s trade references are incomplete.");
        BoardState board = resolver.BoardState;
        LocalTradeCommandHandler trade = game.TradeCommands;
        ITradePropertyRules properties = trade.PropertyRules;
        ITradeView view = new TradeViewFactory().Create(canvasParent, hudCanvas);
        controller = new TradeController(view, new TradePresenter(trade.Service, properties, board.Mortgages),
            trade, properties, game, turns, resolver, new FinanceInputGate(gameplayCanvases, boardInteraction),
            () => boardInteraction.isActiveAndEnabled);
    }
    // Finance panels can change input availability without changing the turn phase.
    private void Update() => controller?.RefreshAvailability();
    private void OnDestroy() => controller?.Dispose();
}
