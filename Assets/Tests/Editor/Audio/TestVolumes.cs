using System;
using GameAudio;
using UnityEngine;

namespace Monopoly.Tests
{
    // Saved under their own name, so a test never touches the volumes someone really uses.
    internal static class TestVolumes
    {
        public const string Name = "GameAudio.Tests";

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
