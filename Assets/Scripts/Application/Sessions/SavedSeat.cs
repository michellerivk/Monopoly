using System;

// What a player needs to come back to a running match, even after closing the game.
public sealed class SavedSeat
{
    // No match lasts longer, and an old room is gone anyway.
    private static readonly TimeSpan Lifetime = TimeSpan.FromHours(6);

    public SavedSeat(string roomCode, string region, byte[] secret, DateTime savedAt)
    {
        RoomCode = roomCode;
        Region = region;
        Secret = secret;
        SavedAt = savedAt;
    }

    public string RoomCode { get; }
    public string Region { get; }

    // Proves the right to the seat. It is only ever sent to Photon's room, never to the other guests.
    public byte[] Secret { get; }
    public DateTime SavedAt { get; }

    public bool IsUsable(DateTime now) => !string.IsNullOrWhiteSpace(RoomCode) && Secret is { Length: > 0 } &&
        now >= SavedAt.AddMinutes(-5) && now - SavedAt <= Lifetime;
}
