// RecruitmentUiAudit.cs — 验证招募按钮与生产状态。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：AuditRecruitmentStates。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;
// 本分文件负责：验证招募按钮与生产状态；与同名 partial 类型共享状态。
public partial class Main
{
    private void AuditRecruitmentStates()
    {
        var prior=sim;bool priorPaused=paused;var priorSelection=selected.ToArray();
        try
        {
            sim=new Simulation{ComputerEnabled=false};paused=false;selected.Clear();
            var button=trainButtons[Kind.Infantry];UpdateEconomyUI();
            if(!button.Disabled||!button.Text.Contains("Needs completed"))throw new Exception("Missing producer is not explained");
            var barracks=sim.Spawn(0,Kind.Barracks,new(4,12));selected.Add(barracks.Id);sim.Teams[0].Credits=0;UpdateEconomyUI();
            if(!button.Disabled||!button.Text.Contains("Need $70 more"))throw new Exception("Missing recruit credits are not explained");
            sim.Teams[0].Credits=5000;UpdateEconomyUI();
            for(int i=0;i<5;i++){button.EmitSignal(Button.SignalName.Pressed);UpdateEconomyUI();}
            if(!button.Disabled||!button.Text.Contains("Queue full")||barracks.Queue.Count!=5)throw new Exception("Full production queue state failed");
            sim.CancelProduction(barracks);UpdateEconomyUI();
            if(button.Disabled||!button.Text.Contains("Queue 4/5"))throw new Exception("Cancelled queue did not unlock recruitment");
            while(sim.ReservedMobileCount(0)<Simulation.UnitCap)sim.Spawn(0,Kind.Infantry,new(3,10));
            UpdateEconomyUI();
            if(!button.Disabled||!button.Text.Contains("cap includes queued"))throw new Exception("Reserved population is not explained");
            int queued=barracks.Queue.Count;float credits=sim.Teams[0].Credits;
            if(sim.Enqueue(0,Kind.Infantry,barracks.Id,out _)||queued!=barracks.Queue.Count||credits!=sim.Teams[0].Credits)throw new Exception("UI and production cap checks disagree");
            paused=true;UpdateEconomyUI();if(!button.Disabled||!button.Text.Contains("Paused"))throw new Exception("Paused recruitment state failed");
            GD.Print("RECRUITMENT_STATES_OK: missing producer, exact credit gap, full queue, cancellation, reserved population and pause");
        }
        finally{sim=prior;paused=priorPaused;selected.Clear();foreach(int id in priorSelection)selected.Add(id);UpdateEconomyUI();}
    }
}
