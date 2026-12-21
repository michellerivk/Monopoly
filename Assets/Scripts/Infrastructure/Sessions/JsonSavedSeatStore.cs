using System;
using System.IO;
using System.Text.Json;

// Keeps at most one seat in a small file. A missing or damaged file simply means that there is no seat.
public sealed class JsonSavedSeatStore
{
    private readonly string path;

    public JsonSavedSeatStore(string path) => this.path = path ?? throw new ArgumentNullException(nameof(path));

    public bool TrySave(SavedSeat seat) => TryUseFile(() =>
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream))
        {
            writer.WriteStartObject();
            writer.WriteString("RoomCode", seat.RoomCode);
            writer.WriteString("Region", seat.Region);
            writer.WriteBase64String("Secret", seat.Secret);
            writer.WriteString("SavedAt", seat.SavedAt);
            writer.WriteEndObject();
        }

        File.WriteAllBytes(path, stream.ToArray());
    });

    public SavedSeat Load(DateTime now)
    {
        SavedSeat seat = null;
        try
        {
            if (!File.Exists(path)) return null;

            using JsonDocument document = JsonDocument.Parse(File.ReadAllBytes(path));
            JsonElement json = document.RootElement;
            seat = new SavedSeat(json.GetProperty("RoomCode").GetString(), json.GetProperty("Region").GetString(),
                json.GetProperty("Secret").GetBytesFromBase64(), json.GetProperty("SavedAt").GetDateTime());
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException
            or InvalidOperationException or FormatException or System.Collections.Generic.KeyNotFoundException) { }

        return seat?.IsUsable(now) == true ? seat : null;
    }

    public void Clear() => TryUseFile(() => File.Delete(path));

    private static bool TryUseFile(Action use)
    {
        try
        {
            use();
            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
