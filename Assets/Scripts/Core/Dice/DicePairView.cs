using System;
using UnityEngine;
using UnityEngine.Serialization;

public sealed class DicePairView : MonoBehaviour
{
    private static readonly int WaitingForRollParameter =
        Animator.StringToHash("WaitingForRoll");

    [SerializeField] private DieView dieA;
    [SerializeField] private DieView dieB;
    [FormerlySerializedAs("_anim")]
    [SerializeField] private Animator animator;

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

        if (animator == null)
        {
            animator = GetComponent<Animator>();
        }

        if (animator == null || animator.runtimeAnimatorController == null)
        {
            throw new InvalidOperationException(
                $"{name} must have a configured Animator for the dice-pair presentation.");
        }

        animator.SetBool(WaitingForRollParameter, false);
    }

    private void OnEnable()
    {
        dieA.RollFinished += HandleDieFinished;
        dieB.RollFinished += HandleDieFinished;
    }

    private void OnDisable()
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

    public void ShowWaitingForRoll()
    {
        if (IsRolling)
        {
            throw new InvalidOperationException(
                "The dice cannot wait for a roll while they are already rolling.");
        }

        animator.SetBool(WaitingForRollParameter, true);
    }

    public void PlayRoll(DiceRoll roll)
    {
        if (IsRolling)
        {
            throw new InvalidOperationException("The dice are already rolling.");
        }

        animator.SetBool(WaitingForRollParameter, false);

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
            RollAnimationFinished?.Invoke(currentRoll);
        }
    }
}
