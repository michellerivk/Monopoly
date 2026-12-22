using NUnit.Framework;
using UnityEngine;

namespace Monopoly.Tests
{
    public sealed class BoardCameraMotionTests
    {
        private static readonly Vector3 Home = new(0f, 9.3f, 9.05f);
        private static readonly Vector3 Pawn = new(5.5f, 0f, -5.5f);

        private readonly BoardCameraFeel feel = new();
        private BoardCameraMotion motion;

        [SetUp]
        public void LookAtTheBoard() =>
            motion = new BoardCameraMotion(feel, Home, new Vector3(0f, -0.8f, -0.6f), Vector3.zero);

        [Test]
        public void ItFollowsThePawnWaitsAndReturns()
        {
            Advance(1f);
            Assert.That(motion.Position, Is.EqualTo(Home), "Nothing moves before a pawn does.");

            motion.Follow();
            Advance(3f);
            Assert.That(Distance(motion.CloseTo(Pawn)), Is.LessThan(0.05f));
            Assert.That(motion.CloseTo(Pawn).y, Is.EqualTo(Home.y * feel.Closeness).Within(0.001f));

            motion.Arrive();
            Advance(feel.WaitSeconds * 0.9f);
            Assert.That(motion.IsMoving, Is.False, "It stays with the pawn for a moment.");

            Advance(3f);
            Assert.That(Distance(Home), Is.LessThan(0.05f));
            Assert.That(motion.IsMoving, Is.False);
        }

        // The dice show their result after 1.15 seconds.
        [Test]
        public void ARollBringsTheWholeBoardBackBeforeTheDiceLieStill()
        {
            motion.Follow();
            Advance(3f);
            motion.ShowBoard();
            Advance(1.15f);
            Assert.That(Distance(Home), Is.LessThan(0.15f));
        }

        [Test]
        public void ASavedStateShowsTheWholeBoardAtOnce()
        {
            motion.Follow();
            Advance(0.4f);
            motion.ShowBoardAtOnce();
            Assert.That(motion.Position, Is.EqualTo(Home));

            Advance(1f);
            Assert.That(motion.Position, Is.EqualTo(Home));
            Assert.That(motion.IsMoving, Is.False);
        }

        private float Distance(Vector3 place) => (motion.Position - place).magnitude;

        private void Advance(float seconds)
        {
            for (float time = 0f; time < seconds; time += 0.02f) motion.Advance(Pawn, 0.02f);
        }
    }
}
