using System;
using System.Collections.Generic;
using System.Linq;

public sealed class TradeSnapshot
{
    public TradeSnapshot(
        int proposerId, int? recipientId, Guid decisionId, TradeStage stage, int offeredCash,
        int requestedCash, IEnumerable<string> offeredProperties, IEnumerable<string> requestedProperties)
    {
        ProposerId = proposerId;
        RecipientId = recipientId;
        DecisionId = decisionId;
        Stage = stage;
        OfferedCash = offeredCash;
        RequestedCash = requestedCash;
        OfferedProperties = Array.AsReadOnly(offeredProperties.ToArray());
        RequestedProperties = Array.AsReadOnly(requestedProperties.ToArray());
    }

    public int ProposerId { get; }
    public int? RecipientId { get; }
    public Guid DecisionId { get; }
    public TradeStage Stage { get; }
    public int OfferedCash { get; }
    public int RequestedCash { get; }
    public IReadOnlyList<string> OfferedProperties { get; }
    public IReadOnlyList<string> RequestedProperties { get; }
}
