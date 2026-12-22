namespace GameAudio
{
    // Decides which source plays the next sound. Every use gets its own number, so an older one no longer fits.
    internal sealed class AudioSourcePool
    {
        public const int None = -1;

        private readonly Slot[] slots;
        private long uses;

        public AudioSourcePool(int size) => slots = new Slot[size];

        // A free slot, or the oldest one with a lower priority. None if everything that plays matters at least as much.
        public int Take(SoundPriority priority, bool isLoop)
        {
            int chosen = None;
            for (int slot = 0; slot < slots.Length; slot++)
            {
                if (!IsUsed(slot))
                {
                    chosen = slot;
                    break;
                }

                bool canGiveWay = !slots[slot].IsLoop && slots[slot].Priority < priority;
                if (canGiveWay && (chosen == None || slots[slot].Use < slots[chosen].Use)) chosen = slot;
            }

            if (chosen != None) slots[chosen] = new Slot(++uses, priority, isLoop);
            return chosen;
        }

        public long UseOf(int slot) => slots[slot].Use;

        public bool IsUsed(int slot) => slots[slot].Use != 0;

        public bool IsStill(int slot, long use) => use != 0 && slots[slot].Use == use;

        public void Release(int slot) => slots[slot] = default;

        private readonly struct Slot
        {
            public Slot(long use, SoundPriority priority, bool isLoop)
            {
                Use = use;
                Priority = priority;
                IsLoop = isLoop;
            }

            // Counts up, so a smaller number also means an older sound. 0 is free.
            public long Use { get; }
            public SoundPriority Priority { get; }
            public bool IsLoop { get; }
        }
    }
}
