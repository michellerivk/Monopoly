using UnityEditor;

namespace GameAudio.Editor
{
    [CustomEditor(typeof(SoundEffectSO))]
    internal sealed class SoundEffectEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            ProblemList.Draw(((SoundEffectSO)target).FindProblems());
        }
    }
}
