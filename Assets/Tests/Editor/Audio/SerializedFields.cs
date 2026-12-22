using System;
using System.Linq;
using UnityEditor;
using Object = UnityEngine.Object;

namespace Monopoly.Tests
{
    // Reads and sets values the way the Inspector does.
    internal static class SerializedFields
    {
        public static void Change(Object owner, string field, Action<SerializedProperty> change)
        {
            using var serialized = new SerializedObject(owner);
            change(serialized.FindProperty(field));
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public static T Reference<T>(Object owner, string field) where T : Object
        {
            using var serialized = new SerializedObject(owner);
            return serialized.FindProperty(field).objectReferenceValue as T;
        }

        public static T[] References<T>(Object owner, string field) where T : Object
        {
            using var serialized = new SerializedObject(owner);
            SerializedProperty list = serialized.FindProperty(field);
            return Enumerable.Range(0, list.arraySize)
                .Select(index => list.GetArrayElementAtIndex(index).objectReferenceValue as T).ToArray();
        }
    }
}
