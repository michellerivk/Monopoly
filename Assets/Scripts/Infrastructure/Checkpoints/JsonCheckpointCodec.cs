using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

public static class JsonCheckpointCodec
{
    private const int FormatVersion = 1;

    public static void Write(Stream stream, MatchSnapshot snapshot)
    {
        using var writer = new Utf8JsonWriter(stream);
        Write(writer, snapshot);
        writer.Flush();
    }

    internal static void Write(Utf8JsonWriter writer, MatchSnapshot snapshot)
    {
        writer.WriteStartObject();
        writer.WriteNumber("formatVersion", FormatVersion);
        writer.WriteStartObject("snapshot");
        writer.WriteNumber("SchemaVersion", snapshot.SchemaVersion);
        writer.WriteString("ContentVersion", snapshot.ContentVersion);
        writer.WriteString("MatchId", snapshot.MatchId);
        writer.WriteNumber("Revision", snapshot.Revision);
        writer.WriteNumber("ActiveSeatId", snapshot.ActiveSeatId);
        writer.WriteBoolean("IsGameOver", snapshot.IsGameOver);
        CheckpointJsonValues.WriteOptional(writer, "WinnerId", snapshot.WinnerId);
        writer.WriteBoolean("BankruptcyPending", snapshot.BankruptcyPending);
        CheckpointBoardJson.Write(writer, snapshot);
        CheckpointTurnJson.Write(writer, snapshot.Turn);
        CheckpointDecisionsJson.Write(writer, snapshot);
        CheckpointReceiptsJson.Write(writer, snapshot.Receipts);
        writer.WriteEndObject();
        writer.WriteEndObject();
    }

    private static IEnumerable<CommandReceiptSnapshot> ReadReceipts(JsonElement snapshot, int schema)
    {
        IEnumerable<CommandReceiptSnapshot> receipts =
            CheckpointReceiptsJson.Read(snapshot.GetProperty(nameof(MatchSnapshot.Receipts)));
        return schema == MatchSnapshot.FullHistorySchema ? CommandReceiptSnapshot.LatestPerSeat(receipts) : receipts;
    }

    public static CheckpointLoadResult Read(Stream stream)
    {
        try
        {
            using JsonDocument document = JsonDocument.Parse(stream);
            return Read(document.RootElement);
        }
        catch (JsonException)
        {
            return new CheckpointLoadResult(CheckpointStatus.Invalid, "The checkpoint is malformed.");
        }
    }

    internal static CheckpointLoadResult Read(JsonElement envelope)
    {
        try
        {
            if (envelope.GetProperty("formatVersion").GetInt32() != FormatVersion)
                return new CheckpointLoadResult(CheckpointStatus.Incompatible, "Unsupported checkpoint format.");

            JsonElement snapshot = envelope.GetProperty("snapshot");
            int schema = snapshot.GetProperty(nameof(MatchSnapshot.SchemaVersion)).GetInt32();
            if (schema is not (MatchSnapshot.CurrentSchema or MatchSnapshot.FullHistorySchema))
                return new CheckpointLoadResult(CheckpointStatus.Incompatible, "Unsupported match schema.");

            // Older saves are read as the current schema.
            MatchSnapshot decoded = new(MatchSnapshot.CurrentSchema, snapshot.GetProperty(nameof(MatchSnapshot.ContentVersion)).GetString(),
                snapshot.GetProperty(nameof(MatchSnapshot.MatchId)).GetGuid(),
                snapshot.GetProperty(nameof(MatchSnapshot.Revision)).GetInt64(),
                snapshot.GetProperty(nameof(MatchSnapshot.ActiveSeatId)).GetInt32(),
                snapshot.GetProperty(nameof(MatchSnapshot.IsGameOver)).GetBoolean(),
                CheckpointBoardJson.OptionalInt(snapshot.GetProperty(nameof(MatchSnapshot.WinnerId))),
                snapshot.GetProperty(nameof(MatchSnapshot.BankruptcyPending)).GetBoolean(),
                CheckpointBoardJson.ReadPlayers(snapshot), CheckpointBoardJson.ReadProperties(snapshot),
                CheckpointTurnJson.Read(snapshot.GetProperty(nameof(MatchSnapshot.Turn))),
                CheckpointBoardJson.ReadDecks(snapshot), CheckpointBoardJson.ReadHeldCards(snapshot),
                CheckpointDecisionsJson.ReadLanding(snapshot.GetProperty(nameof(MatchSnapshot.Landing))),
                CheckpointDecisionsJson.ReadPurchase(snapshot.GetProperty(nameof(MatchSnapshot.Purchase))),
                CheckpointDecisionsJson.ReadCard(snapshot.GetProperty(nameof(MatchSnapshot.Card))),
                CheckpointDecisionsJson.ReadAuction(snapshot.GetProperty(nameof(MatchSnapshot.Auction))),
                CheckpointDecisionsJson.ReadTrade(snapshot.GetProperty(nameof(MatchSnapshot.Trade))),
                CheckpointDecisionsJson.ReadDebt(snapshot.GetProperty(nameof(MatchSnapshot.Debt))),
                ReadReceipts(snapshot, schema));
            return new CheckpointLoadResult(CheckpointStatus.Loaded, "Checkpoint loaded.", decoded);
        }
        catch (Exception error) when (error is JsonException or InvalidOperationException or FormatException
            or KeyNotFoundException or ArgumentException)
        {
            return new CheckpointLoadResult(CheckpointStatus.Invalid, "The checkpoint is malformed.");
        }
    }
}
