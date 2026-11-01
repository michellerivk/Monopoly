using System;
using UnityEngine;

public sealed class BoardSpaceView : MonoBehaviour
{
    [Tooltip("Optional position where a pawn should stand. Uses this GameObject's transform when empty.")]
    [SerializeField] private Transform pawnAnchor;

    private BoardSpaceVisualView visualView;

    public int BoardIndex { get; private set; } = -1;
    public BoardSpaceSO Definition { get; private set; }
    public Transform PawnAnchor => pawnAnchor != null ? pawnAnchor : transform;

    public void Initialize(int boardIndex, BoardSpaceSO definition)
    {
        if (boardIndex < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(boardIndex), boardIndex, "Board index cannot be negative.");
        }

        Definition = definition != null
            ? definition
            : throw new ArgumentNullException(nameof(definition));
            
        BoardIndex = boardIndex;

        visualView ??= GetComponentInChildren<BoardSpaceVisualView>(true);
        visualView?.Initialize(definition);
    }

    public void SetOwnerColor(Color color)
    {
        visualView?.SetOwnerColor(color);
    }

    public void ClearOwner()
    {
        visualView?.ClearOwner();
    }
}
