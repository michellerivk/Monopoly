using System;

internal sealed class OnlineLobbyController : IDisposable
{
    private readonly OnlineLobbyView view;
    private readonly NetworkGameSession session;
    private readonly Action<bool> setModalOpen;
    private bool hosting;
    private bool closing;
    private bool disposed;

    public OnlineLobbyController(OnlineLobbyView view, Action<bool> setModalOpen)
    {
        this.view = view;
        session = view.Session;
        this.setModalOpen = setModalOpen;
        view.SubmitButton.onClick.AddListener(Submit);
        view.CloseButton.onClick.AddListener(Close);
        session.Changed += Refresh;
    }

    public void Open(bool hostGame)
    {
        if (disposed) return;

        hosting = hostGame;
        setModalOpen(true);
        view.Open(hosting);
    }

    private void Submit()
    {
        if (disposed || closing) return;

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
        if (disposed || closing || session.State is NetworkConnectionState.Connecting or NetworkConnectionState.Leaving)
            return;

        closing = true;
        try
        {
            if (session.State == NetworkConnectionState.Connected)
                await session.LeaveAsync();

            if (disposed) return;
            view.gameObject.SetActive(false);
            setModalOpen(false);
        }
        finally
        {
            closing = false;
        }
    }

    private void Refresh() =>
        view.Render(hosting, session.State, session.Message, session.Invite, session.RegionDisplayName, session.PlayerNames);

    public void Dispose()
    {
        if (disposed) return;

        disposed = true;
        session.Changed -= Refresh;
        if (view == null) return;

        view.SubmitButton.onClick.RemoveListener(Submit);
        view.CloseButton.onClick.RemoveListener(Close);
    }
}
