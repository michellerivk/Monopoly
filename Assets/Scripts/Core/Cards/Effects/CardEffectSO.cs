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
        CardEffectContext context,
        int spacesToMove,
        Action completed)
    {
        context.BoardSpaceResolver.MovePawnForward(context.Pawn, spacesToMove);
        completed.Invoke();
    }
}
