using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Monopoly.Tests
{
    internal static class GameplayFlowScene
    {
        public static IEnumerator Load(int playerCount)
        {
            yield return ReplaceScene();
            yield return WaitUntilReady(playerCount);
        }

        // The test runner waits for a scene load only when the test itself yields it, not a helper.
        // Without this wait, a check can still see the previous scene.
        public static IEnumerator ReplaceScene()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync("Gameplay");
            double deadline = EditorApplication.timeSinceStartup + 15d;
            while (!load.isDone && EditorApplication.timeSinceStartup < deadline)
            {
                EditorApplication.QueuePlayerLoopUpdate();
                yield return null;
            }

            Assert.That(load.isDone, Is.True, "The Gameplay scene did not finish loading.");
        }

        public static IEnumerator WaitUntilReady(int playerCount, TurnPhase phase = TurnPhase.WaitingForRoll)
        {
            int startingFrame = Time.frameCount;
            double deadline = EditorApplication.timeSinceStartup + 15d;
            // Let Start, the first Animator evaluation, and canvas initialization finish.
            while ((!IsReady(playerCount, phase) || Time.frameCount - startingFrame < 2) &&
                   EditorApplication.timeSinceStartup < deadline)
            {
                EditorApplication.QueuePlayerLoopUpdate();
                yield return null;
            }

            Assert.That(IsReady(playerCount, phase), Is.True, Describe(playerCount));
            Assert.That(Time.frameCount - startingFrame, Is.GreaterThanOrEqualTo(2),
                "The Editor advanced the test iterator without advancing runtime frames. " + Describe(playerCount));
        }

        private static bool IsReady(int playerCount, TurnPhase phase)
        {
            Scene scene = SceneManager.GetActiveScene();
            if (!Application.isPlaying || scene.name != "Gameplay" || !scene.isLoaded) return false;
            LocalGameSession[] sessions = Object.FindObjectsByType<LocalGameSession>(FindObjectsInactive.Exclude)
                .Where(session => session.gameObject.scene == scene).ToArray();
            if (sessions.Length != 1) return false;
            LocalGameSession game = sessions[0];
            if (game.PlayerCount != playerCount || game.CurrentPlayer == null || game.IsGameOver != (phase == TurnPhase.GameOver) ||
                game.PawnControllers.Any(pawn => pawn == null || pawn.PlayerState == null)) return false;
            TurnController turns = game.GetComponent<TurnController>();
            return turns != null && (phase == TurnPhase.GameOver || turns.ActivePlayer == game.CurrentPlayer) &&
                turns.Phase == phase &&
                Object.FindAnyObjectByType<PropertyFinanceView>(FindObjectsInactive.Include) != null &&
                Object.FindAnyObjectByType<TradeView>(FindObjectsInactive.Include) != null;
        }

        private static string Describe(int expectedPlayers)
        {
            LocalGameSession game = Object.FindAnyObjectByType<LocalGameSession>();
            TurnController turns = Object.FindAnyObjectByType<TurnController>();
            return $"Gameplay was not ready for {expectedPlayers} players. " +
                $"Playing={Application.isPlaying}, paused={EditorApplication.isPaused}, " +
                $"timeScale={Time.timeScale}, frame={Time.frameCount}, scene={SceneManager.GetActiveScene().name}, " +
                $"players={(game == null ? -1 : game.PlayerCount)}, " +
                $"currentPlayer={game?.CurrentPlayer?.DisplayName ?? "null"}, " +
                $"phase={(turns == null ? "missing" : turns.Phase.ToString())}, " +
                $"financeView={Object.FindAnyObjectByType<PropertyFinanceView>(FindObjectsInactive.Include) != null}, " +
                $"tradeView={Object.FindAnyObjectByType<TradeView>(FindObjectsInactive.Include) != null}.";
        }
    }
}
