public interface IGameMessageQueue
{
    void Enqueue(string message);
    void Clear();
}
