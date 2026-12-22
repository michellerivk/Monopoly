using System;
using System.Linq;
using UnityEngine;

namespace GameFeedback
{
    // A burst of particles that can be played anywhere in the scene. It can start again while the last one is still visible.
    [DisallowMultipleComponent]
    public sealed class ParticleBurst : MonoBehaviour
    {
        [Tooltip("These have to run all the time without giving off anything themselves, and simulate in world space.")]
        [SerializeField] private ParticleAmount[] parts;

        private void Awake()
        {
            if (parts == null || parts.Length == 0 || parts.Any(part => part.Particles == null))
                throw new InvalidOperationException($"{name}'s particle burst has an empty part.");
        }

        public void PlayAt(Vector3 position)
        {
            transform.position = position;
            foreach (ParticleAmount part in parts) part.Particles.Emit(part.Count);
        }
    }
}
