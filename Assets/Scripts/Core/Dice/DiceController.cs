using UnityEngine;

public class DiceController : MonoBehaviour, IDiceRollSource
{
    public DiceRoll RollDice()
    {
        int dieA = UnityEngine.Random.Range(1, 7);
        int dieB = UnityEngine.Random.Range(1, 7);

        return new DiceRoll(dieA, dieB);
    }
}
