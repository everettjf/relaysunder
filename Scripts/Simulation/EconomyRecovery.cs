// EconomyRecovery.cs — 寻找可达矿藏并通过采矿、出售和交付恢复经济。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：AssignMining、SellBuilding、ReserveRecoveryFunds。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;
// 本分文件负责：寻找可达矿藏并通过采矿、出售和交付恢复经济；与同名 partial 类型共享状态。
public sealed partial class Simulation
{
    internal bool CanReachOre(Unit u,Ore ore)=>u.Position.DistanceTo(ore.Position)<1.2f||FindPath(u.Position,ore.Position).Count>0;
    public Ore? PreferredOre(Unit u)=>Ores.Where(o=>IsExplored(u.Team,o.Position)&&KnownOreAmount(u.Team,o)!=0&&InHarvestArea(u,o.Position)).OrderBy(o=>o.Position.DistanceSquaredTo(u.Position)).FirstOrDefault(o=>CanReachOre(u,o));
    public bool AssignMining(Unit u,int oreId,out string message)
    {
        var ore=Ores.FirstOrDefault(o=>o.Id==oreId);
        if(Finished||!u.Ready||u.Kind!=Kind.Harvester||ore==null||!IsExplored(u.Team,ore.Position)||KnownOreAmount(u.Team,ore)==0){message="Select a harvester and a known ore deposit.";return false;}
        if(!InHarvestArea(u,ore.Position)){message="Ore is outside this harvester's work radius.";return false;}
        if(!CanReachOre(u,ore)){message="No route to this ore deposit. Clear a path first.";return false;}
        Order(u,"harvest",ore.Id,ore.Position,"Player mining assignment",true);message="Mining assigned. Q returns AI control.";return true;
    }
    public int SalvageValue(Unit b)=>(int)(Content.Get(b.Kind).Cost*.5f*Math.Clamp(b.Hp/b.MaxHp,0,1))+b.Queue.Sum(q=>Content.Get(q.Kind).Cost);
    public bool SellBuilding(Unit b,out string message)
    {
        if(Finished||!b.Ready||!b.Building||b.Kind==Kind.Base){message="Select a completed non-core building to salvage.";return false;}
        int refund=SalvageValue(b);Teams[b.Team].Credits+=refund;b.Queue.Clear();b.Hp=0;InvalidateStructureCells();message=$"Structure salvaged: ${refund}. Production stopped.";return true;
    }
    private bool PotentialMiningIncome(int team)=>Ores.Any(ore=>!IsExplored(team,ore.Position)||KnownOreAmount(team,ore)!=0);
    private bool NeedsOreDelivery(int team)=>Units.Any(u=>u.Team==team&&u.Alive&&u.Kind==Kind.Harvester&&u.Cargo>0);
    private bool ReserveRecoveryFunds(int team)
    {
        bool refinery=Units.Any(u=>u.Alive&&u.Team==team&&u.Kind==Kind.Refinery);
        bool miner=Units.Any(u=>u.Alive&&u.Team==team&&(u.Kind==Kind.Harvester||u.Queue.Any(q=>q.Kind==Kind.Harvester)));
        bool mining=PotentialMiningIncome(team);
        int needed=(!refinery&&(mining||NeedsOreDelivery(team))?Content.Get(Kind.Refinery).Cost:0)+(!miner&&mining?Content.Get(Kind.Harvester).Cost:0);
        if(needed==0)return false;
        foreach(var b in Units.Where(u=>u.Team==team&&u.Ready&&u.Kind is Kind.Turret or Kind.Factory or Kind.Barracks or Kind.DroneBay or Kind.Sentinel or Kind.PhotonArray or Kind.Aegis).OrderByDescending(u=>SalvageValue(u)).ToArray())
        {if(Teams[team].Credits>=needed)break;SellBuilding(b,out _);}
        return true;
    }
}
