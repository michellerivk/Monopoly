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

    public abstract void Resolve(CardEffectContext context);

    protected static void ValidateContext(CardEffectContext context)
    {
        if (context == null) throw new ArgumentNullException(nameof(context));
    }
}
