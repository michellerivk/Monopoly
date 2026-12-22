using System;
using UnityEngine;

[RequireComponent(typeof(Animator), typeof(Rigidbody))]
public sealed class DieView : MonoBehaviour
{
    private static readonly int FaceParameter = Animator.StringToHash("Face");
    private static readonly int RollParameter = Animator.StringToHash("Roll");
    private Quaternion startingLocalRotation;


    [SerializeField] private Animator animator;
    [SerializeField] private Rigidbody dieRigidbody;

    public bool IsRolling { get; private set; }
    internal bool CanAnimate => isActiveAndEnabled && animator != null && animator.isActiveAndEnabled
        && animator.runtimeAnimatorController != null;

    public event Action RollFinished;

    // The falling die has touched the table. It still bounces a little after that.
    public event Action<Vector3> HitTable;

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

    // Called by an Animation Event in the roll clips of the Gameplay scene.
    public void OnHitTable()
    {
        if (IsRolling) HitTable?.Invoke(transform.position);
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
        RollFinished?.Invoke();
    }

    internal float EstimateRollSeconds(int face)
    {
        AnimationClip clip = FindRollClip(face);
        float duration = clip != null ? clip.length : 1.15f;
        return duration / Mathf.Max(animator.speed, 0.01f);
    }

    internal void SnapToFace(int face)
    {
        IsRolling = false;
        if (animator == null || animator.runtimeAnimatorController == null) return;

        animator.speed = 1f;
        animator.ResetTrigger(RollParameter);
        if (animator.isActiveAndEnabled)
        {
            animator.Play($"Roll_{face}", 0, 1f);
            animator.Update(0f);
            return;
        }

        AnimationClip clip = FindRollClip(face);
        if (clip != null) clip.SampleAnimation(animator.gameObject, clip.length);
    }

    private AnimationClip FindRollClip(int face)
    {
        foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
        {
            if (clip.name == $"Roll_{face}") return clip;
        }
        return null;
    }
}
