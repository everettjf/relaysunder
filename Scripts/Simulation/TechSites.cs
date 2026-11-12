// TechSites.cs — 规则 revision 26：工程师占领建筑与中立科技设施（油井、野战医院），或修满己方建筑。
// 学习顺序：Scripts/Simulation/Relay.cs → Scripts/Simulation/RuleCapabilities.cs → 当前文件。
// 使用方式：TickTechSites 在世界阶段运行：首次运行时按地图确定性地放置科技设施，之后结算工程师到达、设施收益与治疗，并驱动电脑工程师。占领沿用 capture 指令，随回放与存档保存。
// 阅读入口：PlaceTechSites、TickEngineers、TickTechSites、TickComputerEngineers、CaptureStructure。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace SignalFront;

/// <summary>中立科技设施的种类；数值随存档保存，只能追加。</summary>
public enum TechKind { OilDerrick, Hospital }
/// <summary>地图上的中立科技设施。不可摧毁，只能由工程师占领；Owner 为 -1 表示无主。</summary>
public sealed class TechSite(int id,TechKind kind,Vector2 position)
{
    public int Id=id;
    public TechKind Kind=kind;
    public Vector2 Position=position;
    public int Owner=-1;
}

// The engineer is the classic way to turn a fight: walk into an enemy factory and it is yours, walk into a
// battered refinery and it is whole again, walk into an oil derrick and it pays you. Tech sites are public map
// features like the relay - placed once from the map's own geometry, never destroyed - so no neutral player is
// needed. Everything here is deterministic and reaches replays through the ordinary recorded capture order.
public sealed partial class Simulation
{
    public const int TechSiteIdBase=21000,DerrickIncomePerSecond=3;
    public const float HospitalHealPerSecond=2,HospitalRadius=6,EngineerReach=1.75f;
    public readonly List<TechSite> TechSites=new();
    public bool TechSitesPlaced;

    public TechSite? GetTechSite(int id)=>TechSites.FirstOrDefault(site=>site.Id==id);

    private void TickTechSites()
    {
        if(!Rules.Engineers)return;
        if(!TechSitesPlaced){PlaceTechSites();TechSitesPlaced=true;}
        TickEngineers();
        TickComputerEngineers();
        if(TickIndex%30!=0)return;
        foreach(var site in TechSites)
        {
            if(site.Owner<0||site.Owner>=Teams.Length||!Base(site.Owner).Alive)continue;
            if(site.Kind==TechKind.OilDerrick){int income=(int)MathF.Round(DerrickIncomePerSecond*IncomeScale(site.Owner));Teams[site.Owner].Credits+=income;Teams[site.Owner].Earned+=income;}
            else foreach(var unit in Units.Where(u=>u.Alive&&u.Team==site.Owner&&Content.IsInfantry(u.Kind)&&u.Hp<u.MaxHp&&u.Position.DistanceTo(site.Position)<=HospitalRadius))
                unit.Hp=MathF.Min(unit.MaxHp,unit.Hp+HospitalHealPerSecond);
        }
    }

    // One derrick per player (two to four) beside the ore fields farthest from every core, so they sit between the
    // bases rather than inside one; one field hospital beside the relay. Cells are chosen in a fixed order from the
    // map, so the same map always gets the same sites.
    private void PlaceTechSites()
    {
        var cores=Units.Where(u=>u.Kind==Kind.Base).Select(u=>u.Position).ToArray();
        if(cores.Length==0)return;
        // Four derricks among five or six seats left someone without one in reach; the mirrored-site rule gives
        // every seat its own.
        int derricks=Math.Clamp(Teams.Length,2,Rules.MirroredBuildSites?6:4);
        var placed=new List<Vector2>();
        foreach(var ore in Ores.OrderByDescending(o=>cores.Min(c=>c.DistanceTo(o.Position))).ThenBy(o=>o.Id))
        {
            if(placed.Count>=derricks)break;
            if(placed.Any(p=>p.DistanceTo(ore.Position)<10))continue;
            if(TechSiteCell(ore.Position,ore.FieldRadius+1.6f,ore.FieldRadius+5,placed) is not {} cell)continue;
            placed.Add(cell);TechSites.Add(new(TechSiteIdBase+TechSites.Count,TechKind.OilDerrick,cell));
        }
        if(TechSiteCell(RelayPosition,3,7,placed) is {} hospital)
            TechSites.Add(new(TechSiteIdBase+TechSites.Count,TechKind.Hospital,hospital));
    }

