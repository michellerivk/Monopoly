using System;
using System.IO;
using System.Text;

// Version, type, then the content. Anything malformed is rejected as a whole.
public static class LobbyMessages
{
    public const byte ProtocolVersion = 1;
    public const int MaximumSize = 4096;

    private static readonly Encoding StrictText = new UTF8Encoding(false, true);

    public static byte[] Encode(LobbyRequest request) => Write(LobbyMessageType.Request, writer =>
    {
        writer.Write((byte)request.Kind);
        writer.Write(request.Value);
        writer.Write(request.IsReady);
    });

    public static byte[] Encode(LobbyResult result) =>
        Write(LobbyMessageType.Result, writer => writer.Write((byte)result));

    public static byte[] Encode(LobbyState state) => Write(LobbyMessageType.State, writer =>
    {
        writer.Write(state.Epoch);
        writer.Write(state.Revision);
        writer.Write(state.IsStarting);
        writer.Write((byte)state.Seats.Count);
        foreach (LobbySeat seat in state.Seats)
        {
            writer.Write(seat.Key);
            writer.Write(seat.Name);
            writer.Write(seat.PawnId);
            writer.Write(seat.IsReady);
            writer.Write(seat.IsHost);
        }
    });

    // Works for every protocol version, because the first two bytes never change.
    public static LobbyMessageType ReadType(byte[] data)
    {
        if (data == null || data.Length < 2 || data.Length > MaximumSize) return LobbyMessageType.Invalid;
        if (data[0] != ProtocolVersion) return LobbyMessageType.OtherVersion;
        return data[1] is (byte)LobbyMessageType.Request or (byte)LobbyMessageType.State or (byte)LobbyMessageType.Result
            ? (LobbyMessageType)data[1]
            : LobbyMessageType.Invalid;
    }

    public static bool TryDecode(byte[] data, out LobbyRequest request) =>
        TryRead(data, LobbyMessageType.Request, reader =>
        {
            byte kind = reader.ReadByte();
            string value = reader.ReadString();
            bool isReady = reader.ReadBoolean();
            return (LobbyRequestKind)kind switch
            {
                LobbyRequestKind.Rename => LobbyRequest.Rename(value),
                LobbyRequestKind.ChoosePawn => LobbyRequest.ChoosePawn(value),
                LobbyRequestKind.SetReady => LobbyRequest.SetReady(isReady),
                _ => null
            };
        }, out request);

    public static bool TryDecode(byte[] data, out LobbyState state) =>
        TryRead(data, LobbyMessageType.State, reader =>
        {
            int epoch = reader.ReadInt32();
            int revision = reader.ReadInt32();
            bool isStarting = reader.ReadBoolean();
            var seats = new LobbySeat[reader.ReadByte()];
            for (int index = 0; index < seats.Length; index++)
                seats[index] = new LobbySeat(reader.ReadString(), reader.ReadString(), reader.ReadString(),
                    reader.ReadBoolean(), reader.ReadBoolean());
            return new LobbyState(epoch, revision, isStarting, seats);
        }, out state);

    public static bool TryDecode(byte[] data, out LobbyResult result)
    {
        bool read = TryRead(data, LobbyMessageType.Result, reader => (object)(LobbyResult)reader.ReadByte(), out object value);
        result = read ? (LobbyResult)value : default;
        return read && Enum.IsDefined(typeof(LobbyResult), result);
    }

    private static byte[] Write(LobbyMessageType type, Action<BinaryWriter> content)
    {
        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream, StrictText, true))
        {
            writer.Write(ProtocolVersion);
            writer.Write((byte)type);
            content(writer);
        }

        return stream.ToArray();
    }

    private static bool TryRead<T>(byte[] data, LobbyMessageType type, Func<BinaryReader, T> content, out T message)
        where T : class
    {
        message = null;
        if (ReadType(data) != type) return false;

        try
        {
            using var stream = new MemoryStream(data, 2, data.Length - 2);
            using var reader = new BinaryReader(stream, StrictText);
            T read = content(reader);
            if (stream.Position == stream.Length) message = read;
        }
        catch (Exception error) when (error is IOException or ArgumentException or FormatException) { }

        return message != null;
    }
}
