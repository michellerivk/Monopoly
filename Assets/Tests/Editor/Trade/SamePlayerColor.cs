using UnityEngine;

namespace Monopoly.Tests
{
    internal sealed class SamePlayerColor : IPlayerColorProvider
    {
        public Color GetColor(PlayerState player) => Color.gray;
    }
}
