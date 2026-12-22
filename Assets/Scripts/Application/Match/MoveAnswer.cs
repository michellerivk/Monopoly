using System;

// The host's answer to one move of a guest.
public sealed class MoveAnswer
{
    public MoveAnswer(Guid commandId, GameCommandResult result)
    {
        CommandId = commandId;
        Result = result;
    }

    public Guid CommandId { get; }
    public GameCommandResult Result { get; }
}
