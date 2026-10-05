using System;
using System.Collections;
using UnityEngine;

public class PawnController : MonoBehaviour
{
    [SerializeField] private BoardView boardView;
    [SerializeField] private PawnView pawnView;

    public PlayerState PlayerState { get; private set; }
    public int CurrentSpaceIndex => PlayerState.CurrentSpaceIndex;
    public int PlayerId => PlayerState.PlayerId;
    public bool IsMoving { get; private set; }

    public event Action MovementEnded;

    private void Awake()
    {
        if (boardView == null)
        {
            throw new InvalidOperationException($"{name} has no BoardView assigned.");
        }

        if (pawnView == null)
        {
            throw new InvalidOperationException($"{name} has no PawnView assigned.");
        }

    }

    public void Initialize(PlayerState playerState)
    {
        if (PlayerState != null)
        {
            throw new InvalidOperationException($"{name} has already been initialized.");
        }

        PlayerState = playerState ?? throw new ArgumentNullException(nameof(playerState));
    }

    public void MoveSpaces(int spacesToMove)
    {
        if (PlayerState == null)
        {
            throw new InvalidOperationException($"{name} has no PlayerState assigned.");
        }

        if (spacesToMove < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(spacesToMove));
        }

        if (IsMoving)
        {
            return;
        }

        StartCoroutine(MoveRoutine(spacesToMove));
    }

    private IEnumerator MoveRoutine(int spacesToMove)
    {
        IsMoving = true;

        for (int step = 0; step < spacesToMove; step++)
        {
            int nextSpaceIndex =
                (CurrentSpaceIndex + 1) % boardView.SpaceCount;

            Vector3 targetPosition = boardView
                .GetSpaceViewAt(nextSpaceIndex)
                .PawnAnchor
                .position;

            yield return pawnView.AnimateTo(targetPosition);

            PlayerState.MoveToSpace(nextSpaceIndex);
        }

        IsMoving = false;
        MovementEnded?.Invoke();
    }
}
