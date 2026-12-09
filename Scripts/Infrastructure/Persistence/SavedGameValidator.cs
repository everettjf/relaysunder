// SavedGameValidator.cs — 校验存档集合形状、数值范围及单位和所属方交叉引用。
// 学习顺序：对应的 Core 数据契约 → 当前文件 → Application 或 Presentation 的组合调用点。
// 使用方式：在边界处理输入、异常和资源释放；调用前确认文件路径、服务地址与取消令牌的来源。
// 阅读入口：Validate、ValidateMetadata、ValidateUnits、ValidateParticipants。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.IO;
using System.Linq;

namespace SignalFront;
// Validation is independent of JSON and disk IO. Collection shape precedes cross references.
internal sealed class SavedGameValidator(SavedGame s, MapDefinition map, MatchParticipants? participants)
{
    private int ownerCount => participants?.Players.Count ?? 2;

    private bool Owner(int id) => id >= 0 && id < ownerCount;
    private static bool Fin(float n) => float.IsFinite(n);
    private bool Point(Vector2 p) => Fin(p.X) && Fin(p.Y) && Math.Abs(p.X) < Math.Max(100, map.Width + 16) && Math.Abs(p.Y) < Math.Max(100, map.Height + 16);
    private bool AirPoint(Vector2 p) => Fin(p.X) && Fin(p.Y) && p.X >= 0 && p.Y >= 0 && p.X < map.Width && p.Y < map.Height;
    /// <summary>先验证存档结构再检查引用与取值；这里不访问磁盘，也不创建实时世界。</summary>
    public static void Validate(SavedGame s)
    {
        if (!Enum.IsDefined((RuleSet)s.OpponentStyle) || s.OpponentStyle != 0 && s.Participants != null)
            throw new InvalidDataException("Invalid opponent style.");
        if (s.ParticipantRulesRevision is < 0 or > 35)
            throw new InvalidDataException("Unsupported participant rules revision.");
        if (!Enum.IsDefined(s.Difficulty))
            throw new InvalidDataException("Unsupported difficulty.");
        if (s.MapIndex < 0 || s.MapIndex >= Maps.All.Length)
            throw new InvalidDataException("Unsupported map.");
        if (s.Version is not (1 or 2 or 3 or 4 or 5 or 6 or 7 or 8 or 9 or 10))
            throw new InvalidDataException("Unsupported save version.");
        if ((s.Version < 3 || !s.ExpandedMap) && s.MapIndex >= Maps.LegacyCount)
            throw new InvalidDataException("Large maps require expanded geometry.");
        MatchParticipants? participants = null;
        if (s.Participants != null)
        {
            if (s.Version is not (5 or 6 or 7 or 8 or 9 or 10) || !s.ExpandedMap)
                throw new InvalidDataException("Participant match requires an expanded participant save.");
            try
            {
                participants = new MatchParticipants(s.Participants, s.SharedAllianceVision, s.Battlefield);
            }
            catch (ArgumentException e)
            {
                throw new InvalidDataException("Invalid participant configuration.", e);
            }
        }

        if(s.AtlasLayoutRevision is not (1 or 2 or 3)||s.Version<8&&s.AtlasLayoutRevision!=1)
            throw new InvalidDataException("Unsupported atlas layout revision for save version.");
        if (s.AdaptiveParticipantLayout && (s.Version < 7 || participants == null))
            throw new InvalidDataException("Adaptive participant layout requires version 7 and participants.");
        int ownerCount = participants?.Players.Count ?? 2;
        if (participants != null && (s.ParticipantDirectorTimes?.Length != ownerCount || s.ParticipantDirectorTimes.Any(t => !float.IsFinite(t) || t < 0)))
            throw new InvalidDataException("Invalid participant director state.");
        if (s.CustomMap != null)
        {
            s.CustomMap.ValidateStructure();
            if (s.Version != 10 || s.AtlasLayoutRevision != 3 || !s.ExpandedMap || participants == null || s.CustomMap.Definition.Players != ownerCount || s.CustomMap.Definition.Ore.Length == 0 || s.CustomMap.Definition.Relay == null)
                throw new InvalidDataException("Invalid embedded custom map.");
        }
        else if (s.Version == 10) throw new InvalidDataException("Missing embedded custom map.");
        var map = s.CustomMap?.Definition ?? (participants == null ? Maps.Get(s.MapIndex, s.Version >= 3 && s.ExpandedMap,s.AtlasLayoutRevision) : ParticipantBattlefield.Create(ownerCount, participants!.Battlefield, s.AdaptiveParticipantLayout,s.AtlasLayoutRevision));
        var validator = new SavedGameValidator(s, map, participants);
        validator.ValidateMetadata();
        validator.ValidateOffices();
        validator.ValidateUnits();
        validator.ValidateParticipants();
        validator.ValidateWorld();
        validator.ValidateEffects();
    }

