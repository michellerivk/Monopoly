using System;
using System.Collections;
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

    // Raised once for each die, with its place.
    public event Action<Vector3> DieHitTable;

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
        dieA.HitTable += HandleDieHitTable;
        dieB.HitTable += HandleDieHitTable;
    }

    private void OnDisable()
    {
        if (dieA != null)
        {
            dieA.RollFinished -= HandleDieFinished;
            dieA.HitTable -= HandleDieHitTable;
        }

        if (dieB != null)
        {
            dieB.RollFinished -= HandleDieFinished;
            dieB.HitTable -= HandleDieHitTable;
        }
    }

    public void ShowWaitingForRoll()
    {
        if (IsRolling)
        {
            throw new InvalidOperationException(
                "The dice cannot wait for a roll while they are already rolling.");
        }

        if (animator != null && animator.isActiveAndEnabled)
            animator.SetBool(WaitingForRollParameter, true);
    }

    internal IEnumerator Play(DiceRoll roll)
    {
        if (this == null) yield break;
        if (!CanAnimate)
        {
            SnapToRoll(roll);
            yield break;
        }

        try
        {
            PlayRoll(roll);
            float budget = Mathf.Max(dieA.EstimateRollSeconds(roll.DieA), dieB.EstimateRollSeconds(roll.DieB)) + 0.5f;
            while (IsRolling && CanAnimate && budget > 0f)
            {
                yield return null;
                budget -= Time.deltaTime;
            }
        }
        finally
        {
            if (IsRolling) SnapToRoll(roll);
        }
    }

    private bool CanAnimate => this != null && isActiveAndEnabled && dieA != null && dieB != null
        && dieA.CanAnimate && dieB.CanAnimate;

    private void PlayRoll(DiceRoll roll)
    {
        if (IsRolling)
        {
            throw new InvalidOperationException("The dice are already rolling.");
        }

        if (animator != null && animator.isActiveAndEnabled)
            animator.SetBool(WaitingForRollParameter, false);

        currentRoll = roll;
        rollsStillAnimating = 2;

        dieA.RollTo(roll.DieA);
        dieB.RollTo(roll.DieB);
    }

    private void HandleDieHitTable(Vector3 place) => DieHitTable?.Invoke(place);

    private void HandleDieFinished()
    {
        if (!IsRolling) return;
        rollsStillAnimating--;
        if (rollsStillAnimating == 0)
        {
            RollAnimationFinished?.Invoke(currentRoll);
        }
    }

    private void SnapToRoll(DiceRoll roll)
    {
        rollsStillAnimating = 0;
        if (animator != null && animator.isActiveAndEnabled)
            animator.SetBool(WaitingForRollParameter, false);
        if (dieA != null) dieA.SnapToFace(roll.DieA);
        if (dieB != null) dieB.SnapToFace(roll.DieB);
    }
}
