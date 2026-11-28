public sealed class CommandReceiptSnapshot
{
    public CommandReceiptSnapshot(
        int actorSeatId, GameCommand command, GameCommandResult result)
    {
        ActorSeatId = actorSeatId;
        Command = command;
        Result = result;
    }

    public int ActorSeatId { get; }
    public GameCommand Command { get; }
    public GameCommandResult Result { get; }
}
