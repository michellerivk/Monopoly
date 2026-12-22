using System;
using System.Collections.Generic;

namespace GameAudio
{
    // Makes repeated sounds differ. It has its own random numbers, so sounds never change what a game rolls.
    internal sealed class SoundVariation
    {
        private readonly Random random;
        private readonly Dictionary<object, int> lastClips = new();

        public SoundVariation(Random random) => this.random = random;

        // Never the same clip twice in a row, unless there is only one.
        public int NextClip(object sound, int clipCount)
        {
            if (clipCount == 1) return 0;

            int clip;
            if (lastClips.TryGetValue(sound, out int last) && last < clipCount)
            {
                clip = random.Next(clipCount - 1);
                if (clip >= last) clip++;
            }
            else clip = random.Next(clipCount);

            lastClips[sound] = clip;
            return clip;
        }

        public float UpTo(float highest, float variation) => highest - (float)random.NextDouble() * variation;

        public float Around(float middle, float variation) => middle + (float)(random.NextDouble() * 2 - 1) * variation;
    }
}
