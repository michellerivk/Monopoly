using System.Linq;
using GameFeedback;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Monopoly.Tests
{
    public sealed class MatchEffectsTests
    {
        private const string Prefab = "Assets/Prefabs/Effects/Match Effects.prefab";

        // A burst can only be started at any time if its particles run all the time and give off nothing themselves.
        [Test]
        public void EveryEffectWaitsForItsBurst()
        {
            GameObject effects = AssetDatabase.LoadAssetAtPath<GameObject>(Prefab);
            ParticleBurst[] bursts = effects.GetComponentsInChildren<ParticleBurst>(true);
            Assert.That(bursts, Is.Not.Empty);
            Assert.That(bursts.All(burst => burst.GetComponentsInChildren<ParticleSystem>(true).Length > 0));

            foreach (ParticleSystem particles in effects.GetComponentsInChildren<ParticleSystem>(true))
            {
                string place = particles.transform.parent.name + "/" + particles.name;
                Assert.That(particles.main.loop && particles.main.playOnAwake, place);
                Assert.That(particles.main.simulationSpace, Is.EqualTo(ParticleSystemSimulationSpace.World), place);
                Assert.That(particles.emission.rateOverTime.constantMax, Is.Zero, place);
                Assert.That(particles.emission.burstCount, Is.Zero, place);
                Assert.That(particles.GetComponent<ParticleSystemRenderer>().sharedMaterial, Is.Not.Null, place);
            }
        }
    }
}
