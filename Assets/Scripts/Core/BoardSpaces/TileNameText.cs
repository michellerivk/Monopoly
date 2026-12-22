using System;

// Lays out the name of a space for a narrow tile.
public static class TileNameText
{
    // "Ben Yehuda Street" becomes "Ben Yehuda" above "Street".
    public static string BreakBeforeLastWord(string name)
    {
        if (name == null)
        {
            throw new ArgumentNullException(nameof(name));
        }

        string trimmed = name.Trim();
        int lastSpace = trimmed.LastIndexOf(' ');
        return lastSpace < 0
            ? trimmed
            : trimmed.Substring(0, lastSpace).TrimEnd() + "\n" + trimmed.Substring(lastSpace + 1);
    }
}
