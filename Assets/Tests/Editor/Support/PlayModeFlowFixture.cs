using System.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Monopoly.Tests
{
    public abstract class PlayModeFlowFixture
    {
        private PlayModeFlowEnvironment environment;

        [UnitySetUp]
        public IEnumerator EnterPlayModeForFlow()
        {
            bool expectsDomainReload = !EditorSettings.enterPlayModeOptionsEnabled ||
                (EditorSettings.enterPlayModeOptions & EnterPlayModeOptions.DisableDomainReload) == 0;

            // Keep the transition in its own setup scope. Fast Enter Play Mode clears
            // active log scopes; the derived setup receives a fresh scope afterward.
            yield return new EnterPlayMode(expectsDomainReload);
            environment = new PlayModeFlowEnvironment();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator ExitPlayModeForFlow()
        {
            PlayerSetupDataStore.Clear();
            environment?.Dispose();
            environment = null;
            if (Application.isPlaying) yield return new ExitPlayMode();
        }
    }
}
