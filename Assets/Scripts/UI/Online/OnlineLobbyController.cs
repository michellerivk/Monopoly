using System;
using UnityEngine;

internal sealed class OnlineLobbyController : IDisposable
{
    private readonly OnlineLobbyView view;
    private readonly NetworkGameSession session;
    private bool disposed;

    private OnlineLobbyController(OnlineLobbyView view, NetworkGameSession session)
    {
        this.view = view;
        this.session = session;
        view.HostButton.onClick.AddListener(Host);
        view.JoinButton.onClick.AddListener(Join);
        view.LeaveButton.onClick.AddListener(Close);
        session.Changed += Refresh;
    }

    public static OnlineLobbyController Create(Transform parent)
    {
        OnlineLobbyView view = OnlineLobbyViewFactory.Create(parent);
        return new OnlineLobbyController(view, view.Panel.AddComponent<NetworkGameSession>());
    }

    public void Open()
    {
        if (disposed) return;

        view.SetVisible(true);
        Refresh();
    }

    public async void Close()
    {
        if (disposed || session.State is NetworkConnectionState.Connecting or NetworkConnectionState.Leaving) return;

        if (session.State == NetworkConnectionState.Connected)
        {
            await session.LeaveAsync();
            if (disposed || session.State == NetworkConnectionState.Failed) return;
        }

        view.SetVisible(false);
    }

    private void Host() => _ = session.HostAsync();

    private void Join() => _ = session.JoinAsync(view.EnteredInvite);

    private void Refresh() =>
        view.Render(session.State, session.Message, session.Invite, session.PeerCount, session.RegionDisplayName);

    public void Dispose()
    {
        if (disposed) return;

        disposed = true;
        session.Changed -= Refresh;
        view.HostButton.onClick.RemoveListener(Host);
        view.JoinButton.onClick.RemoveListener(Join);
        view.LeaveButton.onClick.RemoveListener(Close);
    }
}
