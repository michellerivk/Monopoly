using System;
using System.Collections.Generic;

internal sealed class OnlineLobbyModel
{
    public bool InRoom { get; set; }
    public bool Joining { get; set; }
    public bool Busy { get; set; }
    public bool CanEditName { get; set; }
    public string Heading { get; set; }
    public string Status { get; set; }
    public string PrimaryText { get; set; }
    public bool CanUsePrimary { get; set; }
    public string Code { get; set; }
    public string RegionName { get; set; }
    public string LocalName { get; set; }
    public IReadOnlyList<OnlineLobbyRowModel> Rows { get; set; } = Array.Empty<OnlineLobbyRowModel>();
}
