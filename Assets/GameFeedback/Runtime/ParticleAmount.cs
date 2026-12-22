using System;
using UnityEngine;

namespace GameFeedback
{
    // One kind of particle in a burst, and how many of it.
    [Serializable]
    public sealed class ParticleAmount
    {
        [SerializeField] private ParticleSystem particles;
        [SerializeField, Range(1, 200)] private int count = 8;

        public ParticleSystem Particles => particles;
        public int Count => count;
    }
}
