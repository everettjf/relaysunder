// EconomyGuidance.cs — 根据本方经济与生产状态生成可操作的建议。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：EconomyGuidance。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;
// 本分文件负责：根据本方经济与生产状态生成可操作的建议；与同名 partial 类型共享状态。
public partial class Main
{
    private string ConstructionLaneHint(Kind kind)
    {
        var remaining=sim.Teams[LocalOwner].LaneRemaining[Simulation.StructureLane(kind)];
        var name=Content.DisplayName(kind);
        return remaining <= 0 ? Loc.F("{0} ready: click its card to place.",name)
            : Loc.F("{0} BUILDING / {1}s",name,Math.Ceiling(remaining));
    }
    private string EconomyGuidance()
    {
        if (SidebarConstruction)
        {
            var lanes=sim.Teams[LocalOwner];
            for(int i=0;i<lanes.LaneKind.Length;i++)
                if(lanes.LaneKind[i]>=0 && lanes.LaneRemaining[i]<=0) return ConstructionLaneHint((Kind)lanes.LaneKind[i]);
            if(lanes.LaneKind[0]>=0) return ConstructionLaneHint((Kind)lanes.LaneKind[0]);
        }
        Unit? Pending(Kind kind)=>sim.Units.Where(u=>u.Team==LocalOwner&&u.Alive&&u.Kind==kind&&u.Construction>0)
            .OrderBy(u=>u.Construction).FirstOrDefault();
        string? Building(Kind kind,string name)=>Pending(kind) is { } unit?Loc.F("{0} BUILDING / {1}s",Loc.T(name),Math.Ceiling(unit.Construction)):null;
        if(sim.Efficiency(LocalOwner)<1)return Pending(Kind.PowerPlant) is { } power?Loc.F("LOW POWER / plant ready in {0}s",Math.Ceiling(power.Construction)):Loc.T("LOW POWER / production at 35%");
        if(!sim.Has(LocalOwner,Kind.PowerPlant))return Building(Kind.PowerPlant,"POWER PLANT")??Loc.T("START: Build a power plant");
        var miners=sim.Units.Where(u=>u.Team==LocalOwner&&u.Alive&&u.Kind==Kind.Harvester).ToArray();
        bool anyPossibleOre=sim.Ores.Any(o=>!ViewerExplored(o.Position)||ViewerOreAmount(o)!=0);
        if(!anyPossibleOre&&miners.All(u=>u.Cargo==0))return Loc.T("MINES DEPLETED / conserve credits");
        if(!sim.Has(LocalOwner,Kind.Refinery))return Building(Kind.Refinery,"REFINERY")??Loc.T("NEXT: Build a refinery");
        if(miners.Length==0)return Loc.T(sim.CountWithQueues(LocalOwner,Kind.Harvester)>0?"HARVESTER QUEUED / awaiting launch":"NO HARVESTER / recruit at refinery");
        if(miners.All(u=>u.Cargo==0))
        {
            bool localOre=sim.Ores.Any(o=>ViewerExplored(o.Position)&&ViewerOreAmount(o)!=0&&miners.Any(u=>sim.InHarvestArea(u,o.Position)));
            if(!localOre)return Loc.T("NO LOCAL ORE / scout and expand");
        }
        if(!sim.Has(LocalOwner,Kind.Barracks))return Building(Kind.Barracks,"BARRACKS")??Loc.T("NEXT: Build barracks");
        // The first relay fight can arrive while credits are sitting unused. Show an actionable
        // production reminder only when a ready, unblocked line can pay for two combat units;
        // low power, mining failure and missing opening buildings keep priority above it.
        bool IdleLine(Kind producerKind,Kind recruitKind)=>sim.Time>=90&&sim.Teams[LocalOwner].Credits>=Content.Get(recruitKind).Cost*2&&
            sim.Units.Any(u=>u.Team==LocalOwner&&u.Kind==producerKind&&u.Ready&&u.Queue.Count==0&&u.DisabledUntil<=sim.Time&&
                sim.RecruitmentRequirement(LocalOwner,recruitKind,u.Id)=="");
        if (sim.TerritorialOpening && sim.ComputerEnabled && tutorial == null && homeThreat == HomeThreat.None)
        {
            if (sim.Time >= sim.AssaultTime-60 && sim.Time < sim.AssaultTime)
                return Loc.T("Prepare reserves / cover your core");
            if (sim.Time >= 150 && sim.Time < 420 && sim.RelayOwner != LocalOwner &&
                sim.Units.Count(u => u.Team == LocalOwner && u.Ready && u.Kind is Kind.Infantry or Kind.Rocket) >= 3)
                return Loc.T("Send infantry to contest the relay");
        }
        if(IdleLine(Kind.Factory,Kind.Tank))return Loc.T("FACTORY IDLE / queue combat units");
        if(IdleLine(Kind.Barracks,Kind.Infantry))return Loc.T("BARRACKS IDLE / queue infantry");
        return Loc.T("Economy online / recruit & defend");
    }
}
