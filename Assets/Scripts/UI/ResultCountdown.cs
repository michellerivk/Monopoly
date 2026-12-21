// Closes a result by itself in an online match, so nobody falls behind because they did not press Continue.
public sealed class ResultCountdown
{
    private readonly float seconds;
    private float? endsAt;

    public ResultCountdown(float seconds) => this.seconds = seconds;

    public void Start(float now) => endsAt = now + seconds;
    public void Stop() => endsAt = null;
    public bool HasEnded(float now) => endsAt <= now;
}
