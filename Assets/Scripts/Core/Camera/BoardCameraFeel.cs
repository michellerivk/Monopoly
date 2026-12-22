using System;
using UnityEngine;

// How the camera follows a pawn.
[Serializable]
public sealed class BoardCameraFeel
{
    [Tooltip("Where the camera looks: 0 is the middle of the board, 1 is the pawn itself.")]
    [SerializeField, Range(0f, 1f)] private float reach = 0.7f;

    [Tooltip("The distance while following, as a part of the normal distance. Smaller is closer.")]
    [SerializeField, Range(0.4f, 1f)] private float closeness = 0.69f;

    [Tooltip("How gently it follows. Smaller is quicker.")]
    [SerializeField, Range(0.05f, 2f)] private float followSeconds = 0.3f;

    [Tooltip("How gently it returns to the whole board. Smaller is quicker.")]
    [SerializeField, Range(0.05f, 2f)] private float returnSeconds = 0.35f;

    [Tooltip("How long it stays after the pawn has landed.")]
    [SerializeField, Range(0f, 5f)] private float waitSeconds = 1.2f;

    public float Reach => reach;
    public float Closeness => closeness;
    public float FollowSeconds => followSeconds;
    public float ReturnSeconds => returnSeconds;
    public float WaitSeconds => waitSeconds;
}
