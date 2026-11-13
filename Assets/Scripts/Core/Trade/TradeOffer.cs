using System;
using System.Collections.Generic;
using System.Linq;

public sealed class TradeOffer
{
    public PlayerState Proposer { get; }
    public PlayerState Recipient { get; }
    public int OfferedCash { get; }
    public int RequestedCash { get; }
    public IReadOnlyList<PropertyDefinitionSO> OfferedProperties { get; }
    public IReadOnlyList<PropertyDefinitionSO> RequestedProperties { get; }

    public TradeOffer(PlayerState proposer, PlayerState recipient, int offeredCash, int requestedCash,
        IEnumerable<PropertyDefinitionSO> offeredProperties = null,
        IEnumerable<PropertyDefinitionSO> requestedProperties = null)
    {
        Proposer = proposer ?? throw new ArgumentNullException(nameof(proposer));
        Recipient = recipient ?? throw new ArgumentNullException(nameof(recipient));
        OfferedCash = offeredCash;
        RequestedCash = requestedCash;
        // Review always uses a snapshot, independent of subsequent checkbox edits.
        OfferedProperties = Array.AsReadOnly(offeredProperties?.ToArray() ?? Array.Empty<PropertyDefinitionSO>());
        RequestedProperties = Array.AsReadOnly(requestedProperties?.ToArray() ?? Array.Empty<PropertyDefinitionSO>());
    }
}
