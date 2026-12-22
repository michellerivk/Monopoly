using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Monopoly.Tests
{
    // The window tells players the rules, so its amounts have to be the ones the game really uses.
    public sealed class HowToPlayWindowTests
    {
        private const string PrefabPath = "Assets/Prefabs/UI/How To Play Window.prefab";
        private HowToPlayWindow window;
        private string text;

        [SetUp]
        public void SetUp()
        {
            window = Object.Instantiate(AssetDatabase.LoadAssetAtPath<HowToPlayWindow>(PrefabPath));
            text = string.Join("\n", window.GetComponentsInChildren<TMP_Text>(true).Select(label => label.text));
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(window.gameObject);

        [Test]
        public void EveryButtonShowsOnlyItsOwnPage()
        {
            HowToPlayPage[] pages = window.GetComponentsInChildren<HowToPlayPage>(true);
            Assert.That(pages, Has.Length.EqualTo(6));

            foreach (HowToPlayPage page in pages)
            {
                window.Show(page);
                Assert.That(pages.Where(other => other.IsShown), Is.EqualTo(new[] { page }));
            }
        }

        [Test]
        public void RentsMatchTheRules()
        {
            PropertyDefinitionSO rail = Property("Space_05-Reading_Railroad");
            PropertyDefinitionSO utility = Property("Space_12-Electric_Company");

            Expect($"${rail.GetRent(0)}, ${rail.GetRent(1)}, ${rail.GetRent(2)} or ${rail.GetRent(3)}");
            Expect($"{utility.GetRent(0)} times the dice, or {utility.GetRent(1)} times");
            Assert.That(PropertyRentCalculator.CompleteGroupMultiplier, Is.EqualTo(2));
            Expect("doubles the rent of its empty streets");
        }

        [Test]
        public void JailTaxesAndRepaymentMatchTheRules()
        {
            Expect($"Pay ${JailChoiceService.Fine}");
            Assert.That(JailChoiceService.MaximumJailTurns, Is.EqualTo(3));
            Expect("third failed roll");
            Expect($"Income Tax costs ${Tax("Space_04-Income_Tax")}");
            Expect($"Luxury Tax costs ${Tax("Space_38-Luxury_Tax")}");
            Assert.That(MortgageRepaymentCost.Calculate(100), Is.EqualTo(110));
            Expect("plus 10%");
        }

        [Test]
        public void StartingMoneyAndGoMatchTheMatchScene()
        {
            Scene match = EditorSceneManager.OpenPreviewScene("Assets/Scenes/Gameplay.unity");
            try
            {
                PlayerRuntime[] players = match.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<PlayerRuntime>(true)).ToArray();
                Assert.That(players, Is.Not.Empty);
                foreach (PlayerRuntime player in players)
                {
                    Expect($"starts with {MoneyText.Format(Number(player, "startingMoney"))}");
                    Expect($"You get {MoneyText.Format(Number(player.GetComponent<PawnController>(), "passGoReward"))}");
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(match); }
        }

        [Test]
        public void PlayerCountsMatchTheLobbies()
        {
            Object online = AssetDatabase.LoadMainAssetAtPath("Assets/Data/Online/OnlineLobbySettings.asset");
            PlayerSetupPresentation local = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Prefabs/UI/Player Setup Screen.prefab").GetComponentInChildren<PlayerSetupPresentation>(true);

            Expect($"{Number(local, "minimumPlayers")} to {Number(local, "maximumPlayers")} players share one computer");
            Expect($"Online, {Number(online, "minimumPlayers")} to {Number(online, "maximumPlayers")} players");
        }

        private void Expect(string part) => Assert.That(text, Does.Contain(part));

        private static int Number(Object source, string field) => new SerializedObject(source).FindProperty(field).intValue;

        private static int Tax(string file) => Number(AssetDatabase.LoadMainAssetAtPath(
            $"Assets/Data/BoardSpaces/{file}.asset"), "taxAmount");

        private static PropertyDefinitionSO Property(string file) => GameFinishedTestAssets.Property(file);
    }
}
