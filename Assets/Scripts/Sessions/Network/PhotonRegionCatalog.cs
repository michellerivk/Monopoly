using System;
using System.Collections.Generic;

public static class PhotonRegionCatalog
{
    private static readonly IReadOnlyDictionary<PhotonRegion, (string Code, string Label)> Regions =
        new Dictionary<PhotonRegion, (string Code, string Label)>
        {
            [PhotonRegion.Automatic] = (null, "Automatic"),
            [PhotonRegion.Asia] = ("asia", "Asia"),
            [PhotonRegion.Australia] = ("au", "Australia"),
            [PhotonRegion.CanadaEast] = ("cae", "Canada East"),
            [PhotonRegion.ChinaMainland] = ("cn", "China Mainland"),
            [PhotonRegion.Europe] = ("eu", "Europe"),
            [PhotonRegion.HongKong] = ("hk", "Hong Kong"),
            [PhotonRegion.India] = ("in", "India"),
            [PhotonRegion.Japan] = ("jp", "Japan"),
            [PhotonRegion.SouthAfrica] = ("za", "South Africa"),
            [PhotonRegion.SouthAmerica] = ("sa", "South America"),
            [PhotonRegion.SouthKorea] = ("kr", "South Korea"),
            [PhotonRegion.Turkey] = ("tr", "Turkey"),
            [PhotonRegion.UnitedArabEmirates] = ("uae", "United Arab Emirates"),
            [PhotonRegion.UnitedStatesEast] = ("us", "US East"),
            [PhotonRegion.UnitedStatesWest] = ("usw", "US West"),
            [PhotonRegion.UnitedStatesSouthCentral] = ("ussc", "US South Central")
        };

    public static IReadOnlyList<PhotonRegion> Choices { get; } =
        Array.AsReadOnly((PhotonRegion[])Enum.GetValues(typeof(PhotonRegion)));

    public static string DisplayName(PhotonRegion region) => Regions[region].Label;

    public static PhotonRegion? FromCode(string code)
    {
        if (string.IsNullOrWhiteSpace(code)) return PhotonRegion.Automatic;

        code = code.Trim();
        foreach (var entry in Regions)
            if (string.Equals(entry.Value.Code, code, StringComparison.OrdinalIgnoreCase))
                return entry.Key;

        return null;
    }

    internal static bool TryGetCode(PhotonRegion region, out string code)
    {
        bool found = Regions.TryGetValue(region, out var entry);
        code = entry.Code;
        return found;
    }
}
