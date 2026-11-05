using System;
using UnityEngine;

public enum NearestPropertyType
{
    AnyOwnable,
    Street,
    Railroad,
    Utility
}

public enum PropertyOwnershipRequirement
{
    Any,
    Unowned,
    Owned,
    OwnedByCurrentPlayer,
    OwnedByOtherPlayer
}

[CreateAssetMenu(fileName = "Move To Nearest Property Effect", menuName = "Cards/Effects/Move To Nearest Property")]
public sealed class MoveToNearestPropertyCardEffectSO : CardEffectSO
{
    [SerializeField]
    private NearestPropertyType propertyType;

    [SerializeField]
    private PropertyOwnershipRequirement ownershipRequirement;

    [SerializeField, Min(1)] private int rentMultiplier = 1;
    [SerializeField, Min(0)] private int utilityDiceMultiplier;

    public override bool ResolveDestinationSpace => true;

    public override void Resolve(CardEffectContext context, Action completed)
    {
        ValidateArguments(context, completed);

        context.ConfigureDestinationRent(
            rentMultiplier,
            utilityDiceMultiplier);

        int spacesToMove = FindSpacesToNearestProperty(context);
        MoveForward(context.Pawn, spacesToMove, completed);
    }

    private int FindSpacesToNearestProperty(CardEffectContext context)
    {
        BoardDefinitionSO board = context.BoardDefinition;
        int currentIndex = context.Pawn.CurrentSpaceIndex;

        // Start at 1 so the pawn's current space is not selected.
        for (int distance = 1; distance <= board.SpaceCount; distance++)
        {
            int candidateIndex = (currentIndex + distance) % board.SpaceCount;

            if (board.GetSpaceAt(candidateIndex) is not PropertyDefinitionSO property)
            {
                continue;
            }

            if (MatchesPropertyType(property) && MatchesOwnership(context, property))
            {
                return distance;
            }
        }

        throw new InvalidOperationException(
            $"The board contains no property matching " +
            $"{propertyType} and {ownershipRequirement}.");
    }

    private bool MatchesPropertyType(PropertyDefinitionSO property)
    {
        return propertyType switch
        {
            NearestPropertyType.AnyOwnable => true,

            NearestPropertyType.Street =>
                property.Group != PropertyGroup.Railroad &&
                property.Group != PropertyGroup.Utility,

            NearestPropertyType.Railroad => property.Group == PropertyGroup.Railroad,

            NearestPropertyType.Utility => property.Group == PropertyGroup.Utility,

            _ => false
        };
    }

    private bool MatchesOwnership(CardEffectContext context, PropertyDefinitionSO property)
    {
        PlayerState owner =
            context.BoardSpaceResolver.BoardState.GetOwner(property);

        return ownershipRequirement switch
        {
            PropertyOwnershipRequirement.Any => true,
            PropertyOwnershipRequirement.Unowned => owner == null,
            PropertyOwnershipRequirement.Owned => owner != null,

            PropertyOwnershipRequirement.OwnedByCurrentPlayer =>
                owner == context.Player,

            PropertyOwnershipRequirement.OwnedByOtherPlayer =>
                owner != null && owner != context.Player,

            _ => false
        };
    }
}