    private Vector2? TechSiteCell(Vector2 center,float min,float max,List<Vector2> taken)
    {
        int reach=(int)MathF.Ceiling(max);
        var cells=new List<Vector2>();
        for(int x=-reach;x<=reach;x++)for(int y=-reach;y<=reach;y++)
        {
            var p=(Vector2)Cell(center+new Vector2(x,y));float d=p.DistanceTo(center);
            if(d<min||d>max||p.X<1||p.Y<1||p.X>=Width-1||p.Y>=Height-1)continue;
            cells.Add(p);
        }
        // Equally near cells used to be taken west first, which put every derrick on the western side of its field:
        // a few steps nearer for one seat on a mirrored map. Under the mirrored-site rule the tie goes to the cell
        // nearer the relay, which is the same choice seen from every start.
        foreach(var p in cells.Distinct().OrderBy(p=>p.DistanceSquaredTo(center))
            .ThenBy(p=>Rules.MirroredBuildSites?MathF.Round(p.DistanceSquaredTo(RelayPosition)*4):0).ThenBy(p=>p.X).ThenBy(p=>p.Y))
        {
            if(!Walkable(Cell(p))||taken.Any(t=>t.DistanceTo(p)<4)||TechSites.Any(t=>t.Position.DistanceTo(p)<4))continue;
            if(p.DistanceTo(RelayPosition)<2.5f)continue;
            if(Ores.Any(o=>p.DistanceTo(o.Position)<o.FieldRadius+1.2f))continue;
            if(Units.Any(u=>u.Building&&u.Position.DistanceTo(p)<4))continue;
            // Every neighbour must be open too, so the site never closes a one-tile passage.
            if(new[]{Vector2.Left,Vector2.Right,Vector2.Up,Vector2.Down}.Any(d=>!Walkable(Cell(p+d))))continue;
            return p;
        }
        return null;
    }

    /// <summary>Whether this team's engineer can act on the target id: a hostile non-core structure, a damaged
    /// friendly structure, or a tech site the team does not already hold.</summary>
    public bool EngineerCanTarget(int team,int target)
    {
        if(!Rules.Engineers)return false;
        if(GetBridge(target) is {} bridge)return bridge.Hp<bridge.MaxHp;
        if(target>=TechSiteIdBase&&target<TechSiteIdBase+1000)return GetTechSite(target) is {} site&&!AreAllied(site.Owner,team);
        return Get(target) is {Alive:true,Building:true} b&&(b.Team==team?b.Hp<b.MaxHp:AreHostile(team,b.Team)&&b.Kind is not (Kind.Base or Kind.Wall));
    }

