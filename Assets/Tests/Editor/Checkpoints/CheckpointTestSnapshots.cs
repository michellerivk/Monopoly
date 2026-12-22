using System;

namespace Monopoly.Tests
{
    internal static class CheckpointTestSnapshots
    {
        public const string ContentVersion = "checkpoint-fixture-v1";

        public static MatchSnapshot Purchase(Guid matchId, int revision, string contentVersion = ContentVersion)
        {
            var players = new[]
            {
                new PlayerSnapshot(0, 0, "First", "red", 1500, "property", false, 0, false, 0),
                new PlayerSnapshot(1, 1, "Second", "blue", 1500, "go", false, 0, false, 0)
            };
            Guid landingId = Guid.NewGuid();
            var landing = new LandingProgress(landingId, 0, "property", 3, 1, 0, LandingProgressStage.AwaitingPurchase);
            var purchase = new PurchaseDecision(Guid.NewGuid(), landingId, 0, "property");
            var turn = new TurnSnapshot(LogicalTurnPhase.ResolvingLanding, LogicalTurnPhase.Idle,
                LogicalTurnPhase.Idle, Guid.Empty, null, new DiceRoll(1, 2), 0, DoublesRollOutcome.EndTurnAfterResolution);
            var receipts = new CommandReceiptSnapshot[revision];
            for (int index = 0; index < revision; index++)
            {
                var command = new GameCommand(GameCommandKind.RollDice, Guid.NewGuid(), index, Guid.NewGuid());
                receipts[index] = new CommandReceiptSnapshot(0, command, new GameCommandResult(GameCommandStatus.Accepted, index + 1));
            }

            return new MatchSnapshot(MatchSnapshot.CurrentSchema, contentVersion, matchId, revision, 0, false, null, false,
                players, new[] { new PropertySnapshot("property", null, -1, 0, false) }, turn,
                new[] { new DeckSnapshot(CardDeckType.Chance, new[] { "chance-a", "chance-b" }),
                    new DeckSnapshot(CardDeckType.CommunityChest, new[] { "chest" }) },
                Array.Empty<HeldCardSnapshot>(), landing, purchase, null, null, null, null, receipts);
        }
    }
}
