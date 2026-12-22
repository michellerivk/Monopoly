using System;
using System.Linq;
using GameAudio;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using static Monopoly.Tests.SerializedFields;
using Object = UnityEngine.Object;

namespace Monopoly.Tests
{
    // Counts the sounds of the match. It replaces each one with a silent sound that has the name of its field.
    internal sealed class MatchSoundListener : IDisposable
    {
        private readonly TestSounds testSounds = new();
        private MatchSoundsSO sounds;
        private AudioSource[] sources = Array.Empty<AudioSource>();

        // In alphabetical order. A sound that was played twice is there twice.
        public string[] Heard => testSounds.Heard(sources);

        public int Times(string sound) => Heard.Count(heard => heard == sound);

        public void Listen() => Listen(SceneManager.GetActiveScene());

        // Hears everything from the first frame on: the scene's objects are awake by then, but none has started.
        public void ListenToTheNextScene() => SceneManager.sceneLoaded += ListenOnce;

        public void Dispose()
        {
            SceneManager.sceneLoaded -= ListenOnce;
            Forget();
        }

        private void ListenOnce(Scene scene, LoadSceneMode mode)
        {
            SceneManager.sceneLoaded -= ListenOnce;
            Listen(scene);
        }

        private void Listen(Scene scene)
        {
            Forget();
            GameplayAudioPresenter presenter = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<GameplayAudioPresenter>()).Single();
            sources = References<AudioSource>(Reference<AudioPlayer>(presenter, "player"), "sources");
            sounds = ScriptableObject.CreateInstance<MatchSoundsSO>();
            using (var serialized = new SerializedObject(sounds))
            {
                SerializedProperty field = serialized.GetIterator();
                for (bool enter = true; field.NextVisible(enter); enter = false)
                    if (field.name != "m_Script") field.objectReferenceValue = testSounds.Create(field.name);
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
            Change(presenter, "sounds", value => value.objectReferenceValue = sounds);
        }

        private void Forget()
        {
            sources = Array.Empty<AudioSource>();
            testSounds.Dispose();
            if (sounds != null) Object.DestroyImmediate(sounds);
        }
    }
}
