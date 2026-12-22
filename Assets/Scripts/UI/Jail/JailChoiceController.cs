using System;
using UnityEngine;

public sealed class JailChoiceController : MonoBehaviour
{
    [SerializeField] private TurnController turnController;
    [SerializeField] private JailChoiceView view;

    private readonly JailChoicePresenter presenter = new();
    private IJailChoiceView choiceView;
    private PlayerState displayedPlayer;

    private void Awake()
    {
        if (turnController == null || view == null)
        {
            throw new InvalidOperationException($"{name}'s jail-choice dependencies are incomplete.");
        }

        choiceView = view;
        choiceView.SetVisible(false);
    }

    private void OnEnable()
    {
        turnController.OnPhaseChanged += HandlePhaseChanged;
        choiceView.PayRequested += Pay;
        choiceView.RollRequested += Roll;
        choiceView.UseCardRequested += UseCard;
        Refresh();
    }

    private void OnDisable()
    {
        if (turnController != null) turnController.OnPhaseChanged -= HandlePhaseChanged;
        if (choiceView != null)
        {
            choiceView.PayRequested -= Pay;
            choiceView.RollRequested -= Roll;
            choiceView.UseCardRequested -= UseCard;
            if (view != null) choiceView.SetVisible(false);
        }

        WatchPlayer(null);
    }

    private void HandlePhaseChanged(TurnPhase phase) => Refresh();

    private void Refresh()
    {
        bool waitingForChoice = turnController.Phase == TurnPhase.WaitingForJailChoice && turnController.CanAct;
        WatchPlayer(waitingForChoice ? turnController.ActivePlayer : null);
        if (displayedPlayer == null)
        {
            choiceView.SetVisible(false);
            return;
        }

        choiceView.Render(presenter.Present(
            displayedPlayer,
            turnController.CanPayJailFine,
            turnController.CanRollForDoubles,
            turnController.CanUseJailCard));
        choiceView.SetVisible(true);
    }

    private void WatchPlayer(PlayerState player)
    {
        if (displayedPlayer == player) return;
        if (displayedPlayer != null)
        {
            displayedPlayer.OnMoneyChanged -= Refresh;
            displayedPlayer.OnJailCardsChanged -= Refresh;
        }

        displayedPlayer = player;
        if (displayedPlayer != null)
        {
            displayedPlayer.OnMoneyChanged += Refresh;
            displayedPlayer.OnJailCardsChanged += Refresh;
        }
    }

    private void Pay()
    {
        turnController.TryPayJailFine();
        Refresh();
    }

    private void Roll()
    {
        turnController.TryRollForDoubles();
        Refresh();
    }

    private void UseCard()
    {
        turnController.TryUseGetOutOfJailCard();
        Refresh();
    }
}
