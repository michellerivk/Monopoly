using System;
using System.Collections.Generic;
using System.Linq;

// What one accepted command did, in order.
public sealed class MatchUpdate
{
    public MatchUpdate(long revision, IEnumerable<MatchEvent> events)
    {
        Revision = revision;
        Events = Array.AsReadOnly(events.ToArray());
    }

    public long Revision { get; }
    public IReadOnlyList<MatchEvent> Events { get; }
}
