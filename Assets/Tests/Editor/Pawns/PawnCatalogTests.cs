using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Monopoly.Tests
{
    public sealed class PawnCatalogTests : PlayModeFlowFixture
    {
        private static string[] PawnIds => AssetDatabase.LoadAssetAtPath<PawnCatalogSO>("Assets/Data/PawnCatalog.asset")
            .PawnIds.ToArray();

        [UnityTest]
        public IEnumerator EveryPawnInTheCatalogCanPlayTogether()
        {
            string[] ids = PawnIds;
            Assert.That(ids, Has.Length.EqualTo(9));
            PlayerSetupDataStore.Set(new PlayerSetupData(ids.Select(id => new PlayerSetupEntry($"Player {id}", id))));
            yield return GameplayFlowScene.Load(ids.Length);

            LocalGameSession game = Object.FindAnyObjectByType<LocalGameSession>();
            Assert.That(game.PawnControllers.All(pawn => pawn.isActiveAndEnabled), Is.True);
            Assert.That(game.PawnControllers.Select(pawn => pawn.GetComponent<PlayerRuntime>().PawnId), Is.EqualTo(ids));
            Assert.That(game.CaptureSnapshot().Players.Select(player => player.PawnId), Is.EqualTo(ids));

            Material[] materials = game.PawnControllers
                .Select(pawn => pawn.GetComponentInChildren<Renderer>().sharedMaterial).ToArray();
            Assert.That(materials, Is.Unique, "Two players would look the same.");
        }

        [UnityTest]
        public IEnumerator ThePawnDialogOffersEveryPawn()
        {
            var dialog = AssetDatabase.LoadAssetAtPath<PawnChoiceDialog>("Assets/Prefabs/UI/Pawn Choice Dialog.prefab");
            using SerializedObject serialized = new(dialog);
            SerializedProperty options = serialized.FindProperty("optionViews");
            Assert.That(options.arraySize, Is.EqualTo(PawnIds.Length));
            for (int index = 0; index < options.arraySize; index++)
            {
                using SerializedObject option = new(options.GetArrayElementAtIndex(index).objectReferenceValue);
                Assert.That(option.FindProperty("optionIndex").intValue, Is.EqualTo(index));
            }
            yield break;
        }
    }
}
