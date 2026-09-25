// EmbeddedSaveUI.cs — 验证存档入口和保存状态展示。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：AuditSaveEntry。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.IO;

namespace SignalFront;
// 本分文件负责：验证存档入口和保存状态展示；与同名 partial 类型共享状态。
public partial class Main
{
    private void AuditSaveEntry()
    {
        string directory=Path.Combine(Path.GetTempPath(),"ra7-save-entry-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);string path=Path.Combine(directory,"quicksave.json");
        try
        {
            RefreshSaveEntry(path);
            if(!loadMenuButton.Disabled||loadMenuButton.Text!="No saved skirmish")throw new Exception("Missing-save menu state incorrect");
            var world=new Simulation(1){ComputerEnabled=false};world.Time=125;
            SaveGame.WriteAtomic(path,world.Snapshot(RulesOnlyModel,true,1));RefreshSaveEntry(path);
            if(loadMenuButton.Disabled||loadMenuButton.Text!="Continue / 02:05"||!loadMenuButton.TooltipText.Contains(Maps.All[1].Name))
                throw new Exception("Save preview does not describe the actual saved match");
            world.Time=200;SaveGame.WriteAtomic(path,world.Snapshot(RulesOnlyModel,true,1));File.WriteAllText(path,"broken");
            RefreshSaveEntry(path);
            if(loadMenuButton.Disabled||loadMenuButton.Text!="Recover backup / 02:05"||File.ReadAllText(path)!="broken")
                throw new Exception("Backup preview missing or mutated primary save");
            File.WriteAllText(path+".bak","broken");RefreshSaveEntry(path);
            if(!loadMenuButton.Disabled||loadMenuButton.Text!="Save unavailable")throw new Exception("Corrupt save advertised as resumable");
            var coastal=new Simulation(participants:new MatchParticipants(MatchParticipants.FreeForAll(6,true).Players,battlefield:ParticipantMap.TidalRing));
            SaveGame.WriteAtomic(path,coastal.Snapshot(RulesOnlyModel,true,1));RefreshSaveEntry(path);
            if(loadMenuButton.Disabled||!loadMenuButton.TooltipText.StartsWith(Loc.T("Tidal Ring")+" /"))
                throw new Exception("Participant save preview shows a classic map instead of the saved coastal map");
            GD.Print("SAVE_ENTRY_OK: absent, valid summary, backup recovery and unreadable save; temporary files only");
        }
        finally{Directory.Delete(directory,true);RefreshSaveEntry();}
    }
}
