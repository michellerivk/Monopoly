public readonly struct RoomMessage
{
    public RoomMessage(int sender, byte[] data)
    {
        Sender = sender;
        Data = data;
    }

    public int Sender { get; }
    public byte[] Data { get; }
}
