using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Board Definition", menuName = "Board/Board Definition")]
public sealed class BoardDefinitionSO : ScriptableObject
{
    [SerializeField] private List<BoardSpaceSO> spaces = new();
    [SerializeField] private MatchContentIdsSO snapshotContent;

    internal MatchContentIdsSO SnapshotContent => snapshotContent;
    public IReadOnlyList<BoardSpaceSO> Spaces => spaces;
    public int SpaceCount => spaces.Count;

    public BoardSpaceSO GetSpaceAt(int index)
    {
        if (index < 0 || index >= spaces.Count)
        {
            throw new ArgumentOutOfRangeException(
                nameof(index),
                index,
                $"Board-space index must be between 0 and {spaces.Count - 1}.");
        }

        return spaces[index];
    }

    public int FindSpaceIndex(BoardSpaceType spaceType)
    {
        for (int index = 0; index < spaces.Count; index++)
        {
            BoardSpaceSO space = spaces[index];
            if (space != null && space.SpaceType == spaceType)
            {
                return index;
            }
        }

        throw new InvalidOperationException($"The board has no {spaceType} space.");
    }

    public int FindSpaceIndex(BoardSpaceSO targetSpace)
    {
        if (targetSpace == null)
        {
            throw new ArgumentNullException(nameof(targetSpace));
        }

        for (int index = 0; index < spaces.Count; index++)
        {
            if (spaces[index] == targetSpace)
            {
                return index;
            }
        }

        throw new InvalidOperationException(
            $"{targetSpace.name} is not part of this board.");
    }

    public int CountPropertiesInGroup(PropertyGroup group)
    {
        int count = 0;

        foreach (BoardSpaceSO space in spaces)
        {
            if (space is PropertyDefinitionSO property &&
                property.Group == group)
            {
                count++;
            }
        }

        return count;
    }
}
