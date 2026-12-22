public readonly struct PawnChoiceStatus
{
    public PawnChoiceStatus(string text, bool isAvailable)
    {
        Text = text;
        IsAvailable = isAvailable;
    }

    public string Text { get; }
    public bool IsAvailable { get; }
}
