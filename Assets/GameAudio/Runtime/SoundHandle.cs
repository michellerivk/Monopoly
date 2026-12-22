namespace GameAudio
{
    // One sound that was started. Once that sound is over it does nothing, even if its source already plays another one.
    public readonly struct SoundHandle
    {
        private readonly AudioPlayer player;
        private readonly int slot;
        private readonly long use;

        internal SoundHandle(AudioPlayer player, int slot, long use)
        {
            this.player = player;
            this.slot = slot;
            this.use = use;
        }

        public bool IsPlaying => player != null && player.IsPlaying(slot, use);

        public void Stop()
        {
            if (player != null) player.Stop(slot, use);
        }
    }
}
