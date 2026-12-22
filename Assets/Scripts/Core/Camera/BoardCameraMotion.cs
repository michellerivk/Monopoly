using UnityEngine;

// Works out where the camera is. It always looks in the same direction, so nobody loses their bearings.
// It knows nothing about the scene, so it can be tested on its own.
public sealed class BoardCameraMotion
{
    // Closer than this to its goal, the camera counts as standing still.
    private const float Still = 0.05f;

    private readonly BoardCameraFeel feel;
    private readonly Vector3 home;
    private readonly Vector3 direction;
    private readonly Vector3 boardCentre;
    private Vector3 goal;
    private Vector3 velocity;
    private float secondsLeft;
    private bool isFollowing;

    public BoardCameraMotion(BoardCameraFeel feel, Vector3 home, Vector3 direction, Vector3 boardCentre)
    {
        this.feel = feel;
        this.home = home;
        this.direction = direction.normalized;
        this.boardCentre = boardCentre;
        ShowBoardAtOnce();
    }

    public Vector3 Position { get; private set; }
    public bool IsMoving => (goal - Position).sqrMagnitude > Still * Still;

    public void Follow()
    {
        isFollowing = true;
        secondsLeft = float.PositiveInfinity;
    }

    // The pawn has reached its space.
    public void Arrive() => secondsLeft = feel.WaitSeconds;

    public void ShowBoard() => isFollowing = false;

    public void ShowBoardAtOnce()
    {
        isFollowing = false;
        velocity = Vector3.zero;
        Position = goal = home;
    }

    public void Advance(Vector3 pawn, float seconds)
    {
        if (seconds <= 0f) return;

        secondsLeft -= seconds;
        if (secondsLeft <= 0f) isFollowing = false;

        goal = isFollowing ? CloseTo(pawn) : home;
        float smoothing = isFollowing ? feel.FollowSeconds : feel.ReturnSeconds;
        Position = Vector3.SmoothDamp(Position, goal, ref velocity, smoothing, Mathf.Infinity, seconds);
    }

    // Hops do not count, or the camera would bounce with the pawn.
    public Vector3 CloseTo(Vector3 pawn)
    {
        float normalDistance = (home.y - boardCentre.y) / -direction.y;
        Vector3 space = new(pawn.x, boardCentre.y, pawn.z);
        return Vector3.Lerp(boardCentre, space, feel.Reach) - direction * (normalDistance * feel.Closeness);
    }
}
