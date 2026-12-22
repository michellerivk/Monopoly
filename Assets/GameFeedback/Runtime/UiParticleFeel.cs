using System;
using UnityEngine;

namespace GameFeedback
{
    // How a group of small pictures flies through a window. Lengths are in canvas units, and each range holds
    // the smallest and the largest value.
    [Serializable]
    public sealed class UiParticleFeel
    {
        [SerializeField] private Sprite picture;
        [Tooltip("Each particle gets one of these.")]
        [SerializeField] private Color[] colors = { Color.white };

        [Header("How many")]
        [Tooltip("All at once, when the effect is played.")]
        [SerializeField, Range(0, 200)] private int burst = 12;
        [Tooltip("All the time, while the effect is switched on.")]
        [SerializeField, Range(0f, 100f)] private float perSecond;
        [Tooltip("More than this are never shown at the same time.")]
        [SerializeField, Range(1, 400)] private int limit = 60;

        [Header("Movement")]
        [SerializeField] private Vector2 seconds = new(0.5f, 0.9f);
        [SerializeField] private Vector2 speed = new(60f, 160f);
        [Tooltip("0 is to the right and 90 is up.")]
        [SerializeField, Range(-180f, 180f)] private float direction = 90f;
        [Tooltip("How far a particle can stray from the direction. 180 is every direction.")]
        [SerializeField, Range(0f, 180f)] private float spread = 60f;
        [Tooltip("Above 0 the particles fall, below 0 they rise.")]
        [SerializeField, Range(-1000f, 1000f)] private float gravity;
        [Tooltip("How quickly they slow down.")]
        [SerializeField, Range(0f, 10f)] private float drag;

        [Header("Look")]
        [SerializeField] private Vector2 size = new(10f, 18f);
        [Tooltip("The size at the end, compared with the start.")]
        [SerializeField, Range(0f, 4f)] private float endSize = 0.5f;
        [Tooltip("The fastest turn, in degrees each second.")]
        [SerializeField, Range(0f, 720f)] private float spin;
        [Tooltip("The part of its time in which a particle appears.")]
        [SerializeField, Range(0f, 1f)] private float fadeIn = 0.05f;
        [Tooltip("The part of its time in which a particle disappears.")]
        [SerializeField, Range(0f, 1f)] private float fadeOut = 0.4f;

        public Sprite Picture => picture;
        public Color[] Colors => colors;
        public int Burst => burst;
        public float PerSecond => perSecond;
        public int Limit => limit;
        public Vector2 Seconds => seconds;
        public Vector2 Speed => speed;
        public float Direction => direction;
        public float Spread => spread;
        public float Gravity => gravity;
        public float Drag => drag;
        public Vector2 Size => size;
        public float EndSize => endSize;
        public float Spin => spin;
        public float FadeIn => fadeIn;
        public float FadeOut => fadeOut;
    }
}
