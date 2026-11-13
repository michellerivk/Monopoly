using System;
using UnityEditor;
using UnityEngine;

namespace Monopoly.Tests
{
    internal sealed class PlayModeFlowEnvironment : IDisposable
    {
        private readonly bool previousBackground;
        private readonly bool previousPause;
        private readonly float previousTimeScale;
        private bool disposed;

        public PlayModeFlowEnvironment()
        {
            previousBackground = Application.runInBackground;
            previousPause = EditorApplication.isPaused;
            previousTimeScale = Time.timeScale;
            Application.runInBackground = true;
            EditorApplication.isPaused = false;
            Time.timeScale = 1f;
            EditorApplication.update += RequestRuntimeFrame;
        }

        private void RequestRuntimeFrame()
        {
            if (!EditorApplication.isPlaying || EditorApplication.isCompiling) return;
            // EditMode IEnumerator steps run on Editor updates, not necessarily game frames.
            // Keep animations and Start callbacks advancing even when the Editor loses focus.
            EditorApplication.isPaused = false;
            EditorApplication.QueuePlayerLoopUpdate();
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            EditorApplication.update -= RequestRuntimeFrame;
            Time.timeScale = previousTimeScale;
            Application.runInBackground = previousBackground;
            EditorApplication.isPaused = previousPause;
        }
    }
}
