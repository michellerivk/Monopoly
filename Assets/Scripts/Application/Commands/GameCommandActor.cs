public sealed class GameCommandActor
{
    public GameCommandActor(int seatId) => SeatId = seatId;

    public int SeatId { get; }
}
