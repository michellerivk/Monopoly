using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class OnlineLobbyView : MonoBehaviour
{
    [SerializeField] private GameObject roomForm;
    [SerializeField] private GameObject connectedRoom;
    [SerializeField] private TMP_InputField nameInput;
    [SerializeField] private TMP_InputField codeInput;
    [SerializeField] private OnlineRegionPicker region;
    [SerializeField] private TMP_Text heading;
    [SerializeField] private TMP_Text status;
    [SerializeField] private TMP_Text roomInfo;
    [SerializeField] private TMP_InputField roomCode;
    [SerializeField] private OnlineLobbyPlayerRow[] rosterRows;
    [SerializeField] private Button submitButton;
    [SerializeField] private TMP_Text submitLabel;
    [SerializeField] private Button closeButton;

    private bool inRoom;

    internal string PlayerName => nameInput.text;
    internal string EnteredCode => codeInput.text;
    internal PhotonRegion SelectedRegion => region.SelectedRegion;
    internal Button SubmitButton => submitButton;
    internal Button CloseButton => closeButton;

    internal void Open()
    {
        inRoom = false;
        codeInput.SetTextWithoutNotify(string.Empty);
        region.ResetSelection();
        gameObject.SetActive(true);
    }

    internal void Render(OnlineLobbyModel model)
    {
        bool connected = model.State == NetworkConnectionState.Connected;
        inRoom = connected || (inRoom && model.State == NetworkConnectionState.Leaving);

        roomForm.SetActive(!inRoom);
        codeInput.gameObject.SetActive(!model.Hosting);
        connectedRoom.SetActive(inRoom);
        heading.text = inRoom ? "ONLINE ROOM" : model.Hosting ? "HOST GAME" : "JOIN GAME";

        if (connected)
        {
            roomInfo.text = $"Room code · {model.RegionName}";
            if (roomCode.text != model.Code) roomCode.SetTextWithoutNotify(model.Code);
            for (int index = 0; index < rosterRows.Length; index++)
                rosterRows[index].Render(index < model.Players.Count ? model.Players[index] : null);
        }

        status.text = string.IsNullOrEmpty(model.Status) && !model.Hosting
            ? "Use the region shown in the host’s room."
            : model.Status;
        submitLabel.text = inRoom ? "LEAVE ROOM" : model.Hosting ? "CREATE ROOM" : "JOIN ROOM";

        submitButton.interactable = model.RoomReady && !model.Busy && (connected || NetworkGameSession.IsAvailable);
        closeButton.interactable = !model.Busy;
        region.SetInteractable(!model.Busy);
        nameInput.interactable = !model.Busy;
        codeInput.interactable = !model.Busy;
    }
}
