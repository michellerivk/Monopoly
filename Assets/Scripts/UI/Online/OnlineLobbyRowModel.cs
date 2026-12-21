internal sealed class OnlineLobbyRowModel
{
    public string Key { get; set; }
    public string Name { get; set; }
    public PawnSelectionOption Pawn { get; set; }
    public string Status { get; set; }
    public bool IsReady { get; set; }
    public bool CanChoosePawn { get; set; }
    public bool CanKick { get; set; }
}
