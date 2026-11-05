using System;
using UnityEngine;

public abstract class CardEffectSO : ScriptableObject
{
    [Header("Presentation")]
    [SerializeField, Tooltip("Icon displayed when a card uses this effect.")]
    private Sprite icon;

    public Sprite Icon => icon;
    public virtual bool ResolveDestinationSpace => false;
    public virtual bool RetainCardAfterResolution => false;

    public abstract void Resolve(CardEffectContext context, Action completed);

    protected static void ValidateArguments(
        CardEffectContext context,
        Action completed)
    {
        if (context == null)
        {
            throw new ArgumentNullException(nameof(context));
        }

        if (completed == null)
        {
            throw new ArgumentNullException(nameof(completed));
        }
    }

    protected static void MoveForward(
        PawnController pawn,
        int spacesToMove,
        Action completed)
    {
        if (spacesToMove < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(spacesToMove));
        }

        if (pawn.IsMoving)
        {
            throw new InvalidOperationException($"{pawn.name} is already moving.");
        }

        void HandleMovementEnded()
        {
            pawn.MovementEnded -= HandleMovementEnded;
            completed.Invoke();
        }

        pawn.MovementEnded += HandleMovementEnded;

        try
        {
            pawn.MoveSpaces(spacesToMove);
        }
        catch
        {
            pawn.MovementEnded -= HandleMovementEnded;
            throw;
        }
    }
}
