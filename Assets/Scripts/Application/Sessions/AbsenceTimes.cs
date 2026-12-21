// How long the others wait for a player who is away.
public sealed class AbsenceTimes
{
    public AbsenceTimes(double beforePlaying, double betweenMoves, double unpaidDebt)
    {
        BeforePlaying = beforePlaying;
        BetweenMoves = betweenMoves;
        UnpaidDebt = unpaidDebt;
    }

    // Until the host makes the first move for someone who lost the connection.
    public double BeforePlaying { get; }

    // Lets everyone follow what happens.
    public double BetweenMoves { get; }

    // Until the match ends, because nobody else can sell the property of the player who is away.
    public double UnpaidDebt { get; }
}