    private void ValidateMetadata()
    {
        if (s.Units == null
            || s.Units.Count is < 2 or > 2048
            || s.Teams?.Length != ownerCount
            || s.Ores == null
            || s.Ores.Count > 64
            || s.Shells == null
            || s.Shells.Count > 1024
            || s.Supports == null
            || s.Supports.Count > 32
            || s.Storms == null
            || s.Storms.Count > 8
            || s.Radiation == null
            || s.Radiation.Count > 8
            || s.ChronoShifts == null
            || s.ChronoShifts.Count > 4
            || s.Fields == null
            || s.Fields.Count > 4
            || s.Rocks == null
            || s.Rocks.Count > map.Width * map.Height
            || s.Explored?.Length != ownerCount * map.Width * map.Height
            || s.Memory == null
            || s.Memory.Count > 128
            || !Fin(s.Time)
            || s.Time < 0
            || !Fin(s.DirectorAt)
            || !Fin(s.NextPlayerDefenseAt) || s.NextPlayerDefenseAt<0
            || !Fin(s.NextBaseDefenseAt) || s.NextBaseDefenseAt<0
            || !Fin(s.Gap)
            || s.Gap < .5
            || s.Gap > 5
            || s.Model == null
            || s.Model.Length > 200
            || (s.RelayOwner != -1 && !Owner(s.RelayOwner))
            || (s.RelayCapturing != -1 && !Owner(s.RelayCapturing))
            || !Fin(s.RelayProgress)
            || s.RelayProgress < 0
            || s.RelayProgress > 8)
            throw new InvalidDataException("Invalid save metadata.");
        if (s.Units.Any(u => u == null) || s.Shells.Any(s => s == null) || s.Memory.Any(m => m == null) || s.Ores.Any(o => o == null) || s.Teams.Any(e => e == null))
            throw new InvalidDataException("Missing save entries.");
        if (s.Units.Select(u => u.Id).Distinct().Count() != s.Units.Count)
            throw new InvalidDataException("Duplicate unit IDs.");
    }

