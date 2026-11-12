// MatchParticipants.cs — 定义席位、联盟、出生点与控制器身份及其关系。
// 学习顺序：Scripts/Core/Content.cs → 当前契约 → 使用该类型的 Application 或 Simulation 调用点。
// 使用方式：先分清定义、运行态与快照；持久化字段和枚举值的改动需检查历史数据兼容。
// 阅读入口：MatchParticipants、OneAgainstComputers、Create、ParticipantLifecycle。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
using System.Collections.Generic;
using System.Linq;

namespace SignalFront;

/// <summary>大厅可选战场的稳定标识，持久化后不能随意重排。</summary>
public enum ParticipantMap { Convergence, TidalRing, FrontierExpanse, TempestCoast, MesaShelf, OrbitalFreightlands, StormbreakHarbor, FrostwatchLakes, EmeraldEstuary, CalderaCrown, SapphireLakeCities, IronwoodFrontier, GlacierSound, SunkenMegalopolis, AmberDunes, FiveRiversRepublic, BorealFederation, CoralBastions, ThunderheadHighlands, BlackwaterRefineries, VerdantCoast, AuroraPeninsula, RedMesaReservoir, CrownOfIslands, GreenheartConfluence, AshenCrossingReforged, SplitBasinReforged, TidalReachReforged, FrontierExpanseReforged, IronCorridorReforged, TempestCoastReforged, GlacierStraitReforged, CanyonPassReforged, BitumenFlatsReforged, AshfallAtollReforged, MesaShelfReforged, MireDeltaReforged, FrostSummitReforged, WillowbendValley, CinderBoulevard, FrostgatePass, EmberfallCaldera, SunwellOasis, TidewrackArchipelago, IronjawStrait, ReedmereDelta, BlackgoldYards, HexfallContinent }

/// <summary>席位控制器种类，与联盟和阵营独立。</summary>
public enum ParticipantController { LocalHuman, Computer, ExternalAgent }

// Owner IDs are dense simulation indices. Alliance, faction, colour and spawn slot are
// independent identities; never use any of them to index an owner's economy.
public sealed record ParticipantConfig(int Id, int AllianceId, ParticipantController Controller,
    Faction Faction, int ColorSlot, int SpawnSlot, OpponentDifficulty Difficulty=OpponentDifficulty.Standard)
{
    public RuleSet RuleSet { get; init; }=RuleSet.Balanced;
    public ParticipantModelConfig Model { get; init; }=new();
    /// <summary>Handicap (revision 35): percentage added to this seat's ore and derrick income, from -50 to +100.
    /// Zero is omitted from saves and lobby files, so records made before 0.13.0 are byte-identical.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public int IncomeShift { get; init; }
    // External strategy advisers may retain the ordinary computer's economy and micro.
    public bool RuleBaseline { get; init; }
    // Null preserves archived external-API sessions. Built-in Jev and Laya
    // seats use the same owner-scoped command adapter with separate drivers.
    public AgentProvider? ExternalProvider { get; init; }
}

/// <summary>定义席位、联盟、出生点与控制器身份及其关系。</summary>
public sealed class MatchParticipants
{
    public const int Maximum=6;
    public IReadOnlyList<ParticipantConfig> Players { get; }
    public bool SharedAllianceVision { get; }
    public ParticipantMap Battlefield { get; }
    public int? LocalHumanOwner { get; }

    public MatchParticipants(IEnumerable<ParticipantConfig> players, bool sharedAllianceVision=false,ParticipantMap battlefield=ParticipantMap.Convergence)
    {
        ArgumentNullException.ThrowIfNull(players);
        if(!Enum.IsDefined(battlefield))throw new ArgumentOutOfRangeException(nameof(battlefield));
        Battlefield=battlefield;
        var copy=players.ToArray();
        if(battlefield is ParticipantMap.FrontierExpanse or ParticipantMap.TempestCoast or ParticipantMap.MesaShelf&&copy.Length!=2)
            throw new ArgumentException("Authored battlefields currently support two participants.",nameof(battlefield));
        if((int)battlefield>=5&&copy.Length!=WorldAtlas.Briefs[(int)battlefield-5].Players)
            throw new ArgumentException("This battlefield requires its authored player count.",nameof(battlefield));
        if(copy.Length<2||copy.Length>Maximum)throw new ArgumentException("A match requires two to six participants.",nameof(players));
        if(copy.Any(p=>p is null))throw new ArgumentException("Participant cannot be null.",nameof(players));
        copy=copy.OrderBy(p=>p.Id).ToArray();
        if(copy.Where((p,i)=>p.Id!=i).Any())throw new ArgumentException("Owner IDs must be unique and contiguous from zero.",nameof(players));
        if(copy.Any(p=>p.RuleBaseline&&p.Controller!=ParticipantController.ExternalAgent||p.ExternalProvider!=null&&(p.Controller!=ParticipantController.ExternalAgent||!Enum.IsDefined(p.ExternalProvider.Value))||p.AllianceId<0||p.ColorSlot<0||p.ColorSlot>=Maximum||p.SpawnSlot<0||p.SpawnSlot>=copy.Length||
            !Enum.IsDefined(p.Controller)||!Enum.IsDefined(p.Faction)||!Enum.IsDefined(p.Difficulty)||!Enum.IsDefined(p.RuleSet)||p.IncomeShift is < -50 or > 100||p.Model==null||!p.Model.Valid()))
            throw new ArgumentException("Invalid participant settings.",nameof(players));
        if(copy.Select(p=>p.ColorSlot).Distinct().Count()!=copy.Length||copy.Select(p=>p.SpawnSlot).Distinct().Count()!=copy.Length)
            throw new ArgumentException("Each participant needs a distinct colour and spawn slot.",nameof(players));
        if(copy.Select(p=>p.AllianceId).Distinct().Count()<2)throw new ArgumentException("A match requires opposing alliances.",nameof(players));
        if(copy.Count(p=>p.Controller==ParticipantController.LocalHuman)>1)throw new ArgumentException("Only one local human controller is supported.",nameof(players));
        Players=Array.AsReadOnly(copy);
        LocalHumanOwner=copy.FirstOrDefault(p=>p.Controller==ParticipantController.LocalHuman)?.Id;
        SharedAllianceVision=sharedAllianceVision;
    }

