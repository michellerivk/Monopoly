using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Covers the board until everyone is ready to play. After that only the way out remains.
[DisallowMultipleComponent]
public sealed class OnlineMatchPanel : MonoBehaviour
{
    [SerializeField] private GameObject waiting;
    [SerializeField] private TMP_Text heading;
    [SerializeField] private TMP_Text players;
    [SerializeField] private TMP_Text status;
    [SerializeField] private Button leaveButton;
    [SerializeField] private Button leaveMatchButton;
    [SerializeField] private ConfirmButton endMatchButton;

    private NetworkGameSession session;

    internal void Open(NetworkGameSession room, Action leave, Action endMatch)
    {
        session = room;
        session.Changed += Refresh;
        leaveButton.onClick.AddListener(() => leave());
        leaveMatchButton.onClick.AddListener(() => leave());
        endMatchButton.Confirmed += endMatch;
        gameObject.SetActive(true);
        Refresh();
    }

    private void OnDestroy()
    {
        if (session is not null) session.Changed -= Refresh;
    }

    private void Refresh()
    {
        OnlineMatchPanelModel model = OnlineMatchPresenter.Present(session.State, session.Lobby?.State,
            session.Lobby?.LocalSeat);
        waiting.SetActive(model.IsWaiting);
        leaveMatchButton.gameObject.SetActive(!model.IsWaiting);
        endMatchButton.gameObject.SetActive(model.CanEndMatch);
        heading.text = model.Heading;
        players.text = model.Players;
        status.text = model.Status;
        leaveButton.interactable = model.CanLeave;
    }
}
