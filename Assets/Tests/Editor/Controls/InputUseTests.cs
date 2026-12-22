using GameControls;
using NUnit.Framework;

namespace Monopoly.Tests
{
    public sealed class InputUseTests
    {
        private static readonly InputUse Nothing = new(false, false, false);
        private static readonly InputUse Controller = new(true, false, false);
        private static readonly InputUse Keyboard = new(false, true, false);
        private static readonly InputUse Mouse = new(false, false, true);

        [TestCase(true), TestCase(false)]
        public void NothingChangesWithoutInput(bool before) =>
            Assert.That(Nothing.ShowsSelection(before, false), Is.EqualTo(before));

        [Test]
        public void TheControllerShowsTheSelectionAndTheMouseHidesIt()
        {
            Assert.That(Controller.ShowsSelection(false, false), Is.True);
            Assert.That(Mouse.ShowsSelection(true, false), Is.False);
            Assert.That(Keyboard.ShowsSelection(false, false), Is.True);
        }

        [Test]
        public void TheLettersOfANameDoNotMoveThroughTheMenu()
        {
            Assert.That(Keyboard.ShowsSelection(false, true), Is.False);
            Assert.That(Controller.ShowsSelection(false, true), Is.True);
        }

        [Test]
        public void AControllerWinsOverAMouseThatIsBumped() =>
            Assert.That(new InputUse(true, false, true).ShowsSelection(true, false), Is.True);
    }
}
