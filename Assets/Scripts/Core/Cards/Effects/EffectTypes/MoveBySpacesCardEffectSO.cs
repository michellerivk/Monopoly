using System;
using UnityEngine;

[CreateAssetMenu(fileName = "MoveBySpaces Effect", menuName = "Cards/Effects/MoveBySpaces")]
public sealed class MoveBySpacesCardEffectSO : CardEffectSO
{
    [Tooltip("Positive values move forward. Negative values move backward.")]
    [SerializeField] private int spacesToMove = 1;

    public override bool ResolveDestinationSpace => true;

    public override void Resolve(CardEffectContext context, Action completed)
    {
        ValidateArguments(context, completed);

        if (spacesToMove == 0)
        {
            throw new InvalidOperationException(
                $"{name} must move by a non-zero number of spaces.");
        }

        if (spacesToMove > 0)
        {
            MoveForward(context.Pawn, spacesToMove, completed);
            return;
        }

        int spaceCount = context.BoardDefinition.SpaceCount;
        int targetSpaceIndex =
            (context.Pawn.CurrentSpaceIndex + spacesToMove) % spaceCount;
        targetSpaceIndex = (targetSpaceIndex + spaceCount) % spaceCount;

        context.Pawn.MoveDirectlyToSpace(targetSpaceIndex, completed);
    }
}
