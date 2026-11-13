using System.Globalization;

public static class TradeCashParser
{
    public static bool TryParse(string text, out int amount)
    {
        amount = 0;
        if (string.IsNullOrEmpty(text)) return true;
        foreach (char character in text)
            if (character < '0' || character > '9') return false;
        return int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out amount);
    }
}
