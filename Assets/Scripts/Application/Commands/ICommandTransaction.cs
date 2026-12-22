public interface ICommandTransaction
{
    void Begin();
    void Rollback();
    void Publish();
}
