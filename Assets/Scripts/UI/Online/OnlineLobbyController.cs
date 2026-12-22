using System;
using System.Threading.Tasks;
using UnityEngine;

internal sealed class OnlineLobbyController : IDisposable
{
    private readonly OnlineLobbyView view;
    private readonly OnlineLobbyPresenter presenter;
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
        presenter = new OnlineLobbyPresenter(view.Settings.Pawns);
        view.PrimaryRequested += UsePrimary;
        view.LeaveRequested += Close;
        view.PawnRequested += ChoosePawn;
        view.KickRequested += Kick;
        view.NameChanged += Rename;
    }

    // Lobby actions only make sense while the room is connected.
    private OnlineLobby Lobby => !disposed && session != null && session.State == NetworkConnectionState.Connected
        ? session.Lobby
        : null;

    public async void Open(bool hostGame, string code = null, PhotonRegion region = PhotonRegion.Automatic,
        SavedSeat seat = null)
    {
        if (disposed || opening || closing) return;

        hosting = hostGame;
        opening = true;
        setModalOpen(true);
        view.Open(code, region);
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

            room.Configure(view.Settings.CreateRules(), view.Settings.CreateTimeouts());
            Attach(room);
            if (seat != null) _ = RejoinAsync(seat);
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

    private async Task RejoinAsync(SavedSeat seat)
    {
        NetworkGameSession room = session;
        await room.RejoinAsync(seat);
        // The room is gone or does not want this player, so there is no way back any more.
        if (room.Failure is SessionFailure.RoomNotFound or SessionFailure.RoomClosed or SessionFailure.Kicked)
            SavedSeatFile.Open().Clear();
    }

    private void UsePrimary()
    {
        if (disposed || opening || closing || session == null) return;

        if (session.State == NetworkConnectionState.Idle) Connect();
        else if (Lobby is { State: not null } lobby) UseLobbyPrimary(lobby);
    }

    private void Connect()
    {
        if (!session.TrySelectRegion(view.SelectedRegion)) return;

        _ = hosting ? session.HostAsync(view.PlayerName) : session.JoinAsync(view.EnteredCode, view.PlayerName);
    }

    private static void UseLobbyPrimary(OnlineLobby lobby)
    {
        if (!lobby.IsHost) lobby.Submit(LobbyRequest.SetReady(lobby.LocalSeat?.IsReady != true));
        else if (lobby.State.Phase == LobbyPhase.Open) lobby.Start();
        else lobby.CancelStart();
    }

    private void ChoosePawn()
    {
        if (Lobby is not { LocalSeat: not null } lobby) return;

        view.PawnDialog.Show(view.Settings.Pawns.Pawns, presenter.PresentPawns(lobby.State, lobby.LocalSeat),
            index => Lobby?.Submit(LobbyRequest.ChoosePawn(view.Settings.Pawns.Pawns[index].PawnId)));
    }

    private void Kick(string key) => Lobby?.Kick(key);

    private void Rename(string name)
    {
        if (Lobby is { LocalSeat: not null } lobby && lobby.LocalSeat.Name != name)
            lobby.Submit(LobbyRequest.Rename(name));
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

            view.Close();
            setModalOpen(false);
        }
        finally
        {
            closing = false;
        }
    }

    private bool IsChangingConnection => session != null &&
        session.State is NetworkConnectionState.Connecting or NetworkConnectionState.Migrating or NetworkConnectionState.Leaving;

    private void Attach(NetworkGameSession room)
    {
        if (session is not null) session.Changed -= Refresh;
        session = room;
        if (session is not null) session.Changed += Refresh;
    }

    private void Refresh() => view.Render(presenter.Present(session, hosting, opening));

    // Closing the menu does not close the room, so an online match can continue in another scene.
    public void Dispose()
    {
        if (disposed) return;

        disposed = true;
        Attach(null);
        view.PrimaryRequested -= UsePrimary;
        view.LeaveRequested -= Close;
        view.PawnRequested -= ChoosePawn;
        view.KickRequested -= Kick;
        view.NameChanged -= Rename;
    }
}
