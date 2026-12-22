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
    private Action returnToLobby;
    private Action leaveRoom;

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

    // An online match ends in the lobby. Only the host can take everyone there.
    internal void UseOnlineExits(Action returnToLobby, Action leaveRoom)
    {
        this.returnToLobby = returnToLobby;
        this.leaveRoom = leaveRoom;
        if (isShowingResults) ShowExits();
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
        ShowExits();
        resultsView.SetVisible(true);
    }

    private void ShowExits()
    {
        if (gameSession.IsOnline)
            resultsView.SetPlayAgain(returnToLobby != null ? "BACK TO LOBBY" : "WAITING FOR THE HOST", returnToLobby != null);
    }

    private void PlayAgain()
    {
        if (!TryBeginNavigation())
        {
            return;
        }

        if (gameSession.IsOnline)
        {
            returnToLobby?.Invoke();
            return;
        }

        PlayerSetupDataStore.Set(gameSession.SetupData);
        sceneSwitcher.LoadGameplay();
    }

    private void ReturnToMainMenu()
    {
        if (!TryBeginNavigation()) return;

        if (leaveRoom != null) leaveRoom();
        else sceneSwitcher.LoadMainMenu();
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
