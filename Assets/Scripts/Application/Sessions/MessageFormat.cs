using System;
using System.IO;
using System.Text;

// Every message starts with the protocol version and its type. Anything malformed is rejected as a whole.
public static class MessageFormat
{
    public const byte ProtocolVersion = 6;
    // Leaves plenty of room for a match with nine players, which needs about 10 KB.
    public const int MaximumSize = 64 * 1024;

    private const int HeaderSize = 2;
    private static readonly Encoding StrictText = new UTF8Encoding(false, true);

    public static byte[] Write(byte type, Action<BinaryWriter> content)
    {
        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream, StrictText, true))
        {
            writer.Write(ProtocolVersion);
            writer.Write(type);
            content(writer);
        }

        return stream.ToArray();
    }

    public static bool HasValidSize(byte[] data) => data != null && data.Length is >= HeaderSize and <= MaximumSize;

    public static bool TryRead<T>(byte[] data, byte type, Func<BinaryReader, T> content, out T message) where T : class
    {
        message = null;
        if (!HasValidSize(data) || data[0] != ProtocolVersion || data[1] != type) return false;

        try
        {
            using var stream = new MemoryStream(data, HeaderSize, data.Length - HeaderSize);
            using var reader = new BinaryReader(stream, StrictText);
            T read = content(reader);
            if (stream.Position == stream.Length) message = read;
        }
        catch (Exception error) when (error is IOException or ArgumentException or FormatException) { }

        return message != null;
    }

    public static void Write(this BinaryWriter writer, Guid value) => writer.Write(value.ToByteArray());

    public static Guid ReadGuid(this BinaryReader reader) => new(reader.ReadExactly(16));

    public static byte[] ReadExactly(this BinaryReader reader, int length)
    {
        if (length is < 0 or > MaximumSize) throw new FormatException();
        byte[] bytes = reader.ReadBytes(length);
        return bytes.Length == length ? bytes : throw new EndOfStreamException();
    }

    public static T ReadDefined<T>(this BinaryReader reader) where T : struct, Enum
    {
        var value = (T)Enum.ToObject(typeof(T), reader.ReadByte());
        return Enum.IsDefined(typeof(T), value) ? value : throw new FormatException();
    }
}
