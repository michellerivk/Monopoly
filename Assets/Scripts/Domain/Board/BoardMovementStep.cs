public readonly struct BoardMovementStep
{
    public BoardMovementStep(int spaceIndex, bool awardsGo)
    {
        SpaceIndex = spaceIndex;
        AwardsGo = awardsGo;
    }

    public int SpaceIndex { get; }
    public bool AwardsGo { get; }
}
