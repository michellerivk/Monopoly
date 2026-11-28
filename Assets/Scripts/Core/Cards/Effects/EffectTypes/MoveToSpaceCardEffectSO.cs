using System;
using UnityEngine;

public enum CardMovementMode
{
    Direct,
    AdvanceForward
}

[CreateAssetMenu(
    fileName = "Move To Space Effect",
    menuName = "Cards/Effects/Move To Space")]
public sealed class MoveToSpaceCardEffectSO : CardEffectSO
{
    [SerializeField] private BoardSpaceSO targetSpace;
    [SerializeField] private CardMovementMode movementMode;

    public override bool ResolveDestinationSpace => true;

    public override void Resolve(CardEffectContext context, Action completed)
    {
        ValidateArguments(context, completed);

        if (targetSpace == null)
        {
            throw new InvalidOperationException(
                $"{name} has no target board space assigned.");
        }

        int targetSpaceIndex =
            context.BoardDefinition.FindSpaceIndex(targetSpace);

        switch (movementMode)
        {
            case CardMovementMode.Direct:
                context.BoardSpaceResolver.MovePawnDirect(context.Pawn, targetSpaceIndex);
                completed.Invoke();
                return;

            case CardMovementMode.AdvanceForward:
                int spacesToMove =
                    (targetSpaceIndex - context.Pawn.CurrentSpaceIndex +
                     context.BoardDefinition.SpaceCount) %
                    context.BoardDefinition.SpaceCount;

                MoveForward(context, spacesToMove, completed);
                return;

            default:
                throw new ArgumentOutOfRangeException(
                    nameof(movementMode),
                    movementMode,
                    "Unsupported card movement mode.");
        }
    }
}
