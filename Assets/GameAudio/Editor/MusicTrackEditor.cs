using UnityEditor;

namespace GameAudio.Editor
{
    [CustomEditor(typeof(MusicTrackSO))]
    internal sealed class MusicTrackEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            ProblemList.Draw(((MusicTrackSO)target).FindProblems());
        }
    }
}
