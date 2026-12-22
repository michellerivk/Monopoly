using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using static Monopoly.Tests.SerializedFields;

namespace Monopoly.Tests
{
    public sealed class BoardTileTests
    {
        private const string TilePath = "Assets/Prefabs/Space.prefab";
        private const string CornerPath = "Assets/Prefabs/CornerSpace Variant.prefab";

        private readonly List<GameObject> created = new();
        private BoardDefinitionSO board;

        [SetUp]
        public void LoadTheBoard()
        {
            board = AssetDatabase.LoadAssetAtPath<BoardDefinitionSO>("Assets/Data/Board/Board.asset");
        }

        [TearDown]
        public void RemoveTheTiles()
        {
            foreach (GameObject item in created) Object.DestroyImmediate(item);
            created.Clear();
        }

        [Test]
        public void EverySpaceShowsExactlyOneLookThatFitsIt()
        {
            foreach (BoardSpaceSO space in board.Spaces)
            {
                BoardTileFace[] shown = TileFor(space).GetComponentsInChildren<BoardTileFace>();
                Assert.That(shown, Has.Length.EqualTo(1), space.name);
                Assert.That(shown[0].Shows(space.SpaceType), Is.True, space.name);
            }
        }

        [Test]
        public void EverySpaceExceptAStreetHasAPicture()
        {
            foreach (BoardSpaceSO space in board.Spaces.Where(space => space.SpaceType != BoardSpaceType.Property))
            {
                BoardTileFace face = TileFor(space).GetComponentInChildren<BoardTileFace>();
                Assert.That(space.TileIcon, Is.Not.Null, space.name);
                Assert.That(Reference<Renderer>(face, "picture").enabled, Is.True, space.name);
            }
        }

        [Test]
        public void EveryPropertyShowsItsOwnerRailroadsToo()
        {
            foreach (PropertyDefinitionSO property in board.Spaces.OfType<PropertyDefinitionSO>())
            {
                BoardSpaceView tile = TileFor(property);
                GameObject marker = OwnerMarkerOf(tile);
                Assert.That(marker.activeInHierarchy, Is.False, property.name);

                tile.SetOwnerColor(Color.red);
                Assert.That(marker.activeInHierarchy, Is.True, property.name);

                tile.ClearOwner();
                Assert.That(marker.activeInHierarchy, Is.False, property.name);
            }
        }

        [Test]
        public void AMortgagedPropertyShowsThatInPlaceOfItsPrice()
        {
            foreach (PropertyDefinitionSO property in board.Spaces.OfType<PropertyDefinitionSO>())
            {
                BoardSpaceView tile = TileFor(property);
                BoardTileFace face = tile.GetComponentInChildren<BoardTileFace>();
                var price = Reference<GameObject>(face, "priceTag");
                var mortgage = Reference<GameObject>(face, "mortgageTag");
                Assert.That((price.activeSelf, mortgage.activeSelf), Is.EqualTo((true, false)), property.name);

                tile.SetMortgaged(true);
                Assert.That((price.activeSelf, mortgage.activeSelf), Is.EqualTo((false, true)), property.name);

                tile.SetMortgaged(false);
                Assert.That((price.activeSelf, mortgage.activeSelf), Is.EqualTo((true, false)), property.name);
            }
        }

        private static GameObject OwnerMarkerOf(BoardSpaceView tile) =>
            Reference<Renderer>(tile.GetComponentInChildren<BoardSpaceVisualView>(true), "ownerMarker").gameObject;

        private BoardSpaceView TileFor(BoardSpaceSO space)
        {
            int index = board.FindSpaceIndex(space);
            string path = index % 10 == 0 ? CornerPath : TilePath;
            GameObject tile = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            created.Add(tile);

            BoardSpaceView view = tile.GetComponent<BoardSpaceView>();
            view.Initialize(index, space);
            return view;
        }
    }
}
