using System;

// The match as the host sends it. The session passes the content on without knowing the format.
public sealed class SharedMatchState
{
    public SharedMatchState(long revision, byte[] content)
    {
        Revision = revision;
        Content = content ?? throw new ArgumentNullException(nameof(content));
    }

    public long Revision { get; }
    public byte[] Content { get; }
}
