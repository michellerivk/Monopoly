using System;
using GameControls;
using UnityEngine;

// The frame around a space on the board, for a player with a controller.
[DisallowMultipleComponent]
public sealed class BoardMarker : MonoBehaviour
{
    [SerializeField] private SpriteRenderer picture;
    [Tooltip("In metres of the scene. The board is about 12 wide.")]
    [SerializeField] private FrameFeel feel = new();
    [Tooltip("How far above the space the frame lies.")]
    [SerializeField, Min(0f)] private float height = 0.05f;

    private FrameMotion motion;
    private Rect space;
    private float level;

    private void Awake()
    {
        if (picture == null) throw new InvalidOperationException($"{name} has no picture.");

        motion = new FrameMotion(feel);
        Hide();
    }

    public void Show(BoardSpaceView target)
    {
        space = target.Area;
        level = target.Top + height;
        if (!picture.enabled) motion.JumpTo(space);
        picture.enabled = true;
        Place();
    }

    public void Hide() => picture.enabled = false;

    private void LateUpdate()
    {
        if (!picture.enabled) return;

        motion.Advance(space, Time.deltaTime);
        Place();
    }

    private void Place()
    {
        Rect place = motion.Place;
        transform.position = new Vector3(place.center.x, level, place.center.y);
        picture.size = place.size / transform.lossyScale.x;
    }
}
