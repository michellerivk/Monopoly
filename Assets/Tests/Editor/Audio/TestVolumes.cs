using System;
using GameAudio;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;
using static Monopoly.Tests.SerializedFields;

namespace Monopoly.Tests
{
    // Saved under their own name, so a test never touches the volumes someone really uses.
    internal static class TestVolumes
    {
        public const string Name = "GameAudio.Tests";

        public static AudioMixer Mixer => AssetDatabase.LoadAssetAtPath<AudioMixer>("Assets/GameAudio/GameAudio.mixer");

        public static AudioVolumeControl CreateControl()
        {
            var owner = new GameObject("Volumes");
            owner.SetActive(false);
            var control = owner.AddComponent<AudioVolumeControl>();
            Change(control, "mixer", value => value.objectReferenceValue = Mixer);
            Change(control, "savedAs", value => value.stringValue = Name);
            owner.SetActive(true);
            return control;
        }

        // The mixer keeps its values while Unity stays in Play Mode.
        public static void ResetMixer()
        {
            foreach (AudioChannel channel in Enum.GetValues(typeof(AudioChannel))) Mixer.ClearFloat($"{channel}Volume");
        }

        public static void Clear()
        {
            foreach (AudioChannel channel in Enum.GetValues(typeof(AudioChannel)))
            {
                PlayerPrefs.DeleteKey($"{Name}.{channel}.Level");
                PlayerPrefs.DeleteKey($"{Name}.{channel}.Muted");
            }
        }
    }
}
