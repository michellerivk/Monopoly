using System.Security.Cryptography;

internal static class RoomCode
{
    private const int Length = 6;
    private const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";

    public static string Generate()
    {
        char[] characters = new char[Length];
        for (int index = 0; index < characters.Length; index++)
            characters[index] = Alphabet[RandomNumberGenerator.GetInt32(Alphabet.Length)];
        return new string(characters);
    }

    public static bool TryNormalize(string input, out string code)
    {
        code = null;
        if (input == null) return false;

        string candidate = input.Trim().Replace(" ", string.Empty);
        if (candidate.Length != Length) return false;

        foreach (char character in candidate)
            if (character is not (>= 'A' and <= 'Z' or >= 'a' and <= 'z' or >= '0' and <= '9'))
                return false;

        code = candidate.ToUpperInvariant();
        return true;
    }
}
