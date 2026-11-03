using System;
using System.Collections;
using UnityEngine;

public class PawnController : MonoBehaviour
{
    [SerializeField] private BoardView boardView;
    [SerializeField] private PawnView pawnView;
    [SerializeField, Min(0)] private int passGoReward = 200;

    public PlayerState PlayerState { get; private set; }
    public int CurrentSpaceIndex => PlayerState.CurrentSpaceIndex;
    public int PlayerId => PlayerState.PlayerId;
    public bool IsMoving { get; private set; }

    public event Action MovementEnded;
    public event Action<PlayerState, int> PassedGo;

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

    public void MoveDirectlyToSpace(int targetSpaceIndex, Action completed)
    {
        if (PlayerState == null)
        {
            throw new InvalidOperationException($"{name} has no PlayerState assigned.");
        }

        if (IsMoving)
        {
            throw new InvalidOperationException($"{name} is already moving.");
        }

        BoardSpaceView targetSpace = boardView.GetSpaceViewAt(targetSpaceIndex);
        StartCoroutine(MoveDirectlyRoutine(targetSpaceIndex, targetSpace.PawnAnchor.position, completed));
    }

    public void MoveDirectlyToSpace(BoardSpaceType targetSpaceType, Action completed)
    {
        int targetSpaceIndex = boardView.Definition.FindSpaceIndex(targetSpaceType);
        MoveDirectlyToSpace(targetSpaceIndex, completed);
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
            if (nextSpaceIndex == 0)
            {
                PlayerState.AddMoney(passGoReward);
                PassedGo?.Invoke(PlayerState, passGoReward);
            }
        }

        IsMoving = false;
        MovementEnded?.Invoke();
    }

    private IEnumerator MoveDirectlyRoutine(int targetSpaceIndex, Vector3 targetPosition, Action completed)
    {
        IsMoving = true;

        yield return pawnView.AnimateTo(targetPosition);

        PlayerState.MoveToSpace(targetSpaceIndex);
        IsMoving = false;
        completed?.Invoke();
    }
}
