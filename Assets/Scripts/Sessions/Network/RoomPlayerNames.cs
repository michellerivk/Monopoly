using System;
using System.Text;

internal static class RoomPlayerNames
{
    public const int MaximumLength = 24;
    private const int MaximumNameBytes = MaximumLength * 3;

    public static string Normalize(string value, string fallback)
    {
        if (string.IsNullOrWhiteSpace(value)) return fallback;

        var name = new StringBuilder(MaximumLength);
        foreach (char character in value.Trim())
        {
            if (char.IsControl(character)) continue;
            if (name.Length == MaximumLength) break;
            name.Append(character);
        }

        if (name.Length > 0 && char.IsHighSurrogate(name[name.Length - 1]))
            name.Length--;

        string result = name.ToString().Trim();
        return result.Length == 0 ? fallback : result;
    }

    public static byte[] EncodeToken(string name) => Encoding.UTF8.GetBytes(Normalize(name, string.Empty));

    public static string DecodeToken(byte[] token, string fallback) =>
        token == null || token.Length > MaximumNameBytes
            ? fallback
            : Normalize(Encoding.UTF8.GetString(token), fallback);

    public static byte[] EncodeRoster(string[] names) => Encoding.UTF8.GetBytes(string.Join("\n", names));

    public static bool TryDecodeRoster(ReadOnlySpan<byte> data, int capacity, out string[] names)
    {
        names = null;
        if (data.IsEmpty || data.Length > capacity * (MaximumNameBytes + 1)) return false;

        string[] entries = Encoding.UTF8.GetString(data).Split('\n');
        if (entries.Length > capacity) return false;

        for (int index = 0; index < entries.Length; index++)
            entries[index] = Normalize(entries[index], $"Player {index + 1}");

        names = entries;
        return true;
    }
}
