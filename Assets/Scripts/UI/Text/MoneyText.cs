using System.Globalization;

/// <summary>Writes an amount of money the same way everywhere, such as $1,500.</summary>
internal static class MoneyText
{
    public static string Format(int amount) => amount < 0
        ? "-$" + (-amount).ToString("N0", CultureInfo.InvariantCulture)
        : "$" + amount.ToString("N0", CultureInfo.InvariantCulture);
}
