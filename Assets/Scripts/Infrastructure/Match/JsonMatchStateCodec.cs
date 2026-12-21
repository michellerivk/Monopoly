using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using static CheckpointJsonValues;

// A match state for the other players: the same content as a save, plus the events that led to it.
public static class JsonMatchStateCodec
{
    public static byte[] Write(MatchSnapshot snapshot, MatchUpdate update = null)
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream))
        {
            writer.WriteStartObject();
            writer.WritePropertyName("state");
            JsonCheckpointCodec.Write(writer, snapshot);
            WriteArray(writer, "events", update?.Events ?? Array.Empty<MatchEvent>(), MatchEventJson.Write);
            writer.WriteEndObject();
        }

        return stream.ToArray();
    }

    public static bool TryRead(byte[] content, out MatchSnapshot snapshot, out MatchUpdate update)
    {
        snapshot = null;
        update = null;
        try
        {
            using JsonDocument document = JsonDocument.Parse(content);
            CheckpointLoadResult state = JsonCheckpointCodec.Read(document.RootElement.GetProperty("state"));
            if (!state.Succeeded) return false;

            MatchEvent[] events = document.RootElement.GetProperty("events").EnumerateArray()
                .Select(MatchEventJson.Read).ToArray();
            snapshot = state.Snapshot;
            update = new MatchUpdate(snapshot.Revision, events);
            return true;
        }
        catch (Exception error) when (error is JsonException or InvalidOperationException or FormatException
            or KeyNotFoundException or ArgumentException)
        {
            return false;
        }
    }
}
