// ParticipantSimulation.cs — 构造多参与者战场、出生布局与席位生命周期。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：StartForMap、Name、Create、EnemyBase。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;

namespace SignalFront;

// Radial, open ground with equal starting resource distances. Separate from the
// archived two-player map catalogue so old saves retain their authored terrain.
public static class ParticipantBattlefield
{
    public static float Radius(int count,bool adaptive=false)=>adaptive?15/Mathf.Sin(Mathf.Pi/count):23;
    public static int Size(int count,bool adaptive=false)=>adaptive?(int)MathF.Ceiling((Radius(count,true)+10)*2/8)*8:64;
    public static Vector2 Center(int count,bool adaptive=false)=>Vector2.One*(Size(count,adaptive)/2f);
    public static Vector2 Start(int count,int slot,bool adaptive=false)=>Center(count,adaptive)+Vector2.FromAngle(Mathf.Tau*slot/count+Mathf.Pi)*Radius(count,adaptive);
    public static Vector2 StartForMap(int count,int slot,ParticipantMap battlefield,bool adaptive=false)
    {
        if((int)battlefield>=5)return Create(count,battlefield,adaptive).Spawns![slot];
        if(battlefield is ParticipantMap.Convergence or ParticipantMap.TidalRing)return Start(count,slot,adaptive);
        var map=Create(count,battlefield,adaptive);
        return slot==0?map.PlayerStart!.Value:map.EnemyStart!.Value;
    }
    public static string Name(ParticipantMap battlefield)=>(int)battlefield>=5?WorldAtlas.Briefs[(int)battlefield-5].Name:battlefield switch
    {
        ParticipantMap.TidalRing=>"Tidal Ring",ParticipantMap.FrontierExpanse=>"Frontier Expanse",
        ParticipantMap.TempestCoast=>"Tempest Coast",ParticipantMap.MesaShelf=>"Mesa Shelf",_=>"Convergence"
    };
    public static MapDefinition Create(int count,ParticipantMap battlefield=ParticipantMap.Convergence,bool adaptive=false,int atlasLayoutRevision=3)
    {
        if(count<2||count>6||!Enum.IsDefined(battlefield))throw new ArgumentOutOfRangeException();
        if((int)battlefield>=5)
        {
            var authored=Maps.Get(WorldAtlas.FirstIndex+(int)battlefield-5,true,atlasLayoutRevision);
            if(count!=authored.Players)throw new ArgumentOutOfRangeException(nameof(count));
            return authored;
        }
        if(battlefield is ParticipantMap.FrontierExpanse or ParticipantMap.TempestCoast or ParticipantMap.MesaShelf)
        {
            if(count!=2)throw new ArgumentOutOfRangeException(nameof(count),"Authored battlefields support two participants.");
            return Maps.All[battlefield switch{ParticipantMap.FrontierExpanse=>3,ParticipantMap.TempestCoast=>5,_=>10}];
        }
        var starts=Enumerable.Range(0,count).Select(i=>Start(count,i,adaptive)).ToArray();
        var center=Center(count,adaptive);int size=Size(count,adaptive);float coast=Radius(count,adaptive)+6;
        var ores=starts.Select(p=>p+(p-center).Normalized()*5)
            .Concat(starts.Select(p=>center+(p-center)*.5f)).ToArray();
        if(battlefield==ParticipantMap.TidalRing)
        {
            var water=Enumerable.Range(0,size).SelectMany(x=>Enumerable.Range(0,size)
                .Where(y=>new Vector2(x,y).DistanceSquaredTo(center)>=coast*coast)
                .Select(y=>new Vector2I(x,y))).ToArray();
            return new("Tidal Ring","A shared inland battlefield surrounded by a continuous naval route.",Array.Empty<Vector2I>(),ores,
                "746d50","81795b",Water:water,Width:size,Height:size,PlayerStart:starts[0],EnemyStart:starts[1],Relay:center,Style:TerrainStyle.Coast);
        }
        return new("Convergence","Equal starting sectors around a central relay.",Array.Empty<Vector2I>(),ores,
            "594b43","615249",Width:size,Height:size,PlayerStart:starts[0],EnemyStart:starts[1],Relay:center);
    }
}

