using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class OnlineLobbyView : MonoBehaviour
{
    [SerializeField] private NetworkGameSession session;
    [SerializeField] private GameObject roomForm;
    [SerializeField] private GameObject connectedRoom;
    [SerializeField] private TMP_InputField nameInput;
    [SerializeField] private TMP_InputField codeInput;
    [SerializeField] private OnlineRegionPicker region;
    [SerializeField] private TMP_Text heading;
    [SerializeField] private TMP_Text status;
    [SerializeField] private TMP_Text roomInfo;
    [SerializeField] private TMP_InputField roomCode;
    [SerializeField] private TMP_Text[] rosterLabels;
    [SerializeField] private Button submitButton;
    [SerializeField] private TMP_Text submitLabel;
    [SerializeField] private Button closeButton;

    private bool inRoom;

    internal NetworkGameSession Session => session;
    internal string PlayerName => nameInput.text;
    internal string EnteredCode => codeInput.text;
    internal PhotonRegion SelectedRegion => region.SelectedRegion;
    internal Button SubmitButton => submitButton;
    internal Button CloseButton => closeButton;

    internal void Open(bool hosting)
    {
        inRoom = false;
        codeInput.SetTextWithoutNotify(string.Empty);
        region.ResetSelection();
        gameObject.SetActive(true);
        Render(hosting, NetworkConnectionState.Idle, string.Empty, null, null, Array.Empty<string>());
    }

    internal void Render(bool hosting, NetworkConnectionState state, string message, string code, string regionName,
        IReadOnlyList<string> players)
    {
        bool connected = state == NetworkConnectionState.Connected;
        bool busy = state is NetworkConnectionState.Connecting or NetworkConnectionState.Leaving;
        inRoom = connected || (inRoom && state == NetworkConnectionState.Leaving);

        roomForm.SetActive(!inRoom);
        codeInput.gameObject.SetActive(!hosting);
        connectedRoom.SetActive(inRoom);
        heading.text = inRoom ? "ONLINE ROOM" : hosting ? "HOST GAME" : "JOIN GAME";

        if (connected)
        {
            roomInfo.text = $"Room code · {regionName}";
            if (roomCode.text != code) roomCode.SetTextWithoutNotify(code);
            for (int index = 0; index < rosterLabels.Length; index++)
                rosterLabels[index].text = index < players.Count ? players[index] : "Waiting for player…";
        }

        status.text = string.IsNullOrEmpty(message) && !hosting ? "Use the region shown in the host’s room." : message;
        submitLabel.text = inRoom ? "LEAVE ROOM" : hosting ? "CREATE ROOM" : "JOIN ROOM";
        if (!NetworkGameSession.IsAvailable)
            status.text = "Online rooms are available in development builds.";

        submitButton.interactable = !busy && (connected || NetworkGameSession.IsAvailable);
        closeButton.interactable = !busy;
        region.SetInteractable(!busy);
        nameInput.interactable = !busy;
        codeInput.interactable = !busy;
    }
}
