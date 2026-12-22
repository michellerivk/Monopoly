using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Monopoly.Tests
{
    // These Editor tests enter PlayMode and exercise the actual saved Gameplay scene.
    public sealed class GameFinishedFlowTests : PlayModeFlowFixture
    {
        [UnityTest]
        public IEnumerator TwoPlayerEndingAndNavigation() => VerifyEndingAndNavigation(2);

        [UnityTest]
        public IEnumerator ThreePlayerEndingAndNavigation() => VerifyEndingAndNavigation(3);

        [UnityTest]
        public IEnumerator FourPlayerEndingAndNavigation() => VerifyEndingAndNavigation(4);

        private static IEnumerator VerifyEndingAndNavigation(int playerCount)
        {
            string[] pawnIds = { "red", "yellow", "green", "blue" };
            PlayerSetupData setup = new(Enumerable.Range(0, playerCount)
                .Select(index => new PlayerSetupEntry($"Player {index + 1}", pawnIds[index])));
            PlayerSetupDataStore.Set(setup);
            yield return GameplayFlowScene.Load(playerCount);

            LocalGameSession session = Object.FindAnyObjectByType<LocalGameSession>();
            TurnController turns = Object.FindAnyObjectByType<TurnController>();
            BoardSpaceResolver resolver = Object.FindAnyObjectByType<BoardSpaceResolver>();
            GameFinishedView view = Object.FindAnyObjectByType<GameFinishedView>(FindObjectsInactive.Include);
            Assert.That(session.PlayerCount, Is.EqualTo(playerCount));
            Assert.That(view.gameObject.activeSelf, Is.False, "Results must start hidden.");

            int[] configuredCash = session.PawnControllers.Select(pawn =>
                GameplayTestPlayers.ConfiguredStartingCash(pawn.GetComponent<PlayerRuntime>())).ToArray();
            int[] configuredSpaces = session.PawnControllers.Select(pawn =>
                GameplayTestPlayers.ConfiguredStartingSpace(pawn.GetComponent<PlayerRuntime>())).ToArray();
            GameplayTestPlayers.Arrange(session);
            PlayerState payer = session.CurrentPlayer;
            PlayerState winner = session.PawnControllers.Select(pawn => pawn.PlayerState)
                .First(player => player != payer);
            PropertyDefinitionSO street = GameFinishedTestAssets.Property("Space_01-Hatmarim_Boulevard");
            PropertyDefinitionSO hotel = GameFinishedTestAssets.Property("Space_11-Shazar_Boulevard");
            PropertyDefinitionSO railroad = GameFinishedTestAssets.Property("Space_05-Reading_Railroad");
            resolver.BoardState.TrySetOwner(street, winner);
            resolver.BoardState.TrySetOwner(hotel, winner);
            resolver.BoardState.TrySetOwner(railroad, winner);
            resolver.BoardState.TrySetOwner(GameFinishedTestAssets.Property("Space_12-Electric_Company"), winner);
            resolver.BoardState.SetDevelopmentLevel(street, 4);
            resolver.BoardState.SetDevelopmentLevel(hotel, 5);
            LogAssert.Expect(LogType.Log,
                $"[Property] {payer.DisplayName} paid $25 rent to " +
                $"{winner.DisplayName} for {railroad.DisplayName}.");
            new PropertySpaceResolver(resolver.BoardState,
                PropertyRentCalculatorFactory.Create(TradeTestServices.Board, resolver.BoardState)).Resolve(payer, railroad, 7, () => { });
            payer.TrySpendMoney(payer.Money);

            foreach (PawnController pawn in session.PawnControllers)
            {
                if (pawn.PlayerState != winner && pawn.PlayerState != payer)
                {
                    pawn.PlayerState.DeclareBankrupt();
                }
            }

            int endEvents = 0;
            session.GameEnded += player => endEvents++;
            // All pawns start on GO. A non-double 4 lands on Income Tax and bankrupts the payer.
            LogAssert.Expect(LogType.Log, "Landed on: Tax");
            turns.RollDice(new DiceRoll(1, 3));
            float deadline = Time.realtimeSinceStartup + 20f;
            while (turns.Phase != TurnPhase.ResolvingDebt && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.That(turns.Phase, Is.EqualTo(TurnPhase.ResolvingDebt));
            Assert.That(payer.IsBankrupt, Is.False, "An unpaid tax must offer debt resolution first.");
            Assert.That(resolver.Payments.TryDeclareBankruptcy(), Is.True);
            Assert.That(payer.IsBankrupt, Is.True);
            Assert.That(session.IsGameOver, Is.True);
            Assert.That(session.Winner, Is.SameAs(winner));
            Assert.That(turns.Phase, Is.EqualTo(TurnPhase.GameOver));
            Assert.That(view.gameObject.activeInHierarchy, Is.True);
            Assert.That(endEvents, Is.EqualTo(1));

            session.BeginNextTurn();
            // Simulate a duplicate completion callback after the match has already ended.
            typeof(LocalGameSession).GetMethod("HandleTurnCompleted", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(session, new object[] { null, default(DiceRoll), null });
            Assert.That(endEvents, Is.EqualTo(1));

            TMP_Text[] labels = view.GetComponentsInChildren<TMP_Text>();
            Assert.That(labels.Single(label => label.name == "WinnerNameText").text, Is.EqualTo(winner.DisplayName));
            Assert.That(labels.Single(label => label.name == "FinalBalanceValue").text, Is.EqualTo("$1,525"));
            Assert.That(labels.Single(label => label.name == "PropertiesOwnedValue").text, Is.EqualTo("4"));
            Assert.That(labels.Single(label => label.name == "RailroadsUtilitiesValue").text, Is.EqualTo("1 / 1"));
            Assert.That(labels.Single(label => label.name == "BuildingsValue").text, Is.EqualTo("4 / 1"));
            Assert.That(labels.Single(label => label.name == "RentCollectedValue").text, Is.EqualTo("$25"));
            Assert.That(labels.Single(label => label.name == "WinnerNameText").richText, Is.False);
            Assert.That(view.GetComponentInParent<Canvas>().sortingOrder, Is.GreaterThan(20));

            Assert.That(Object.FindAnyObjectByType<RollDiceButtonController>().GetComponent<Button>().interactable, Is.False);
            Assert.That(Object.FindAnyObjectByType<EndTurnButtonController>().GetComponent<Button>().interactable, Is.False);
            BoardSpaceInteractionRouter router = Object.FindAnyObjectByType<BoardSpaceInteractionRouter>(FindObjectsInactive.Include);
            int clicks = 0;
            router.PropertyClicked += property => clicks++;
            router.Click(street);
            Assert.That(clicks, Is.Zero);
            Assert.That(Object.FindAnyObjectByType<PropertyUIController>(FindObjectsInactive.Include).enabled, Is.False);
            foreach (CanvasGroup group in Object.FindObjectsByType<CanvasGroup>(FindObjectsInactive.Include))
            {
                Assert.That(group.interactable, Is.False);
                Assert.That(group.blocksRaycasts, Is.False);
            }

            Button playAgain = view.GetComponentsInChildren<Button>().Single(button => button.name == "Play Again Button");
            playAgain.onClick.Invoke();
            playAgain.onClick.Invoke();
            Assert.That(playAgain.interactable, Is.False);
            Assert.That(PlayerSetupDataStore.Current, Is.SameAs(setup));
            deadline = Time.realtimeSinceStartup + 10f;
            while (session != null && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
            Assert.That(session == null, Is.True, "Play Again must unload the old session.");
            yield return GameplayFlowScene.WaitUntilReady(playerCount);

            session = Object.FindAnyObjectByType<LocalGameSession>();
            Assert.That(session, Is.Not.Null);
            Assert.That(session.IsGameOver, Is.False);
            Assert.That(session.PlayerCount, Is.EqualTo(playerCount));
            Assert.That(session.SetupData, Is.SameAs(setup));
            Assert.That(Object.FindAnyObjectByType<GameFinishedView>(FindObjectsInactive.Include).gameObject.activeSelf, Is.False);
            for (int index = 0; index < playerCount; index++)
            {
                PlayerState freshPlayer = session.PawnControllers[index].PlayerState;
                Assert.That(freshPlayer.DisplayName, Is.EqualTo(setup.Players[index].DisplayName));
                Assert.That(session.PawnControllers[index].GetComponent<PlayerRuntime>().PawnId, Is.EqualTo(pawnIds[index]));
                Assert.That(freshPlayer.Money, Is.EqualTo(configuredCash[index]));
                Assert.That(freshPlayer.OwnedProperties, Is.Empty);
                Assert.That(freshPlayer.MatchStatistics.RentCollected, Is.Zero);
                Assert.That(freshPlayer.IsBankrupt, Is.False);
                Assert.That(freshPlayer.IsInJail, Is.False);
                Assert.That(freshPlayer.GetOutOfJailCardCount, Is.Zero);
                Assert.That(freshPlayer.CurrentSpaceIndex, Is.EqualTo(configuredSpaces[index]));
            }

            foreach (PawnController pawn in session.PawnControllers.Skip(1))
            {
                pawn.PlayerState.DeclareBankrupt();
            }
            session.BeginNextTurn();
            view = Object.FindAnyObjectByType<GameFinishedView>();
            Button mainMenu = view.GetComponentsInChildren<Button>().Single(button => button.name == "Main Menu Button");
            mainMenu.onClick.Invoke();
            mainMenu.onClick.Invoke();
            Assert.That(PlayerSetupDataStore.HasSetup, Is.False);
            deadline = Time.realtimeSinceStartup + 10f;
            while (SceneManager.GetActiveScene().name != "MainMenu" && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("MainMenu"));
            Assert.That(Object.FindAnyObjectByType<LocalGameSession>(), Is.Null);
            Assert.That(PlayerSetupDataStore.HasSetup, Is.False);
            LogAssert.NoUnexpectedReceived();
        }
    }
}
