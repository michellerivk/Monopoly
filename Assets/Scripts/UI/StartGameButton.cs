using System;
using UnityEngine;

public sealed class StartGameButton : MonoBehaviour
{
    public event Action StartGamePressed;

    public void StartGame()
    {
        StartGamePressed?.Invoke();
    }
}