    private void ValidateOffices()
    {
        if(s.Offices==null||s.OfficeEntries==null||s.OfficeAttacks==null||s.OfficeAttacks.Count>2048||s.OfficeRulesRevision is not (1 or 2 or 3 or 4 or 5 or 6 or 7 or 8 or 9 or 10 or 11 or 12 or 13 or 14)||s.OfficeEntries.Count>2048||
            !s.OfficeGarrisonsEnabled&&(s.Offices.Count!=0||s.OfficeEntries.Count!=0||s.OfficeAttacks.Count!=0)||
            s.OfficeRulesRevision<2&&s.OfficeAttacks.Count!=0||
            s.OfficeGarrisonsEnabled&&(s.Version<9||map.LayoutRevision<2))
            throw new InvalidDataException("Invalid office feature state.");
        bool memoryEnabled=s.OfficeGarrisonsEnabled&&s.OfficeRulesRevision>=3;
        if(!memoryEnabled&&s.OfficeVision!=null)
            throw new InvalidDataException("Unexpected office visibility state.");
        if(!s.OfficeGarrisonsEnabled)return;
        if(memoryEnabled)
        {
            int cells=ownerCount*map.Width*map.Height;
            if(s.OfficeVision==null||s.OfficeVision.Visible==null||s.OfficeVision.Visible.Length!=(cells+7)/8||
                !Fin(s.OfficeVision.NextRefresh)||s.OfficeVision.NextRefresh<0||s.OfficeVision.NextRefresh>s.Time+.251f)
                throw new InvalidDataException("Invalid office visibility cache.");
            for(int i=0;i<cells;i++)
                if((s.OfficeVision.Visible[i>>3]&(1<<(i&7)))!=0&&!s.Explored[i])
                    throw new InvalidDataException("Visible office-world cell was not explored.");
            if(cells%8!=0&&(s.OfficeVision.Visible[^1]>>cells%8)!=0)
                throw new InvalidDataException("Invalid office visibility padding.");
        }
        var plots=OfficePlot.FromMap(map).ToDictionary(p=>p.Id);
        if(s.Offices.Count!=plots.Count||s.Offices.Any(o=>o==null)||s.Offices.Select(o=>o.Id).Distinct().Count()!=plots.Count)
            throw new InvalidDataException("Invalid office roster.");
        foreach(var office in s.Offices)
        {
            if(!plots.TryGetValue(office.Id,out var plot)||!Fin(office.Health)||office.Health<0||office.Health>plot.MaximumHealth||
                office.Occupants==null||office.Occupants.Count>plot.Capacity||office.Health==0&&office.Occupants.Count>0||
                office.Occupants.Any(u=>u==null||!u.Alive||!Owner(u.Team)||u.Kind is not (Kind.Infantry or Kind.Rocket)||
                    u.Passengers==null||u.Passengers.Count>0)||office.Occupants.Select(u=>u.Team).Distinct().Count()>1)
                throw new InvalidDataException("Invalid office occupants or health.");
            bool ValidEmp(float? until)=>s.OfficeRulesRevision>=10?until is {} value&&Fin(value)&&value>=0&&value<=s.Time+10.1f:until==null;
            if(!ValidEmp(office.DisabledUntil)||office.Observations!=null&&office.Observations.Any(o=>o!=null&&!ValidEmp(o.DisabledUntil)))
                throw new InvalidDataException("Invalid office EMP expiry.");
            if(office.Occupants.Any(u=>!s.Units.Any(b=>b.Kind==Kind.Base&&b.Team==u.Team&&b.Alive)))
                throw new InvalidDataException("Eliminated owner retained office occupants.");
            if(!memoryEnabled&&office.Observations!=null||memoryEnabled&&(office.Observations==null||
                office.Observations.Count>ownerCount||office.Observations.Any(o=>o==null)))
                throw new InvalidDataException("Invalid office observation collection.");
            if(office.Observations is {} observations)
            {
                bool WasExplored(int viewer)
                {
                    bool Seen(Vector2 point)
                    {
                        var cell=Simulation.Cell(point);
                        return cell.X>=0&&cell.Y>=0&&cell.X<map.Width&&cell.Y<map.Height&&
                            s.Explored[(viewer*map.Width+cell.X)*map.Height+cell.Y];
                    }
                    if(Seen(plot.Entrance))return true;
                    for(int x=0;x<plot.Footprint.X;x++)for(int y=0;y<plot.Footprint.Y;y++)
                        if(Seen(plot.Position+new Vector2(x,y)))return true;
                    return false;
                }
                if(observations.Select(o=>o.Viewer).Distinct().Count()!=observations.Count||observations.Any(o=>
                    !Owner(o.Viewer)||!WasExplored(o.Viewer)||o.Owner < -1||o.Owner>=ownerCount||!Fin(o.Health)||o.Health<0||o.Health>plot.MaximumHealth||
                    (o.Health==0&&o.Owner!=-1)||
                    (o.Owner==-1?o.Occupants!=0:o.Owner==o.Viewer?o.Occupants<1||o.Occupants>plot.Capacity:o.Occupants!=-1)))
                    throw new InvalidDataException("Invalid remembered office state.");
            }
        }
        if(s.Units.Any(u=>u.Passengers==null||u.Passengers.Any(p=>p==null)))
            throw new InvalidDataException("Invalid transport cargo collection.");
        if(s.OfficeAttacks.Any(e=>e==null||!plots.ContainsKey(e.OfficeId)||!s.Units.Any(u=>u.Id==e.UnitId&&u.Alive&&
            (u.Kind is Kind.Tank or Kind.Infantry or Kind.Rocket||s.OfficeRulesRevision>=4&&u.Kind is Kind.Artillery or Kind.Atlas||
             s.OfficeRulesRevision>=5&&u.Kind is Kind.Hornet or Kind.Marauder or Kind.Skyhammer||
             s.OfficeRulesRevision>=6&&Content.IsShip(u.Kind)||
             s.OfficeRulesRevision>=7&&u.Kind==Kind.PrismTank||
             s.OfficeRulesRevision>=11&&u.Kind is Kind.Turret or Kind.PhotonArray)))||
            s.OfficeAttacks.Select(e=>e.UnitId).Distinct().Count()!=s.OfficeAttacks.Count||
            s.OfficeAttacks.Any(a=>s.OfficeEntries.Any(e=>e.UnitId==a.UnitId)))
            throw new InvalidDataException("Invalid office attack intent.");
        var rocks=s.Rocks.Select(Simulation.Cell).ToHashSet();
        foreach(var office in s.Offices)
        {
            var plot=plots[office.Id];var origin=Simulation.Cell(plot.Position);
            for(int y=0;y<plot.Footprint.Y;y++)for(int x=0;x<plot.Footprint.X;x++)
                if(rocks.Contains(origin+new Vector2I(x,y))!=(office.Health>0))
                    throw new InvalidDataException("Office health/collision state mismatch.");
        }
        var ids=s.Units.Select(u=>u.Id).Concat(s.Units.SelectMany(u=>u.Passengers??new()).Select(u=>u.Id))
            .Concat(s.Offices.SelectMany(o=>o.Occupants).Select(u=>u.Id)).ToArray();
        if(ids.Distinct().Count()!=ids.Length)throw new InvalidDataException("Duplicate ground/cargo/garrison unit ID.");
        if(s.OfficeEntries.Any(e=>e==null||!plots.ContainsKey(e.OfficeId)||!s.Units.Any(u=>u.Id==e.UnitId&&u.Alive&&u.Kind is Kind.Infantry or Kind.Rocket))||
            s.OfficeEntries.Select(e=>e.UnitId).Distinct().Count()!=s.OfficeEntries.Count)
            throw new InvalidDataException("Invalid pending office entry.");
    }
    private void ValidateUnits()
    {
        foreach (var u in s.Units.Concat(s.Offices.SelectMany(o=>o.Occupants)))
        {
            try
            {
                if (u.Passengers == null)
                    throw new InvalidDataException("Passengers must not be null.");
                if (u.Orders == null || u.Orders.Any(order => order == null))
                    throw new InvalidDataException("Orders must contain valid entries.");
                if (u.MiningRally != -1 && (u.Kind != Kind.Refinery || !s.Ores.Any(o => o != null && o.Id == u.MiningRally)))
                    throw new InvalidDataException("Invalid refinery ore assignment.");
                if ((u.PrismTarget < -1&&!(s.OfficeGarrisonsEnabled&&s.OfficeRulesRevision>=7&&(u.Kind==Kind.PrismTank||s.OfficeRulesRevision>=11&&u.Kind==Kind.PhotonArray)&&s.Offices.Any(o=>(long)o.Id==-(long)u.PrismTarget-1)))||u.PrismTarget>1_000_000
                    || !Fin(u.PulseUntil)
                    || u.PulseUntil < 0
                    || u.PulseSource is < -1 or > 1_000_000
                    || !Point(u.PulseCenter)
                    || u.Id < 0
                    || u.Id > 1_000_000
                    || !Owner(u.Team)
                    || !Enum.IsDefined(u.Kind)
                    || !Enum.IsDefined(u.RetreatPolicy)
                    || !Enum.IsDefined(u.Faction)
                    || !Fin(u.PassUntil)
                    || !Point(u.PassHeading)
                    || !Fin(u.LastDecisionAt)
                    || !Fin(u.DisabledUntil)
                    || !Fin(u.RetreatUntil)
                    || u.RetreatUntil < 0
                    || !Point(u.Position)
                    || !Point(u.Goal)
                    || u.FormationAnchor is {} anchor && !Point(anchor)
                    || !Fin(u.FormationWait) || u.FormationWait<0
                    || !Point(u.Rally)
                    || !Point(u.Facing)
                    || !Fin(u.Hp)
                    || !Fin(u.Cooldown)
                    || !Fin(u.Construction)
                    || !Fin(u.Deployed)
                    || !Fin(u.SignalCharge)
                    || u.SignalCharge < 0
                    || u.SignalCharge > Simulation.SignalChargeSeconds
                    || !Fin(u.PhotonCharge)
                    || u.PhotonCharge < 0
                    || u.PhotonCharge > 1
                    || !Fin(u.RepathAt)
                    || !Fin(u.LastRequest)
                    || !Fin(u.HarvestRadius)
                    || u.HarvestRadius < 0
                    || !Point(u.GuardOrigin)
                    || !Fin(u.Experience) || u.Experience < 0 || u.Experience > 10_000_000
                    || !Fin(u.AlertUntil) || u.AlertUntil<0 || !Fin(u.AlertOrigin.X) || !Fin(u.AlertOrigin.Y)
                    || (u.AlertUntil>0&&!Point(u.AlertOrigin))
                    || u.Cargo is < 0 or > 200
                    || u.AiLevel is < 0 or > 1
                    || (!Fin(u.LockUntil) && !float.IsPositiveInfinity(u.LockUntil))
                    || u.Path == null
                    || u.Path.Count > map.Width * map.Height
                    || u.Path.Any(p => !Point(p))
                    || u.Queue == null
                    || u.Queue.Count > 5
                    || u.Action == null
                    || !new[]
                {
                    "hold",
                    "move",
                    "attack",
                    "advance",
                    "repair",
                    "retreat",
                    "harvest",
                    "capture",
                    "scout",
                    "attack-ground"
                }.Contains(u.Action) || u.Reason == null || u.Reason.Length > 2000 || u.Source == null || u.Source.Length > 100)
                    throw new InvalidDataException("Invalid unit state.");
                if (u.Airborne && (!AirPoint(u.Position) || !AirPoint(u.Goal) || u.Path.Any(p => !AirPoint(p))))
                    throw new InvalidDataException("Invalid airborne position.");
                if (u.Seaborne)
                {
                    var water = map.Water;
                    bool Sea(Vector2 p) => water != null && water.Contains(Simulation.Cell(p)) && !s.Rocks.Any(r => Simulation.Cell(r) == Simulation.Cell(p));
                    if (!Sea(u.Position) || !Sea(u.Goal) || u.Path.Any(p => !Sea(p)))
                        throw new InvalidDataException("Invalid naval position.");
                }

                if (u.Action == "scout" && (u.Kind != Kind.Wisp || u.Target < 30000 || u.Target > 30004))
                    throw new InvalidDataException("Invalid scout mission.");
                if (u.ServiceBay < -1
                    || u.ServiceBay >= 0 && (!(u.Airborne
                    || u.Seaborne)
                    || !s.Units.Any(b => b.Id == u.ServiceBay && b.Kind == (u.Seaborne ? Kind.Shipyard : Kind.DroneBay) && b.Team == u.Team)))
                    throw new InvalidDataException("Invalid drone service assignment.");
                if (u.Passengers.Any(rider => rider == null || rider.Id < 0 || rider.Id > 1_000_000 || rider.Team != u.Team || !Fin(rider.Hp) || rider.Hp <= 0))
                    throw new InvalidDataException("Invalid transport cargo.");
                foreach (var q in u.Queue)
                    if (q == null || !Enum.IsDefined(q.Kind) || Content.Get(q.Kind).Producer != u.Kind || !Fin(q.Remaining))
                        throw new InvalidDataException("Invalid production queue.");
            }
            catch (InvalidDataException error)
            {
                throw new InvalidDataException($"Units[id={u.Id}]: {error.Message}", error);
            }
        }
    }

