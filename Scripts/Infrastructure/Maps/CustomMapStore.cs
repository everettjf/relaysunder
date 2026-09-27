// CustomMapStore.cs — 有界 JSON 地图文件、内容摘要和原子草稿保存。
// 学习顺序：Core/Maps/CustomMap.cs → 本文件 → Presentation/MapEditor。
// 使用方式：只处理值数据；调用方提供本地路径。先验证新内容再轮换有效备份。
using Godot;
using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SignalFront;

public sealed class MapCellConverter : JsonConverter<Vector2I>
{
    public override Vector2I Read(ref Utf8JsonReader r, Type t, JsonSerializerOptions o)
    {
        if (r.TokenType != JsonTokenType.StartArray) throw new JsonException();
        r.Read(); int x = r.GetInt32(); r.Read(); int y = r.GetInt32(); r.Read();
        if (r.TokenType != JsonTokenType.EndArray) throw new JsonException();
        return new(x,y);
    }
    public override void Write(Utf8JsonWriter w, Vector2I v, JsonSerializerOptions o)
    { w.WriteStartArray(); w.WriteNumberValue(v.X); w.WriteNumberValue(v.Y); w.WriteEndArray(); }
}

public static class CustomMapStore
{
    public const int MaximumBytes = 12_000_000;
    private sealed record Envelope(CustomMap Map, string Sha256);
    private static readonly JsonSerializerOptions Options = new()
    {
        Converters = { new VectorSaveConverter(), new MapCellConverter() },
        WriteIndented = false
    };
    public static string Digest(CustomMap map) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(map,Options))));
    public static string Encode(CustomMap map)
    {
        map.ValidateStructure();
        var json = JsonSerializer.Serialize(new Envelope(map, Digest(map)),Options);
        if (Encoding.UTF8.GetByteCount(json) > MaximumBytes) throw new InvalidDataException("Map file is too large.");
        return json;
    }
    public static CustomMap Decode(string json)
    {
        if (Encoding.UTF8.GetByteCount(json) > MaximumBytes) throw new InvalidDataException("Map file is too large.");
        var envelope = JsonSerializer.Deserialize<Envelope>(json,Options) ?? throw new InvalidDataException("Empty map file.");
        if (envelope.Map == null) throw new InvalidDataException("Missing map.");
        envelope.Map.ValidateStructure();
        if (Digest(envelope.Map) != envelope.Sha256) throw new InvalidDataException("Map content checksum mismatch.");
        return envelope.Map;
    }
    public static CustomMap Read(string path)
    {
        if (new FileInfo(path).Length > MaximumBytes) throw new InvalidDataException("Map file is too large.");
        return Decode(File.ReadAllText(path));
    }
    public static CustomMap ReadWithBackup(string path, out bool recovered)
    {
        recovered = false;
        try { return Read(path); }
        catch (Exception e) when (e is IOException or InvalidDataException or JsonException or UnauthorizedAccessException)
        { var map = Read(path+".bak"); recovered = true; return map; }
    }
    public static void Write(string path, CustomMap map)
    {
        var json = Encode(map);
        if (File.Exists(path))
        {
            try { Atomic(path+".bak",Encode(Read(path))); }
            catch (Exception e) when (e is InvalidDataException or JsonException) { }
        }
        Atomic(path,json);
    }
    /// <summary>沙盒原生面板可能只授权选中的文件；备份留在容器，不创建未授权的相邻 .tmp/.bak。</summary>
    public static void WriteSelectedFile(string path,CustomMap map,string backupDirectory)
    {
        string json=Encode(map); // Validate completely before opening the authorized destination.
        if(File.Exists(path))
        {
            try{Write(SelectedBackup(path,backupDirectory),Read(path));}
            catch(Exception e)when(e is InvalidDataException or JsonException) { }
        }
        using var file=new FileStream(path,FileMode.Create,System.IO.FileAccess.Write,FileShare.None);
        file.Write(Encoding.UTF8.GetBytes(json));file.Flush(true);
    }
    public static CustomMap ReadSelectedFile(string path,string backupDirectory,out bool recovered)
    {
        recovered=false;
        try{return Read(path);}
        catch(Exception e)when(e is IOException or InvalidDataException or JsonException or UnauthorizedAccessException)
        {var map=Read(SelectedBackup(path,backupDirectory));recovered=true;return map;}
    }
    private static string SelectedBackup(string path,string directory)
        =>Path.Combine(directory,Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Path.GetFullPath(path))))+".orbmap");

    private static void Atomic(string path, string json)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        string temp = path+".tmp";
        try
        {
            using (var f = new FileStream(temp,FileMode.Create,System.IO.FileAccess.Write,FileShare.None))
            { f.Write(Encoding.UTF8.GetBytes(json)); f.Flush(true); }
            File.Move(temp,path,true);
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }
}
