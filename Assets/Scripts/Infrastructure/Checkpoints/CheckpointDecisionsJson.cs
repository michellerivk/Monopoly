using System.Text.Json;
using static CheckpointJsonValues;
using static CheckpointBoardJson;

internal static class CheckpointDecisionsJson
{
    public static void Write(Utf8JsonWriter writer, MatchSnapshot snapshot)
    {
        WriteSection(writer, "Landing", snapshot.Landing, WriteLanding);
        WriteSection(writer, "Purchase", snapshot.Purchase, WritePurchase);
        WriteSection(writer, "Card", snapshot.Card, WriteCard);
        WriteSection(writer, "Auction", snapshot.Auction, WriteAuction);
        WriteSection(writer, "Trade", snapshot.Trade, WriteTrade);
        WriteSection(writer, "Debt", snapshot.Debt, WriteDebt);
    }

    private static void WriteLanding(Utf8JsonWriter writer, LandingProgress item)
    {
        writer.WriteString("Id", item.Id);
        writer.WriteNumber("PlayerId", item.PlayerId);
        writer.WriteString("SpaceId", item.SpaceId);
        writer.WriteNumber("DiceTotal", item.DiceTotal);
        writer.WriteNumber("RentMultiplier", item.RentMultiplier);
        writer.WriteNumber("UtilityDiceMultiplier", item.UtilityDiceMultiplier);
        writer.WriteNumber("Stage", (int)item.Stage);
    }

    private static void WritePurchase(Utf8JsonWriter writer, PurchaseDecision item)
    {
        writer.WriteString("DecisionId", item.DecisionId);
        writer.WriteString("LandingId", item.LandingId);
        writer.WriteNumber("BuyerId", item.BuyerId);
        writer.WriteString("SpaceId", item.SpaceId);
    }

    private static void WriteCard(Utf8JsonWriter writer, CardProgress item)
    {
        writer.WriteString("Id", item.Id);
        writer.WriteString("LandingId", item.LandingId);
        writer.WriteNumber("PlayerId", item.PlayerId);
        writer.WriteString("CardId", item.CardId);
        writer.WriteNumber("Deck", (int)item.Deck);
        writer.WriteNumber("Stage", (int)item.Stage);
        writer.WriteNumber("RentMultiplier", item.RentMultiplier);
        writer.WriteNumber("UtilityDiceMultiplier", item.UtilityDiceMultiplier);
        WriteSection(writer, "Batch", item.Batch, (json, batch) =>
        {
            json.WriteNumber("Direction", (int)batch.Direction);
            json.WriteNumber("Amount", batch.Amount);
            json.WriteNumber("NextSeatIndex", batch.NextSeatIndex);
        });
    }

    private static void WriteAuction(Utf8JsonWriter writer, AuctionSnapshot item)
    {
        writer.WriteString("LandingId", item.LandingId);
        writer.WriteString("SpaceId", item.SpaceId);
        WriteArray(writer, "Participants", item.Participants, (json, seat) => json.WriteNumberValue(seat));
        WriteArray(writer, "Withdrawn", item.Withdrawn, (json, seat) => json.WriteNumberValue(seat));
        writer.WriteNumber("Cursor", item.Cursor);
        WriteOptional(writer, "CurrentBidderId", item.CurrentBidderId);
        WriteOptional(writer, "HighestBidderId", item.HighestBidderId);
        writer.WriteNumber("HighestBid", item.HighestBid);
        writer.WriteString("DecisionId", item.DecisionId);
        writer.WriteBoolean("Settled", item.Settled);
        writer.WriteBoolean("Awarded", item.Awarded);
    }

    private static void WriteTrade(Utf8JsonWriter writer, TradeSnapshot item)
    {
        writer.WriteNumber("ProposerId", item.ProposerId);
        WriteOptional(writer, "RecipientId", item.RecipientId);
        writer.WriteString("DecisionId", item.DecisionId);
        writer.WriteNumber("Stage", (int)item.Stage);
        writer.WriteNumber("OfferedCash", item.OfferedCash);
        writer.WriteNumber("RequestedCash", item.RequestedCash);
        WriteArray(writer, "OfferedProperties", item.OfferedProperties, (json, id) => json.WriteStringValue(id));
        WriteArray(writer, "RequestedProperties", item.RequestedProperties, (json, id) => json.WriteStringValue(id));
    }

