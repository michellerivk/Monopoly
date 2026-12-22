public interface IDoublesRule
{
    int ConsecutiveDoubles { get; }
    void BeginTurn();
    void RestoreCounter(int count);
    DoublesRollOutcome Evaluate(DiceRoll roll);
}
