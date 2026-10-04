using System;
using UnityEngine;

[RequireComponent(typeof(Animator), typeof(Rigidbody))]
public sealed class DieView : MonoBehaviour
{
    private static readonly int FaceParameter = Animator.StringToHash("Face");
    private static readonly int RollParameter = Animator.StringToHash("Roll");
    private static readonly int Pulse = Animator.StringToHash("Pulse");
    private Quaternion startingLocalRotation;


    [SerializeField] private Animator animator;
    [SerializeField] private Rigidbody dieRigidbody;

    public bool IsRolling { get; private set; }

    public event Action RollFinished;

    private void Awake()
    {
        if (animator == null)
        {
            animator = GetComponent<Animator>();
        }

        if (dieRigidbody == null)
        {
            dieRigidbody = GetComponent<Rigidbody>();
        }

        dieRigidbody.isKinematic = true;
        dieRigidbody.useGravity = false;

        startingLocalRotation = transform.localRotation;
    }

    public void RollTo(int face)
    {
        if (face < 1 || face > 6)
        {
            throw new ArgumentOutOfRangeException(
                nameof(face), face, "Die face must be between 1 and 6.");
        }

        if (animator.runtimeAnimatorController == null)
        {
            throw new InvalidOperationException($"{name} has no dice Animator Controller assigned.");
        }
        float randomYaw = UnityEngine.Random.Range(0f, 360f);

        transform.localRotation =
            startingLocalRotation * Quaternion.Euler(0f, randomYaw, 0f);

        animator.speed = UnityEngine.Random.Range(0.88f, 1.12f);


        IsRolling = true;
        animator.SetInteger(FaceParameter, face);
        animator.ResetTrigger(RollParameter);
        animator.SetTrigger(RollParameter);
    }

    // Called by an Animation Event on the final frame of every generated roll clip.
    public void OnRollAnimationFinished()
    {
        if (!IsRolling)
        {
            return;
        }

        animator.speed = 1f;
        IsRolling = false;
        animator.SetTrigger(Pulse);
        RollFinished?.Invoke();
    }
}
