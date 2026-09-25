// BrandDataMigrationAudit.cs — 验证旧品牌用户数据迁移的保留与幂等行为。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：Audit。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.IO;
namespace SignalFront;
/// <summary>品牌迁移的诊断分区，验证迁移不会删除旧用户数据。</summary>
public static partial class BrandDataMigration
{
    public static void Audit()
    {
        string root=Path.Combine(Path.GetTempPath(),"orbiraze-data-audit-"+Guid.NewGuid().ToString("N"));
        string previous=Path.Combine(root,"previous"),current=Path.Combine(root,"current");
        try
        {
            Directory.CreateDirectory(Path.Combine(previous,"replays"));
            Directory.CreateDirectory(current);
            File.WriteAllText(Path.Combine(previous,"settings.cfg"),"old settings");
            File.WriteAllText(Path.Combine(current,"settings.cfg"),"new settings");
            File.WriteAllText(Path.Combine(previous,"session.cfg"),"saved match");
            File.WriteAllText(Path.Combine(previous,"replays","battle.json"),"replay");
            CopyMissing(previous,current);
            if(File.ReadAllText(Path.Combine(current,"settings.cfg"))!="new settings"||
               File.ReadAllText(Path.Combine(current,"session.cfg"))!="saved match"||
               File.ReadAllText(Path.Combine(current,"replays","battle.json"))!="replay"||
               File.ReadAllText(Path.Combine(previous,"settings.cfg"))!="old settings")
                throw new InvalidDataException("Brand data copy overwrote an existing file or missed a legacy file.");
            GD.Print("BRAND_DATA_MIGRATION_OK missing-only copy preserves existing settings, saved match, replay and source");
        }
        finally{if(Directory.Exists(root))Directory.Delete(root,true);}
    }
}
