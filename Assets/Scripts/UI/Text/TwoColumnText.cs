/// <summary>A label on the left and its value on the right of the same line.</summary>
internal static class TwoColumnText
{
    // The value is written on a second line without height, so it lands beside the label.
    public static string Row(string label, string value) =>
        $"<align=left>{label}<line-height=0>\n<align=right>{value}<line-height=150%>";
}
