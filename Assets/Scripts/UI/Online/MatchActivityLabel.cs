using System;
using System.Linq;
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
        PlayerState awaited = FindAwaitedPlayer(out string activity);
        if (IsAway(awaited)) return $"{awaited.DisplayName} is away. The game plays for them.";
        return activity != null && !game.IsLocal(awaited) ? activity : DescribeAbsences();
    }

    // Who has to act next, and what they are doing if that needs a word.
    private PlayerState FindAwaitedPlayer(out string activity)
    {
        activity = null;
        PlayerState current = game.CurrentPlayer;
        switch (turns.Phase)
        {
            case TurnPhase.WaitingForJailChoice:
                activity = $"{current.DisplayName} is choosing how to leave jail";
                return current;
            case TurnPhase.ResolvingSpace when resolver.TryReadPurchase(out PlayerState buyer, out PropertyDefinitionSO property, out _):
                activity = $"{buyer.DisplayName} is deciding about {property.DisplayName}";
                return buyer;
            case TurnPhase.ResolvingDebt when resolver.Payments.CurrentDebt is PendingDebt debt:
                activity = $"{debt.Payment.Debtor.DisplayName} has to pay ${debt.Payment.Amount:N0}";
                return debt.Payment.Debtor;
            case TurnPhase.Trading when trades.Trade.Current?.Stage == TradeStage.Draft:
                activity = $"{trades.Trade.Proposer.DisplayName} is preparing a trade";
                return trades.Trade.Proposer;
            default:
                return current;
        }
    }

    private string DescribeAbsences()
    {
        string[] names = game.PawnControllers.Select(pawn => pawn.PlayerState)
            .Where(player => !player.IsBankrupt && IsAway(player)).Select(player => player.DisplayName).ToArray();
        return names.Length == 0 ? null : $"Away: {string.Join(", ", names)}";
    }

    private bool IsAway(PlayerState player) => player != null && game.Link.IsAway(player.PlayerId);
}
