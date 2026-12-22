using System.Globalization;

/// <summary>Writes an amount of money the same way everywhere, such as $1,500.</summary>
public static class MoneyText
{
    public static string Format(int amount) => amount < 0
        ? "-$" + (-amount).ToString("N0", CultureInfo.InvariantCulture)
        : "$" + amount.ToString("N0", CultureInfo.InvariantCulture);

    // The sign is always written, such as +$200 or -$50.
    public static string FormatChange(int change) => (change > 0 ? "+" : string.Empty) + Format(change);
}
