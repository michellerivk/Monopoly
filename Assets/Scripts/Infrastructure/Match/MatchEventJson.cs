using System;
using System.Linq;
using System.Text.Json;
using static CheckpointJsonValues;

// Writes each event with its type name. A test makes sure that no event type is missing here.
internal static class MatchEventJson
{
    public static void Write(Utf8JsonWriter writer, MatchEvent matchEvent)
    {
        writer.WriteStartObject();
        writer.WriteString("Type", matchEvent.GetType().Name);
        switch (matchEvent)
        {
            case TurnPhaseChangedEvent phase:
                writer.WriteNumber("Phase", (int)phase.Phase);
                WriteOptional(writer, "PlayerId", phase.PlayerId);
                writer.WriteString("DecisionId", phase.DecisionId);
                break;
            case TurnStartedEvent turn:
                writer.WriteNumber("PlayerId", turn.PlayerId);
                break;
            case DiceRolledEvent rolled:
                writer.WriteNumber("PlayerId", rolled.PlayerId);
                writer.WriteNumber("DieA", rolled.Roll.DieA);
                writer.WriteNumber("DieB", rolled.Roll.DieB);
                break;
            case PawnMovedEvent moved:
                writer.WriteNumber("PlayerId", moved.PlayerId);
                WriteArray(writer, "Path", moved.Path, (target, space) => target.WriteNumberValue(space));
                break;
            case GoPassedEvent passed:
                writer.WriteNumber("PlayerId", passed.PlayerId);
                writer.WriteNumber("Amount", passed.Amount);
                break;
            case SentToJailEvent jailed:
                writer.WriteNumber("PlayerId", jailed.PlayerId);
                break;
            case LeftJailEvent left:
                writer.WriteNumber("PlayerId", left.PlayerId);
                writer.WriteNumber("Exit", (int)left.Exit);
                writer.WriteNumber("FinePaid", left.FinePaid);
                break;
            case JailRollFailedEvent failed:
                writer.WriteNumber("PlayerId", failed.PlayerId);
                writer.WriteNumber("TurnsRemaining", failed.TurnsRemaining);
                break;
            case CardDrawnEvent drawn:
                writer.WriteNumber("PlayerId", drawn.PlayerId);
                writer.WriteString("CardId", drawn.CardId);
                break;
            case CardAcknowledgedEvent card:
                writer.WriteNumber("PlayerId", card.PlayerId);
                writer.WriteString("CardId", card.CardId);
                break;
            case PropertyBoughtEvent bought:
                writer.WriteNumber("PlayerId", bought.PlayerId);
                writer.WriteString("SpaceId", bought.SpaceId);
                writer.WriteNumber("Price", bought.Price);
                break;
            case RentPaidEvent rent:
                writer.WriteNumber("PayerId", rent.PayerId);
                writer.WriteNumber("OwnerId", rent.OwnerId);
                writer.WriteString("SpaceId", rent.SpaceId);
                writer.WriteNumber("Amount", rent.Amount);
                break;
            case TaxPaidEvent tax:
                writer.WriteNumber("PlayerId", tax.PlayerId);
                writer.WriteNumber("Amount", tax.Amount);
                break;
            case DevelopmentChangedEvent development:
                writer.WriteNumber("PlayerId", development.PlayerId);
                writer.WriteString("SpaceId", development.SpaceId);
                writer.WriteBoolean("Built", development.Built);
                break;
            case MortgageChangedEvent mortgage:
                writer.WriteNumber("PlayerId", mortgage.PlayerId);
                writer.WriteString("SpaceId", mortgage.SpaceId);
                writer.WriteBoolean("Mortgaged", mortgage.Mortgaged);
                break;
            case AuctionStartedEvent opened:
                writer.WriteString("SpaceId", opened.SpaceId);
                break;
            case AuctionBidEvent bid:
                writer.WriteNumber("PlayerId", bid.PlayerId);
                writer.WriteNumber("Amount", bid.Amount);
                break;
            case AuctionEndedEvent auction:
                WriteOptional(writer, "WinnerId", auction.WinnerId);
                writer.WriteNumber("Price", auction.Price);
                break;
            case TradeOfferedEvent offer:
                writer.WriteNumber("ProposerId", offer.ProposerId);
                writer.WriteNumber("RecipientId", offer.RecipientId);
                break;
            case TradeAnsweredEvent trade:
                writer.WriteNumber("ProposerId", trade.ProposerId);
                writer.WriteNumber("RecipientId", trade.RecipientId);
                writer.WriteBoolean("Accepted", trade.Accepted);
                break;
            case PlayerEliminatedEvent eliminated:
                writer.WriteNumber("PlayerId", eliminated.PlayerId);
                break;
            case BankruptcySettledEvent bankruptcy:
                writer.WriteNumber("DebtorId", bankruptcy.DebtorId);
                WriteOptional(writer, "CreditorId", bankruptcy.CreditorId);
                break;
            case MatchEndedEvent ended:
                WriteOptional(writer, "WinnerId", ended.WinnerId);
                break;
        }
        writer.WriteEndObject();
    }

