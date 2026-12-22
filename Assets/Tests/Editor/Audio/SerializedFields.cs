using System;
using UnityEditor;
using Object = UnityEngine.Object;

namespace Monopoly.Tests
{
    // Sets a value the way the Inspector does.
    internal static class SerializedFields
    {
        public static void Change(Object owner, string field, Action<SerializedProperty> change)
        {
            using var serialized = new SerializedObject(owner);
            change(serialized.FindProperty(field));
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
