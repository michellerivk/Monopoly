using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Serialization;

public class PawnController : MonoBehaviour
{
    [SerializeField] private BoardView boardView;
    [SerializeField] private PawnView pawnView;
    [FormerlySerializedAs("_pawnNumber")]
    [SerializeField] private int pawnNumber;

    public int CurrentSpaceIndex { get; private set; }
    public int PawnNumber { get; private set; }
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

        Initialize(pawnNumber, 0);
    }

    private void Initialize(int playerNumber, int startingSpaceIndex)
    {
        CurrentSpaceIndex = startingSpaceIndex;
        PawnNumber = playerNumber;
    }

    public void MoveSpaces(int spacesToMove)
    {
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

            CurrentSpaceIndex = nextSpaceIndex;
        }

        IsMoving = false;
        MovementEnded?.Invoke();
    }
}
