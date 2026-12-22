using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using static Monopoly.Tests.SerializedFields;

namespace Monopoly.Tests
{
    public sealed class TradeWindowTests
    {
        [Test]
        public void EachSideHasARowForEveryPropertyOnTheBoard()
        {
            int properties = TradeTestServices.Board.Spaces.OfType<PropertyDefinitionSO>().Count();
            GameObject window = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/Game Panels/Trade Window.prefab");
            TradePropertyListView[] lists = window.GetComponentsInChildren<TradePropertyListView>(true);

            Assert.That(lists, Has.Length.EqualTo(2));
            foreach (TradePropertyListView list in lists)
            {
                SerializedProperty rows = new SerializedObject(list).FindProperty("rows");
                Object[] placed = Enumerable.Range(0, rows.arraySize)
                    .Select(i => rows.GetArrayElementAtIndex(i).objectReferenceValue).ToArray();
                Assert.That(placed, Has.None.Null);
                Assert.That(placed.Distinct().Count(), Is.EqualTo(properties), list.transform.parent.name);
            }
        }

        [Test]
        public void ARowExplainsMortgagesAndPropertiesThatCannotBeTraded()
        {
            PropertyDefinitionSO street = GameFinishedTestAssets.Property("Space_01-Hatmarim_Boulevard");
            PropertyDefinitionSO rail = GameFinishedTestAssets.Property("Space_05-Reading_Railroad");
            PlayerState owner = new(0, "Maya", 1500);
            BoardState board = new();
            board.TrySetOwner(street, owner);
            board.TrySetOwner(rail, owner);
            new MortgageService(board, new PropertyGroupCatalog(TradeTestServices.Board)).TryMortgage(owner, rail);
            TradeSidePresenter sides = new(
                new TradePropertyRules(PropertyOwnershipTransferServiceFactory.Create(TradeTestServices.Board, board)),
                board.Mortgages, new SamePlayerColor());
            TradeDraft draft = new(owner, new PlayerState(1, "Noam", 1500));

            TradeSideModel side = sides.Present(draft, null, true, true);
            TradePropertyOptionModel free = side.Properties.Single(option => option.Property == street);
            TradePropertyOptionModel mortgaged = side.Properties.Single(option => option.Property == rail);
            Assert.That(side.Title, Is.EqualTo("Maya gives"));
            Assert.That(side.ChosenText, Is.EqualTo("none chosen"));
            Assert.That((free.Interactable, free.HasWarning), Is.EqualTo((true, false)));
            Assert.That((mortgaged.Interactable, mortgaged.HasWarning), Is.EqualTo((true, true)));
            Assert.That(mortgaged.Note, Does.StartWith("Mortgaged"));

            foreach (PropertyDefinitionSO property in new PropertyGroupCatalog(TradeTestServices.Board).GetProperties(street.Group))
            {
                board.TrySetOwner(property, owner);
                board.SetDevelopmentLevel(property, 1);
            }
            TradePropertyOptionModel built = sides.Present(draft, null, true, true).Properties
                .Single(option => option.Property == street);
            Assert.That((built.Interactable, built.IsUnavailable, built.HasWarning), Is.EqualTo((false, true, true)));
        }
    }
}