    public bool Contains(int owner)=>owner>=0&&owner<Players.Count;
    public bool AreAllied(int first,int second)=>Contains(first)&&Contains(second)&&Players[first].AllianceId==Players[second].AllianceId;
    public bool AreHostile(int first,int second)=>Contains(first)&&Contains(second)&&!AreAllied(first,second);
    public bool SharesVision(int viewer,int owner)=>Contains(viewer)&&Contains(owner)&&
        (viewer==owner||SharedAllianceVision&&AreAllied(viewer,owner));

    public static MatchParticipants FreeForAll(int count, bool localHuman=true)
        =>Create(count,localHuman,false);
    public static MatchParticipants OneAgainstComputers(int opponents)
    {
        if(opponents<1||opponents>=Maximum)throw new ArgumentOutOfRangeException(nameof(opponents));
        return Create(opponents+1,true,true);
    }
    private static MatchParticipants Create(int count,bool localHuman,bool alliedComputers)
    {
        if(count<2||count>Maximum)throw new ArgumentOutOfRangeException(nameof(count));
        return new(Enumerable.Range(0,count).Select(id=>new ParticipantConfig(id,alliedComputers&&id>0?1:id,
            id==0&&localHuman?ParticipantController.LocalHuman:ParticipantController.Computer,
            id%2==0?Faction.Bastion:Faction.Veil,id,id)));
    }
}

/// <summary>多参与者比赛结果的值表示。</summary>
public enum MatchOutcome { Ongoing, AllianceVictory, Draw }

// Rules state only: the simulation adapter must remove eliminated owners' assets and
// cancel production/model work. Submit ALL core losses from a tick in one batch so
// simultaneous destruction cannot award a premature victory to the first survivor.
public sealed class ParticipantLifecycle
{
    public MatchParticipants Config { get; }
    private readonly bool[] eliminated;
    public MatchOutcome Outcome { get; private set; }
    public int? WinningAlliance { get; private set; }

    public ParticipantLifecycle(MatchParticipants config)
    {
        Config=config??throw new ArgumentNullException(nameof(config));
        eliminated=new bool[config.Players.Count];
    }
    public bool IsActive(int owner)=>Config.Contains(owner)&&!eliminated[owner];
    // The issuer is an authenticated owner supplied by the input adapter, never a
    // caller-supplied alliance or network peer ID. Allies do not share control.
    public bool CanControl(int issuer,int owner)=>Outcome==MatchOutcome.Ongoing&&issuer==owner&&IsActive(owner);
    public bool CanIssueLocal(int owner)=>CanControl(owner,owner)&&Config.Players[owner].Controller==ParticipantController.LocalHuman;
    public bool CanRunComputer(int owner)=>CanControl(owner,owner)&&
        (Config.Players[owner].Controller==ParticipantController.Computer||
         Config.Players[owner] is { Controller:ParticipantController.ExternalAgent, RuleBaseline:true });

    public void EliminateBatch(IEnumerable<int> owners)
    {
        ArgumentNullException.ThrowIfNull(owners);
        var batch=owners.Distinct().ToArray();
        // Validate the whole batch before changing state.
        if(batch.Any(id=>!Config.Contains(id)))throw new ArgumentOutOfRangeException(nameof(owners));
        if(Outcome!=MatchOutcome.Ongoing)return;
        foreach(var id in batch)eliminated[id]=true;
        var remaining=Config.Players.Where(p=>IsActive(p.Id)).Select(p=>p.AllianceId).Distinct().ToArray();
        if(remaining.Length==0)Outcome=MatchOutcome.Draw;
        else if(remaining.Length==1){Outcome=MatchOutcome.AllianceVictory;WinningAlliance=remaining[0];}
    }
}
