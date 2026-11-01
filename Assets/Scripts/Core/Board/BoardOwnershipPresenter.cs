using System;
using UnityEngine;

public sealed class BoardOwnershipPresenter : MonoBehaviour
{
    [SerializeField] private BoardView boardView;
    [SerializeField] private BoardSpaceResolver boardSpaceResolver;
    [SerializeField] private LocalGameSession localGameSession;

    private void OnEnable()
    {
        if (boardSpaceResolver == null)
        {
            throw new InvalidOperationException($"{name} has no BoardSpaceResolver assigned.");
        }

        boardSpaceResolver.BoardState.OwnershipChanged += HandleOwnershipChanged;
    }

    private void OnDisable()
    {
        if (boardSpaceResolver != null)
        {
            boardSpaceResolver.BoardState.OwnershipChanged -= HandleOwnershipChanged;
        }
    }

    private void HandleOwnershipChanged(PropertyDefinitionSO property, PlayerState owner)
    {
        if (boardView == null)
        {
            throw new InvalidOperationException($"{name} has no BoardView assigned.");
        }

        BoardSpaceView spaceView = boardView.GetSpaceView(property);
        if (owner == null)
        {
            spaceView.ClearOwner();
            return;
        }

        if (localGameSession == null)
        {
            throw new InvalidOperationException($"{name} has no LocalGameSession assigned.");
        }

        PawnController pawn = localGameSession.GetPawnForPlayer(owner);
        Renderer pawnRenderer = pawn.GetComponentInChildren<Renderer>(true);
        if (pawnRenderer == null)
        {
            throw new InvalidOperationException($"{pawn.name} has no Renderer for its player color.");
        }

        spaceView.SetOwnerColor(pawnRenderer.sharedMaterial.color);
    }
}
