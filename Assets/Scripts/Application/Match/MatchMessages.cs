using System;
using System.IO;

public static class MatchMessages
{
    public static byte[] Encode(Guid matchId, SharedMatchState state) => Write(MatchMessageType.State, writer =>
    {
        writer.Write(matchId);
        writer.Write(state.Revision);
        writer.Write(state.Content.Length);
        writer.Write(state.Content);
    });

    public static byte[] Encode(Guid matchId, GameCommand move) => Write(MatchMessageType.Move, writer =>
    {
        writer.Write(matchId);
        writer.Write((byte)move.Kind);
        writer.Write(move.CommandId);
        writer.Write(move.ExpectedRevision);
        writer.Write(move.DecisionId);
        WriteOptional(writer, move.PropertyIndex);
        WriteOptional(writer, move.Bid);
        writer.Write(move.Trade != null);
        if (move.Trade != null) WriteTerms(writer, move.Trade);
    });

    public static byte[] Encode(MoveAnswer answer) => Write(MatchMessageType.Answer, writer =>
    {
        writer.Write(answer.CommandId);
        writer.Write((byte)answer.Result.Status);
        writer.Write(answer.Result.Revision);
    });

    public static bool TryDecode(byte[] data, out Guid matchId, out SharedMatchState state)
    {
        Guid match = Guid.Empty;
        bool read = TryRead(data, MatchMessageType.State, reader =>
        {
            match = reader.ReadGuid();
            long revision = reader.ReadInt64();
            return new SharedMatchState(revision, reader.ReadExactly(reader.ReadInt32()));
        }, out state);
        matchId = match;
        return read;
    }

    public static bool TryDecode(byte[] data, out Guid matchId, out GameCommand move)
    {
        Guid match = Guid.Empty;
        bool read = TryRead(data, MatchMessageType.Move, reader =>
        {
            match = reader.ReadGuid();
            GameCommandKind kind = reader.ReadDefined<GameCommandKind>();
            Guid commandId = reader.ReadGuid();
            long expectedRevision = reader.ReadInt64();
            Guid decisionId = reader.ReadGuid();
            int? property = ReadOptional(reader);
            int? bid = ReadOptional(reader);
            return new GameCommand(kind, commandId, expectedRevision, decisionId, property, bid,
                reader.ReadBoolean() ? ReadTerms(reader) : null);
        }, out move);
        matchId = match;
        return read;
    }

    public static bool TryDecode(byte[] data, out MoveAnswer answer) => TryRead(data, MatchMessageType.Answer, reader =>
    {
        Guid commandId = reader.ReadGuid();
        GameCommandStatus status = reader.ReadDefined<GameCommandStatus>();
        return new MoveAnswer(commandId, new GameCommandResult(status, reader.ReadInt64()));
    }, out answer);

    private static void WriteTerms(BinaryWriter writer, TradeCommandTerms terms)
    {
        writer.Write(terms.TargetSeat);
        writer.Write(terms.OfferedCash);
        writer.Write(terms.RequestedCash);
        WriteProperties(writer, terms.OfferedProperties);
        WriteProperties(writer, terms.RequestedProperties);
    }

    private static TradeCommandTerms ReadTerms(BinaryReader reader) => new(reader.ReadInt32(), reader.ReadInt32(),
        reader.ReadInt32(), ReadProperties(reader), ReadProperties(reader));

    private static void WriteProperties(BinaryWriter writer, System.Collections.Generic.IReadOnlyList<int> properties)
    {
        writer.Write((byte)properties.Count);
        foreach (int property in properties) writer.Write(property);
    }

    private static int[] ReadProperties(BinaryReader reader)
    {
        var properties = new int[reader.ReadByte()];
        for (int index = 0; index < properties.Length; index++) properties[index] = reader.ReadInt32();
        return properties;
    }

    private static void WriteOptional(BinaryWriter writer, int? value)
    {
        writer.Write(value.HasValue);
        if (value.HasValue) writer.Write(value.Value);
    }

    private static int? ReadOptional(BinaryReader reader) => reader.ReadBoolean() ? reader.ReadInt32() : null;

    private static byte[] Write(MatchMessageType type, Action<BinaryWriter> content) =>
        MessageFormat.Write((byte)type, content);

    private static bool TryRead<T>(byte[] data, MatchMessageType type, Func<BinaryReader, T> content, out T message)
        where T : class => MessageFormat.TryRead(data, (byte)type, content, out message);
}
