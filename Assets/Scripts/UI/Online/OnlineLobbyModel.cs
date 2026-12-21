using System;
using System.Collections.Generic;

internal sealed class OnlineLobbyModel
{
    public bool Hosting { get; set; }
    public bool RoomReady { get; set; }
    public bool Busy { get; set; }
    public NetworkConnectionState State { get; set; }
    public string Status { get; set; } = string.Empty;
    public string Code { get; set; }
    public string RegionName { get; set; }
    public IReadOnlyList<string> Players { get; set; } = Array.Empty<string>();
}
