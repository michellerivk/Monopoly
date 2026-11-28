using System;
using System.Collections.Generic;

public sealed class GameCommandDispatcher : IGameCommandDispatcher
{
    private readonly object gate = new();
    private readonly Func<int, bool> isRosterSeat;
    private readonly Dictionary<GameCommandKind, IGameCommandHandler> handlers = new();
    private readonly Dictionary<(int Seat, Guid Id), (GameCommand Command, GameCommandResult Result)> receipts = new();
    private bool executing;
    private long revision;
    private Exception fault;

    public GameCommandDispatcher(Func<int, bool> isRosterSeat, params IGameCommandHandler[] handlers)
    {
        this.isRosterSeat = isRosterSeat ?? throw new ArgumentNullException(nameof(isRosterSeat));
        foreach (IGameCommandHandler handler in handlers)
            foreach (GameCommandKind kind in handler.Kinds)
                this.handlers.Add(kind, handler);
    }

    public long Revision { get { lock (gate) return revision; } }
    public Exception Fault { get { lock (gate) return fault; } }

    public GameCommandResult Dispatch(GameCommandActor actor, GameCommand command)
    {
        lock (gate) return DispatchCore(actor, command);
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
        try
        {
            GameCommandStatus status = handler.Execute(actor, command);
            if (status != GameCommandStatus.Accepted) return Result(status);

            revision++;
            GameCommandResult accepted = Result(status);
            receipts.Add(key, (command, accepted));
            return accepted;
        }
        catch (Exception error)
        {
            fault = error;
            return Result(GameCommandStatus.MatchFaulted);
        }
        finally { executing = false; }
    }

    private GameCommandResult Result(GameCommandStatus status) => new(status, revision);
}
