public sealed class PropertySnapshot
{
    public PropertySnapshot(
        string spaceId, int? ownerId, int portfolioIndex, int developmentLevel, bool isMortgaged)
    {
        SpaceId = spaceId;
        OwnerId = ownerId;
        PortfolioIndex = portfolioIndex;
        DevelopmentLevel = developmentLevel;
        IsMortgaged = isMortgaged;
    }

    public string SpaceId { get; }
    public int? OwnerId { get; }
    public int PortfolioIndex { get; }
    public int DevelopmentLevel { get; }
    public bool IsMortgaged { get; }
}
