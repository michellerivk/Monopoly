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
    internal int PassGoReward => passGoReward;

    public event Action<PlayerState, int> PassedGo;

    private void Awake()
    {
        if (boardView == null || pawnView == null)
            throw new InvalidOperationException($"{name}'s pawn presentation references are incomplete.");
    }

    public void Initialize(PlayerState playerState)
    {
        if (PlayerState != null)
            throw new InvalidOperationException($"{name} has already been initialized.");
        PlayerState = playerState ?? throw new ArgumentNullException(nameof(playerState));
    }

    internal IEnumerator PlayStep(int spaceIndex)
    {
        if (this == null || pawnView == null) yield break;

        Vector3 destination = boardView.GetSpaceViewAt(spaceIndex).PawnAnchor.position;
        IEnumerator animation = pawnView.AnimateTo(destination);
        try
        {
            IsMoving = true;
            while (isActiveAndEnabled && pawnView != null && pawnView.isActiveAndEnabled && animation.MoveNext())
                yield return null;
        }
        finally
        {
            (animation as IDisposable)?.Dispose();
            if (pawnView != null) pawnView.transform.position = destination;
            IsMoving = false;
        }
    }

    internal void ShowPassGo() => PassedGo?.Invoke(PlayerState, passGoReward);

    internal void SnapToCurrentSpace() =>
        pawnView.transform.position = boardView.GetSpaceViewAt(CurrentSpaceIndex).PawnAnchor.position;
}
