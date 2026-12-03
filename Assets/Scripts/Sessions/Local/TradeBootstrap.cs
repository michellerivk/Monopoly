using System;
using UnityEngine;
using UnityEngine.UI;

public sealed class TradeBootstrap : MonoBehaviour
{
    [SerializeField] private LocalGameSession game;
    [SerializeField] private TurnController turns;
    [SerializeField] private BoardSpaceResolver resolver;
    [SerializeField] private Button entryButton;
    [SerializeField] private TradeView view;
    [SerializeField] private CanvasGroup[] gameplayCanvases;
    [SerializeField] private BoardSpaceInteractionRouter boardInteraction;
    private TradeController controller;
    private ITradeDecisionView trade;
    private TradePresenter presenter;
    private ITradePropertyRules properties;

    internal void Initialize(ITradeDecisionView trade, TradePresenter presenter, ITradePropertyRules properties)
    {
        this.trade = trade;
        this.presenter = presenter;
        this.properties = properties;
    }

    private void Start()
    {
        if (game == null || turns == null || resolver == null || entryButton == null ||
            view == null || gameplayCanvases == null || boardInteraction == null)
            throw new InvalidOperationException($"{name}'s trade references are incomplete.");
        if (trade == null)
            throw new InvalidOperationException($"{name}'s trade dependencies have not been composed.");

        view.Initialize(entryButton);
        controller = new TradeController(view, presenter, trade, properties, game, turns,
            resolver.Payments, resolver.BoardState, resolver.Presentation,
            new FinanceInputGate(gameplayCanvases, boardInteraction),
            () => boardInteraction.isActiveAndEnabled);
    }
    // Finance panels can change input availability without changing the turn phase.
    private void Update() => controller?.RefreshAvailability();
    private void OnDestroy()
    {
        controller?.Dispose();
        view?.UnbindEntryButton();
    }
}