    private static void WriteDebt(Utf8JsonWriter writer, DebtSnapshot item)
    {
        writer.WriteString("DecisionId", item.DecisionId);
        writer.WriteNumber("DebtorId", item.DebtorId);
        WriteOptional(writer, "CreditorId", item.CreditorId);
        writer.WriteNumber("Amount", item.Amount);
        writer.WriteNumber("Reason", (int)item.Reason);
        writer.WriteStartObject("Continuation");
        writer.WriteNumber("Kind", (int)item.Continuation.Kind);
        writer.WriteString("SourceId", item.Continuation.SourceId);
        writer.WriteEndObject();
    }

    public static LandingProgress ReadLanding(JsonElement item) => item.ValueKind == JsonValueKind.Null ? null :
        new LandingProgress(item.GetProperty("Id").GetGuid(), item.GetProperty("PlayerId").GetInt32(),
            item.GetProperty("SpaceId").GetString(), item.GetProperty("DiceTotal").GetInt32(),
            item.GetProperty("RentMultiplier").GetInt32(), item.GetProperty("UtilityDiceMultiplier").GetInt32(),
            (LandingProgressStage)item.GetProperty("Stage").GetInt32());

    public static PurchaseDecision ReadPurchase(JsonElement item) => item.ValueKind == JsonValueKind.Null ? null :
        new PurchaseDecision(item.GetProperty("DecisionId").GetGuid(), item.GetProperty("LandingId").GetGuid(),
            item.GetProperty("BuyerId").GetInt32(), item.GetProperty("SpaceId").GetString());

    public static CardProgress ReadCard(JsonElement item)
    {
        if (item.ValueKind == JsonValueKind.Null) return null;
        JsonElement batch = item.GetProperty("Batch");
        CardPaymentProgress payment = batch.ValueKind == JsonValueKind.Null ? null : new CardPaymentProgress(
            (PlayerPaymentDirection)batch.GetProperty("Direction").GetInt32(), batch.GetProperty("Amount").GetInt32(),
            batch.GetProperty("NextSeatIndex").GetInt32());

        return new CardProgress(item.GetProperty("Id").GetGuid(), item.GetProperty("LandingId").GetGuid(),
            item.GetProperty("PlayerId").GetInt32(), item.GetProperty("CardId").GetString(),
            (CardDeckType)item.GetProperty("Deck").GetInt32(), (CardProgressStage)item.GetProperty("Stage").GetInt32(),
            item.GetProperty("RentMultiplier").GetInt32(), item.GetProperty("UtilityDiceMultiplier").GetInt32(), payment);
    }

    public static AuctionSnapshot ReadAuction(JsonElement item) => item.ValueKind == JsonValueKind.Null ? null :
        new AuctionSnapshot(item.GetProperty("LandingId").GetGuid(), item.GetProperty("SpaceId").GetString(),
            Integers(item.GetProperty("Participants")), Integers(item.GetProperty("Withdrawn")),
            item.GetProperty("Cursor").GetInt32(), OptionalInt(item.GetProperty("CurrentBidderId")),
            OptionalInt(item.GetProperty("HighestBidderId")), item.GetProperty("HighestBid").GetInt32(),
            item.GetProperty("DecisionId").GetGuid(), item.GetProperty("Settled").GetBoolean(),
            item.GetProperty("Awarded").GetBoolean());

    public static TradeSnapshot ReadTrade(JsonElement item) => item.ValueKind == JsonValueKind.Null ? null :
        new TradeSnapshot(item.GetProperty("ProposerId").GetInt32(), OptionalInt(item.GetProperty("RecipientId")),
            item.GetProperty("DecisionId").GetGuid(), (TradeStage)item.GetProperty("Stage").GetInt32(),
            item.GetProperty("OfferedCash").GetInt32(), item.GetProperty("RequestedCash").GetInt32(),
            Strings(item.GetProperty("OfferedProperties")), Strings(item.GetProperty("RequestedProperties")));

    public static DebtSnapshot ReadDebt(JsonElement item)
    {
        if (item.ValueKind == JsonValueKind.Null) return null;
        JsonElement continuation = item.GetProperty("Continuation");
        return new DebtSnapshot(item.GetProperty("DecisionId").GetGuid(), item.GetProperty("DebtorId").GetInt32(),
            OptionalInt(item.GetProperty("CreditorId")), item.GetProperty("Amount").GetInt32(),
            (PaymentReason)item.GetProperty("Reason").GetInt32(),
            new PaymentContinuation((PaymentContinuationKind)continuation.GetProperty("Kind").GetInt32(),
                continuation.GetProperty("SourceId").GetGuid()));
    }
}
