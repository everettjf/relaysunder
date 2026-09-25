// SaveGame.cs — 提供存档编解码兼容入口、原子写入与有效备份恢复。
// 学习顺序：对应的 Core 数据契约 → 当前文件 → Application 或 Presentation 的组合调用点。
// 使用方式：在边界处理输入、异常和资源释放；调用前确认文件路径、服务地址与取消令牌的来源。
// 阅读入口：WriteAtomic、WriteJsonAtomic、Read、ReadWithBackup。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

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
    /// <summary>先验证新存档，仅把可读的旧主档轮换到备份，再原子替换主档；损坏主档不能覆盖有效备份。</summary>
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

    /// <summary>在同目录写临时文件并强制刷盘，再替换目标；finally 清理残留临时文件。</summary>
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

    /// <summary>主档缺失或内容无效时尝试备份；恢复成功通过 recovered 告知界面，均失败则保留原异常。</summary>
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