    private void TickEngineers()
    {
        foreach(var engineer in Units.Where(u=>u.Alive&&u.Kind==Kind.Engineer&&u.CurrentAction==UnitAction.Capture).ToArray())
        {
            if(!EngineerCanTarget(engineer.Team,engineer.Target))
            {
                engineer.CurrentAction=UnitAction.Hold;engineer.Path.Clear();engineer.Goal=engineer.Position;
                engineer.Reason="Engineer target no longer valid";engineer.Revision++;engineer.LockUntil=0;continue;
            }
            if(GetBridge(engineer.Target) is {} bridge)
            {
                var end=BridgeEndNear(bridge,engineer.Position);
                if(engineer.Position.DistanceTo(end)>EngineerReach)continue;
                RepairBridge(bridge,engineer.Team);ConsumeEngineer(engineer);continue;
            }
            if(engineer.Target>=TechSiteIdBase&&engineer.Target<TechSiteIdBase+1000)
            {
                var site=GetTechSite(engineer.Target)!;
                if(engineer.Position.DistanceTo(site.Position)>EngineerReach)continue;
                site.Owner=engineer.Team;
                Notice=engineer.Team==LocalHumanOwner?GameText.T(site.Kind==TechKind.OilDerrick?"Oil derrick captured.":"Field hospital captured."):GameText.T("A tech site was captured.");
                ConsumeEngineer(engineer);continue;
            }
            var structure=Get(engineer.Target)!;
            if(engineer.Position.DistanceTo(structure.Position)>EngineerReach+StructureReach(structure))continue;
            if(structure.Team==engineer.Team)
            {
                structure.Hp=structure.MaxHp;
                if(engineer.Team==LocalHumanOwner)Notice=GameText.F("{0} fully repaired.",structure.Name);
            }
            else
            {
                int previous=structure.Team;
                CaptureStructure(structure,engineer.Team);
                if(engineer.Team==LocalHumanOwner)Notice=GameText.F("{0} captured.",structure.Name);
                else if(previous==LocalHumanOwner)Notice=GameText.F("Our {0} was captured.",structure.Name);
            }
            ConsumeEngineer(engineer);
        }
    }

    // A captured structure starts fresh for its new owner: its queue (already paid by the old owner) and settings
    // are dropped. Its faction design stays, as in the original.
    private void CaptureStructure(Unit structure,int team)
    {
        structure.Team=team;
        structure.Queue.Clear();structure.ProductionHeld=false;structure.RepairEnabled=false;
        structure.Rally=structure.Position+HomeForward(team)*2;structure.MiningRally=-1;
        structure.Target=-1;structure.Revision++;
    }

    // The engineer goes inside and is gone - out of the world like a passenger, not a casualty, so nothing reports
    // it destroyed.
    private void ConsumeEngineer(Unit engineer)
    {
        pendingRepathGoals.Remove(engineer.Id);retainedRouteRefresh.Remove(engineer.Id);
        officeEntries.Remove(engineer.Id);officeAttacks.Remove(engineer.Id);
        MutableUnits.Remove(engineer);
    }

    // The computer keeps one engineer in hand once it is established and sends it to the nearest tech site it
    // knows about and does not hold; it does not try to capture structures.
    private void TickComputerEngineers()
    {
        if(TickIndex%90!=45||Time<120)return;
        for(int team=0;team<Teams.Length;team++)
        {
            if(!IsComputer(team)||!Base(team).Alive)continue;
            var home=Base(team).Position;
            var targets=TechSites.Where(s=>!AreAllied(s.Owner,team)&&IsExplored(team,s.Position)).OrderBy(s=>s.Position.DistanceSquaredTo(home)).ThenBy(s=>s.Id).ToArray();
            if(targets.Length==0)continue;
            var engineers=Units.Where(u=>u.Alive&&u.Team==team&&u.Kind==Kind.Engineer).OrderBy(u=>u.Id).ToArray();
            foreach(var engineer in engineers.Where(u=>u.CurrentAction!=UnitAction.Capture))
            {
                var site=targets.OrderBy(s=>s.Position.DistanceSquaredTo(engineer.Position)).ThenBy(s=>s.Id).First();
                Order(engineer,"capture",site.Id,site.Position,"Capture tech site",false,record:false);
                engineer.Source="Rules";engineer.LockUntil=Time+90;
            }
            bool queued=Units.Any(u=>u.Team==team&&u.Alive&&u.Queue.Any(q=>q.Kind==Kind.Engineer));
            if(engineers.Length==0&&!queued&&Teams[team].Credits>=Content.Get(Kind.Engineer).Cost+500&&
               Units.FirstOrDefault(u=>u.Team==team&&u.Alive&&u.Kind==Kind.Barracks&&u.Ready) is {} barracks)
                Enqueue(team,Kind.Engineer,barracks.Id,out _);
        }
    }
}
