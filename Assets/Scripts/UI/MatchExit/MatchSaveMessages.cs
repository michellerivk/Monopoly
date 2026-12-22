using System;

// Tells players what happens to their match when they leave it.
public static class MatchSaveMessages
{
    public static string Describe(MatchSaveState state) => state switch
    {
        MatchSaveState.Saved =>
            "Your match is saved. To play on later, press CONTINUE LOCAL GAME in the main menu.",
        MatchSaveState.LastSaveFailed =>
            "The last save didn't work. If you leave now, your latest moves are lost.",
        MatchSaveState.NotSaved =>
            "This match isn't saved yet. If you leave now, you can't come back to it.",
        _ => throw new ArgumentOutOfRangeException(nameof(state), state, null)
    };
}
