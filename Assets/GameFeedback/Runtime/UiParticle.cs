using UnityEngine;

namespace GameFeedback
{
    // One flying particle as it looks at this moment.
    internal readonly struct UiParticle
    {
        public UiParticle(Vector2 position, float size, float angle, Color color)
        {
            Position = position;
            Size = size;
            Angle = angle;
            Color = color;
        }

        public Vector2 Position { get; }
        public float Size { get; }
        public float Angle { get; }
        public Color Color { get; }
    }
}
