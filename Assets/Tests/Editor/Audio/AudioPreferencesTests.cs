using GameAudio;
using NUnit.Framework;

namespace Monopoly.Tests
{
    public sealed class AudioPreferencesTests
    {
        [SetUp, TearDown]
        public void ForgetTestVolumes() => TestVolumes.Clear();

        [Test]
        public void EverythingStartsAtFullVolume([Values] AudioChannel channel)
        {
            var preferences = new AudioPreferences(TestVolumes.Name);

            Assert.That(preferences.GetLevel(channel), Is.EqualTo(1f));
            Assert.That(preferences.IsMuted(channel), Is.False);
        }

        [Test]
        public void VolumesAreStillThereLater()
        {
            var before = new AudioPreferences(TestVolumes.Name);
            before.SetLevel(AudioChannel.Music, 0.3f);
            before.SetMuted(AudioChannel.Ui, true);
            before.Save();

            var after = new AudioPreferences(TestVolumes.Name);

            Assert.That(after.GetLevel(AudioChannel.Music), Is.EqualTo(0.3f).Within(0.0001f));
            Assert.That(after.IsMuted(AudioChannel.Ui), Is.True);
            Assert.That(after.GetLevel(AudioChannel.Master), Is.EqualTo(1f));
            Assert.That(after.IsMuted(AudioChannel.Sfx), Is.False);
        }

        [Test]
        public void MutingKeepsTheLevel()
        {
            var preferences = new AudioPreferences(TestVolumes.Name);
            preferences.SetLevel(AudioChannel.Sfx, 0.4f);

            preferences.SetMuted(AudioChannel.Sfx, true);
            preferences.SetMuted(AudioChannel.Sfx, false);

            Assert.That(preferences.GetLevel(AudioChannel.Sfx), Is.EqualTo(0.4f).Within(0.0001f));
        }

        [TestCase(-0.5f, 0f)]
        [TestCase(3f, 1f)]
        public void ALevelStaysBetweenSilentAndFull(float level, float expected)
        {
            var preferences = new AudioPreferences(TestVolumes.Name);

            preferences.SetLevel(AudioChannel.Master, level);

            Assert.That(preferences.GetLevel(AudioChannel.Master), Is.EqualTo(expected));
        }

        [TestCase(null), TestCase(""), TestCase(" ")]
        public void ANameIsRequired(string name) =>
            Assert.That(() => new AudioPreferences(name), Throws.ArgumentException);
    }
}
