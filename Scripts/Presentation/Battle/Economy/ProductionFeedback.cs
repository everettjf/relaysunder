// ProductionFeedback.cs — 显示目录生产进度与队列摘要。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：UpdateCatalogProgress、ProductionSummary。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
namespace SignalFront;
// 本分文件负责：显示目录生产进度与队列摘要；与同名 partial 类型共享状态。
public partial class Main
{
    private void UpdateCatalogProgress(Button button,float? fraction,bool waiting)
    {
        var bar=catalogProgress[button];bar.Visible=fraction.HasValue&&running&&!sim.Finished;
        if(catalogClocks.TryGetValue(button,out var clock))clock.Visible=bar.Visible;
        if(!bar.Visible)return;
        bar.Value=Mathf.Clamp(fraction!.Value,0,1);
        bar.FillColor=waiting?new Color(UiPalette.Warning):UiPalette.Accent;
        if(clock!=null){clock.Value=bar.Value;clock.Waiting=waiting;}
    }
    private string ProductionSummary(Unit? producer)
    {
        if(producer==null)return Loc.T("Select a producer to view its queue.\nRecruit buttons use an available producer.");
        if(!IsProductionBuilding(producer))return Loc.F("{0} / No recruitment\nSelect a producer to view its queue.",producer.Name);
        if(!producer.Ready)return Loc.F("{0}\nUnder construction / {1}s\nRecruitment available when complete.",producer.Name,Math.Ceiling(producer.Construction));
        string state=BattleSuspended?Loc.T("PAUSED"):producer.DisabledUntil>sim.Time?Loc.F("BLACKOUT / {0}s",Math.Ceiling(producer.DisabledUntil-sim.Time)):
            producer.Queue.Count>0&&producer.Queue[0].Remaining<=0?Loc.T("EXIT BLOCKED / clear the launch area"):
            Loc.T(sim.BuildingEfficiency(producer)<1?"LOW POWER / 35% speed":"Production active");
        if(producer.Queue.Count==0)return Loc.F("{0}\nQueue empty",producer.Name)+(producer.Kind==Kind.Refinery?Loc.T(producer.MiningRally<0?" / Auto mining":" / Ore rally set"):"")+(Loc.T("Production active")==state?"":"\n"+state);
        var job=producer.Queue[0];float efficiency=sim.BuildingEfficiency(producer);
        string time=BattleSuspended||efficiency<=0?Loc.F("{0:F1}s work",job.Remaining):job.Remaining<=0?Loc.T("Ready"):Loc.F("{0:F1}s left",job.Remaining/efficiency);
        return Loc.F("{0} / {1} queued\n{2} / {3}\n{4}",producer.Name,producer.Queue.Count,Factions.UnitName(job.Kind,producer.Faction),time,state);
    }
}
