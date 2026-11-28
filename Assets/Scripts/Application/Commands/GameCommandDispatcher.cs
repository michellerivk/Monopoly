using System;
using System.Collections.Generic;
using System.Linq;

public sealed class GameCommandDispatcher : IGameCommandDispatcher
{
    private readonly object gate = new();
    private readonly Func<int, bool> isRosterSeat;
    private readonly ICommandTransaction transaction;
    private readonly Dictionary<GameCommandKind, IGameCommandHandler> handlers = new();
    private readonly Dictionary<(int Seat, Guid Id), (GameCommand Command, GameCommandResult Result)> receipts = new();
    private bool executing;
    private bool applying;
    private long revision;
    private Exception fault;
    private Exception publicationFault;

    public GameCommandDispatcher(Func<int, bool> isRosterSeat, params IGameCommandHandler[] handlers)
        : this(isRosterSeat, null, handlers) { }

    public GameCommandDispatcher(Func<int, bool> isRosterSeat, ICommandTransaction transaction,
        params IGameCommandHandler[] handlers)
    {
        this.isRosterSeat = isRosterSeat ?? throw new ArgumentNullException(nameof(isRosterSeat));
        this.transaction = transaction;
        foreach (IGameCommandHandler handler in handlers)
            foreach (GameCommandKind kind in handler.Kinds)
                this.handlers.Add(kind, handler);
    }

    public long Revision { get { lock (gate) return revision; } }
    public Exception Fault { get { lock (gate) return fault; } }
    public Exception PublicationFault { get { lock (gate) return publicationFault; } }

    public GameCommandResult Dispatch(GameCommandActor actor, GameCommand command)
    {
        lock (gate) return DispatchCore(actor, command);
    }

    public T ReadAtBoundary<T>(Func<long, T> read)
    {
        lock (gate)
        {
            if (applying || fault != null)
                throw new InvalidOperationException("Match state requires a stable command boundary.");
            return read(revision);
        }
    }

    public T CaptureAtBoundary<T>(Func<long, IReadOnlyList<CommandReceiptSnapshot>, T> capture) =>
        ReadAtBoundary(currentRevision => capture(currentRevision, receipts
            .Select(entry => new CommandReceiptSnapshot(entry.Key.Seat, entry.Value.Command, entry.Value.Result))
            .OrderBy(entry => entry.Result.Revision)
            .ToArray()));

    public void RestoreReceipts(MatchSnapshot snapshot)
    {
        lock (gate)
        {
            if (executing || fault != null || revision != 0 || receipts.Count != 0)
                throw new InvalidOperationException("Receipt restoration requires a fresh dispatcher.");

            foreach (CommandReceiptSnapshot entry in snapshot.Receipts)
                receipts.Add((entry.ActorSeatId, entry.Command.CommandId), (entry.Command, entry.Result));
            revision = snapshot.Revision;
        }
    }

    private GameCommandResult DispatchCore(GameCommandActor actor, GameCommand command)
    {
        if (actor == null || !isRosterSeat(actor.SeatId)) return Result(GameCommandStatus.UnknownActor);
        if (command == null || !command.IsWellFormed) return Result(GameCommandStatus.InvalidCommand);

        var key = (actor.SeatId, command.CommandId);
        if (receipts.TryGetValue(key, out var receipt))
        {
            return receipt.Command.HasSameContents(command)
                ? receipt.Result
                : Result(GameCommandStatus.CommandIdConflict);
        }

        if (executing) return Result(GameCommandStatus.Busy);
        if (fault != null || revision == long.MaxValue) return Result(GameCommandStatus.MatchFaulted);
        if (command.ExpectedRevision != revision) return Result(GameCommandStatus.StaleRevision);
        if (!handlers.TryGetValue(command.Kind, out IGameCommandHandler handler))
            return Result(GameCommandStatus.UnknownCommand);

        executing = true;
        applying = true;
        try
        {
            GameCommandResult result = Apply(handler, actor, command, key);
            applying = false;
            if (result.IsAccepted)
            {
                try { transaction?.Publish(); }
                catch (Exception error) { publicationFault = error; }
            }
            return result;
        }
        finally
        {
            applying = false;
            executing = false;
        }
    }

    private GameCommandResult Apply(IGameCommandHandler handler, GameCommandActor actor, GameCommand command,
        (int Seat, Guid Id) key)
    {
        bool rollingBack = false;
        try
        {
            transaction?.Begin();
            GameCommandStatus status = handler.Execute(actor, command);
            if (status != GameCommandStatus.Accepted)
            {
                rollingBack = true;
                transaction?.Rollback();
                return Result(status);
            }

            GameCommandResult accepted = new(status, revision + 1);
            receipts.Add(key, (command, accepted));
            revision = accepted.Revision;
            return accepted;
        }
        catch (Exception error)
        {
            fault = error;
            if (!rollingBack)
            {
                try { transaction?.Rollback(); }
                catch (Exception rollbackError) { fault = new AggregateException(error, rollbackError); }
            }
            return Result(GameCommandStatus.MatchFaulted);
        }
    }

    private GameCommandResult Result(GameCommandStatus status) => new(status, revision);
}
