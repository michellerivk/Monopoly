using System;

public interface IMatchEventRecorder
{
    void Record(MatchEvent matchEvent);

    // Holds back everything the operation records until it has finished.
    void Together(Action operation);
}
