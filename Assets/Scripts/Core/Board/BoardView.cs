using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class BoardView : MonoBehaviour
{
    [SerializeField] private BoardDefinitionSO boardDefinition;
    [Tooltip("Component that receives tile hover/click interactions.")]
    [SerializeField] private MonoBehaviour interactionSinkBehaviour;

    [Tooltip("Physical spaces in movement order, starting with GO at index 0.")]
    [SerializeField] private List<BoardSpaceView> spaceViews = new();

    private bool isInitialized;

    public BoardDefinitionSO Definition => boardDefinition;
    public int SpaceCount => spaceViews.Count;

    private void Awake()
    {
        InitializeSpaceViews();
    }

    public void InitializeSpaceViews()
    {
        if (boardDefinition == null)
        {
            throw new InvalidOperationException($"{name} has no board definition assigned.");
        }

        if (boardDefinition.SpaceCount == 0)
        {
            throw new InvalidOperationException($"{name}'s board definition has no spaces.");
        }

        if (spaceViews.Count != boardDefinition.SpaceCount)
        {
            throw new InvalidOperationException(
                $"{name} has {spaceViews.Count} space views, but its board definition has " +
                $"{boardDefinition.SpaceCount} spaces.");
        }

        IBoardSpaceInteractionSink interactionSink = interactionSinkBehaviour as IBoardSpaceInteractionSink;
        if (interactionSinkBehaviour != null && interactionSink == null)
        {
            throw new InvalidOperationException(
                $"{interactionSinkBehaviour.name} does not accept board-space interactions.");
        }

        for (int index = 0; index < spaceViews.Count; index++)
        {
            BoardSpaceView spaceView = spaceViews[index];
            if (spaceView == null)
            {
                throw new InvalidOperationException($"The space view at index {index} is missing.");
            }

            BoardSpaceSO spaceDefinition = boardDefinition.GetSpaceAt(index);
            if (spaceDefinition == null)
            {
                throw new InvalidOperationException($"The board definition has no space at index {index}.");
            }

            spaceView.Initialize(index, spaceDefinition, interactionSink);
        }

        isInitialized = true;
    }

    public BoardSpaceView GetSpaceViewAt(int index)
    {
        EnsureInitialized();

        if (index < 0 || index >= spaceViews.Count)
        {
            throw new ArgumentOutOfRangeException(
                nameof(index),
                index,
                $"Board-space index must be between 0 and {spaceViews.Count - 1}.");
        }

        return spaceViews[index];
    }

    public BoardSpaceSO GetSpaceDefinitionAt(int index)
    {
        EnsureInitialized();
        return boardDefinition.GetSpaceAt(index);
    }

    public BoardSpaceView GetSpaceView(PropertyDefinitionSO property)
    {
        if (property == null)
        {
            throw new ArgumentNullException(nameof(property));
        }

        EnsureInitialized();
        foreach (BoardSpaceView spaceView in spaceViews)
        {
            if (spaceView.Definition == property)
            {
                return spaceView;
            }
        }

        throw new ArgumentException(
            $"{property.name} is not part of this board.", nameof(property));
    }

    [ContextMenu("Collect Space Views In Hierarchy Order")]
    private void CollectSpaceViewsInHierarchyOrder()
    {
        spaceViews.Clear();
        GetComponentsInChildren(true, spaceViews);

#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(this);
#endif
    }

    private void EnsureInitialized()
    {
        if (!isInitialized)
        {
            InitializeSpaceViews();
        }
    }
}
