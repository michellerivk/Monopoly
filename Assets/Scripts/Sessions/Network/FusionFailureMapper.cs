using Fusion;

internal static class FusionFailureMapper
{
    // Reasons without a specific meaning for the player depend on when they happen.
    public static SessionFailure Map(ShutdownReason reason, SessionFailure fallback) => reason switch
    {
        ShutdownReason.GameNotFound => SessionFailure.RoomNotFound,
        ShutdownReason.GameIsFull => SessionFailure.RoomFull,
        ShutdownReason.GameClosed => SessionFailure.RoomClosed,
        ShutdownReason.GameIdAlreadyExists => SessionFailure.RoomCodeUnavailable,
        ShutdownReason.InvalidRegion => SessionFailure.RegionUnavailable,
        ShutdownReason.InvalidAuthentication or ShutdownReason.CustomAuthenticationFailed or
            ShutdownReason.AuthenticationTicketExpired => SessionFailure.AuthenticationRejected,
        ShutdownReason.IncompatibleConfiguration => SessionFailure.IncompatibleConfiguration,
        ShutdownReason.MaxCcuReached => SessionFailure.ServiceFull,
        ShutdownReason.ConnectionTimeout or ShutdownReason.PhotonCloudTimeout or
            ShutdownReason.OperationTimeout => SessionFailure.TimedOut,
        _ => fallback
    };
}
