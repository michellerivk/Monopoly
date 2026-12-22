using System;
using System.Collections;
using System.Linq;
using GameAudio;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using static Monopoly.Tests.MatchSnapshotTestDriver;
using static Monopoly.Tests.SerializedFields;
using Object = UnityEngine.Object;

namespace Monopoly.Tests
{
    // Plays real moves and counts every sound.
    public sealed class MatchSoundFlowTests : PlayModeFlowFixture
    {
        private static readonly string[] RollOfThree = { "dieHit", "dieHit", "pawnStep", "pawnStep", "pawnStep" };

        private readonly TestSounds testSounds = new();
        private MatchSoundsSO sounds;
        private AudioSource[] sources;

        [TearDown]
        public void RemoveSounds()
        {
            testSounds.Dispose();
            if (sounds != null) Object.DestroyImmediate(sounds);
        }

        [UnityTest]
        public IEnumerator ARollIsHeardOncePerDieAndOncePerSpace()
        {
            yield return Load(2);
            Listen();

            Turns.RollDice(new DiceRoll(1, 2));
            Assert.That(Heard(), Is.Empty, "The rules are done, but nothing has moved yet.");
            yield return WaitFor(() => Turns.Phase == TurnPhase.ResolvingSpace);
            Assert.That(Heard(), Is.EqualTo(RollOfThree));

            Object.FindAnyObjectByType<PropertyUIController>().Buy();
            Assert.That(Heard(), Is.EqualTo(RollOfThree.Append("propertyBought")));
            Turns.EndTurn();
            Assert.That(Heard(), Is.EqualTo(RollOfThree.Append("propertyBought").Append("turnStarted")));
        }

