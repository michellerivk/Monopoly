using System;
using System.Collections.Generic;
using System.Linq;

public sealed class TradeCommandTerms
{
    public TradeCommandTerms(int targetSeat, int offeredCash, int requestedCash,
        IEnumerable<int> offeredProperties, IEnumerable<int> requestedProperties)
    {
        TargetSeat = targetSeat;
        OfferedCash = offeredCash;
        RequestedCash = requestedCash;
        OfferedProperties = Array.AsReadOnly(offeredProperties.ToArray());
        RequestedProperties = Array.AsReadOnly(requestedProperties.ToArray());
    }

    public int TargetSeat { get; }
    public int OfferedCash { get; }
    public int RequestedCash { get; }
    public IReadOnlyList<int> OfferedProperties { get; }
    public IReadOnlyList<int> RequestedProperties { get; }

    internal bool HasSameContents(TradeCommandTerms other) =>
        other != null && TargetSeat == other.TargetSeat && OfferedCash == other.OfferedCash &&
        RequestedCash == other.RequestedCash && OfferedProperties.SequenceEqual(other.OfferedProperties) &&
        RequestedProperties.SequenceEqual(other.RequestedProperties);
}
