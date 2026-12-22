using System;
using System.Collections;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Monopoly.Tests
{
    // Opens real rooms inside this one Unity and waits for what happens in them.
    internal static class RoomTestDriver
    {
        // One Unity has one Gameplay scene. It belongs to the host, so every other room gets a stand-in.
        public static IEnumerator OpenRoom(Action<NetworkGameSession> opened, bool showsGameplay)
        {
            Task<NetworkGameSession> loading = PersistentSceneObject.LoadAsync<NetworkGameSession>("OnlineRoom");
            yield return Complete(loading, "A room did not load.");
            NetworkGameSession room = loading.Result;
            if (!showsGameplay)
            {
                room.GetComponent<OnlineMatchDirector>().enabled = false;
                room.MatchScene = new RemoteMatchScene(room);
            }

            var settings = AssetDatabase.LoadAssetAtPath<OnlineLobbySettingsSO>("Assets/Data/Online/OnlineLobbySettings.asset");
            room.Configure(settings.CreateRules(), settings.CreateTimeouts());
            Assert.That(room.TrySelectRegion(PhotonRegion.Europe), Is.True);
            opened(room);
        }

        public static IEnumerator Complete(Task task, string failure)
        {
            float deadline = Time.realtimeSinceStartup + 45f;
            while (!task.IsCompleted && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(task.IsCompleted, Is.True, failure);
            if (task.IsFaulted) throw task.Exception;
        }

        public static IEnumerator Until(Func<bool> reached, Func<string> describe, float seconds = 25f)
        {
            float deadline = Time.realtimeSinceStartup + seconds;
            while (!reached() && Time.realtimeSinceStartup < deadline) yield return null;
            if (!reached()) Assert.Fail(describe());
        }

        public static string Names(NetworkGameSession room) => room.Lobby?.State == null ? string.Empty
            : string.Join(", ", room.Lobby.State.Seats.Select(seat => seat.Name));

        public static string Describe(NetworkGameSession room) => room == null ? "gone"
            : $"{room.State}, {room.Failure}, phase {room.Lobby?.State?.Phase.ToString() ?? "none"}, " +
              $"seats {string.Join("/", room.Lobby?.State?.Seats.Select(seat => $"{seat.Presence}:{seat.Step}") ?? Array.Empty<string>())}";

        public static void Report(string text) => TestContext.WriteLine(text);
    }
}
