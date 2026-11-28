public enum GameCommandStatus
{
    InvalidCommand,
    Accepted,
    UnknownActor,
    UnknownCommand,
    CommandIdConflict,
    StaleRevision,
    Busy,
    MatchFaulted,
    WrongActor,
    WrongPhase,
    InvalidDecision,
    InvalidTarget,
    RuleRejected
}
