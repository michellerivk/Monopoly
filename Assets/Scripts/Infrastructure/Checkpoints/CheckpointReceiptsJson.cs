using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using static CheckpointJsonValues;
using static CheckpointBoardJson;

internal static class CheckpointReceiptsJson
{
    public static void Write(Utf8JsonWriter writer, IReadOnlyList<CommandReceiptSnapshot> receipts) =>
        WriteArray(writer, "Receipts", receipts, WriteReceipt);

    private static void WriteReceipt(Utf8JsonWriter writer, CommandReceiptSnapshot receipt)
    {
        writer.WriteStartObject();
        writer.WriteNumber("ActorSeatId", receipt.ActorSeatId);
        WriteSection(writer, "Command", receipt.Command, WriteCommand);
        writer.WriteStartObject("Result");
        writer.WriteNumber("Status", (int)receipt.Result.Status);
        writer.WriteNumber("Revision", receipt.Result.Revision);
        writer.WriteEndObject();
        writer.WriteEndObject();
    }

    private static void WriteCommand(Utf8JsonWriter writer, GameCommand command)
    {
        writer.WriteNumber("Kind", (int)command.Kind);
        writer.WriteString("CommandId", command.CommandId);
        writer.WriteNumber("ExpectedRevision", command.ExpectedRevision);
        writer.WriteString("DecisionId", command.DecisionId);
        WriteOptional(writer, "PropertyIndex", command.PropertyIndex);
        WriteOptional(writer, "Bid", command.Bid);
        WriteSection(writer, "Trade", command.Trade, (json, terms) =>
        {
            json.WriteNumber("TargetSeat", terms.TargetSeat);
            json.WriteNumber("OfferedCash", terms.OfferedCash);
            json.WriteNumber("RequestedCash", terms.RequestedCash);
            WriteArray(json, "OfferedProperties", terms.OfferedProperties, (output, index) => output.WriteNumberValue(index));
            WriteArray(json, "RequestedProperties", terms.RequestedProperties, (output, index) => output.WriteNumberValue(index));
        });
    }

    public static IEnumerable<CommandReceiptSnapshot> Read(JsonElement receipts) =>
        receipts.EnumerateArray().Select(receipt =>
        {
            JsonElement result = receipt.GetProperty("Result");
            return new CommandReceiptSnapshot(receipt.GetProperty("ActorSeatId").GetInt32(),
                ReadCommand(receipt.GetProperty("Command")),
                new GameCommandResult((GameCommandStatus)result.GetProperty("Status").GetInt32(),
                    result.GetProperty("Revision").GetInt64()));
        });

    private static GameCommand ReadCommand(JsonElement command)
    {
        JsonElement trade = command.GetProperty("Trade");
        TradeCommandTerms terms = trade.ValueKind == JsonValueKind.Null ? null : new TradeCommandTerms(
            trade.GetProperty("TargetSeat").GetInt32(), trade.GetProperty("OfferedCash").GetInt32(),
            trade.GetProperty("RequestedCash").GetInt32(), Integers(trade.GetProperty("OfferedProperties")),
            Integers(trade.GetProperty("RequestedProperties")));
        return new GameCommand((GameCommandKind)command.GetProperty("Kind").GetInt32(),
            command.GetProperty("CommandId").GetGuid(), command.GetProperty("ExpectedRevision").GetInt64(),
            command.GetProperty("DecisionId").GetGuid(), OptionalInt(command.GetProperty("PropertyIndex")),
            OptionalInt(command.GetProperty("Bid")), terms);
    }
}
