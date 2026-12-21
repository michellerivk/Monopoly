using System;

namespace Monopoly.Tests
{
    // Stands in for the Gameplay scene of one player.
    internal sealed class SimulatedMatchScene : IMatchScene
    {
        public Guid Opened { get; set; }
        public byte[] State { get; set; }
        public byte[] Shown { get; private set; }
        public int TimesShown { get; private set; }
        public bool RefusesStates { get; set; }

        public bool IsReady(Guid matchId) => Opened == matchId;
        public byte[] CaptureState() => State;

        public bool TryShowState(byte[] state)
        {
            if (RefusesStates) return false;

            Shown = state;
            TimesShown++;
            return true;
        }
    }
}
