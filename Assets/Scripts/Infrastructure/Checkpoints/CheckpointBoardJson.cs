using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using static CheckpointJsonValues;

internal static class CheckpointBoardJson
{
    public static void Write(Utf8JsonWriter writer, MatchSnapshot snapshot)
    {
        WriteArray(writer, "Players", snapshot.Players, WritePlayer);
        WriteArray(writer, "Properties", snapshot.Properties, WriteProperty);
        WriteArray(writer, "Decks", snapshot.Decks, WriteDeck);
        WriteArray(writer, "HeldCards", snapshot.HeldCards, WriteHeldCard);
    }

    private static void WritePlayer(Utf8JsonWriter writer, PlayerSnapshot player)
    {
        writer.WriteStartObject();
        writer.WriteNumber("PlayerId", player.PlayerId);
        writer.WriteNumber("SeatId", player.SeatId);
        writer.WriteString("DisplayName", player.DisplayName);
        writer.WriteString("PawnId", player.PawnId);
        writer.WriteNumber("Money", player.Money);
        writer.WriteString("SpaceId", player.SpaceId);
        writer.WriteBoolean("IsInJail", player.IsInJail);
        writer.WriteNumber("JailTurns", player.JailTurns);
        writer.WriteBoolean("IsBankrupt", player.IsBankrupt);
        writer.WriteNumber("RentCollected", player.RentCollected);
        writer.WriteEndObject();
    }

    private static void WriteProperty(Utf8JsonWriter writer, PropertySnapshot property)
    {
        writer.WriteStartObject();
        writer.WriteString("SpaceId", property.SpaceId);
        WriteOptional(writer, "OwnerId", property.OwnerId);
        writer.WriteNumber("PortfolioIndex", property.PortfolioIndex);
        writer.WriteNumber("DevelopmentLevel", property.DevelopmentLevel);
        writer.WriteBoolean("IsMortgaged", property.IsMortgaged);
        writer.WriteEndObject();
    }

    private static void WriteDeck(Utf8JsonWriter writer, DeckSnapshot deck)
    {
        writer.WriteStartObject();
        writer.WriteNumber("Deck", (int)deck.Deck);
        WriteArray(writer, "Cards", deck.Cards, (json, card) => json.WriteStringValue(card));
        writer.WriteEndObject();
    }

    private static void WriteHeldCard(Utf8JsonWriter writer, HeldCardSnapshot card)
    {
        writer.WriteStartObject();
        writer.WriteNumber("PlayerId", card.PlayerId);
        writer.WriteNumber("Deck", (int)card.Deck);
        writer.WriteString("CardId", card.CardId);
        writer.WriteEndObject();
    }

    public static IEnumerable<PlayerSnapshot> ReadPlayers(JsonElement snapshot) =>
        snapshot.GetProperty("Players").EnumerateArray().Select(player => new PlayerSnapshot(
            player.GetProperty("PlayerId").GetInt32(), player.GetProperty("SeatId").GetInt32(),
            player.GetProperty("DisplayName").GetString(), player.GetProperty("PawnId").GetString(),
            player.GetProperty("Money").GetInt32(), player.GetProperty("SpaceId").GetString(),
            player.GetProperty("IsInJail").GetBoolean(), player.GetProperty("JailTurns").GetInt32(),
            player.GetProperty("IsBankrupt").GetBoolean(), player.GetProperty("RentCollected").GetInt64()));

    public static IEnumerable<PropertySnapshot> ReadProperties(JsonElement snapshot) =>
        snapshot.GetProperty("Properties").EnumerateArray().Select(property => new PropertySnapshot(
            property.GetProperty("SpaceId").GetString(), OptionalInt(property.GetProperty("OwnerId")),
            property.GetProperty("PortfolioIndex").GetInt32(), property.GetProperty("DevelopmentLevel").GetInt32(),
            property.GetProperty("IsMortgaged").GetBoolean()));

    public static IEnumerable<DeckSnapshot> ReadDecks(JsonElement snapshot) =>
        snapshot.GetProperty("Decks").EnumerateArray().Select(deck => new DeckSnapshot(
            (CardDeckType)deck.GetProperty("Deck").GetInt32(), Strings(deck.GetProperty("Cards"))));

    public static IEnumerable<HeldCardSnapshot> ReadHeldCards(JsonElement snapshot) =>
        snapshot.GetProperty("HeldCards").EnumerateArray().Select(card => new HeldCardSnapshot(
            card.GetProperty("PlayerId").GetInt32(), (CardDeckType)card.GetProperty("Deck").GetInt32(),
            card.GetProperty("CardId").GetString()));

    public static int? OptionalInt(JsonElement value) =>
        value.ValueKind == JsonValueKind.Null ? null : value.GetInt32();

    public static IEnumerable<int> Integers(JsonElement array) =>
        array.EnumerateArray().Select(item => item.GetInt32());

    public static IEnumerable<string> Strings(JsonElement array) =>
        array.EnumerateArray().Select(item => item.GetString());
}
