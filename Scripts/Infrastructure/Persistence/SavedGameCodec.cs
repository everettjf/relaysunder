using Godot;
using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SignalFront;
public sealed class VectorSaveConverter : JsonConverter<Vector2>
{
    public override Vector2 Read(ref Utf8JsonReader r, Type t, JsonSerializerOptions o)
    {
        if (r.TokenType != JsonTokenType.StartArray)
            throw new JsonException();
        r.Read();
        float x = r.GetSingle();
        r.Read();
        float y = r.GetSingle();
        r.Read();
        if (r.TokenType != JsonTokenType.EndArray)
            throw new JsonException();
        return new(x, y);
    }

    public override void Write(Utf8JsonWriter w, Vector2 v, JsonSerializerOptions o)
    {
        w.WriteStartArray();
        w.WriteNumberValue(v.X);
        w.WriteNumberValue(v.Y);
        w.WriteEndArray();
    }
}

public static class SavedGameCodec
{
    // Six-owner 320x240 exploration grids exceed the former 4 MB text limit.
    public const int MaximumBytes = 16_000_000;
    public static readonly JsonSerializerOptions Options = new()
    {
        IncludeFields = true,
        IgnoreReadOnlyProperties = true,
        WriteIndented = true,
        NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals,
        Converters =
        {
            new VectorSaveConverter()
        }
    };
    public static string Encode(SavedGame save) => JsonSerializer.Serialize(save, Options);
    public static SavedGame Decode(string json)
    {
        if (json.Length > MaximumBytes)
            throw new InvalidDataException("Save file is too large.");
        var s = JsonSerializer.Deserialize<SavedGame>(json, Options) ?? throw new InvalidDataException("Empty save file.");
        SavedGameValidator.Validate(s);
        return s;
    }
}
