using GameAudio;
using NUnit.Framework;

namespace Monopoly.Tests
{
    public sealed class AudioSourcePoolTests
    {
        private readonly AudioSourcePool pool = new(3);

        [SetUp]
        public void FreeEverything()
        {
            for (int slot = 0; slot < 3; slot++) pool.Release(slot);
        }

        [Test]
        public void EverySoundGetsItsOwnSlotWhileThereIsRoom()
        {
            int[] taken = { Take(SoundPriority.Low), Take(SoundPriority.Low), Take(SoundPriority.Low) };

            Assert.That(taken, Is.EquivalentTo(new[] { 0, 1, 2 }));
        }

        [TestCase(SoundPriority.Low), TestCase(SoundPriority.Normal), TestCase(SoundPriority.High)]
        public void AFullPoolSkipsASoundThatMattersNoMore(SoundPriority priority)
        {
            Fill(priority);

            Assert.That(Take(priority), Is.EqualTo(AudioSourcePool.None));
        }

        [Test]
        public void TheOldestSoundWithALowerPriorityGivesWay()
        {
            Take(SoundPriority.High);
            int oldest = Take(SoundPriority.Normal);
            Take(SoundPriority.Low);

            Assert.That(Take(SoundPriority.High), Is.EqualTo(oldest));
        }

        [Test]
        public void AgeCountsAndNotThePlaceInTheList()
        {
            Fill(SoundPriority.Low);
            pool.Release(0);
            Take(SoundPriority.Low);

            Assert.That(Take(SoundPriority.High), Is.EqualTo(1));
        }

        [Test]
        public void ALoopNeverGivesWay()
        {
            for (int count = 0; count < 3; count++) pool.Take(SoundPriority.Low, isLoop: true);

            Assert.That(Take(SoundPriority.High), Is.EqualTo(AudioSourcePool.None));
        }

        [Test]
        public void AnOlderUseOfASlotNoLongerFits()
        {
            int slot = Take(SoundPriority.Normal);
            long before = pool.UseOf(slot);
            pool.Release(slot);
            Assert.That(pool.IsStill(slot, before), Is.False);

            Assert.That(Take(SoundPriority.Normal), Is.EqualTo(slot));

            Assert.That(pool.IsStill(slot, before), Is.False);
            Assert.That(pool.IsStill(slot, pool.UseOf(slot)), Is.True);
        }

        [Test]
        public void ASoundThatGaveWayNoLongerFits()
        {
            Fill(SoundPriority.Low);
            long before = pool.UseOf(0);

            Assert.That(Take(SoundPriority.High), Is.EqualTo(0));

            Assert.That(pool.IsStill(0, before), Is.False);
        }

        private int Take(SoundPriority priority) => pool.Take(priority, isLoop: false);

        private void Fill(SoundPriority priority)
        {
            for (int count = 0; count < 3; count++) Take(priority);
        }
    }
}
