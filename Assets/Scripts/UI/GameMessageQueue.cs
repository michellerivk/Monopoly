using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed class GameMessageQueue : MonoBehaviour, IGameMessageQueue
{
    private readonly Queue<string> pendingMessages = new();
    private IGameMessageView view;
    private float displaySeconds;
    private float fadeSeconds;
    private Coroutine messageRoutine;

    public void Initialize(IGameMessageView view, float displaySeconds, float fadeSeconds)
    {
        this.view = view;
        this.displaySeconds = displaySeconds;
        this.fadeSeconds = fadeSeconds;
    }

    public void Enqueue(string message)
    {
        pendingMessages.Enqueue(message);
        if (messageRoutine == null && isActiveAndEnabled)
        {
            messageRoutine = StartCoroutine(DisplayQueue());
        }
    }

    public void Clear()
    {
        pendingMessages.Clear();
        if (messageRoutine != null)
        {
            StopCoroutine(messageRoutine);
            messageRoutine = null;
        }

        view?.Hide();
    }

    private void OnDisable()
    {
        Clear();
    }

    private IEnumerator DisplayQueue()
    {
        while (pendingMessages.Count > 0)
        {
            view.Show(pendingMessages.Dequeue());
            yield return new WaitForSecondsRealtime(displaySeconds);

            float elapsed = 0f;
            while (elapsed < fadeSeconds)
            {
                elapsed += Time.unscaledDeltaTime;
                view.SetAlpha(1f - Mathf.Clamp01(elapsed / fadeSeconds));
                yield return null;
            }

            view.Hide();
        }

        messageRoutine = null;
    }
}