    private void ValidateParticipants()
    {
        for (int team = 0; team < ownerCount; team++)
            if (s.Units.Count(u => u.Team == team && u.Kind == Kind.Base) != 1 || (participants == null && !s.Units.Any(u => u.Team == team && u.Kind == Kind.Base && u.Alive)))
                throw new InvalidDataException("Save has no active command core.");
        if (s.ModelUsage == null
            || s.ModelUsage.Count > ownerCount
            || s.ModelUsage.Any(u => u == null
            || participants == null
            || !Owner(u.Owner)
            || u.Requests < 0
            || u.Requests > 100000
            || u.Tokens < 0
            || u.Failures < 0)
            || s.ModelUsage.Select(u => u.Owner).Distinct().Count() != s.ModelUsage.Count)
            throw new InvalidDataException("Invalid model usage state.");
        if (s.ModelStrategies == null
            || s.ModelStrategies.Count > ownerCount
            || s.ModelStrategies.Any(p => p == null
            || !Owner(p.Owner)
            || !Owner(p.Enemy)
            || !float.IsFinite(p.Until)
            || p.Until < 0
            || p.Until > s.Time + 45.1f
            || !new[] { "balanced", "armor", "siege" }.Contains(p.Production))
            || s.ModelStrategies.Select(p => p.Owner).Distinct().Count() != s.ModelStrategies.Count
            || s.ModelStrategies.Any(p => participants == null
            || !participants.AreHostile(p.Owner, p.Enemy)
            || !(participants.Players[p.Owner].Model.Roles.HasFlag(ModelRole.Strategy)
            || participants.Players[p.Owner].RuleBaseline)))
            throw new InvalidDataException("Invalid model strategy state.");
        if (participants != null)
        {
            foreach (var player in participants.Players)
            {
                if (s.Teams[player.Id] == null || s.Teams[player.Id].Faction != player.Faction)
                    throw new InvalidDataException("Participant faction does not match economy.");
                if (!s.Units.Single(u => u.Team == player.Id && u.Kind == Kind.Base).Alive && s.Units.Any(u => u.Team == player.Id && (u.Alive || u.Queue.Count > 0 || u.Passengers.Count > 0)))
                    throw new InvalidDataException("Eliminated owner retains active assets.");
            }
        }
    }

