using System;
using System.Collections.Generic;
using System.Linq;
using GameAudio;
using NUnit.Framework;

namespace Monopoly.Tests
{
    public sealed class SoundVariationTests
    {
        private readonly SoundVariation variation = new(new Random(7));

        [TestCase(2), TestCase(3), TestCase(5)]
        public void AClipNeverRepeatsAtOnceAndEveryClipIsUsed(int clips)
        {
            object sound = new();
            List<int> played = Enumerable.Range(0, 200).Select(_ => variation.NextClip(sound, clips)).ToList();

            Assert.That(played.Zip(played.Skip(1), (one, next) => one == next), Has.None.True);
            Assert.That(played.Distinct(), Is.EquivalentTo(Enumerable.Range(0, clips)));
        }

        [Test]
        public void ASingleClipIsAlwaysUsed() =>
            Assert.That(Enumerable.Range(0, 5).Select(_ => variation.NextClip(this, 1)), Has.All.EqualTo(0));

        [Test]
        public void SoundsDoNotAffectEachOther()
        {
            object one = new(), other = new();
            int last = variation.NextClip(one, 2);

            for (int count = 0; count < 9; count++) variation.NextClip(other, 2);

            Assert.That(variation.NextClip(one, 2), Is.EqualTo(1 - last));
        }

        [Test]
        public void ClipsCanBeRemovedWhilePlaying()
        {
            object sound = new();
            for (int count = 0; count < 20; count++) variation.NextClip(sound, 5);

            Assert.That(Enumerable.Range(0, 20).Select(_ => variation.NextClip(sound, 2)), Has.All.InRange(0, 1));
        }

        [Test]
        public void VolumeOnlyGetsQuieterAndPitchGoesBothWays()
        {
            float[] volumes = Enumerable.Range(0, 200).Select(_ => variation.UpTo(0.8f, 0.3f)).ToArray();
            float[] pitches = Enumerable.Range(0, 200).Select(_ => variation.Around(1f, 0.1f)).ToArray();

            Assert.That(volumes, Has.All.InRange(0.4999f, 0.8001f));
            Assert.That(volumes.Distinct().Count(), Is.GreaterThan(100));
            Assert.That(pitches, Has.All.InRange(0.8999f, 1.1001f));
            Assert.That(pitches, Has.Some.LessThan(1f).And.Some.GreaterThan(1f));
        }

        [Test]
        public void WithoutVariationNothingChanges()
        {
            Assert.That(variation.UpTo(0.6f, 0f), Is.EqualTo(0.6f));
            Assert.That(variation.Around(1.2f, 0f), Is.EqualTo(1.2f));
        }
    }
}
