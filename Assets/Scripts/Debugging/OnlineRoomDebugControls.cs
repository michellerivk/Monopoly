using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Temporary: lets a connected room change scenes before the lobby can start a match. Remove in Milestone 6.
[DisallowMultipleComponent]
[AddComponentMenu("Debug/Online Room Controls")]
public sealed class OnlineRoomDebugControls : MonoBehaviour
{
    private const string MainMenuScene = "MainMenu";

    [SerializeField] private NetworkGameSession session;

    private bool leaving;

    private static bool IsInMenu => SceneManager.GetActiveScene().name == MainMenuScene;

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || !NetworkGameSession.IsAvailable) return;

        if (IsInMenu)
        {
            if (keyboard.f9Key.wasPressedThisFrame) session.TryLoadGameplay();
        }
        else if (keyboard.f10Key.wasPressedThisFrame) ReturnToMenu();
    }

    private async void ReturnToMenu()
    {
        if (leaving) return;

        leaving = true;
        SceneSwitcher scenes = FindAnyObjectByType<SceneSwitcher>();
        try { await session.CloseAsync(); }
        catch (Exception error) { Debug.LogException(error); }
        if (scenes != null) scenes.LoadMainMenu();
    }

    private void OnGUI()
    {
        if (!NetworkGameSession.IsAvailable) return;

        string action = !IsInMenu ? "F10: leave the room"
            : session.State == NetworkConnectionState.Connected ? "F9: move the room to Gameplay (host)" : string.Empty;
        if (IsInMenu && action.Length == 0) return;

        string status = session.Failure == SessionFailure.None ? session.State.ToString() : session.Failure.ToString();
        int players = session.Lobby?.State?.Seats.Count ?? 0;
        GUI.Label(new Rect(12f, 12f, 600f, 24f), $"Online room: {status}, {players} players. {action}");
    }
}
