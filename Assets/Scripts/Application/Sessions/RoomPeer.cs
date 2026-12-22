public readonly struct RoomPeer
{
    // Clients address the host with this ID. Fusion numbers players from one.
    public const int Host = 0;

    public RoomPeer(int id, string key)
    {
        Id = id;
        Key = key;
    }

    public int Id { get; }

    // Hash of the secret the player connected with. It stays the same when the connection changes.
    public string Key { get; }
}
