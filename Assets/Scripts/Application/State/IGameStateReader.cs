public interface IGameStateReader
{
    GameStateView Read(GameCommandActor actor);
}
