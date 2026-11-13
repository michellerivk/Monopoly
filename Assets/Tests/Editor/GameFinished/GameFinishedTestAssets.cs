using NUnit.Framework;
using UnityEditor;

namespace Monopoly.Tests
{
    internal static class GameFinishedTestAssets
    {
        public static PropertyDefinitionSO Property(string fileName)
        {
            PropertyDefinitionSO property = AssetDatabase.LoadAssetAtPath<PropertyDefinitionSO>(
                $"Assets/Data/PropertySpaces/{fileName}.asset");
            Assert.That(property, Is.Not.Null, $"Missing property fixture: {fileName}");
            return property;
        }
    }
}
