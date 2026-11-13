using UnityEngine;

namespace Monopoly.Tests
{
    internal sealed class FixedPlayerColorProvider : IPlayerColorProvider
    {
        private readonly Color color;

        public FixedPlayerColorProvider(Color color)
        {
            this.color = color;
        }

        public Color GetColor(PlayerState player) => color;
    }
}
