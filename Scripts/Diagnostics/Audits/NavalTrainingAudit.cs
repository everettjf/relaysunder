// NavalTrainingAudit.cs — 检查海军教学的进度与界面。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：AuditNavalTraining。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;
namespace SignalFront;
// 本分文件负责：检查海军教学的进度与界面；与同名 partial 类型共享状态。
public partial class Main
{
    private async Task AuditNavalTraining()
    {
        try
        {
            models.Clear();AddModelChoice("audit-model-no-network");models.Select(0);mapChoice.Select(0);factionChoice.Select(1);
            // The entry lives on the menu's advanced page, so the lookup walks the whole menu tree instead
            // of assuming a flat list; this broke silently when the home screen was reorganised.
            MenuButton("Naval drill").EmitSignal(Button.SignalName.Pressed);
            if(!navalTraining||sim.MapIndex!=2||sim.Teams[0].Faction!=Faction.Veil)throw new Exception("Naval menu entry failed");
            void Step(float seconds)
            {for(int i=0;i<(int)(seconds*30)&&!sim.Finished;i++){sim.TickHybridAi();sim.Tick(1f/30);UpdateNavalTraining();}}
            if(!sim.Build(0,Kind.Shipyard,new(1,5),out var error))throw new Exception(error);
            Step(22);
            if(navalStage!=1)throw new Exception("Shipyard stage did not complete");
            var yard=sim.Units.Single(u=>u.Team==0&&u.Kind==Kind.Shipyard);
            if(!sim.Enqueue(0,Kind.Tidebreaker,yard.Id,out error))throw new Exception(error);
            Step(30);
            if(navalStage!=2)throw new Exception("Rally movement must not complete manual sailing stage");
            var ship=sim.Get(trainingShip)!;
            sim.Order(ship,"move",-1,new(9,3),"Player training sailing",true);
            Step(65);
            if(navalStage!=4||sim.Finished)throw new Exception($"Naval combat failed: stage={navalStage}, finished={sim.Finished}, hp={ship.Hp}");
            if(ship.Hp>=ship.MaxHp)throw new Exception("Training combat did not demonstrate damage");
            float before=sim.Teams[0].Credits;
            sim.Order(ship,"move",-1,sim.SeaApproach(yard.Position,ship.Position),"Player training service return",true);
            Step(90);
            if(!sim.Finished||sim.Winner!=0||ship.Hp!=ship.MaxHp||sim.Teams[0].Credits>=before)throw new Exception("Training service or completion failed");
            sim.Finished=false;ship.Hp=ship.MaxHp-.005f;
            UpdateNavalTraining();
            if(sim.Finished)throw new Exception("Nearly full health completed training before repair finished");
            Step(1);
            if(!sim.Finished||ship.Hp!=ship.MaxHp)throw new Exception("Final fractional repair failed to complete training");
            if(pending!=null||model!=RulesOnlyModel)throw new Exception("Naval training requires a model");
            GD.Print($"NAVAL_TRAINING_OK: real build, production, manual sailing, combat damage and paid repair; time={sim.Time:F1}, credits={sim.Teams[0].Credits:F0}");
            _Process(0);
            if(!result.Visible)throw new Exception("Naval victory screen missing");
            var completedWorld=sim;
            if(!debriefSkirmish.Visible||!debriefSkirmish.Text.Contains("Tidal Reach"))throw new Exception("Naval graduation does not identify its next battlefield");
            debriefSkirmish.EmitSignal(Button.SignalName.Pressed);
            if(navalTraining||sim.MapIndex!=2||model!=RulesOnlyModel||!sim.ComputerEnabled||sim.Time!=0||sim.Teams[0].Credits!=startingFunds)
                throw new Exception("Naval graduation lost map/mode or retained training state");
            GD.Print("NAVAL_GRADUATION_OK: Tidal Reach rules-only skirmish, fresh economy and enabled opponent");
            sim=completedWorld;navalTraining=true;result.Visible=true;UpdateDebrief();
            result.GetChildren().OfType<Button>().Single(b=>b.Text=="Play again").EmitSignal(Button.SignalName.Pressed);
            if(!navalTraining||navalStage!=0||sim.Finished)throw new Exception("Naval retry opened the wrong mode");
            ShowMenu();StartMatch();
            if(navalTraining)throw new Exception("Naval mode leaked into a normal skirmish");
            GD.Print("NAVAL_TRAINING_LIFECYCLE_OK: menu entry, victory, retry and ordinary skirmish reset");
            await ToSignal(GetTree().CreateTimer(.8),SceneTreeTimer.SignalName.Timeout);
            QuitWithAudio();
        }
        catch(Exception error){GD.PrintErr(error);QuitWithAudio(1);}
    }
}