    private void ValidateWorld()
    {
        if (s.TechSites != null && (s.TechSites.Count > 16 || s.TechSites.Any(t => t == null || !Enum.IsDefined((TechKind)t.Kind) ||
            !Fin(t.X) || !Fin(t.Y) || t.Owner < -1 || t.Owner >= s.Teams.Length || t.Id < Simulation.TechSiteIdBase || t.Id >= Simulation.TechSiteIdBase + 1000) ||
            s.TechSites.Select(t => t.Id).Distinct().Count() != s.TechSites.Count))
            throw new InvalidDataException("Invalid tech sites.");
        if (s.CratesSpawned < 0 || s.NextCrateTick < 0 || s.Crates != null && (s.Crates.Count > 16 || s.Crates.Any(c => c == null || !Enum.IsDefined((CrateKind)c.Kind) ||
            !Fin(c.X) || !Fin(c.Y) || c.Id < Simulation.CrateIdBase || c.Id >= Simulation.CrateIdBase + 1000) ||
            s.Crates.Select(c => c.Id).Distinct().Count() != s.Crates.Count))
            throw new InvalidDataException("Invalid bonus crates.");
        // The record carries no map size here; restoring checks the cells against the map itself.
        static bool Cell(int x, int y) => x is >= 0 and < 1024 && y is >= 0 and < 1024;
        int maximumCount = s.CustomMap?.Definition.AuthoredBridges == null ? Simulation.MaxBridges : MapBridgeSpan.MaximumCount;
        int maximumDeckCoordinates = s.CustomMap?.Definition.AuthoredBridges == null ? 16 : MapBridgeSpan.MaximumDeckLength * 2;
        if (s.Bridges != null && (s.Bridges.Count > maximumCount || s.Bridges.Any(b => b == null || b.Deck == null || b.Deck.Length < 2 || b.Deck.Length > maximumDeckCoordinates || b.Deck.Length % 2 != 0 ||
            Enumerable.Range(0, b.Deck.Length / 2).Any(i => !Cell(b.Deck[i * 2], b.Deck[i * 2 + 1])) || !Cell(b.AX, b.AY) || !Cell(b.BX, b.BY) ||
            !Fin(b.MaxHp) || !Fin(b.Hp) || b.MaxHp <= 0 || b.Hp < 0 || b.Hp > b.MaxHp || b.Id < Simulation.BridgeIdBase || b.Id >= Simulation.BridgeIdBase + 1000) ||
            s.Bridges.Select(b => b.Id).Distinct().Count() != s.Bridges.Count))
            throw new InvalidDataException("Invalid bridges.");
        if (s.BridgeAttacks != null && (s.BridgeAttacks.Count > 512 || s.BridgeAttacks.Any(a => a == null || s.Bridges?.Any(b => b.Id == a.BridgeId) != true) ||
            s.BridgeAttacks.Select(a => a.UnitId).Distinct().Count() != s.BridgeAttacks.Count))
            throw new InvalidDataException("Invalid bridge attack orders.");
        if (s.Mission is { } mission)
        {
            var ids = mission.Definition?.Objectives?.Select(o => o?.Id).ToHashSet();
            if (mission.Definition == null || mission.Definition.Validate() != "" || mission.States == null || mission.Revealed == null || mission.Fired == null || mission.Tags == null ||
                !Fin(mission.StartedAt) || mission.States.Count != ids!.Count || mission.States.Any(e => !ids.Contains(e.Key) || e.Value is < 0 or > 2) ||
                mission.Revealed.Any(id => !ids.Contains(id)) || mission.Fired.Any(id => mission.Definition.Triggers.All(t => t.Id != id)) ||
                mission.Tags.Count > 64 || mission.Tags.Any(e => e.Key == null || e.Key.Length > 32 || e.Value == null || e.Value.Length > 200))
                throw new InvalidDataException("Invalid mission state.");
        }
        if (s.Teams.Any(e => e == null
            || e.LaneKind != null && (e.LaneKind.Length != 2 || e.LaneKind.Any(k => k != -1 && (!Enum.IsDefined((Kind)k) || !Content.Buildings.Contains((Kind)k) || Simulation.StructureLane((Kind)k) != Array.IndexOf(e.LaneKind, k))))
            || e.LaneRemaining != null && (e.LaneRemaining.Length != 2 || e.LaneRemaining.Any(r => !Fin(r) || r < 0 || r > 600))
            || !Fin(e.Credits)
            || e.Credits < 0
            || !Enum.IsDefined(e.Faction)
            || !Fin(e.SupportReadyAt)
            || !Fin(e.MissileThreatUntil)
            || e.MissileThreatUntil < 0
            || e.MissileThreatUntil > s.Time + 60.1f
            || e.DefaultAi is < 0 or > 1
            || !Fin(e.StormCharge)
            || e.StormCharge < 0
            || e.StormCharge > Simulation.StormChargeSeconds + .01f
            || !Fin(e.StormChargedAt)
            || e.StormChargedAt < -1
            || e.StormConduit < -1
            || e.StormConduit > 1_000_000
            || !Fin(e.NukeCharge)
            || e.NukeCharge < 0
            || e.NukeCharge > Simulation.NukeChargeSeconds + .01f
            || !Fin(e.NukeChargedAt)
            || e.NukeChargedAt < -1
            || e.NukeSilo < -1
            || e.NukeSilo > 1_000_000
            || !Fin(e.ChronoCharge)
            || e.ChronoCharge < 0
            || e.ChronoCharge > Simulation.ChronoChargeSeconds + .01f
            || !Fin(e.ChronoChargedAt)
            || e.ChronoChargedAt < -1
            || e.ChronoChamber < -1
            || e.ChronoChamber > 1_000_000
            || !Fin(e.FieldCharge)
            || e.FieldCharge < 0
            || e.FieldCharge > Simulation.FieldChargeSeconds + .01f
            || !Fin(e.FieldChargedAt)
            || e.FieldChargedAt < -1
            || e.FieldEmitter < -1
            || e.FieldEmitter > 1_000_000)
            || s.Ores.Any(o => o == null
            || !Point(o.Position)
            || o.Amount < 0
            || !Fin(o.FieldRadius)
            || o.FieldRadius < 0
            || o.FieldRadius > 5
            || !Enum.IsDefined(o.Grade))
            || s.Ores.Select(o => o.Id).Distinct().Count() != s.Ores.Count
            || s.Rocks.Any(p => !Point(p))
            || s.Memory.Any(m => !Owner(m.Team)
            || m.Amount < 0
            || !s.Ores.Any(o => o.Id == m.Id))
            || s.Shells.Any(s => s.SourceUnitId is < -1 or > 1_000_000
            || s.SourceFaction.HasValue && !Enum.IsDefined(s.SourceFaction.Value)
            || !Owner(s.Team)
            || !Point(s.From)
            || !Point(s.To)
            || !Fin(s.Fired)
            || !Fin(s.Impact)
            || s.Impact < s.Fired))
            throw new InvalidDataException("Invalid world state.");
    }

