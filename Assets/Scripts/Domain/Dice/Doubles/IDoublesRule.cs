public interface IDoublesRule
{
    void BeginTurn();
    DoublesRollOutcome Evaluate(DiceRoll roll);
}