// 本分文件负责：构造多参与者战场、出生布局与席位生命周期；与同名 partial 类型共享状态。
public sealed partial class Simulation
{
    // Revisions 0/1 preserve archived behavior; revision 2 resolves near-equal core distances by spawn order.
    // Changing the revision of a world that already has units (restore, fixtures) restamps their balance era.
    internal int ParticipantRulesRevision { get=>participantRulesRevision; set { participantRulesRevision=value; ApplyBalanceEra(); } }
    private int participantRulesRevision=3;
    internal bool RadialBuildSites {get=>Participants!=null&&Rules.RadialConstruction;set=>ParticipantRulesRevision=value?Math.Max(1,ParticipantRulesRevision):0;}
    public MatchParticipants? Participants { get; }
    public int? LocalHumanOwner=>Participants==null?0:Participants.LocalHumanOwner;
    public bool AdaptiveParticipantLayout { get; }
    public ParticipantLifecycle? Lifecycle { get; }
    private readonly MapDefinition? participantMap;
    private readonly float[] directorTimes;
    public bool AreAllied(int first,int second)=>Participants?.AreAllied(first,second)??(first==second&&first>=0&&first<Teams.Length);
    public bool AreHostile(int first,int second)=>Participants?.AreHostile(first,second)??(first!=second&&first>=0&&second>=0&&first<Teams.Length&&second<Teams.Length);
    public bool IsComputer(int owner)=>ComputerEnabled&&(Lifecycle?.CanRunComputer(owner)??(owner==1&&!Finished));
    public OpponentDifficulty DifficultyFor(int owner)=>Participants?.Players[owner].Difficulty??Difficulty;
    // Public spawn locations, never hidden enemy resources or army strength.
    // Stable tie-breaks keep equal-distance choices reproducible.
    public Unit EnemyBase(int owner)
    {
        var enemies=Units.Where(u=>u.Kind==Kind.Base&&u.Alive&&AreHostile(owner,u.Team));
        if(Participants==null||!Rules.ParticipantDirector)
            return enemies.OrderBy(u=>StrategyFor(owner)?.Enemy==u.Team?0:1).ThenBy(u=>u.Position.DistanceSquaredTo(Base(owner).Position)).ThenBy(u=>u.Team).FirstOrDefault()??Base(owner);
        var candidates=enemies.ToArray();if(candidates.Length==0)return Base(owner);
        if(StrategyFor(owner) is {} strategy&&candidates.FirstOrDefault(u=>u.Team==strategy.Enemy) is {} preferred)return preferred;
        var home=Base(owner).Position;float nearest=candidates.Min(u=>u.Position.DistanceSquaredTo(home));
        int slot=Participants.Players[owner].SpawnSlot,count=Participants.Players.Count;
        // Trigonometric coordinates differ by floating-point noise even on an equilateral map.
        // Equal neighbours use clockwise spawn order, not owner ID or an accidental float ordering.
        return candidates.Where(u=>u.Position.DistanceSquaredTo(home)<=nearest+.01f)
            .OrderBy(u=>(Participants.Players[u.Team].SpawnSlot-slot+count)%count).ThenBy(u=>u.Team).First();
    }
    private bool SurrenderParticipant(int owner)
    {
        if(Lifecycle==null||Finished||!Lifecycle.IsActive(owner))return false;
        Base(owner).Hp=0;InvalidateStructureCells();
        ResolveParticipantEliminations();
        return true;
    }
    private void ResolveParticipantEliminations()
    {
        if(Lifecycle==null)return;
        var losses=Participants!.Players.Where(p=>Lifecycle.IsActive(p.Id)&&!Base(p.Id).Alive).Select(p=>p.Id).ToArray();
        if(losses.Length==0)return;
        Lifecycle.EliminateBatch(losses);
        foreach(var owner in ModelStrategies.Where(p=>losses.Contains(p.Key)||losses.Contains(p.Value.Enemy)).Select(p=>p.Key).ToArray())ModelStrategies.Remove(owner);
        foreach(var unit in Units.Where(u=>losses.Contains(u.Team)))
        {
            unit.Hp=0;unit.Revision++;unit.Queue.Clear();unit.Orders.Clear();unit.Path.Clear();unit.Passengers.Clear();
            if(unit.Building)InvalidateStructureCells();
        }
        ResolveOfficeEliminations();
        if(RadialBuildSites&&Lifecycle.Outcome==MatchOutcome.Ongoing)
        {
            // Revision 1: persistent rule missions must not remain
            // aimed at a core that has just left a multi-owner match. Preserve locks
            // and explicit player/model tasks, and leave local combat targets alone.
            var lostCores=losses.Select(owner=>Base(owner).Position).ToArray();
            foreach(var unit in Units.Where(u=>u.Ready&&IsComputer(u.Team)&&u.Source=="Rules"&&u.Action=="advance"&&
                Time>=u.LockUntil&&lostCores.Any(p=>u.Goal.DistanceSquaredTo(p)<2.25f)))
                RuleOrder(unit,"advance",EnemyBase(unit.Team).Position,"Standing mission: retarget surviving enemy core");
        }
        // Shells already in flight retain their payload and original ownership.
        // Caster-bound powers are cancelled by their ordinary missing-caster check.
        if(RelayOwner>=0&&!Participants.Players.Any(p=>Lifecycle.IsActive(p.Id)&&AreAllied(p.Id,RelayOwner)))
        {RelayOwner=-1;RelayCapturing=-1;RelayProgress=0;}
        if(Lifecycle.Outcome==MatchOutcome.Ongoing)return;
        Finished=true;
        // Multi-participant winner is a representative owner; alliance is authoritative.
        // Draw uses count, outside all valid owner indices (classic two-player uses 2).
        Winner=Lifecycle.WinningAlliance is { } alliance?
            Participants.Players.First(p=>p.AllianceId==alliance&&Lifecycle.IsActive(p.Id)).Id:Teams.Length;
        EndReason=GameText.T("Command core destroyed");
    }
}
