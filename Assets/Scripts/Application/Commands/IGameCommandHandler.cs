using System.Collections.Generic;

public interface IGameCommandHandler
{
    IReadOnlyList<GameCommandKind> Kinds { get; }
    GameCommandStatus Execute(GameCommandActor actor, GameCommand command);
}
