using System;
using System.Collections.Generic;
using System.Text.Json;

internal static class CheckpointJsonValues
{
    public static void WriteOptional(Utf8JsonWriter writer, string name, int? value)
    {
        if (value.HasValue) writer.WriteNumber(name, value.Value);
        else writer.WriteNull(name);
    }

    public static void WriteSection<T>(Utf8JsonWriter writer, string name, T value,
        Action<Utf8JsonWriter, T> write) where T : class
    {
        if (value == null)
        {
            writer.WriteNull(name);
            return;
        }

        writer.WriteStartObject(name);
        write(writer, value);
        writer.WriteEndObject();
    }

    public static void WriteArray<T>(Utf8JsonWriter writer, string name, IEnumerable<T> values,
        Action<Utf8JsonWriter, T> write)
    {
        writer.WriteStartArray(name);
        foreach (T value in values) write(writer, value);
        writer.WriteEndArray();
    }
}
