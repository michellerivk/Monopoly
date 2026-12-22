using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MainMenuButtons : MonoBehaviour
{
    [SerializeField] private GameObject playerSetupScreen;
    [SerializeField] private LocalCheckpointContentSO checkpointContent;
    [SerializeField] private TMP_Text checkpointStatus;
    [SerializeField] private MainMenuCardNavigation cards;
    [SerializeField] private OnlineLobbyView onlineRoomSetup;
    [SerializeField] private Button rejoinButton;
    [SerializeField] private AudioSettingsWindow settings;
    [SerializeField] private HowToPlayWindow howToPlay;

    private PlayerSetupController playerSetup;
    private OnlineLobbyController onlineLobby;

    void Awake()
    {
        if (playerSetupScreen != null)
        {
            playerSetup = playerSetupScreen.GetComponentInChildren<PlayerSetupController>(true);
            playerSetupScreen.SetActive(false);
        }
        if (rejoinButton != null) rejoinButton.onClick.AddListener(RejoinMatch);
        OfferTheWayBack();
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

    public void OpenSettings()
    {
        if (settings == null) return;

        settings.transform.SetAsLastSibling();
        settings.Open();
    }

    public void OpenHowToPlay()
    {
        if (howToPlay != null) howToPlay.Open();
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
        OfferTheWayBack();
    }

    public void CloseOnlineLobby() => cards.ShowMenu();

    public void OpenHostGame() => OpenRoomForm(hosting: true);

    public void OpenJoinGame() => OpenRoomForm(hosting: false);

    private void OpenRoomForm(bool hosting)
    {
        if (cards.CanOpenRoom && onlineRoomSetup != null) ShowRoomForm(hosting, null, PhotonRegion.Automatic);
    }

    private void ShowRoomForm(bool hosting, string code, PhotonRegion region, SavedSeat seat = null)
    {
        onlineLobby ??= new OnlineLobbyController(onlineRoomSetup, SetRoomOpen);
        onlineLobby.Open(hosting, code, region, seat);
    }

    private void SetRoomOpen(bool open)
    {
        cards.SetModalOpen(open);
        if (!open) OfferTheWayBack();
    }

    // The button only exists while there is a match to come back to.
    private void OfferTheWayBack()
    {
        if (rejoinButton != null) rejoinButton.gameObject.SetActive(SavedSeatFile.Load() != null);
    }

    private void RejoinMatch()
    {
        SavedSeat seat = SavedSeatFile.Load();
        if (seat != null && cards.CanOpenRoom && onlineRoomSetup != null)
            ShowRoomForm(false, seat.RoomCode, PhotonRegionCatalog.FromCode(seat.Region) ?? PhotonRegion.Automatic, seat);
        else OfferTheWayBack();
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
