public interface ISaveSystem
{
    CheckpointSaveResult Save(MatchSnapshot snapshot);
    CheckpointLoadResult Load();
}
