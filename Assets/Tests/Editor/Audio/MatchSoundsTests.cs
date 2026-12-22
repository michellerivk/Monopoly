using System;
using System.Collections.Generic;
using System.Linq;
using GameAudio;
using NUnit.Framework;
using UnityEditor;

namespace Monopoly.Tests
{
    public sealed class MatchSoundsTests
    {
        private static readonly MatchEvent[] Audible =
        {
            new TurnStartedEvent(0), new GoPassedEvent(0, 200),
            new PropertyBoughtEvent(0, "space", 60), new RentPaidEvent(0, 1, "space", 10), new TaxPaidEvent(0, 100),
            new CardDrawnEvent(0, "card"),
            new SentToJailEvent(0), new LeftJailEvent(0, JailExit.Card), new JailRollFailedEvent(0, 2),
            new DevelopmentChangedEvent(0, "space", true), new DevelopmentChangedEvent(0, "space", false),
            new MortgageChangedEvent(0, "space", true), new MortgageChangedEvent(0, "space", false),
            new AuctionStartedEvent("space"), new AuctionBidEvent(0, 10),
            new AuctionEndedEvent(0, 10), new AuctionEndedEvent(null, 0),
            new TradeOfferedEvent(0, 1), new TradeAnsweredEvent(0, 1, true), new TradeAnsweredEvent(0, 1, false),
            new PlayerEliminatedEvent(0), new MatchEndedEvent(1)
        };

        // The dice and pawns are heard through their animations. The others come together with an audible event.
        private static readonly MatchEvent[] Silent =
        {
            new DiceRolledEvent(0, new DiceRoll(1, 2)), new PawnMovedEvent(0, new[] { 1 }),
            new TurnPhaseChangedEvent(TurnPhase.WaitingForRoll), new LandingResumedEvent(),
            new CardAcknowledgedEvent(0, "card"), new BankruptcySettledEvent(0, 1)
        };

        private MatchSoundsSO sounds;

        [SetUp]
        public void LoadTheAsset() => sounds = AssetDatabase.LoadAssetAtPath<MatchSoundsSO>("Assets/Data/Audio/Match Sounds.asset");

        [Test]
        public void EveryEventIsAudibleOrSilentOnPurpose()
        {
            IEnumerable<Type> known = typeof(MatchEvent).Assembly.GetTypes().Where(type => type.IsSubclassOf(typeof(MatchEvent)));
            Assert.That(Audible.Concat(Silent).Select(sample => sample.GetType()).Distinct(), Is.EquivalentTo(known),
                "Decide whether a new event has a sound, and add it to one of the two lists.");

            Assert.That(Silent.Select(sounds.For), Has.All.Null);
            SoundEffectSO[] chosen = Audible.Select(sounds.For).ToArray();
            Assert.That(chosen, Has.None.Null);
            Assert.That(chosen, Is.Unique);
        }

        [Test]
        public void EverySoundOfTheMatchIsReadyToPlay()
        {
            SoundEffectSO[] all = Audible.Select(sounds.For).Append(sounds.PawnStep).Append(sounds.DieHit).ToArray();
            Assert.That(all, Has.None.Null);
            Assert.That(all.SelectMany(sound => sound.FindProblems().Select(problem => $"{sound.name}: {problem}")), Is.Empty);
            Assert.That(all.Select(sound => sound.Output.name), Has.All.EqualTo("SFX"));
        }
    }
}
