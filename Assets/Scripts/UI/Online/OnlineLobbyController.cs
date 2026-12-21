using System;
using UnityEngine;

internal sealed class OnlineLobbyController : IDisposable
{
    private readonly OnlineLobbyView view;
    private readonly Action<bool> setModalOpen;
    private NetworkGameSession session;
    private bool hosting;
    private bool opening;
    private bool closing;
    private bool disposed;

    public OnlineLobbyController(OnlineLobbyView view, Action<bool> setModalOpen)
    {
        this.view = view;
        this.setModalOpen = setModalOpen;
        view.SubmitButton.onClick.AddListener(Submit);
        view.CloseButton.onClick.AddListener(Close);
    }

    public async void Open(bool hostGame)
    {
        if (disposed || opening || closing) return;

        hosting = hostGame;
        opening = true;
        setModalOpen(true);
        view.Open();
        Refresh();
        try
        {
            NetworkGameSession room = await OnlineRoomLoader.GetOrLoadAsync();
            if (disposed)
            {
                // The menu closed while its room was loading.
                if (room.State == NetworkConnectionState.Idle) await room.CloseAsync();
                return;
            }

            Attach(room);
        }
        catch (Exception error)
        {
            Debug.LogException(error);
        }
        finally
        {
            opening = false;
        }

        if (!disposed) Refresh();
    }

    private void Submit()
    {
        if (disposed || opening || closing || session == null) return;

        if (session.State == NetworkConnectionState.Connected)
        {
            Close();
            return;
        }

        if (!session.TrySelectRegion(view.SelectedRegion)) return;

        _ = hosting ? session.HostAsync(view.PlayerName) : session.JoinAsync(view.EnteredCode, view.PlayerName);
    }

    private async void Close()
    {
        if (disposed || opening || closing || IsChangingConnection) return;

        closing = true;
        try
        {
            if (session != null) await session.CloseAsync();
            Attach(null);
            if (disposed) return;

            view.gameObject.SetActive(false);
            setModalOpen(false);
        }
        finally
        {
            closing = false;
        }
    }

    private bool IsChangingConnection =>
        session != null && session.State is NetworkConnectionState.Connecting or NetworkConnectionState.Leaving;

    private void Attach(NetworkGameSession room)
    {
        if (session is not null) session.Changed -= Refresh;
        session = room;
        if (session is not null) session.Changed += Refresh;
    }

    private void Refresh()
    {
        bool ready = session != null;
        view.Render(new OnlineLobbyModel
        {
            Hosting = hosting,
            RoomReady = ready,
            Busy = opening || IsChangingConnection,
            State = ready ? session.State : NetworkConnectionState.Idle,
            Status = StatusText(ready),
            Code = ready ? session.Invite : null,
            RegionName = ready ? session.RegionDisplayName : null,
            Players = ready ? session.PlayerNames : Array.Empty<string>()
        });
    }

    private string StatusText(bool ready)
    {
        if (!NetworkGameSession.IsAvailable) return OnlineFailureMessages.For(SessionFailure.OnlineUnavailable);
        if (!ready) return opening ? string.Empty : OnlineFailureMessages.For(SessionFailure.ConfigurationMissing);

        return session.State switch
        {
            NetworkConnectionState.Connecting => hosting ? "Creating room..." : "Joining room...",
            NetworkConnectionState.Connected => hosting ? "Room ready. Share the code and region." : "Joined the room.",
            NetworkConnectionState.Leaving => "Leaving room...",
            _ => OnlineFailureMessages.For(session.Failure)
        };
    }

    // Closing the menu does not close the room, so an online match can continue in another scene.
    public void Dispose()
    {
        if (disposed) return;

        disposed = true;
        Attach(null);
        if (view == null) return;

        view.SubmitButton.onClick.RemoveListener(Submit);
        view.CloseButton.onClick.RemoveListener(Close);
    }
}
