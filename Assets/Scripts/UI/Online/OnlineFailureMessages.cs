public static class OnlineFailureMessages
{
    public static string For(SessionFailure failure) => failure switch
    {
        SessionFailure.None => string.Empty,
        SessionFailure.OnlineUnavailable => "Online rooms are available in development builds.",
        SessionFailure.ConfigurationMissing => "Online play is not set up correctly in this version of the game.",
        SessionFailure.InvalidRoomCode => "Enter a six-character room code using letters or digits.",
        SessionFailure.RoomNotFound => "Room not found. Check the room code and the host's region.",
        SessionFailure.RoomFull => "The room is full.",
        SessionFailure.RoomClosed => "The room has closed.",
        SessionFailure.RoomCodeUnavailable => "Could not reserve a room code. Try hosting again.",
        SessionFailure.RegionUnavailable => "This region is unavailable. Try another one.",
        SessionFailure.AuthenticationRejected => "The online service rejected the connection.",
        SessionFailure.IncompatibleConfiguration => "This game's online settings do not match the room.",
        SessionFailure.ServiceFull => "The online service is full. Try again later.",
        SessionFailure.TimedOut => "The connection timed out. Try again.",
        SessionFailure.ConnectionLost => "The connection to the room was lost.",
        SessionFailure.Kicked => "The host removed you from the room.",
        SessionFailure.IncompatibleVersion => "You and the host have different versions of the game.",
        SessionFailure.HostMigrationFailed => "The host left and no one else could take over the room.",
        SessionFailure.CleanupFailed => "The room did not close cleanly. Restart the game if you cannot reconnect.",
        _ => "Could not connect. Try again."
    };
}
