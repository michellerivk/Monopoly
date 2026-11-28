using System;
using TMPro;
using UnityEngine;

public class MainMenuButtons : MonoBehaviour
{
    [SerializeField] private GameObject playerSetupScreen;
    [SerializeField] private LocalCheckpointContentSO checkpointContent;
    [SerializeField] private TMP_Text checkpointStatus;

    void Awake()
    {
        if (playerSetupScreen != null)
            playerSetupScreen.SetActive(false);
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
        //playerSetupScreen.SetActive(true);
    }
    public void CloseOnlineLobby()
    {
        //playerSetupScreen.SetActive(false);
    }

    public void QuitGame()
    {
        Application.Quit();

        #if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
        #endif
    }
}
