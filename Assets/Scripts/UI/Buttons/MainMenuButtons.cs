using System;
using TMPro;
using UnityEngine;

public class MainMenuButtons : MonoBehaviour
{
    [SerializeField] private GameObject playerSetupScreen;
    [SerializeField] private LocalCheckpointContentSO checkpointContent;
    [SerializeField] private TMP_Text checkpointStatus;
    [SerializeField] private MainMenuCardNavigation cards;
    [SerializeField] private OnlineLobbyView onlineRoomSetup;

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

    // After an online match the room is still there: either open, or with a failure to show.
    private void Start()
    {
        NetworkGameSession room = FindAnyObjectByType<NetworkGameSession>();
        if (room == null || cards == null || onlineRoomSetup == null) return;

        cards.ShowOnline();
        ShowRoomForm(false, room.LastRoomCode, room.LastRegion);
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
        if (playerSetupScreen == null) return;

        playerSetupScreen.transform.SetAsLastSibling();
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
        if (sceneSwitcher == null || checkpointContent == null)
        {
            ShowCheckpointStatus("Local checkpoint loading is unavailable.");
            return;
        }

        IMatchContentCatalog catalog;
        try { catalog = checkpointContent.CreateCatalog(); }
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
        CloseLocalLobby();
        ShowCheckpointStatus(string.Empty);
        cards.ShowOnline();
    }

    public void CloseOnlineLobby() => cards.ShowMenu();

    public void OpenHostGame() => OpenRoomForm(hosting: true);

    public void OpenJoinGame() => OpenRoomForm(hosting: false);

    private void OpenRoomForm(bool hosting)
    {
        if (cards.CanOpenRoom && onlineRoomSetup != null) ShowRoomForm(hosting, null, PhotonRegion.Automatic);
    }

    private void ShowRoomForm(bool hosting, string code, PhotonRegion region)
    {
        onlineLobby ??= new OnlineLobbyController(onlineRoomSetup, cards.SetModalOpen);
        onlineLobby.Open(hosting, code, region);
    }

    private void OnDestroy() => onlineLobby?.Dispose();

    public void QuitGame()
    {
        Application.Quit();

        #if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
        #endif
    }
}
