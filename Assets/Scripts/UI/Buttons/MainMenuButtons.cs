using System;
using TMPro;
using UnityEngine;

public class MainMenuButtons : MonoBehaviour
{
    [SerializeField] private GameObject playerSetupScreen;
    [SerializeField] private LocalCheckpointContentSO checkpointContent;
    [SerializeField] private TMP_Text checkpointStatus;

    private PlayerSetupController playerSetup;
    private OnlineLobbyController onlineLobby;

    void Awake()
    {
        if (playerSetupScreen != null)
        {
            playerSetup = playerSetupScreen.GetComponentInChildren<PlayerSetupController>(true);
            playerSetupScreen.SetActive(false);
        }
    }

    private void OnEnable()
    {
        if (playerSetup != null)
        {
            playerSetup.SetupSubmitted += StartLocalGame;
        }
    }

    private void OnDisable()
    {
        if (playerSetup != null)
        {
            playerSetup.SetupSubmitted -= StartLocalGame;
        }
    }

    private void StartLocalGame(PlayerSetupData _)
    {
        SceneSwitcher sceneSwitcher = FindAnyObjectByType<SceneSwitcher>();
        if (sceneSwitcher == null)
        {
            Debug.LogError("Could not start a local game because the scene loader is missing.", this);
            return;
        }

        sceneSwitcher.LoadGameplay();
    }

    public void OpenLocalLobby()
    {
        if (playerSetupScreen != null)
            playerSetupScreen.SetActive(true);
    }
    public void CloseLocalLobby()
    {
        if (playerSetupScreen != null)
            playerSetupScreen.SetActive(false);
    }

    public void ContinueLocalGame()
    {
        SceneSwitcher sceneSwitcher = FindAnyObjectByType<SceneSwitcher>();
        PawnSelectionController pawns = playerSetupScreen == null ? null :
            playerSetupScreen.GetComponentInChildren<PawnSelectionController>(true);
        if (sceneSwitcher == null || pawns == null || checkpointContent == null)
        {
            ShowCheckpointStatus("Local checkpoint loading is unavailable.");
            return;
        }

        IMatchContentCatalog catalog;
        try { catalog = checkpointContent.CreateCatalog(pawns.AvailablePawnIds); }
        catch (InvalidOperationException)
        {
            ShowCheckpointStatus("Local checkpoint content is invalid.");
            return;
        }

        var checkpoints = new LocalCheckpointCoordinator(LocalCheckpointStoreFactory.Create(catalog));
        CheckpointLoadResult result = checkpoints.Load();
        if (!result.Succeeded)
        {
            ShowCheckpointStatus(result.Message);
            return;
        }

        ShowCheckpointStatus(string.Empty);
        string notice = result.Status == CheckpointStatus.Recovered ? result.Message : null;
        sceneSwitcher.LoadCheckpoint(result.Snapshot, notice, ShowCheckpointStatus);
    }

    private void ShowCheckpointStatus(string message)
    {
        if (checkpointStatus != null) checkpointStatus.text = message;
    }

    public void OpenOnlineLobby()
    {
        if (!NetworkGameSession.IsAvailable)
        {
            ShowCheckpointStatus("Online rooms are available in development builds.");
            return;
        }

        CloseLocalLobby();
        ShowCheckpointStatus(string.Empty);
        onlineLobby ??= OnlineLobbyController.Create(transform);
        onlineLobby.Open();
    }

    public void CloseOnlineLobby() => onlineLobby?.Close();

    private void OnDestroy() => onlineLobby?.Dispose();

    public void QuitGame()
    {
        Application.Quit();

        #if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
        #endif
    }
}