        [UnityTest]
        public IEnumerator AnAuctionResultIsHeardWhileItsWindowIsStillOpen()
        {
            yield return Load(2);
            Listen();
            Turns.RollDice(new DiceRoll(1, 2));
            yield return WaitFor(() => Turns.Phase == TurnPhase.ResolvingSpace);
            Object.FindAnyObjectByType<PropertyUIController>().Decline();
            Assert.That(Times("auctionStarted"), Is.EqualTo(1));

            PropertyAuctionView view = Object.FindAnyObjectByType<PropertyAuctionView>();
            view.GetComponentInChildren<TMP_InputField>(true).text = "10";
            ButtonOf(view, "Auction Bid Button").onClick.Invoke();
            Assert.That(Times("auctionBid"), Is.EqualTo(1));
            Assert.That(Times("auctionWon"), Is.Zero);

            ButtonOf(view, "Auction Withdraw Button").onClick.Invoke();
            Assert.That(ButtonOf(view, "Auction Continue Button").gameObject.activeInHierarchy, Is.True);
            Assert.That(Times("auctionWon"), Is.EqualTo(1));
            Assert.That(Times("auctionBid"), Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator ATradeIsHeardWhenItIsOfferedAndAnswered()
        {
            yield return Load(2);
            Listen();
            TradeFlowTestDriver.Choose(TradeAction.Open);
            TradeFlowTestDriver.Cash(true).text = "75";
            Assert.That(Heard(), Is.Empty);

            TradeFlowTestDriver.Choose(TradeAction.Propose);
            Assert.That(Heard(), Is.EqualTo(new[] { "tradeOffered" }));

            TradeFlowTestDriver.Choose(TradeAction.Accept);
            Assert.That(TradeFlowTestDriver.View.gameObject.activeInHierarchy, Is.True);
            Assert.That(Heard(), Is.EqualTo(new[] { "tradeAccepted", "tradeOffered" }));
        }

        [UnityTest]
        public IEnumerator BuildingAndMortgagingAreHeard()
        {
            yield return Load(2);
            foreach (int space in new[] { 1, 3 }) Board.BoardState.TrySetOwner(PropertyAt(space), Game.CurrentPlayer);
            Turns.RollDice(new DiceRoll(1, 2));
            yield return WaitFor(() => Turns.Phase == TurnPhase.WaitingForEndTurn);
            Listen();

            Send(GameCommandKind.BuyDevelopment, 3);
            Assert.That(Heard(), Is.EqualTo(new[] { "buildingBought" }));
            Send(GameCommandKind.SellDevelopment, 3);
            Assert.That(Heard(), Is.EqualTo(new[] { "buildingBought", "buildingSold" }));
            Send(GameCommandKind.MortgageProperty, 1);
            Assert.That(Heard(), Is.EqualTo(new[] { "buildingBought", "buildingSold", "propertyMortgaged" }));
            Send(GameCommandKind.RedeemMortgage, 1);
            Assert.That(Heard(), Is.EqualTo(new[] { "buildingBought", "buildingSold", "mortgageRedeemed", "propertyMortgaged" }));
        }

        [UnityTest]
        public IEnumerator ADrawnCardIsHeard()
        {
            yield return Load(2);
            Listen();
            Turns.RollDice(new DiceRoll(3, 4));
            yield return WaitFor(() => Turns.Phase == TurnPhase.ResolvingSpace);

            Assert.That(Times("cardDrawn"), Is.EqualTo(1));
            Assert.That(Times("pawnStep"), Is.EqualTo(7));
        }

        [UnityTest]
        public IEnumerator AnotherPlayerHearsTheSameButACurrentStateIsSilent()
        {
            yield return Load(2);
            MatchSnapshot start = Game.CaptureSnapshot();
            MatchUpdate rolled = null;
            Game.Updated += update => rolled ??= update;
            Turns.RollDice(new DiceRoll(1, 2));
            MatchSnapshot afterwards = Game.CaptureSnapshot();
            Assert.That(rolled?.Revision, Is.EqualTo(afterwards.Revision));

            var players = new PlayerSetupData(start.Players.Select(player => new PlayerSetupEntry(player.DisplayName, player.PawnId)));
            MatchLaunchInput.Stage(MatchLaunch.Online(start.MatchId, players, new RecordingMatchLink()));
            yield return GameplayFlowScene.ReplaceScene();
            yield return null;
            Listen();
            Show(JsonMatchStateCodec.Write(start));
            for (int frame = 0; frame < 3; frame++) yield return null;
            Assert.That(Heard(), Is.Empty, "Joining a running match must be silent.");

            Show(JsonMatchStateCodec.Write(afterwards, rolled));
            yield return WaitFor(() => Turns.Phase == TurnPhase.ResolvingSpace);
            Assert.That(Heard(), Is.EqualTo(RollOfThree));

            Show(JsonMatchStateCodec.Write(afterwards));
            for (int frame = 0; frame < 3; frame++) yield return null;
            Assert.That(Heard(), Is.EqualTo(RollOfThree), "Catching up must be silent.");
        }

        // Replaces every sound of the match with a silent one that has the name of its field.
        private void Listen()
        {
            GameplayAudioPresenter presenter = Object.FindAnyObjectByType<GameplayAudioPresenter>();
            sources = References<AudioSource>(Reference<AudioPlayer>(presenter, "player"), "sources");
            sounds = ScriptableObject.CreateInstance<MatchSoundsSO>();
            using (var serialized = new SerializedObject(sounds))
            {
                SerializedProperty field = serialized.GetIterator();
                for (bool enter = true; field.NextVisible(enter); enter = false)
                    if (field.name != "m_Script") field.objectReferenceValue = testSounds.Create(field.name);
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
            Change(presenter, "sounds", value => value.objectReferenceValue = sounds);
        }

        private string[] Heard() => testSounds.Heard(sources);

        private int Times(string sound) => Heard().Count(heard => heard == sound);

        private static void Send(GameCommandKind kind, int space)
        {
            IGameCommandDispatcher dispatcher = LocalCommandFlowTests.DispatcherFor(Game);
            int seat = Game.ActivePlayerIndex;
            var command = new GameCommand(kind, Guid.NewGuid(), dispatcher.Revision, ViewFor(seat).DecisionId.Value, space);
            Assert.That(dispatcher.Dispatch(new GameCommandActor(seat), command).Status,
                Is.EqualTo(GameCommandStatus.Accepted), kind.ToString());
        }

        private static void Show(byte[] content)
        {
            Assert.That(JsonMatchStateCodec.TryRead(content, out MatchSnapshot snapshot, out MatchUpdate update), Is.True);
            Game.ApplySnapshot(snapshot, update);
        }

        private static Button ButtonOf(PropertyAuctionView view, string name) =>
            view.GetComponentsInChildren<Button>(true).Single(button => button.name == name);
    }
}
