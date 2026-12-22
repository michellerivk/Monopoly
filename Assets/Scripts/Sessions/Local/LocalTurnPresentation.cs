using System;
using System.Collections;
using System.Collections.Generic;

internal sealed class LocalTurnPresentation : IGameplayPresentationQueue
{
    private readonly Queue<Action> cues = new();
    private IEnumerator playback;
    private Action activeHold;
    private int batchDepth;
    private bool draining;

    public bool IsMatchOver { get; private set; }

    // True while a saved or missed state is shown. Nothing may count or move towards it.
    public bool IsJumping { get; private set; }
    public LocalMatchNotifications Notifications { get; }

    public LocalTurnPresentation() => Notifications = new LocalMatchNotifications(Run);

    // Start playback only after the calling operation has queued its related updates.
    public void Run(Action produceCues)
    {
        batchDepth++;
        try { produceCues(); }
        finally
        {
            batchDepth--;
            Drain();
        }
    }

    public void Jump(Action showState)
    {
        IsJumping = true;
        try { showState(); }
        finally { IsJumping = false; }
    }

    public void Show(Action cue) => Notifications.Schedule(() =>
    {
        cues.Enqueue(cue);
        Drain();
    });

    public void Play(IEnumerator animation) => Play(() => animation);

    // For an animation that depends on what is on screen when it starts.
    public void Play(Func<IEnumerator> startAnimation) => Show(() =>
    {
        playback = startAnimation();
        AdvancePlayback();
    });

    public Action HoldAfterQueuedCues()
    {
        bool released = false;
        Action release = null;
        release = () =>
        {
            released = true;
            if (activeHold != release) return;
            activeHold = null;
            Drain();
        };

        Show(() =>
        {
            if (!released && !IsMatchOver) activeHold = release;
        });
        return release;
    }

    public void MarkMatchOver() => Notifications.Schedule(() =>
    {
        IsMatchOver = true;
        activeHold?.Invoke();
    });

    public void Tick()
    {
        AdvancePlayback();
        Drain();
    }

    public void Clear()
    {
        cues.Clear();
        activeHold = null;
        DisposePlayback();
    }

    // Forgets everything about the match that was on screen.
    public void Restart()
    {
        Clear();
        IsMatchOver = false;
    }

    private void AdvancePlayback()
    {
        if (playback == null) return;

        try
        {
            if (!playback.MoveNext()) DisposePlayback();
        }
        catch (Exception error)
        {
            DisposePlayback();
            UnityEngine.Debug.LogException(error);
        }
    }

    private void DisposePlayback()
    {
        IEnumerator interrupted = playback;
        playback = null;
        (interrupted as IDisposable)?.Dispose();
    }

    private void Drain()
    {
        if (draining || batchDepth != 0 || Notifications.IsBuffering) return;

        draining = true;
        try
        {
            while (playback == null && activeHold == null && cues.Count > 0)
            {
                Action cue = cues.Dequeue();
                try { cue(); }
                catch (Exception error) { UnityEngine.Debug.LogException(error); }
            }
        }
        finally { draining = false; }
    }
}
