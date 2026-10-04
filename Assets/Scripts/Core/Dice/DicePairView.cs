using System;
using UnityEngine;

public sealed class DicePairView : MonoBehaviour
{
    [SerializeField] private DieView dieA;
    [SerializeField] private DieView dieB;
    [SerializeField] private Animator _anim;

    private int rollsStillAnimating;
    private DiceRoll currentRoll;

    public bool IsRolling => rollsStillAnimating > 0;

    public event Action<DiceRoll> RollAnimationFinished;

    private void Awake()
    {
        if (dieA == null || dieB == null)
        {
            throw new InvalidOperationException($"{name} must reference both die views.");
        }

        if (_anim == null) _anim = GetComponent<Animator>();

        dieA.RollFinished += HandleDieFinished;
        dieB.RollFinished += HandleDieFinished;
    }

    private void OnDestroy()
    {
        if (dieA != null)
        {
            dieA.RollFinished -= HandleDieFinished;
        }

        if (dieB != null)
        {
            dieB.RollFinished -= HandleDieFinished;
        }
    }

    public void PlayRoll(DiceRoll roll)
    {
        if (IsRolling)
        {
            // Event for turning of the button
            throw new InvalidOperationException("The dice are already rolling.");
        }

        //_anim.SetBool("Rolled", true); // TODO: start it only at the start of the turn

        currentRoll = roll;
        rollsStillAnimating = 2;

        dieA.RollTo(roll.DieA);
        dieB.RollTo(roll.DieB);
    }

    private void HandleDieFinished()
    {
        rollsStillAnimating--;
        if (rollsStillAnimating == 0)
        {
            _anim.SetBool("Rolled", false);
            RollAnimationFinished?.Invoke(currentRoll);
        }
    }
}
