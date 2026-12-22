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

    // Where the pawn is on screen right now, which can be behind the rules.
    public Vector3 ShownPosition => pawnView.transform.position;
    internal int PassGoReward => passGoReward;

    public event Action<PlayerState, int> PassedGo;

    // A hop has ended on a space. A hop that is cut short does not count.
    public event Action Landed;

    public event Action LandingSoundDue;

    // The pawn touches a space at this position, shortly before the hop ends.
    public event Action<Vector3> TouchedDown;

    private void Awake()
    {
        if (boardView == null || pawnView == null)
            throw new InvalidOperationException($"{name}'s pawn presentation references are incomplete.");
        pawnView.LandingSoundDue += ReportLandingSound;
        pawnView.TouchedDown += ReportTouchDown;
    }

    private void OnDestroy()
    {
        if (pawnView is null) return;
        pawnView.LandingSoundDue -= ReportLandingSound;
        pawnView.TouchedDown -= ReportTouchDown;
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
        bool arrived = false;
        try
        {
            IsMoving = true;
            while (isActiveAndEnabled && pawnView != null && pawnView.isActiveAndEnabled)
            {
                if (!animation.MoveNext())
                {
                    arrived = true;
                    break;
                }
                yield return null;
            }
        }
        finally
        {
            (animation as IDisposable)?.Dispose();
            if (pawnView != null) pawnView.Place(destination, spot.Size);
            IsMoving = false;
        }
        if (hops && arrived) Landed?.Invoke();
    }

    internal void ShowPassGo() => PassedGo?.Invoke(PlayerState, passGoReward);

    internal void PlaceAt(int spaceIndex, PawnSpot spot) => pawnView.Place(PositionOf(spaceIndex, spot), spot.Size);

    private void ReportLandingSound() => LandingSoundDue?.Invoke();

    private void ReportTouchDown() => TouchedDown?.Invoke(ShownPosition);

    private Vector3 PositionOf(int spaceIndex, PawnSpot spot)
    {
        Transform anchor = boardView.GetSpaceViewAt(spaceIndex).PawnAnchor;
        return anchor.position + anchor.rotation * spot.Offset;
    }
}
