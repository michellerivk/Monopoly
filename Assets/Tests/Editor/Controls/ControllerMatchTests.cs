using System.Collections;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Monopoly.Tests
{
    // Plays parts of a local match without a mouse.
    public sealed class ControllerMatchTests : ControllerFlowFixture
    {
        private TurnController turns;
        private PlayerState player;

        [UnitySetUp]
        public IEnumerator OpenAMatch()
        {
            PlayerSetupDataStore.Set(new PlayerSetupData(new[]
            {
                new PlayerSetupEntry("First player", "red"),
                new PlayerSetupEntry("Second player", "blue")
            }));
            yield return GameplayFlowScene.Load(2);
            GameplayTestPlayers.Arrange(Object.FindAnyObjectByType<LocalGameSession>());
            turns = Object.FindAnyObjectByType<TurnController>();
            player = turns.ActivePlayer;

            yield return PlugIn();
            // The first press only shows what is selected.
            yield return Tap(GamepadButton.South);
            Assert.That(Selected, Is.EqualTo("RollDice"));
            Assert.That(turns.Phase, Is.EqualTo(TurnPhase.WaitingForRoll));
        }

        [UnityTest]
        public IEnumerator ATurnWithAPurchaseIsPlayed()
        {
            // The button would roll any number.
            turns.RollDice(new DiceRoll(1, 2));
            yield return WaitFor(() => Selected == "Buy");

            yield return Tap(GamepadButton.East);
            Assert.That(Selected, Is.EqualTo("Buy"), "Going back must not decline the purchase.");

            yield return Tap(GamepadButton.South);
            yield return WaitFor(() => Selected == "EndTurn");
            Assert.That(player.OwnedProperties, Has.Count.EqualTo(1));

            yield return Tap(GamepadButton.South);
            yield return WaitFor(() => turns.ActivePlayer != player && Selected == "RollDice");
        }

        [UnityTest]
        public IEnumerator ThePlayerLooksAroundTheBoard()
        {
            SpriteRenderer marker = Object.FindAnyObjectByType<BoardMarker>().GetComponent<SpriteRenderer>();

            yield return Tap(GamepadButton.North);
            Assert.That(marker.enabled, Is.True);
            Assert.That(Selected, Is.Null);
            string first = ShownProperty;

            yield return Tap(GamepadButton.DpadLeft);
            Assert.That(ShownProperty, Is.Not.EqualTo(first));

            yield return Tap(GamepadButton.South);
            Assert.That(Selected, Is.EqualTo("Close"));

            yield return Tap(GamepadButton.East);
            Assert.That(Selected, Is.Null);
            Assert.That(marker.enabled, Is.True);

            yield return Tap(GamepadButton.East);
            Assert.That(marker.enabled, Is.False);
            Assert.That(Object.FindAnyObjectByType<PropertyDetailsView>(), Is.Null);
            Assert.That(Selected, Is.EqualTo("RollDice"));
        }

        [UnityTest]
        public IEnumerator CashIsTypedWithTheNumberPad()
        {
            yield return Tap(GamepadButton.DpadRight);
            Assert.That(Selected, Is.EqualTo("Trade Button"));

            yield return Tap(GamepadButton.South);
            Assert.That(Selected, Is.EqualTo("Offered Cash Input"));

            yield return Tap(GamepadButton.South);
            Assert.That(Selected, Is.EqualTo("Key 5"));

            yield return Tap(GamepadButton.South);
            yield return Tap(GamepadButton.DpadDown);
            yield return Tap(GamepadButton.South);
            yield return Tap(GamepadButton.East);
            Assert.That(Selected, Is.EqualTo("Offered Cash Input"));
            Assert.That(GameObject.Find("Offered Cash Input").GetComponent<TMP_InputField>().text, Is.EqualTo("58"));
        }

        [UnityTest]
        public IEnumerator TheMenuButtonAsksBeforeLeaving()
        {
            yield return Tap(GamepadButton.Start);
            Assert.That(Selected, Is.EqualTo("Keep Playing Button"));

            yield return Tap(GamepadButton.East);
            Assert.That(Selected, Is.EqualTo("RollDice"));
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Gameplay"));
        }

        [UnityTest]
        public IEnumerator TheCornerOfAnOnlineMatchIsVisited()
        {
            Object.FindAnyObjectByType<LocalMatchExit>().gameObject.SetActive(false);
            OnlineMatchPanel panel = Object.FindAnyObjectByType<OnlineMatchPanel>(FindObjectsInactive.Include);
            panel.transform.Find("Waiting").gameObject.SetActive(false);
            panel.gameObject.SetActive(true);
            yield return null;
            Assert.That(Selected, Is.EqualTo("RollDice"));

            yield return Tap(GamepadButton.Start);
            Assert.That(Selected, Is.EqualTo("Leave Match Button"));
            yield return Tap(GamepadButton.DpadDown);
            Assert.That(Selected, Is.EqualTo("End Match Button"));

            yield return Tap(GamepadButton.East);
            Assert.That(Selected, Is.EqualTo("RollDice"));

            yield return Tap(GamepadButton.Start);
            panel.transform.Find("Waiting").gameObject.SetActive(true);
            yield return null;
            panel.transform.Find("Waiting").gameObject.SetActive(false);
            yield return null;
            yield return null;
            Assert.That(Selected, Is.EqualTo("RollDice"), "Nobody should return to Leave by surprise.");
        }

        private static string ShownProperty
        {
            get
            {
                PropertyDetailsView card = Object.FindAnyObjectByType<PropertyDetailsView>();
                Assert.That(card, Is.Not.Null, "The card of the property is not shown.");
                return card.GetComponentInChildren<TMP_Text>().text;
            }
        }
    }
}
