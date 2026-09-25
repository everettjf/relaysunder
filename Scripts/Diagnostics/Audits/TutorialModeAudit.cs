// TutorialModeAudit.cs — 检查教学模式与普通对局之间的切换。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：AuditTutorialModes。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;
// 本分文件负责：检查教学模式与普通对局之间的切换；与同名 partial 类型共享状态。
public partial class Main
{
    private void AuditTutorialModes()
    {
        foreach(bool rulesOnly in new[]{true,false})
        {
            models.Clear();AddModelChoice(rulesOnly?RulesOnlyModel:"audit-model-no-network");models.Select(0);
            StartTutorial();
            if(tutorial==null||sim.ComputerEnabled)throw new Exception("Tutorial initialization failed");
            var guard=sim.Units.First(u=>u.Team==0&&u.Kind==Kind.Infantry);selected.Add(guard.Id);
            UpdateTutorial();
            sim.Order(guard,"move",-1,guard.Position+Vector2.Right*2,"Player move",true);
            guard.Position+=Vector2.Right*2;UpdateTutorial();
            // Construct a completion-state fixture for the already-tested economy stages.
            foreach(var kind in new[]{Kind.PowerPlant,Kind.Refinery,Kind.Barracks,Kind.Factory})sim.Spawn(0,kind,new(5,5));
            sim.Teams[0].Earned=160;sim.Spawn(0,Kind.Infantry,new(5,8));sim.Spawn(0,Kind.Tank,new(6,8));sim.RelayOwner=0;
            for(int i=0;i<6;i++)UpdateTutorial();
            UpdateTutorialUI();
            if(tutorial.Stage!=8||!feed.Text.Contains(Factions.UnitName(Kind.Tank,sim.Teams[0].Faction)))throw new Exception("Tank tutorial does not match faction recruit name");
            for(int i=0;i<2;i++)UpdateTutorial();
            if(tutorial.Stage!=10||sim.Finished)throw new Exception("Tutorial skipped delegation stage");
            UpdateTutorialUI();
            if(rulesOnly&&!feed.Text.Contains("rules-only"))throw new Exception("Rules tutorial requests model inference");
            selected.Clear();Autonomy();UpdateTutorial();
            if(sim.Finished)throw new Exception("Tutorial completed without an armed selection");
            selected.Add(guard.Id);Hold();UpdateTutorial();
            if(sim.Finished)throw new Exception("Manual hold counted as delegated control");
            Autonomy();UpdateTutorial();
            if(rulesOnly)
            {
                if(!sim.Finished||sim.Winner!=0||pending!=null)throw new Exception("Rules tutorial did not finish without inference");
            }
            else
            {
                if(sim.Finished)throw new Exception("Hybrid tutorial accepts release without a model decision");
                guard.Source="Ollama";guard.Decisions=1;UpdateTutorial();
                if(!sim.Finished)throw new Exception("Hybrid tutorial rejected model completion state");
            }
            ShowMenu();
        }
        GD.Print("TUTORIAL_MODES_OK: rules release, selection/manual safeguards, hybrid decision gate; fixture-based");
    }
}
