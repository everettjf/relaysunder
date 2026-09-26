// SavedGameCodec.cs — 限制输入大小并执行 JSON 编解码，把结构校验交给验证器。
// 学习顺序：对应的 Core 数据契约 → 当前文件 → Application 或 Presentation 的组合调用点。
// 使用方式：在边界处理输入、异常和资源释放；调用前确认文件路径、服务地址与取消令牌的来源。
// 阅读入口：Read、Write、Decode。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SignalFront;
/// <summary>把二维坐标编码为两个数值的 JSON 数组，保留存档格式。</summary>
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

/// <summary>限制输入大小并执行 JSON 编解码，把结构校验交给验证器。</summary>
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
            new VectorSaveConverter(), new MapCellConverter()
        }
    };
    public static string Encode(SavedGame save) => JsonSerializer.Serialize(save, Options);
    /// <summary>反序列化后必须执行领域校验；合法 JSON 并不意味着可以安全恢复为战斗世界。</summary>
    public static SavedGame Decode(string json)
    {
        if (json.Length > MaximumBytes)
            throw new InvalidDataException("Save file is too large.");
        var s = JsonSerializer.Deserialize<SavedGame>(json, Options) ?? throw new InvalidDataException("Empty save file.");
        SavedGameValidator.Validate(s);
        return s;
    }
}
