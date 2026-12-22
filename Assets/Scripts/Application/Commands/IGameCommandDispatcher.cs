public interface IGameCommandDispatcher
{
    long Revision { get; }
    GameCommandResult Dispatch(GameCommandActor actor, GameCommand command);
}
