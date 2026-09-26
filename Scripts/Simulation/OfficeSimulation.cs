// OfficeSimulation.cs — 驻军命令与自动路程筛选、到门转移、撤离及按席位保存的侦察记忆。
// 学习顺序：Core/OfficePlot.cs → OfficeGarrison.cs → 当前文件 → SnapshotMapping.cs。
// 使用方式：游戏线程执行；命令经 BattleCommands，观察经 BattleQueries；revision 3 保存视野边界，旧版不加记忆。
using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
namespace SignalFront;
public sealed partial class Simulation
{
    public bool OfficeGarrisonsEnabled {get;}
    private readonly List<OfficeGarrison> offices=new();
    private readonly Dictionary<int,int> officeEntries=new();
    // Read-only intent for the query layer. Movement can be holding at the firing
    // position while an office attack remains active; it is not the player's task.
    internal string? OfficeOrderTask(int unitId)=>officeAttacks.ContainsKey(unitId)?"Attack office":
        officeEntries.ContainsKey(unitId)?"Enter office":null;
    public IReadOnlyList<OfficeGarrison> Offices=>offices.AsReadOnly();
    private bool OfficeMemoryEnabled=>OfficeGarrisonsEnabled&&OfficeRulesRevision>=3;
    private bool OfficeWindowVisionEnabled=>OfficeGarrisonsEnabled&&OfficeRulesRevision>=13;
    private bool OfficePreciseEntryEnabled=>OfficeGarrisonsEnabled&&OfficeRulesRevision>=14;
    // Any visible part of the footprint or entrance identifies the building; its origin
    // alone is often behind a blocking facade. Only the simulation updates observations.
    private bool OfficeRevealed(OfficeGarrison office,int viewer,bool explored=false)
    {
        bool Seen(Vector2 p)=>explored?IsExplored(viewer,p):IsVisible(viewer,p);
        if(Seen(office.Plot.Entrance))return true;
        for(int x=0;x<office.Plot.Footprint.X;x++)for(int y=0;y<office.Plot.Footprint.Y;y++)
            if(Seen(office.Plot.Position+new Vector2(x,y)))return true;
        return false;
    }
    private void RememberOfficeStates()
    {
        if(!OfficeMemoryEnabled)return;
        foreach(var office in offices)for(int viewer=0;viewer<Teams.Length;viewer++)
            if(OfficeRevealed(office,viewer))office.Remember(viewer,OfficeEmpEnabled);
    }
    /// <summary>游戏线程上的只读观察；不因 UI 查询更新记忆、哈希或视野。-1 代表全图观察者。</summary>
    internal OfficeView? ObserveOffice(int viewer,int id)
    {
        if(viewer < -1||viewer>=Teams.Length)return null;
        var office=offices.FirstOrDefault(o=>o.Plot.Id==id);
        if(office==null)return null;
        bool visible=viewer==-1||OfficeRevealed(office,viewer);
        if(visible)return new(office.Plot,office.Owner,office.Health,
            viewer==-1||office.Owner==viewer||office.Owner<0?office.Occupants.Count:null,true,OfficeEmpEnabled?office.DisabledUntil:null);
        var memory=office.LastSeen(viewer);
        if(memory!=null)return new(office.Plot,memory.Owner,memory.Health,memory.Occupants<0?null:memory.Occupants,false,memory.DisabledUntil);
        return OfficeRevealed(office,viewer,explored:true)?new(office.Plot,null,null,null,false):null;
    }
    // Compact the whole visibility cache, not just office cells: it also controls the
    // next garrison shot and the observations made before the next scheduled refresh.
    private OfficeVisionSnapshot? CaptureOfficeVision()
    {
        if(!OfficeMemoryEnabled)return null;
        var bits=new byte[(Visible.Length+7)/8];int index=0;
        foreach(bool visible in Visible)
        {if(visible)bits[index>>3]|=(byte)(1<<(index&7));index++;}
        return new(){NextRefresh=visionAt,Visible=bits};
    }
    private void RestoreOfficeVision(OfficeVisionSnapshot saved)
    {
        int index=0;
        for(int owner=0;owner<Teams.Length;owner++)for(int x=0;x<Width;x++)for(int y=0;y<Height;y++)
        {Visible[owner,x,y]=(saved.Visible[index>>3]&(1<<(index&7)))!=0;index++;}
        visionAt=saved.NextRefresh;
    }
    internal int GarrisonCount(int owner)=>!OfficeGarrisonsEnabled?0:offices.Sum(o=>o.Occupants.Count(u=>u.Alive&&u.Team==owner));
    // Owner-scoped model facts: never expose another owner's crew identities or inbound orders.
    internal Unit[] OwnOfficeCrew(int owner,int officeId)=>offices.FirstOrDefault(o=>o.Plot.Id==officeId&&o.Owner==owner)?.Occupants.ToArray()??Array.Empty<Unit>();
    internal int OfficeInboundCount(int owner,int officeId)=>officeEntries.Count(e=>e.Value==officeId&&Get(e.Key)?.Team==owner);
    internal bool EnterOffice(Unit soldier,int officeId,out string message,bool autonomous=false)
    {
        message=GameText.T("Office unavailable");
        var office=offices.FirstOrDefault(o=>o.Plot.Id==officeId);
        if(Finished||!OfficeGarrisonsEnabled||office==null||!soldier.Ready||
            !Units.Contains(soldier)||!Base(soldier.Team).Alive||soldier.Kind is not (Kind.Infantry or Kind.Rocket)||
            (!OfficeMemoryEnabled&&(!office.Alive||!IsExplored(soldier.Team,office.Plot.Entrance))))return false;
        var known=OfficeMemoryEnabled?ObserveOffice(soldier.Team,officeId):null;
        if(OfficeMemoryEnabled&&(known==null||known.Health==0||known.Owner>=0&&known.Owner!=soldier.Team))return false;
        // An explored but currently hidden office accepts a movement intent; hidden ownership
        // and fullness are resolved on arrival, never disclosed by a remote command rejection.
        bool visible=OfficeMemoryEnabled?known!.Visible:IsVisible(soldier.Team,office.Plot.Entrance);
        if(visible&&office.Owner>=0&&office.Owner!=soldier.Team)return false;
        if(visible&&office.Occupants.Count>=office.Plot.Capacity){message=GameText.T("Office full");return false;}
        if(!CanMoveTo(soldier,office.Plot.Entrance)){message=GameText.T("Office entrance unreachable");return false;}
        if(soldier.Position.DistanceSquaredTo(office.Plot.Entrance)>.36f)
        {
            var route=FindPath(soldier.Position,office.Plot.Entrance);
            // The director considers offices within twelve straight-line cells. Across
            // a bay that can still mean minutes of walking and a reserved infantry slot.
            // Bound automatic assignments to twice that local radius using the real route;
            // explicit player/model orders may deliberately take any reachable detour.
            if(route.Count==0||autonomous&&PathLength(soldier.Position,route)>OfficeGuardRouteLimit)
            {message=GameText.T("Office entrance unreachable");return false;}
        }
        // Record one typed intent, not a second independently replayed movement command.
        Order(soldier,"move",-1,office.Plot.Entrance,"Enter office",!autonomous,record:false);
        if(autonomous){soldier.Source="Rules";soldier.Reason=OfficeGuardReason;}
        officeEntries[soldier.Id]=officeId;
        if(Recording&&!autonomous)Replay.Add(new(TickIndex,soldier.Id,"office-enter",officeId,0,0,"Enter office",false){Owner=soldier.Team});
        message="";return true;
    }
    // A director rebalance may release only the excess crew. The limit counts successful
    // exits, not blocked or manually controlled occupants; normal commands evacuate all.
    internal bool EvacuateOffice(int owner,int officeId,out string message,bool autonomous=false,int maximumCrew=int.MaxValue)
    {
        message=GameText.T("Office unavailable");
        var office=offices.FirstOrDefault(o=>o.Plot.Id==officeId);
        if(Finished||office==null||office.Owner!=owner||!office.Alive)return false;
        Vector2? Exit(Unit soldier)
        {
            if(maximumCrew<=0||autonomous&&!ManagedOfficeGuard(soldier))return null;
            foreach(var cell in WorldAtlas.BuildingPerimeter(Cell(office.Plot.Position),office.Plot.Footprint)
                .OrderBy(c=>((Vector2)c).DistanceSquaredTo(office.Plot.Entrance)).ThenBy(c=>c.Y).ThenBy(c=>c.X))
            {
                var p=(Vector2)cell;
                if((!autonomous||SafeOfficeExit(soldier,p))&&CanMoveTo(soldier,p)&&!Units.Any(u=>u.Alive&&!u.Airborne&&u.Position.DistanceSquaredTo(p)<.64f))
                {maximumCrew--;return p;}
            }
            return null;
        }
        if(office.Evacuate(owner,MutableUnits,Exit)==0){message=GameText.T("Office exits blocked");return false;}
        if(Recording&&!autonomous)Replay.Add(new(TickIndex,-1,"office-exit",officeId,0,0,"Evacuate office",false){Owner=owner});
        RefreshVision();message="";return true;
    }
    private void TickOfficeEntries()
    {
        bool changed=false;
        foreach(var entry in officeEntries.OrderBy(p=>p.Key).ToArray())
        {
            var soldier=Get(entry.Key);var office=offices.FirstOrDefault(o=>o.Plot.Id==entry.Value);
            if(soldier==null||!Base(soldier.Team).Alive||office==null)
            {officeEntries.Remove(entry.Key);continue;}
            if(OfficeMemoryEnabled&&!OfficeRevealed(office,soldier.Team)&&soldier.Position.DistanceSquaredTo(office.Plot.Entrance)>.36f)continue;
            if(!office.Alive||office.Occupants.Count>=office.Plot.Capacity||office.Owner>=0&&office.Owner!=soldier.Team)
            {officeEntries.Remove(entry.Key);continue;}
            if(office.TryEnter(soldier,MutableUnits))
            {officeEntries.Remove(entry.Key);officeAttacks.Remove(soldier.Id);pendingRepathGoals.Remove(soldier.Id);changed=true;}
        }
        if(changed)RefreshVision();
    }
    // Hash the complete occupant snapshot, not merely headcount/health: unloaded soldiers
    // retain control policy, faction and cooldown. Read-only serialization performs no IO.
    private static readonly System.Text.Json.JsonSerializerOptions officeHashOptions=new()
    {
        IncludeFields=true,IgnoreReadOnlyProperties=true,
        NumberHandling=System.Text.Json.Serialization.JsonNumberHandling.AllowNamedFloatingPointLiterals
    };
    private void MixOfficeState(Action<string> mix)
    {
        if(!OfficeGarrisonsEnabled)return;
        mix("office-garrison-v1");
        if(OfficeRulesRevision>=2)mix("office-combat-v2");
        if(OfficeSiegeEnabled)mix("office-siege-v4");
        if(OfficeAirEnabled)mix("office-air-v5");
        if(OfficeNavalEnabled)mix("office-naval-v6");
        if(OfficePrismEnabled)mix("office-prism-v7");
        if(OfficePowersEnabled)mix("office-powers-v8");
        if(OfficeSignalEnabled)mix("office-signal-v9");
        if(OfficeEmpEnabled)mix("office-emp-v10");
        if(OfficeDefenseEnabled)mix("office-defense-v11");
        if(OfficeComputerEnabled)mix("office-computer-v12");
        if(OfficeWindowVisionEnabled)mix("office-window-vision-v13");
        if(OfficePreciseEntryEnabled)mix("office-precise-entry-v14");
        if(CaptureOfficeVision() is {} vision)
        {
            mix("office-memory-v3");
            mix(vision.NextRefresh.ToString("R",System.Globalization.CultureInfo.InvariantCulture));
            mix(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(vision.Visible)));
        }
        foreach(var office in offices.OrderBy(o=>o.Plot.Id))
        {
            var saved=office.Capture(OfficeMemoryEnabled,OfficeEmpEnabled);
            // These request-lifetime values are intentionally rebased during ordinary restore,
            // just as they are excluded from the existing ground-unit world hash.
            foreach(var soldier in saved.Occupants){soldier.Revision=0;soldier.LastRequest=-100;}
            mix(System.Text.Json.JsonSerializer.Serialize(saved,officeHashOptions));
        }
        foreach(var entry in officeEntries.OrderBy(e=>e.Key))mix($"{entry.Key}:{entry.Value}");
        foreach(var entry in officeAttacks.OrderBy(e=>e.Key))mix($"attack:{entry.Key}:{entry.Value}");
    }
    private void ResolveOfficeEliminations()
    {
        if(!OfficeGarrisonsEnabled)return;
        foreach(var office in offices.Where(o=>o.Owner>=0&&!Base(o.Owner).Alive))office.EliminateOwner(office.Owner);
        foreach(var id in officeEntries.Keys.Where(id=>Get(id)==null||!Base(Get(id)!.Team).Alive).ToArray())officeEntries.Remove(id);
        foreach(var id in officeAttacks.Keys.Where(id=>Get(id)==null||!Base(Get(id)!.Team).Alive).ToArray())officeAttacks.Remove(id);
    }
    private void RevealOffices()
    {
        if(!OfficeGarrisonsEnabled)return;
        foreach(var office in offices.Where(o=>o.Alive&&o.Owner>=0))
        {
            if(OfficeWindowVisionEnabled)
            {
                // Occupants watch every facade. Starting at the entrance lets the office's
                // own footprint hide attackers at all other windows, even inside firing range.
                var start=Cell(office.Plot.Position);var size=office.Plot.Footprint;
                for(int x=Math.Max(0,start.X-6);x<=Math.Min(Width-1,start.X+size.X+6);x++)
                for(int y=Math.Max(0,start.Y-6);y<=Math.Min(Height-1,start.Y+size.Y+6);y++)
                {
                    if(Visible[office.Owner,x,y])continue;
                    var point=new Vector2(x,y);var window=OfficeWindow(office,point);
                    if(window.DistanceSquaredTo(point)<=36&&OfficeWeaponLine(office,window,point))
                        Visible[office.Owner,x,y]=Explored[office.Owner,x,y]=true;
                }
                continue;
            }
            var origin=office.Plot.Entrance;var center=Cell(origin);
            for(int x=Math.Max(0,center.X-6);x<=Math.Min(Width-1,center.X+6);x++)
            for(int y=Math.Max(0,center.Y-6);y<=Math.Min(Height-1,center.Y+6);y++)
                if(origin.DistanceSquaredTo(new(x,y))<=36&&ClearShot(origin,new(x,y)))
                    Visible[office.Owner,x,y]=Explored[office.Owner,x,y]=true;
        }
    }
}
