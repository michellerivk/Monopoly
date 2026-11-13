using System;

public sealed class BoardMortgagePresenter : IDisposable
{
    private readonly BoardView board;
    private readonly MortgageStateStore mortgages;
    public BoardMortgagePresenter(BoardView board, MortgageStateStore mortgages)
    {
        this.board = board;
        this.mortgages = mortgages;
        mortgages.Changed += HandleChanged;
        foreach (BoardSpaceSO space in board.Definition.Spaces)
            if (space is PropertyDefinitionSO property) HandleChanged(property, mortgages.IsMortgaged(property));
    }
    private void HandleChanged(PropertyDefinitionSO property, bool mortgaged)
    {
        board.GetSpaceView(property).GetComponentInChildren<BoardSpaceLabelView>(true)
            ?.SetMortgageState(property, mortgaged);
    }
    public void Dispose() => mortgages.Changed -= HandleChanged;
}
