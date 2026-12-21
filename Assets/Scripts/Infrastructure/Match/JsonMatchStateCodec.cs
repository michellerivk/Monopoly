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
            // Without a move there is nothing to play, which is different from a move without events.
            if (update == null) writer.WriteNull("events");
            else WriteArray(writer, "events", update.Events, MatchEventJson.Write);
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

            JsonElement events = document.RootElement.GetProperty("events");
            MatchEvent[] played = events.ValueKind == JsonValueKind.Null
                ? null
                : events.EnumerateArray().Select(MatchEventJson.Read).ToArray();
            snapshot = state.Snapshot;
            update = played == null ? null : new MatchUpdate(snapshot.Revision, played);
            return true;
        }
        catch (Exception error) when (error is JsonException or InvalidOperationException or FormatException
            or KeyNotFoundException or ArgumentException)
        {
            return false;
        }
    }
}
