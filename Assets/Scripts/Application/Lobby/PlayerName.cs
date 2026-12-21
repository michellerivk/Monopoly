using System.Text;

public static class PlayerName
{
    public const int MaximumLength = 24;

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

        if (name.Length > 0 && char.IsHighSurrogate(name[name.Length - 1])) name.Length--;

        string result = name.ToString().Trim();
        return result.Length == 0 ? fallback : result;
    }
}
