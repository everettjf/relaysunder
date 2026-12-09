// EmbeddedEconomyGuidance.cs — 验证经济提示是否反映当前可执行操作。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：AuditEconomyGuidance。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;

namespace SignalFront;
// 本分文件负责：验证经济提示是否反映当前可执行操作；与同名 partial 类型共享状态。
public partial class Main
{
    private void AuditEconomyGuidance()
    {
        var previous=sim;
        try
        {
            sim=new Simulation{ComputerEnabled=false};
            var power=sim.Spawn(0,Kind.PowerPlant,new(3,12));power.Construction=7;
            if(EconomyGuidance()!="POWER PLANT BUILDING / 7s")throw new Exception("Pending opening generator prompts redundant construction");
            sim.Tick(2);
            if(EconomyGuidance()!="POWER PLANT BUILDING / 5s")throw new Exception("Construction guidance does not follow actual remaining work");
            power.Construction=0;var refinery=sim.Spawn(0,Kind.Refinery,new(5,12));refinery.Construction=12;
            if(EconomyGuidance()!="REFINERY BUILDING / 12s")throw new Exception("Pending refinery prompts redundant construction");
            refinery.Hp=0;
            if(EconomyGuidance()!="NEXT: Build a refinery")throw new Exception("Destroyed construction still promises refinery completion");
            refinery.Hp=refinery.MaxHp;refinery.Construction=0;
            var barracks=sim.Spawn(0,Kind.Barracks,new(7,12));barracks.Construction=10;
            if(EconomyGuidance()!="BARRACKS BUILDING / 10s")throw new Exception("Pending barracks prompts redundant construction");
            power.DisabledUntil=sim.Time+20;var replacement=sim.Spawn(0,Kind.PowerPlant,new(3,15));replacement.Construction=8;
            if(EconomyGuidance()!="LOW POWER / plant ready in 8s")throw new Exception("Power recovery construction is omitted from low-power guidance");
            power.DisabledUntil=0;replacement.Hp=0;
            GD.Print("CONSTRUCTION_GUIDANCE_OK actual countdown, generator/refinery/barracks, destroyed work and power recovery");
            var miner=sim.Units.Single(u=>u.Team==0&&u.Kind==Kind.Harvester);miner.Hp=0;
            if(!EconomyGuidance().StartsWith("NO HARVESTER"))throw new Exception("Missing miner is advertised as a working economy");
            sim.Enqueue(0,Kind.Harvester,refinery.Id,out _);
            if(!EconomyGuidance().StartsWith("HARVESTER QUEUED"))throw new Exception("Paid replacement miner is not acknowledged");
            refinery.Queue.Clear();miner.Hp=miner.MaxHp;
            foreach(var ore in sim.Ores)ore.Amount=0;
            sim.RefreshVision();
            if(EconomyGuidance().StartsWith("MINES DEPLETED"))throw new Exception("Economic guidance reveals unobserved ore depletion");
            foreach(var ore in sim.Ores)sim.Spawn(0,Kind.Wisp,ore.Position);
            sim.RefreshVision();
            if(!EconomyGuidance().StartsWith("MINES DEPLETED"))throw new Exception("Confirmed depletion is not explained");
            miner.Hp=0;
            if(!EconomyGuidance().StartsWith("MINES DEPLETED"))throw new Exception("Exhausted economy recommends a useless replacement miner");
            miner.Hp=miner.MaxHp;miner.Cargo=80;
            if(EconomyGuidance().StartsWith("MINES DEPLETED"))throw new Exception("Deliverable cargo is ignored by economic guidance");
            foreach(var ore in sim.Ores)ore.Amount=Ore.StandardAmount;
            sim.Time=180;sim.Teams[0].Credits=1200;
            barracks.Construction=0;
            var factory=sim.Spawn(0,Kind.Factory,new(9,12));
            if(EconomyGuidance()!="FACTORY IDLE / queue combat units")throw new Exception("Affordable idle factory is not surfaced during the opening");
            sim.Enqueue(0,Kind.Tank,factory.Id,out _);
            if(EconomyGuidance()!="BARRACKS IDLE / queue infantry")throw new Exception("Busy factory hides an affordable idle barracks");
            sim.Enqueue(0,Kind.Infantry,barracks.Id,out _);
            if(EconomyGuidance()!="Economy online / recruit & defend")throw new Exception("Production reminder persists after both lines start working");
            barracks.Queue.Clear();factory.Queue.Clear();sim.Teams[0].Credits=0;
            if(EconomyGuidance().Contains("IDLE"))throw new Exception("Unaffordable recruitment is called idle production");
            sim.TerritorialOpening=true;sim.ComputerEnabled=true;
            for(int i=0;i<3;i++)sim.Spawn(0,Kind.Infantry,sim.Base(0).Position);
            if(EconomyGuidance()!="Send infantry to contest the relay")throw new Exception("Opening troops lack a midfield objective");
            sim.Time=sim.AssaultTime-60;
            if(EconomyGuidance()!="Prepare reserves / cover your core")throw new Exception("Missing reserve reminder before the main push");
            refinery.Hp=0;
            if(EconomyGuidance()!="NEXT: Build a refinery")throw new Exception("Assault reminder hides missing mining infrastructure");
            GD.Print("TERRITORIAL_GUIDANCE_OK: relay objective, reserve warning and economy priority");
            GD.Print("PRODUCTION_GUIDANCE_OK: affordable idle lines surface; queued and unaffordable lines do not");
            GD.Print("ECONOMY_GUIDANCE_OK: missing/queued harvester, fog-safe depletion and carried cargo");
        }
        finally{sim=previous;}
    }
}
