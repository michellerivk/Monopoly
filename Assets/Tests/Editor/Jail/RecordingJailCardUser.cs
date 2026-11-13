namespace Monopoly.Tests
{
    internal sealed class RecordingJailCardUser : IJailCardUser
    {
        public bool RejectUse { get; set; }
        public int UseCalls { get; private set; }

        public bool TryUseGetOutOfJailCard(PlayerState player)
        {
            UseCalls++;
            return !RejectUse && player.TryUseGetOutOfJailCard();
        }
    }
}
