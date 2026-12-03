using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal sealed class OnlineLobbyView
{
    private readonly GameObject panel;
    private readonly TMP_InputField invite;
    private readonly TMP_Text status;
    private readonly TMP_Text peers;
    private readonly TMP_Text leaveLabel;

    public OnlineLobbyView(GameObject panel, TMP_InputField invite, TMP_Text status, TMP_Text peers,
        Button hostButton, Button joinButton, Button leaveButton, TMP_Text leaveLabel)
    {
        this.panel = panel;
        this.invite = invite;
        this.status = status;
        this.peers = peers;
        this.leaveLabel = leaveLabel;
        HostButton = hostButton;
        JoinButton = joinButton;
        LeaveButton = leaveButton;
    }

    public GameObject Panel => panel;
    public string EnteredInvite => invite.text;
    public Button HostButton { get; }
    public Button JoinButton { get; }
    public Button LeaveButton { get; }

    public void SetVisible(bool visible) => panel.SetActive(visible);

    public void Render(NetworkConnectionState state, string message, string roomInvite, int peerCount, string regionName)
    {
        bool connected = state == NetworkConnectionState.Connected;
        bool busy = state is NetworkConnectionState.Connecting or NetworkConnectionState.Leaving;

        status.text = message;
        peers.text = connected ? $"{regionName}  ·  Connected peers: {peerCount}" : regionName;
        HostButton.interactable = !connected && !busy;
        JoinButton.interactable = !connected && !busy;
        LeaveButton.interactable = !busy;
        leaveLabel.text = connected ? "LEAVE ROOM" : "BACK";

        invite.interactable = !busy;
        invite.readOnly = connected;
        if (connected && invite.text != roomInvite) invite.SetTextWithoutNotify(roomInvite);
    }
}
