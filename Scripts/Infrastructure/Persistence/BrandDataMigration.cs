// BrandDataMigration.cs — 按品牌更替顺序补齐用户数据，保留每个旧目录。
// 学习顺序：对应的 Core 数据契约 → 当前文件 → Application 或 Presentation 的组合调用点。
// 使用方式：在边界处理输入、异常和资源释放；调用前确认文件路径、服务地址与取消令牌的来源。
// 阅读入口：CopyLegacyUserData、CopyMissing。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.IO;
namespace SignalFront;

// Godot uses application/config/name as the user:// folder name. Keep settings, saves and replays
// available after the public title changes without altering or deleting the old development folder.
public static partial class BrandDataMigration
{
    private static readonly string[] PreviousFolders={"Orbifract","Orbiraze","RA7 · Signal Front"};
    private const string Marker=".relaysunder-data-imported";

    public static void CopyLegacyUserData()
    {
        if(DistributionPolicy.MacAppStore)return;
        try
        {
            string current=OS.GetUserDataDir();
            string? parent=Path.GetDirectoryName(current);
            if(parent==null)return;
            Directory.CreateDirectory(current);
            string marker=Path.Combine(current,Marker);
            if(File.Exists(marker))return;
            foreach(string folder in PreviousFolders)
            {
                string previous=Path.Combine(parent,folder);
                if(Directory.Exists(previous)&&Path.GetFullPath(previous)!=Path.GetFullPath(current))
                    CopyMissing(previous,current);
            }
            File.WriteAllText(marker,"Legacy player data copied without replacing existing files.\n");
            GD.Print("RELAYSUNDER_DATA_IMPORT_OK");
        }
        catch(Exception error){GD.PushWarning("Could not import earlier player data: "+error.Message);}
    }

    private static void CopyMissing(string source,string destination)
    {
        foreach(string file in Directory.EnumerateFiles(source))
        {
            if((File.GetAttributes(file)&FileAttributes.ReparsePoint)!=0)continue;
            string target=Path.Combine(destination,Path.GetFileName(file));
            if(!File.Exists(target))File.Copy(file,target);
        }
        foreach(string directory in Directory.EnumerateDirectories(source))
        {
            if((File.GetAttributes(directory)&FileAttributes.ReparsePoint)!=0)continue;
            string target=Path.Combine(destination,Path.GetFileName(directory));
            Directory.CreateDirectory(target);
            CopyMissing(directory,target);
        }
    }

}
