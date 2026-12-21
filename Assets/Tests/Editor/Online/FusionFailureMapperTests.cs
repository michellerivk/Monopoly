using System;
using Fusion;
using NUnit.Framework;
using Assert = NUnit.Framework.Assert;

namespace Monopoly.Tests
{
    public sealed class FusionFailureMapperTests
    {
        [Test]
        public void EveryShutdownReasonReportsAFailure()
        {
            foreach (ShutdownReason reason in Enum.GetValues(typeof(ShutdownReason)))
                Assert.That(FusionFailureMapper.Map(reason, SessionFailure.ConnectionFailed),
                    Is.Not.EqualTo(SessionFailure.None), reason.ToString());
        }

        [TestCase(ShutdownReason.GameNotFound, SessionFailure.RoomNotFound)]
        [TestCase(ShutdownReason.GameIsFull, SessionFailure.RoomFull)]
        [TestCase(ShutdownReason.GameClosed, SessionFailure.RoomClosed)]
        [TestCase(ShutdownReason.GameIdAlreadyExists, SessionFailure.RoomCodeUnavailable)]
        [TestCase(ShutdownReason.InvalidRegion, SessionFailure.RegionUnavailable)]
        [TestCase(ShutdownReason.PhotonCloudTimeout, SessionFailure.TimedOut)]
        public void KnownReasonsKeepTheirMeaning(ShutdownReason reason, SessionFailure expected) =>
            Assert.That(FusionFailureMapper.Map(reason, SessionFailure.ConnectionLost), Is.EqualTo(expected));

        [TestCase(SessionFailure.ConnectionFailed)]
        [TestCase(SessionFailure.ConnectionLost)]
        public void UnspecificReasonsUseTheFallback(SessionFailure fallback)
        {
            Assert.That(FusionFailureMapper.Map(ShutdownReason.Error, fallback), Is.EqualTo(fallback));
            Assert.That(FusionFailureMapper.Map(ShutdownReason.Ok, fallback), Is.EqualTo(fallback));
        }
    }
}
