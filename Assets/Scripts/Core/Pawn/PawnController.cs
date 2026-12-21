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

    internal IEnumerator MoveTo(int spaceIndex, PawnSpot spot, bool hops)
    {
        if (this == null || pawnView == null) yield break;

        Vector3 destination = PositionOf(spaceIndex, spot);
        IEnumerator animation = pawnView.AnimateTo(destination, spot.Size, hops);
        try
        {
            IsMoving = true;
            while (isActiveAndEnabled && pawnView != null && pawnView.isActiveAndEnabled && animation.MoveNext())
                yield return null;
        }
        finally
        {
            (animation as IDisposable)?.Dispose();
            if (pawnView != null) pawnView.Place(destination, spot.Size);
            IsMoving = false;
        }
    }

    internal void ShowPassGo() => PassedGo?.Invoke(PlayerState, passGoReward);

    internal void PlaceAt(int spaceIndex, PawnSpot spot) => pawnView.Place(PositionOf(spaceIndex, spot), spot.Size);

    private Vector3 PositionOf(int spaceIndex, PawnSpot spot)
    {
        Transform anchor = boardView.GetSpaceViewAt(spaceIndex).PawnAnchor;
        return anchor.position + anchor.rotation * spot.Offset;
    }
}
