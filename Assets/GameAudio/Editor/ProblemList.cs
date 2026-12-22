using System.Collections.Generic;
using UnityEditor;

namespace GameAudio.Editor
{
    // Shows what is wrong with an asset below its values, until it is fixed.
    internal static class ProblemList
    {
        public static void Draw(IEnumerable<string> problems)
        {
            foreach (string problem in problems) EditorGUILayout.HelpBox(problem, MessageType.Warning);
        }
    }
}
