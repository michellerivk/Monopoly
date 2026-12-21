using System;
using System.Collections.Generic;

internal sealed class LocalCommandTransaction : ICommandTransaction
{
    private readonly Func<LocalMatchMemento> capture;
    private readonly Action<LocalMatchMemento> restore;
    private readonly LocalTurnPresentation presentation;
    private LocalMatchMemento prior;

    public LocalCommandTransaction(Func<LocalMatchMemento> capture, Action<LocalMatchMemento> restore,
        LocalTurnPresentation presentation)
    {
        this.capture = capture;
        this.restore = restore;
        this.presentation = presentation;
    }

    // The events of each accepted command, in the order they happened.
    public event Action<IReadOnlyList<MatchEvent>> Published;

    public void Begin()
    {
        prior = capture();
        presentation.Notifications.Begin();
    }

    public void Rollback()
    {
        presentation.Notifications.Discard();
        if (prior == null) return;

        LocalMatchMemento memento = prior;
        prior = null;
        UnityEngine.Random.state = memento.RandomState;
        restore(memento);
    }

    public void Publish()
    {
        prior = null;
        IReadOnlyList<MatchEvent> events = null;
        presentation.Run(() => events = presentation.Notifications.Publish());
        Published?.Invoke(events);
    }
}
