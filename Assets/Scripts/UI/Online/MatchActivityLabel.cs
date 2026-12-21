using System;
using TMPro;
using UnityEngine;

// Tells the others in an online match what everyone is waiting for.
[DisallowMultipleComponent]
public sealed class MatchActivityLabel : MonoBehaviour
{
    private const float SecondsBetweenChecks = 0.2f;

    [SerializeField] private LocalGameSession game;
    [SerializeField] private TurnController turns;
    [SerializeField] private BoardSpaceResolver resolver;
    [SerializeField] private TradeBootstrap trades;
    [SerializeField] private GameObject box;
    [SerializeField] private TMP_Text label;

    private float nextCheck;

    private void Awake()
    {
        if (game == null || turns == null || resolver == null || trades == null || box == null || label == null)
            throw new InvalidOperationException($"{name}'s activity references are incomplete.");
        box.SetActive(false);
    }

    private void Update()
    {
        if (!game.IsOnline || Time.unscaledTime < nextCheck) return;

        nextCheck = Time.unscaledTime + SecondsBetweenChecks;
        string text = game.IsGameOver ? null : Describe();
        box.SetActive(text != null);
        if (text != null) label.text = text;
    }

    private string Describe()
    {
        switch (turns.Phase)
        {
            case TurnPhase.WaitingForJailChoice when !game.IsLocal(game.CurrentPlayer):
                return $"{game.CurrentPlayer.DisplayName} is choosing how to leave jail";
            case TurnPhase.ResolvingSpace when resolver.TryReadPurchase(out PlayerState buyer, out PropertyDefinitionSO property, out _)
                    && !game.IsLocal(buyer):
                return $"{buyer.DisplayName} is deciding about {property.DisplayName}";
            case TurnPhase.ResolvingDebt when resolver.Payments.CurrentDebt is PendingDebt debt && !game.IsLocal(debt.Payment.Debtor):
                return $"{debt.Payment.Debtor.DisplayName} has to pay ${debt.Payment.Amount:N0}";
            case TurnPhase.Trading when trades.Trade.Current?.Stage == TradeStage.Draft && !game.IsLocal(trades.Trade.Proposer):
                return $"{trades.Trade.Proposer.DisplayName} is preparing a trade";
            default:
                return null;
        }
    }
}
