using System.Collections.Generic;
using System.Linq;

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

    // Enough to answer a repeated command. Older ones are refused by their revision anyway.
    public static IEnumerable<CommandReceiptSnapshot> LatestPerSeat(IEnumerable<CommandReceiptSnapshot> receipts) =>
        receipts.GroupBy(receipt => receipt.ActorSeatId)
            .Select(seat => seat.OrderBy(receipt => receipt.Result.Revision).Last())
            .OrderBy(receipt => receipt.Result.Revision);
}
