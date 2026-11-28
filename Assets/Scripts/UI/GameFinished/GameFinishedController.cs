using System;
using UnityEngine;

public sealed class GameFinishedController : MonoBehaviour
{
    [SerializeField] private LocalGameSession gameSession;
    [SerializeField] private BoardSpaceResolver boardSpaceResolver;
    [SerializeField] private GameFinishedView view;
    [SerializeField] private GameplayInputBlocker inputBlocker;
    [SerializeField] private SceneSwitcher sceneSwitcher;

    private IGameFinishedView resultsView;
    private GameFinishedPresenter presenter;
    private bool isShowingResults;
    private bool isNavigating;

    private void Awake()
    {
        if (gameSession == null || boardSpaceResolver == null || view == null ||
            inputBlocker == null || sceneSwitcher == null)
        {
            throw new InvalidOperationException($"{name}'s game-finished dependencies are incomplete.");
        }

        resultsView = view;
        presenter = new GameFinishedPresenter(
            boardSpaceResolver.BoardState,
            new PawnPlayerColorProvider(gameSession));
        resultsView.SetVisible(false);
    }

    private void OnEnable()
    {
        gameSession.GameEnded += QueueResults;
        resultsView.PlayAgainRequested += PlayAgain;
        resultsView.MainMenuRequested += ReturnToMainMenu;

        if (gameSession.IsGameOver)
        {
            QueueResults(gameSession.Winner);
        }
    }

    private void OnDisable()
    {
        if (gameSession != null)
        {
            gameSession.GameEnded -= QueueResults;
        }

        if (resultsView != null)
        {
            resultsView.PlayAgainRequested -= PlayAgain;
            resultsView.MainMenuRequested -= ReturnToMainMenu;
        }
    }

    private void QueueResults(PlayerState winner) => boardSpaceResolver.Presentation.Show(() =>
    {
        if (isActiveAndEnabled) ShowResults(winner);
    });

    private void ShowResults(PlayerState winner)
    {
        if (isShowingResults)
        {
            return;
        }

        isShowingResults = true;
        inputBlocker.Block();
        string pawnId = winner == null ? null : gameSession.SetupData.Players[winner.PlayerId].PawnId;
        resultsView.Render(presenter.Present(winner, pawnId));
        resultsView.SetNavigationInteractable(true);
        resultsView.SetVisible(true);
    }

    private void PlayAgain()
    {
        if (!TryBeginNavigation())
        {
            return;
        }

        PlayerSetupDataStore.Set(gameSession.SetupData);
        sceneSwitcher.LoadGameplay();
    }

    private void ReturnToMainMenu()
    {
        if (TryBeginNavigation())
        {
            sceneSwitcher.LoadMainMenu();
        }
    }

    private bool TryBeginNavigation()
    {
        if (!isShowingResults || isNavigating)
        {
            return false;
        }

        isNavigating = true;
        resultsView.SetNavigationInteractable(false);
        return true;
    }
}
