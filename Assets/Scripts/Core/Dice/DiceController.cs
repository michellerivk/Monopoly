using System;
using UnityEngine;

// Creates the logic methods for the dice
public readonly struct DiceRoll
{
    public int DieA { get; }
    public int DieB { get; }
    public int Total => DieA + DieB;

    public DiceRoll(int dieA, int dieB)
    {
        if (dieA < 1 || dieA > 6)
        {
            throw new ArgumentOutOfRangeException(
                nameof(dieA), dieA, "Die value must be between 1 and 6.");
        }

        if (dieB < 1 || dieB > 6)
        {
            throw new ArgumentOutOfRangeException(
                nameof(dieB), dieB, "Die value must be between 1 and 6.");
        }

        DieA = dieA;
        DieB = dieB;
    }
}

public class DiceController : MonoBehaviour
{
    public DiceRoll RollDice()
    {
        int dieA = UnityEngine.Random.Range(1, 7);
        int dieB = UnityEngine.Random.Range(1, 7);
        
        return new DiceRoll(dieA, dieB);
    } 

    // TEST
    [SerializeField] private DicePairView dicePairView;

    [ContextMenu("Test Roll")]
    public void TestRoll()
    {
        DiceRoll roll = RollDice();

        Debug.Log(
            $"A: {roll.DieA}, B: {roll.DieB}, Total: {roll.Total}");

        dicePairView.PlayRoll(roll);
    }
}
