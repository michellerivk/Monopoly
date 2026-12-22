using System;
using System.IO;

public static class LobbyMessages
{
    public static byte[] Encode(LobbyRequest request) => Write(LobbyMessageType.Request, writer =>
    {
        writer.Write((byte)request.Kind);
        writer.Write(request.Value);
        writer.Write(request.IsReady);
        writer.Write(request.MatchId);
        writer.Write((byte)request.Step);
    });

    public static byte[] Encode(LobbyResult result) =>
        Write(LobbyMessageType.Result, writer => writer.Write((byte)result));

    public static byte[] Encode(LobbyState state) => Write(LobbyMessageType.State, writer =>
    {
        writer.Write(state.Epoch);
        writer.Write(state.Revision);
        writer.Write((byte)state.Phase);
        writer.Write(state.MatchId);
        writer.Write((byte)state.Seats.Count);
        foreach (LobbySeat seat in state.Seats)
        {
            writer.Write(seat.Key);
            writer.Write(seat.Name);
            writer.Write(seat.PawnId);
            writer.Write(seat.IsReady);
            writer.Write(seat.IsHost);
            writer.Write((byte)seat.Step);
            writer.Write((byte)seat.Presence);
        }
    });

    // Works for every protocol version, because the first two bytes never change.
    public static LobbyMessageType ReadType(byte[] data)
    {
        if (!MessageFormat.HasValidSize(data)) return LobbyMessageType.Invalid;
        if (data[0] != MessageFormat.ProtocolVersion) return LobbyMessageType.OtherVersion;
        return data[1] is >= (byte)LobbyMessageType.Request and <= (byte)LobbyMessageType.Result
            ? (LobbyMessageType)data[1]
            : LobbyMessageType.Invalid;
    }

    public static bool TryDecode(byte[] data, out LobbyRequest request) =>
        TryRead(data, LobbyMessageType.Request, reader =>
        {
            byte kind = reader.ReadByte();
            string value = reader.ReadString();
            bool isReady = reader.ReadBoolean();
            Guid matchId = reader.ReadGuid();
            StartStep step = reader.ReadDefined<StartStep>();
            return (LobbyRequestKind)kind switch
            {
                LobbyRequestKind.Rename => LobbyRequest.Rename(value),
                LobbyRequestKind.ChoosePawn => LobbyRequest.ChoosePawn(value),
                LobbyRequestKind.SetReady => LobbyRequest.SetReady(isReady),
                LobbyRequestKind.ConfirmStart => LobbyRequest.Confirm(matchId, step),
                LobbyRequestKind.LeaveMatch => LobbyRequest.LeaveMatch(),
                _ => null
            };
        }, out request);

    public static bool TryDecode(byte[] data, out LobbyState state) =>
        TryRead(data, LobbyMessageType.State, reader =>
        {
            int epoch = reader.ReadInt32();
            int revision = reader.ReadInt32();
            LobbyPhase phase = reader.ReadDefined<LobbyPhase>();
            Guid matchId = reader.ReadGuid();
            var seats = new LobbySeat[reader.ReadByte()];
            for (int index = 0; index < seats.Length; index++)
                seats[index] = new LobbySeat(reader.ReadString(), reader.ReadString(), reader.ReadString(),
                    reader.ReadBoolean(), reader.ReadBoolean(), reader.ReadDefined<StartStep>(),
                    reader.ReadDefined<PlayerPresence>());
            return new LobbyState(epoch, revision, phase, matchId, seats);
        }, out state);

    public static bool TryDecode(byte[] data, out LobbyResult result)
    {
        bool read = TryRead(data, LobbyMessageType.Result, reader => (object)(LobbyResult)reader.ReadByte(), out object value);
        result = read ? (LobbyResult)value : default;
        return read && Enum.IsDefined(typeof(LobbyResult), result);
    }

    private static byte[] Write(LobbyMessageType type, Action<BinaryWriter> content) =>
        MessageFormat.Write((byte)type, content);

    private static bool TryRead<T>(byte[] data, LobbyMessageType type, Func<BinaryReader, T> content, out T message)
        where T : class => MessageFormat.TryRead(data, (byte)type, content, out message);
}
