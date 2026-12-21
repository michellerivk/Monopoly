using System;
using System.Collections.Generic;
using UnityEngine;

// Holds back everything a command announces until the command is accepted, and drops it otherwise.
internal sealed class LocalMatchNotifications : IMatchNotifications, IMatchEventRecorder
{
    private readonly Action<Action> showTogether;
    private List<Action> pending;
    private List<MatchEvent> delivered;

    public LocalMatchNotifications(Action<Action> showTogether) => this.showTogether = showTogether;

    public bool IsBuffering => pending != null;

    public event Action<MatchEvent> EventPublished;

    public void Begin()
    {
        if (IsBuffering) throw new InvalidOperationException("Match notifications are already buffered.");
        pending = new List<Action>();
    }

    public void Post(Action notification) => Schedule(() => Invoke(notification));

    public void Record(MatchEvent matchEvent) => Schedule(() => Deliver(matchEvent));

    public void Together(Action operation) => showTogether(operation);

    public void Schedule(Action operation)
    {
        if (IsBuffering) pending.Add(operation);
        else operation();
    }

    public void Discard() => pending = null;

    // Returns the events of the accepted command in the order they happened.
    public IReadOnlyList<MatchEvent> Publish()
    {
        List<Action> notifications = pending;
        List<MatchEvent> events = new();
        pending = null;
        delivered = events;
        foreach (Action notification in notifications) Invoke(notification);
        delivered = null;
        return events;
    }

    private void Deliver(MatchEvent matchEvent)
    {
        delivered?.Add(matchEvent);
        if (EventPublished == null) return;

        foreach (Delegate subscriber in EventPublished.GetInvocationList())
            Invoke(() => ((Action<MatchEvent>)subscriber)(matchEvent));
    }

    private static void Invoke(Action notification)
    {
        try { notification(); }
        catch (Exception error) { Debug.LogException(error); }
    }
}
