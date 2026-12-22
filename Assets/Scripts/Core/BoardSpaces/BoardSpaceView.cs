using System;
using UnityEngine;

public sealed class BoardSpaceView : MonoBehaviour
{
    [Tooltip("Optional position where a pawn should stand. Uses this GameObject's transform when empty.")]
    [SerializeField] private Transform pawnAnchor;

    private BoardSpaceVisualView visualView;
    private BoardSpaceFaceView faceView;
    private BoardSpacePointerView pointerView;

    public int BoardIndex { get; private set; } = -1;
    public BoardSpaceSO Definition { get; private set; }
    public Transform PawnAnchor => pawnAnchor != null ? pawnAnchor : transform;

    public void Initialize(
        int boardIndex,
        BoardSpaceSO definition,
        IBoardSpaceInteractionSink interactionSink = null)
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

        faceView ??= GetComponentInChildren<BoardSpaceFaceView>(true);
        faceView?.Initialize(definition);

        pointerView ??= GetComponent<BoardSpacePointerView>();
        pointerView?.Initialize(definition, interactionSink);
    }

    public void SetOwnerColor(Color color)
    {
        visualView?.SetOwnerColor(color);
    }

    public void ClearOwner()
    {
        visualView?.ClearOwner();
    }

    public void SetMortgaged(bool mortgaged)
    {
        faceView?.SetMortgaged(mortgaged);
    }

    public void SetDevelopmentLevel(
        int developmentLevel,
        GameObject housePrefab,
        GameObject hotelPrefab)
    {
        visualView?.SetDevelopmentLevel(
            developmentLevel,
            housePrefab,
            hotelPrefab);
    }
}