    private void ValidateEffects()
    {
        if (s.Version < 6 && (s.Teams.Any(t => t.Faction == Faction.Resonance) || s.Units.Any(u => u.Kind == Kind.SignalSpire) || s.Supports.Any(v => v != null && v.Superweapon)))
            throw new InvalidDataException("Resonance state requires save version 6.");
        if (s.Supports.Any(v => v == null || !Owner(v.Team) || !Enum.IsDefined(v.Faction) || (v.Superweapon && v.Faction != Faction.Resonance) || !Point(v.Target) || !Fin(v.Activates)))
            throw new InvalidDataException("Invalid support state.");
        if (s.Storms.Any(v => v == null || !Owner(v.Team) || !Point(v.Target) || !Fin(v.Activates) || !Fin(v.Ends) || v.Ends < v.Activates || v.Pulses < 0))
            throw new InvalidDataException("Invalid storm state.");
        if (s.Radiation.Any(v => v == null || !Point(v.Center) || !Fin(v.Until) || !Fin(v.NextTick)))
            throw new InvalidDataException("Invalid radiation state.");
        if (s.ChronoShifts.Any(v => v == null || !Owner(v.Team) || !Point(v.Target) || !Fin(v.Activates)))
            throw new InvalidDataException("Invalid chrono state.");
        if (s.Fields.Any(v => v == null || !Owner(v.Team) || !Point(v.Center) || !Fin(v.From) || !Fin(v.Until) || v.Until < v.From))
            throw new InvalidDataException("Invalid field state.");
        if (s.PathRequests != null && (s.PathBudget < 0
            || s.PathBudget > Simulation.MaxRepathsPerTick
            || s.PathRequests.Count > 10000
            || s.PathRequests.Any(p => p.Id < 0
            || p.X.HasValue != p.Y.HasValue)))
            throw new InvalidDataException("Invalid path planning snapshot.");
    }
}
