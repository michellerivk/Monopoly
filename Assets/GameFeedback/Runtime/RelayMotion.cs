using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace GameFeedback
{
    // Works out where the items of a relay are. The stops form a ring, and some of them are posts.
    // Again and again, every item hops from its post along the stops to the next post.
    internal sealed class RelayMotion
    {
        private readonly RelayFeel feel;
        private readonly int stopCount;
        private readonly int[] posts;
        private readonly int[] hopsToNext;
        private readonly int[] landings;
        private readonly float roundSeconds;
        private int rounds;
        private float time;

        // Every post holds one item. The posts are given in the order of the ring.
        public RelayMotion(RelayFeel feel, int stopCount, IEnumerable<int> posts)
        {
            this.feel = feel;
            this.stopCount = stopCount;
            this.posts = posts.ToArray();
            if (this.posts.Length == 0 || this.posts.Any(post => post < 0 || post >= stopCount))
                throw new ArgumentException("Every post has to be one of the stops.", nameof(posts));

            hopsToNext = this.posts.Select((post, index) => HopsBetween(post, this.posts[(index + 1) % this.posts.Length])).ToArray();
            landings = new int[this.posts.Length];
            roundSeconds = feel.RestSeconds + feel.NextDelay * (this.posts.Length - 1) + feel.HopSeconds * hopsToNext.Max();
        }

        public void Advance(float seconds)
        {
            time += seconds;
            while (time >= roundSeconds)
            {
                for (int item = 0; item < posts.Length; item++) landings[item] += hopsToNext[PostOf(item)];
                time -= roundSeconds;
                rounds++;
            }
        }

        public RelayPlace PlaceOf(int item)
        {
            int post = PostOf(item);
            int hops = hopsToNext[post];
            float hopped = Mathf.Clamp((time - feel.RestSeconds - feel.NextDelay * item) / feel.HopSeconds, 0f, hops);
            int done = Mathf.Min((int)hopped, hops - 1);
            float progress = hopped - done;

            return new RelayPlace(StopAfter(post, done), StopAfter(post, done + 1), progress,
                Mathf.Clamp01(Mathf.Min(hopped, hops - hopped)),
                landings[item] + done + (progress >= HopMotion.TouchDown ? 1 : 0));
        }

        private int PostOf(int item) => (item + rounds) % posts.Length;

        private int StopAfter(int post, int hops) => (posts[post] + hops) % stopCount;

        // With a single post, the way leads once around the whole ring.
        private int HopsBetween(int from, int to) => to > from ? to - from : to - from + stopCount;
    }
}
