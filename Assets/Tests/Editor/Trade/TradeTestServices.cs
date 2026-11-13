using UnityEditor;

namespace Monopoly.Tests
{
    internal static class TradeTestServices
    {
        public static BoardDefinitionSO Board => AssetDatabase.LoadAssetAtPath<BoardDefinitionSO>("Assets/Data/Board/Board.asset");
        public static ITradeService CashOnly() => new TradeService(
            new TradeOfferValidator(new CashOnlyTradePropertyRules()), new TradeSettlementService(new BoardState()));
        public static ITradeService ForBoard(BoardState board) => new TradeService(
            new TradeOfferValidator(new TradePropertyRules(PropertyOwnershipTransferServiceFactory.Create(Board, board))),
            new TradeSettlementService(board));
    }
}
