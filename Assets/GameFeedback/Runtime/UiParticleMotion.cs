using System;
using UnityEngine;

namespace GameFeedback
{
    // Moves a limited number of particles. It keeps no objects, so nothing is created while the game runs.
    internal sealed class UiParticleMotion
    {
        private readonly UiParticleFeel feel;
        private readonly System.Random random;
        private readonly Flight[] flights;

        public UiParticleMotion(UiParticleFeel feel, System.Random random)
        {
            this.feel = feel;
            this.random = random ?? throw new ArgumentNullException(nameof(random));
            flights = new Flight[feel.Limit];
        }

        public int Count { get; private set; }

        public UiParticle this[int index] => flights[index].Show(feel);

        public void Clear() => Count = 0;

        // Does nothing once the limit is reached.
        public void Add(Vector2 position)
        {
            if (Count == flights.Length) return;

            float angle = (feel.Direction + Mathf.Lerp(-feel.Spread, feel.Spread, Chance())) * Mathf.Deg2Rad;
            flights[Count++] = new Flight
            {
                Position = position,
                Velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Between(feel.Speed),
                Seconds = Mathf.Max(0.01f, Between(feel.Seconds)),
                Size = Between(feel.Size),
                Angle = feel.Spin > 0f ? 360f * Chance() : 0f,
                Spin = Mathf.Lerp(-feel.Spin, feel.Spin, Chance()),
                Color = feel.Colors.Length == 0 ? Color.white : feel.Colors[random.Next(feel.Colors.Length)]
            };
        }

        public void Advance(float seconds)
        {
            for (int index = Count - 1; index >= 0; index--)
            {
                Flight flight = flights[index];
                flight.Age += seconds;
                if (flight.Age >= flight.Seconds)
                {
                    flights[index] = flights[--Count];
                    continue;
                }

                flight.Velocity += Vector2.down * (feel.Gravity * seconds);
                flight.Velocity *= Mathf.Exp(-feel.Drag * seconds);
                flight.Position += flight.Velocity * seconds;
                flight.Angle += flight.Spin * seconds;
                flights[index] = flight;
            }
        }

        private float Chance() => (float)random.NextDouble();

        private float Between(Vector2 range) => Mathf.Lerp(range.x, range.y, Chance());

        private struct Flight
        {
            public Vector2 Position;
            public Vector2 Velocity;
            public float Age;
            public float Seconds;
            public float Size;
            public float Angle;
            public float Spin;
            public Color Color;

            public UiParticle Show(UiParticleFeel feel)
            {
                float share = Age / Seconds;
                float appeared = feel.FadeIn <= 0f ? 1f : Mathf.Clamp01(share / feel.FadeIn);
                float left = feel.FadeOut <= 0f ? 1f : Mathf.Clamp01((1f - share) / feel.FadeOut);
                Color color = Color;
                color.a *= appeared * left;
                return new UiParticle(Position, Size * Mathf.Lerp(1f, feel.EndSize, share), Angle, color);
            }
        }
    }
}
