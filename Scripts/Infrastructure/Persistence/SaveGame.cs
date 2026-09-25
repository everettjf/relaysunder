using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SignalFront;
// Compatibility facade and atomic storage. Serialization and validation have separate owners.
public static class SaveGame
{
    public const int MaximumBytes = SavedGameCodec.MaximumBytes;
    public static JsonSerializerOptions Options => SavedGameCodec.Options;

    public static string Encode(SavedGame save) => SavedGameCodec.Encode(save);
    public static SavedGame Decode(string json) => SavedGameCodec.Decode(json);
    public static void WriteAtomic(string path, SavedGame save)
    {
        string json = Encode(save);
        Decode(json);
        // Rotate only a validated primary save; a damaged file must not replace a good backup.
        if (File.Exists(path))
        {
            string? previous = null;
            try
            {
                previous = Encode(Read(path));
            }
            catch (Exception e)when (e is InvalidDataException or System.Text.Json.JsonException)
            {
            }

            if (previous != null)
                WriteJsonAtomic(path + ".bak", previous);
        }

        WriteJsonAtomic(path, json);
    }

    private static void WriteJsonAtomic(string path, string json)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        string temp = path + ".tmp";
        try
        {
            using (var f = new FileStream(temp, FileMode.Create, System.IO.FileAccess.Write, FileShare.None))
            {
                var bytes = System.Text.Encoding.UTF8.GetBytes(json);
                f.Write(bytes);
                f.Flush(true);
            }

            File.Move(temp, path, true);
        }
        finally
        {
            if (File.Exists(temp))
                File.Delete(temp);
        }
    }

    public static SavedGame Read(string path)
    {
        if (new FileInfo(path).Length > MaximumBytes)
            throw new InvalidDataException("Save file is too large.");
        return Decode(File.ReadAllText(path));
    }

    public static SavedGame ReadWithBackup(string path, out bool recovered)
    {
        recovered = false;
        try
        {
            return Read(path);
        }
        catch (Exception error)when (error is FileNotFoundException or DirectoryNotFoundException or InvalidDataException or System.Text.Json.JsonException)
        {
            try
            {
                var backup = Read(path + ".bak");
                recovered = true;
                return backup;
            }
            catch (Exception backupError)when (backupError is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
            {
            }

            throw;
        }
    }
}
