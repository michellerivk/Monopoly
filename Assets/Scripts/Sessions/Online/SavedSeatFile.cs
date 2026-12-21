using System;
using System.IO;
using UnityEngine;

// The one place that knows where this computer keeps its seat.
internal static class SavedSeatFile
{
    public static JsonSavedSeatStore Open() => new(Path.Combine(Application.persistentDataPath, FileName));

    public static SavedSeat Load() => Open().Load(DateTime.UtcNow);

    // Several editors on one computer share the same folder, so each gets a file of its own.
    private static string FileName => Application.isEditor
        ? $"online-seat-{Hash128.Compute(Application.dataPath)}.json"
        : "online-seat.json";
}
