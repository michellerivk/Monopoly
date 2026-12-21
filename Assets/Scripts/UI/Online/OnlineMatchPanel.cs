using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Covers the board of an online match. It shows who is still loading and lets the player leave.
[DisallowMultipleComponent]
public sealed class OnlineMatchPanel : MonoBehaviour
{
    [SerializeField] private GameObject waitingCard;
    [SerializeField] private TMP_Text heading;
    [SerializeField] private TMP_Text players;
    [SerializeField] private TMP_Text status;
    [SerializeField] private Button leaveButton;

    private NetworkGameSession session;

    internal void Open(NetworkGameSession room, Action leave)
    {
        session = room;
        session.Changed += Refresh;
        leaveButton.onClick.AddListener(() => leave());
        gameObject.SetActive(true);
        Refresh();
    }

    private void OnDestroy()
    {
        if (session is not null) session.Changed -= Refresh;
    }

    private void Refresh()
    {
        OnlineMatchPanelModel model = OnlineMatchPresenter.Present(session.State, session.Lobby?.State);
        waitingCard.SetActive(model.IsWaiting);
        heading.text = model.Heading;
        players.text = model.Players;
        status.text = model.Status;
        leaveButton.interactable = model.CanLeave;
    }
}
