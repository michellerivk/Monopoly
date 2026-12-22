using System.Text.Json;
using static CheckpointJsonValues;

internal static class CheckpointTurnJson
{
    public static void Write(Utf8JsonWriter writer, TurnSnapshot turn)
    {
        writer.WriteStartObject("Turn");
        writer.WriteNumber("Phase", (int)turn.Phase);
        writer.WriteNumber("PhaseBeforeDebt", (int)turn.PhaseBeforeDebt);
        writer.WriteNumber("PhaseBeforeTrade", (int)turn.PhaseBeforeTrade);
        writer.WriteString("DecisionId", turn.DecisionId);
        writer.WriteString("ResolvedSpaceId", turn.ResolvedSpaceId);
        if (turn.Roll is DiceRoll roll)
        {
            writer.WriteStartObject("Roll");
            writer.WriteNumber("DieA", roll.DieA);
            writer.WriteNumber("DieB", roll.DieB);
            writer.WriteEndObject();
        }
        else writer.WriteNull("Roll");
        writer.WriteNumber("ConsecutiveDoubles", turn.ConsecutiveDoubles);
        writer.WriteNumber("DoublesOutcome", (int)turn.DoublesOutcome);
        writer.WriteEndObject();
    }

    public static TurnSnapshot Read(JsonElement turn)
    {
        JsonElement roll = turn.GetProperty("Roll");
        return new TurnSnapshot(
            (LogicalTurnPhase)turn.GetProperty("Phase").GetInt32(),
            (LogicalTurnPhase)turn.GetProperty("PhaseBeforeDebt").GetInt32(),
            (LogicalTurnPhase)turn.GetProperty("PhaseBeforeTrade").GetInt32(),
            turn.GetProperty("DecisionId").GetGuid(), turn.GetProperty("ResolvedSpaceId").GetString(),
            roll.ValueKind == JsonValueKind.Null ? null :
                new DiceRoll(roll.GetProperty("DieA").GetInt32(), roll.GetProperty("DieB").GetInt32()),
            turn.GetProperty("ConsecutiveDoubles").GetInt32(),
            (DoublesRollOutcome)turn.GetProperty("DoublesOutcome").GetInt32());
    }
}