    public static MatchEvent Read(JsonElement json)
    {
        int Number(string name) => json.GetProperty(name).GetInt32();
        int? Optional(string name) => CheckpointBoardJson.OptionalInt(json.GetProperty(name));
        string Text(string name) => json.GetProperty(name).GetString();
        bool Flag(string name) => json.GetProperty(name).GetBoolean();

        return Text("Type") switch
        {
            nameof(TurnPhaseChangedEvent) => new TurnPhaseChangedEvent((TurnPhase)Number("Phase"), Optional("PlayerId"),
                json.GetProperty("DecisionId").GetGuid()),
            nameof(LandingResumedEvent) => new LandingResumedEvent(),
            nameof(TurnStartedEvent) => new TurnStartedEvent(Number("PlayerId")),
            nameof(DiceRolledEvent) => new DiceRolledEvent(Number("PlayerId"), new DiceRoll(Number("DieA"), Number("DieB"))),
            nameof(PawnMovedEvent) => new PawnMovedEvent(Number("PlayerId"),
                json.GetProperty("Path").EnumerateArray().Select(space => space.GetInt32())),
            nameof(GoPassedEvent) => new GoPassedEvent(Number("PlayerId"), Number("Amount")),
            nameof(SentToJailEvent) => new SentToJailEvent(Number("PlayerId")),
            nameof(LeftJailEvent) => new LeftJailEvent(Number("PlayerId"), (JailExit)Number("Exit"), Number("FinePaid")),
            nameof(JailRollFailedEvent) => new JailRollFailedEvent(Number("PlayerId"), Number("TurnsRemaining")),
            nameof(CardDrawnEvent) => new CardDrawnEvent(Number("PlayerId"), Text("CardId")),
            nameof(CardAcknowledgedEvent) => new CardAcknowledgedEvent(Number("PlayerId"), Text("CardId")),
            nameof(PropertyBoughtEvent) => new PropertyBoughtEvent(Number("PlayerId"), Text("SpaceId"), Number("Price")),
            nameof(RentPaidEvent) => new RentPaidEvent(Number("PayerId"), Number("OwnerId"), Text("SpaceId"), Number("Amount")),
            nameof(TaxPaidEvent) => new TaxPaidEvent(Number("PlayerId"), Number("Amount")),
            nameof(DevelopmentChangedEvent) => new DevelopmentChangedEvent(Number("PlayerId"), Text("SpaceId"), Flag("Built")),
            nameof(MortgageChangedEvent) => new MortgageChangedEvent(Number("PlayerId"), Text("SpaceId"), Flag("Mortgaged")),
            nameof(AuctionStartedEvent) => new AuctionStartedEvent(Text("SpaceId")),
            nameof(AuctionBidEvent) => new AuctionBidEvent(Number("PlayerId"), Number("Amount")),
            nameof(AuctionEndedEvent) => new AuctionEndedEvent(Optional("WinnerId"), Number("Price")),
            nameof(TradeOfferedEvent) => new TradeOfferedEvent(Number("ProposerId"), Number("RecipientId")),
            nameof(TradeAnsweredEvent) => new TradeAnsweredEvent(Number("ProposerId"), Number("RecipientId"), Flag("Accepted")),
            nameof(PlayerEliminatedEvent) => new PlayerEliminatedEvent(Number("PlayerId")),
            nameof(BankruptcySettledEvent) => new BankruptcySettledEvent(Number("DebtorId"), Optional("CreditorId")),
            nameof(MatchEndedEvent) => new MatchEndedEvent(Optional("WinnerId")),
            _ => throw new FormatException("Unknown match event.")
        };
    }
}
