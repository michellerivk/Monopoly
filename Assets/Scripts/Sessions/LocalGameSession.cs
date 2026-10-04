using UnityEngine;

public class LocalGameSession : MonoBehaviour
{
    
    // TEST
    [SerializeField] private DicePairView dicePairView;
    [SerializeField] private DiceController diceController;

    [ContextMenu("Test Roll")]
    public void TestRoll()
    {
        DiceRoll roll = diceController.RollDice();

        Debug.Log(
            $"A: {roll.DieA}, B: {roll.DieB}, Total: {roll.Total}");

        dicePairView.PlayRoll(roll);
    }
}
