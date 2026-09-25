// SaveRecoveryUiAudit.cs — 验证损坏主存档后的备份恢复反馈。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：AuditSaveRecoveryUi。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.IO;
namespace SignalFront;
// 本分文件负责：验证损坏主存档后的备份恢复反馈；与同名 partial 类型共享状态。
public partial class Main
{
    private void AuditSaveRecoveryUi()
    {
        string folder=Path.Combine(Path.GetTempPath(),"ra7-save-ui-"+Guid.NewGuid().ToString("N"));
        string path=Path.Combine(folder,"quicksave.json");
        var previous=sim;string previousModel=model;
        try
        {
            var fixture=new Simulation{ComputerEnabled=false,Time=40};
            SaveGame.WriteAtomic(path,fixture.Snapshot(RulesOnlyModel,tactical,decisionInterval));
            fixture.Time=80;SaveGame.WriteAtomic(path,fixture.Snapshot(RulesOnlyModel,tactical,decisionInterval));
            File.WriteAllText(path,"{broken");
            LoadSavedGame(path);
            if(!running||!paused||sim.Time!=40||model!=RulesOnlyModel||!lastEvent.Contains("Recovered the previous quicksave backup")||!lastEvent.Contains("primary file was kept")||File.ReadAllText(path)!="{broken")
                throw new Exception("Backup recovery UI failed to restore paused game with explicit recovery notice");
            _Process(.1);
            if(sim.Time!=40||pending!=null)throw new Exception("Recovered save advanced before player resumed");
            GD.Print("SAVE_RECOVERY_UI_OK: previous save restored paused, visible fallback notice, primary preserved, no inference before resume");
        }
        finally{sim=previous;model=previousModel;paused=false;if(Directory.Exists(folder))Directory.Delete(folder,true);UpdateEconomyUI();}
    }
}
