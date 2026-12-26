// SkirmishBenchmark.cs — 运行脚本遭遇战并记录胜负和控制输入。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；--benchmark-seconds=120..1800 可截取早期对局，其他参数见 docs/DEVELOPER_FLAGS.md。
// 阅读入口：Run、PlayerCommands、DefendPlayerBase。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
namespace SignalFront;

// Reproducible adversarial play, not a human-playability or balance certification.
// Player commands spend ordinary resources and use the same build/order APIs as UI.
public static class SkirmishBenchmark
{
    // Reuse actual player inputs to measure two opponent policies. Continue both worlds
    // with local rules after the last input; the original recording is read-only.
    internal static int CompareOpening(string path)
    {
        try
        {
            var log = ReplayIO.Load(path);
            ReplayRunner.ValidateVersion(log);
            if (!log.DigestOk || log.Version != 1 || !log.HybridRuleLayer || log.InitialSnapshot == null)
                throw new ArgumentException("Expected an intact two-side skirmish recording with local rules.");
            foreach (bool territorial in new[] { false, true })
            {
                var sim = ReplayRunner.CreateWorld(log);
                if (!sim.ModernControls || !sim.ComputerEnabled || sim.Mission != null || sim.Difficulty != OpponentDifficulty.Standard)
                    throw new ArgumentException("Expected a Standard quick skirmish.");
                sim.TerritorialOpening = territorial;
                int cursor = 0;
                float? coreHit = null, firstFight = null, firstCapture = null;
                sim.ObserveDamage = (unit,attacker) =>
                {
                    if (attacker < 0 || !sim.AreHostile(unit.Team,attacker)) return;
                    firstFight ??= sim.Time;
                    if (unit.Team == 0 && unit.Kind == Kind.Base) coreHit ??= sim.Time;
                };
                while (!sim.Finished && sim.TickIndex < 30 * 1800)
                {
                    while (cursor < log.Entries.Count && log.Entries[cursor].Tick <= sim.TickIndex)
                        ReplayRunner.ApplyEntry(sim,log.Entries[cursor++]);
                    sim.TickHybridAi();
                    sim.Tick(1f/30);
                    if (sim.RelayOwner >= 0) firstCapture ??= sim.Time;
                }
                GD.Print(JsonSerializer.Serialize(new { territorial, map=sim.MapIndex, style=sim.OpponentStyle.ToString(),
                    inputs=cursor, firstFight, firstCapture, coreHit, end=sim.Time, sim.Finished, sim.Winner }));
            }
            return 0;
        }
        catch (Exception error) { GD.PrintErr(error); return 1; }
    }

    public static void Run(SceneTree tree)
    {
        try
        {
            bool modern=OS.GetCmdlineUserArgs().Contains("--modern-skirmish");
            int limit=modern?1800:900;
            var durationArg=OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith("--benchmark-seconds="));
            if(durationArg!=null&&(!int.TryParse(durationArg["--benchmark-seconds=".Length..],out limit)||limit<120||limit>1800))
                throw new ArgumentException("Benchmark duration must be between 120 and 1800 seconds.");
            bool siege=OS.GetCmdlineUserArgs().Contains("--siege-player");
            bool fortified=OS.GetCmdlineUserArgs().Contains("--fortified-player");
            bool seaRoute=OS.GetCmdlineUserArgs().Contains("--shoreline-player");
            bool landRoute=OS.GetCmdlineUserArgs().Contains("--land-route-player");
            if(seaRoute&&landRoute)throw new ArgumentException("Choose one route per match.");
            bool combined=seaRoute||landRoute||fortified||OS.GetCmdlineUserArgs().Contains("--combined-arms-player");
            float sampleInterval=OS.GetCmdlineUserArgs().Contains("--economy-trace")?30:120;
            var clearanceArg=OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith("--building-clearance="));
            float clearance=clearanceArg==null?Simulation.BuildingClearance:float.Parse(clearanceArg["--building-clearance=".Length..],System.Globalization.CultureInfo.InvariantCulture);
            if(!float.IsFinite(clearance)||clearance<2||clearance>4)throw new Exception("Diagnostic building clearance must be between 2 and 4 tiles");
            bool support=OS.GetCmdlineUserArgs().Contains("--support-player");
            bool defend=siege||OS.GetCmdlineUserArgs().Contains("--defensive-player");
            bool allDifficulties=OS.GetCmdlineUserArgs().Contains("--all-difficulties");
            var difficulties=allDifficulties?new[]{OpponentDifficulty.Relaxed,OpponentDifficulty.Standard,OpponentDifficulty.Veteran}:new[]{OpponentDifficulty.Standard};
            var maps=OS.GetCmdlineUserArgs().Contains("--focus-maps")?new[]{3,5,10}:Enumerable.Range(0,Maps.All.Length).ToArray();
            var mapArgument=OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith("--benchmark-map="));
            if(mapArgument!=null)
            {
                if(!int.TryParse(mapArgument["--benchmark-map=".Length..],out int selectedMap)||selectedMap<0||selectedMap>=Maps.All.Length)
                    throw new Exception("Benchmark map index is invalid");
                maps=new[]{selectedMap};
            }
            foreach(var difficulty in difficulties)
            foreach(int map in maps)
            foreach(var faction in new[]{Faction.Bastion,Faction.Veil})
            {
                var enemy=faction==Faction.Bastion?Faction.Veil:Faction.Bastion;
                var sim=modern?Simulation.ForSkirmish(map,faction,enemy,difficulty,Simulation.DefaultSkirmishCredits,true,RuleSet.Balanced):
                    new Simulation(map,faction,enemy){Difficulty=difficulty};
                // Diagnostic startup normally chooses grid routes. A fresh player profile chooses
                // eight-way routes; --grid-movement reproduces a player who disabled them.
                if(modern)sim.EightWayRoutes=!OS.GetCmdlineUserArgs().Contains("--grid-movement");
                sim.LegacyAirDefensePlacement=OS.GetCmdlineUserArgs().Contains("--legacy-air-defense-placement");
                sim.DiagnosticBuildingClearance=clearance;
                // Optional per-match recording: the comparison tool can then report order counts and action
                // mixes per match, not only winners and lengths. Recording only collects state, so the
                // simulation and the printed JSON stay identical with or without it.
                string? replayDirectory=OS.GetCmdlineUserArgs().FirstOrDefault(arg=>arg.StartsWith("--record-replays=",StringComparison.Ordinal))?["--record-replays=".Length..];
                string? replaySnapshot=null;var replayHashes=new System.Collections.Generic.List<(int Tick,ulong Hash)>();
                if(replayDirectory!=null)
                {
                    replaySnapshot=SaveGame.Encode(sim.Snapshot());
                    sim.Recording=true;
                }
                sim.DiagnosticRelayAssault=OS.GetCmdlineUserArgs().Contains("--relay-objective");
                var observedDefenseShots=new System.Collections.Generic.HashSet<Shot>();
                var observedNavalShots=new System.Collections.Generic.HashSet<Shot>();
                var defenseShots=new System.Collections.Generic.Dictionary<int,int>();
                var observedMissiles=new System.Collections.Generic.HashSet<Shell>();
                var observedSupports=new System.Collections.Generic.HashSet<SupportStrike>();
                var blackoutGeneratorSeconds=new float[2];
                var milestones=new System.Collections.Generic.Dictionary<string,double>();
                if(modern)sim.ObserveDamage=(unit,attacker)=>
                {
                    if(unit.Team==1&&attacker==0&&unit.Kind is Kind.Refinery or Kind.Harvester)
                        milestones.TryAdd("enemyEconomyHit",Math.Round(sim.Time,2));
                    if(unit.Kind==Kind.Base)
                    {
                        string source=attacker<0?"Environment":"Combat";
                        milestones.TryAdd($"team{unit.Team}Core{source}Hit",Math.Round(sim.Time,2));
                    }
                };
                int previousOwner=sim.RelayOwner;
                var relayChanges=new List<(int Tick,int Owner)>();
                var phaseMs=new Dictionary<string,double>();
                if(OS.GetCmdlineUserArgs().Contains("--preview-profile"))
                    sim.StepMeasured=(phase,ms)=>
                    {
                        if(!phase.StartsWith("alloc:",StringComparison.Ordinal))
                            phaseMs[phase]=phaseMs.GetValueOrDefault(phase)+ms;
                    };
                float commandAt=0,sampleAt=sampleInterval;
                int lateSamples=0,knownStructureSamples=0,missileBudgetSamples=0,missileAffordableSamples=0,baseRaidSamples=0;
                while(!sim.Finished&&sim.Time<limit)
                {
                    if(sim.Time>=commandAt)
                    {
                        if(sim.Time>=240)
                        {
                            lateSamples++;
                            if(sim.Units.Any(u=>u.Team==0&&u.Ready&&u.Building&&sim.CanSee(1,u)))knownStructureSamples++;
                            if(sim.ComputerTechnologyReserve(1)==Content.Get(Kind.Atlas).Cost+350)missileBudgetSamples++;
                            if(sim.Teams[1].Credits>=Content.Get(Kind.Atlas).Cost+350)missileAffordableSamples++;
                            if(sim.Units.Any(u=>u.Team==0&&u.Ready&&!u.Building&&u.Armed&&sim.CanSee(1,u)&&u.Position.DistanceSquaredTo(sim.Base(1).Position)<49))baseRaidSamples++;
                        }
                        if(support&&sim.Time>=150&&sim.Teams[0].Credits>=650)
                        {
                            var target=sim.Units.Where(u=>u.Team==1&&u.Ready&&u.Building&&sim.CanSee(0,u))
                                .OrderByDescending(u=>faction==Faction.Veil?u.Kind==Kind.PowerPlant:u.Kind==Kind.Base).FirstOrDefault();
                            if(target!=null)sim.CastSupport(0,target.Position,out _);
                        }
                        if(combined)CombinedArmsPlayer.Tick(sim,fortified,OS.GetCmdlineUserArgs().Contains("--threat-aware-player"),seaRoute,landRoute);else PlayerCommands(sim,defend,siege);commandAt=sim.Time+3;
                    }
                    sim.TickHybridAi();sim.Tick(1f/30);
                    foreach(var shot in sim.Shots.Where(s=>s.SourceKind==Kind.Tidebreaker))observedNavalShots.Add(shot);
                    if(replayDirectory!=null&&sim.TickIndex%30==0&&(replayHashes.Count==0||replayHashes[^1].Tick!=sim.TickIndex))
                        replayHashes.Add((sim.TickIndex,sim.WorldHash()));
                    foreach(var shot in sim.Shots.Where(s=>s.SourceKind is Kind.Sentinel or Kind.Turret))
                        if(observedDefenseShots.Add(shot))
                        {
                            var tower=sim.Units.Where(u=>u.Kind==shot.SourceKind&&u.Position==shot.From).OrderByDescending(u=>u.Id).FirstOrDefault();
                            if(tower!=null)defenseShots[tower.Id]=defenseShots.GetValueOrDefault(tower.Id)+1;
                        }
                    if(combined||modern)
                    {
                        void Mark(string key,bool reached){if(reached)milestones.TryAdd(key,Math.Round(sim.Time,2));}
                        if(sim.RelayOwner!=previousOwner)
                        {
                            previousOwner=sim.RelayOwner;
                            relayChanges.Add((sim.TickIndex,previousOwner));
                        }
                        Mark("relayContested",sim.RelayContested);
                        Mark("playerShipAtEnemyShore",sim.Units.Any(u=>u.Team==0&&u.Ready&&u.Seaborne&&
                            u.Reason==CombinedArmsPlayer.ShorelineOrder&&u.Position.DistanceSquaredTo(u.Goal)<=4));
                        Mark("playerShipFired",sim.Shots.Any(s=>s.SourceKind==Kind.Tidebreaker&&s.SourceFaction==faction));
                        Mark("playerRelay",sim.RelayOwner==0);
                        Mark("computerRelay",sim.RelayOwner==1);
                        // Keep the warning-to-impact interval observable in scripted matches. The
                        // same visible-contact filter drives the player's live sidebar cue.
                        Mark("playerVisibleHomeThreat",DefenseGuidance.Observe(sim,0)!=HomeThreat.None);
                        Mark("playerSecondRefinery",sim.Units.Count(u=>u.Team==0&&u.Ready&&u.Kind==Kind.Refinery)>=2);
                        foreach(int team in new[]{0,1})
                        {
                            Mark($"team{team}GroundAssaultAtEnemyBase",sim.Units.Any(u=>u.Team==team&&u.Ready&&!u.Building&&
                                u.Armed&&!u.Seaborne&&!u.Airborne&&u.Position.DistanceSquaredTo(sim.Base(1-team).Position)<=49));
                            Mark($"team{team}CoreDamage",sim.Base(team).Hp<sim.Base(team).MaxHp);
                            Mark($"team{team}MobileDamage",sim.Units.Any(u=>u.Team==team&&!u.Building&&u.Hp<u.MaxHp));
                            Mark($"team{team}MobileLoss",sim.Units.Any(u=>u.Team==team&&!u.Building&&!u.Alive));
                            foreach(var kind in new[]{Kind.Turret,Kind.DroneBay,Kind.Hornet,Kind.Atlas,Kind.Shipyard,Kind.Tidebreaker})
                                Mark($"team{team}{kind}",sim.Units.Any(u=>u.Team==team&&u.Ready&&u.Kind==kind));
                            Mark($"team{team}EightHornets",sim.Units.Count(u=>u.Team==team&&u.Ready&&u.Kind==Kind.Hornet)>=8);
                        }
                    }
                    foreach(var shell in sim.Shells.Where(s=>s.CruiseMissile))observedMissiles.Add(shell);
                    foreach(var strike in sim.Supports)observedSupports.Add(strike);
                    for(int team=0;team<2;team++)
                    {
                        if(sim.Units.Any(u=>u.Team==team&&u.Ready&&u.Kind==Kind.PowerPlant&&u.DisabledUntil>sim.Time))blackoutGeneratorSeconds[team]+=1f/30;
                        if(sim.Teams[team].Credits<-.01f||sim.ReservedMobileCount(team)>sim.ArmyCap)
                            throw new Exception($"Invalid economy or population in match {map}/{faction}/{difficulty}");
                    }
                    if(sim.Time>=sampleAt||sim.Finished)
                    {
                        GD.Print(JsonSerializer.Serialize(new{type="sample",difficulty=difficulty.ToString(),map=Maps.All[map].Name,faction=faction.ToString(),seconds=Math.Round(sim.Time),
                            cores=new[]{sim.Base(0).Hp,sim.Base(1).Hp},credits=sim.Teams.Select(t=>Math.Round(t.Credits)),
                            living=Enumerable.Range(0,2).Select(t=>sim.MobileCount(t)),sim.Finished,
                            computerEconomy=new{technologyReserve=sim.ComputerTechnologyReserve(1),workers=sim.CountWithQueues(1,Kind.Harvester),
                                factory=sim.Has(1,Kind.Factory),refinery=sim.Has(1,Kind.Refinery),reserved=sim.ReservedMobileCount(1),
                                atlas=sim.CountWithQueues(1,Kind.Atlas),frigates=sim.CountWithQueues(1,Kind.Tidebreaker),
                                knownStructures=sim.Units.Count(u=>u.Team==0&&u.Ready&&u.Building&&sim.CanSee(1,u)),
                                visibleBaseRaid=sim.Units.Any(u=>u.Team==0&&u.Ready&&!u.Building&&u.Armed&&sim.CanSee(1,u)&&u.Position.DistanceSquaredTo(sim.Base(1).Position)<49)}}));
                        if(phaseMs.Count>0)
                        {
                            GD.Print(JsonSerializer.Serialize(new{type="stepProfile",seconds=Math.Round(sim.Time),
                                milliseconds=phaseMs.OrderByDescending(pair=>pair.Value).Take(8).ToDictionary()}));
                            phaseMs.Clear();
                        }
                        sampleAt+=sampleInterval;
                    }
                }
                if(replayDirectory!=null)
                {
                    // The benchmark owns this directory, so it also keeps it bounded by the retention policy
                    // (200 files by default, ten default runs); everything older is pruned after the run.
                    try{ReplayStorage.Prune(replayDirectory,ReplayStorage.LoadPolicy().KeepBenchmark);}catch(Exception){}
                }
                if(replayDirectory!=null)
                {
                    try
                    {
                        var log=new ReplayLog
                        {
                            CreatedUtc=DateTime.UtcNow.ToString("O"),MapIndex=map,PlayerFaction=(int)faction,
                            EnemyFaction=(int)enemy,Difficulty=difficulty,HybridRuleLayer=true,
                            InitialSnapshot=replaySnapshot,Entries=sim.Replay.ToList(),Hashes=replayHashes,
                            MatchFinished=sim.Finished,Winner=sim.Winner,EndReason=sim.EndReason,FinalTicks=sim.TickIndex,
                        };
                        System.IO.Directory.CreateDirectory(replayDirectory);
                        string name=$"{Maps.All[map].Name.Replace(' ','-')}-{faction}-{difficulty}.json";
                        ReplayIO.Save(log,System.IO.Path.Combine(replayDirectory,name));
                    }
                    catch(Exception error){GD.PrintErr("Replay recording failed: "+error.Message);}
                }
                var snapshots=OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith("--record-snapshots="))?["--record-snapshots=".Length..];
                if(snapshots!=null)
                {
                    System.IO.Directory.CreateDirectory(snapshots);
                    System.IO.File.WriteAllText(System.IO.Path.Combine(snapshots,$"map-{map}-{faction}-{difficulty}.json"),SaveGame.Encode(sim.Snapshot()));
                }
                GD.Print(JsonSerializer.Serialize(new{type="result",modern,limit,sim.EightWayRoutes,threatAwarePlayer=OS.GetCmdlineUserArgs().Contains("--threat-aware-player"),playerPolicy=seaRoute?"shoreline":landRoute?"land-route":fortified?"fortified-combined-arms":combined?"combined-arms":siege?"siege":defend?"defensive":"baseline",difficulty=difficulty.ToString(),map=Maps.All[map].Name,faction=faction.ToString(),seconds=Math.Round(sim.Time),
                    sim.RelayOwner,oreMemory=sim.Ores.Select(o=>new{o.Id,o.Amount,known=Enumerable.Range(0,2).Select(t=>sim.KnownOreAmount(t,o))}),
                    navalShots=observedNavalShots.Count,
                    missileLaunches=Enumerable.Range(0,2).Select(team=>observedMissiles.Count(s=>s.Team==team)),
                    supportEnabled=support,supportCasts=Enumerable.Range(0,2).Select(team=>observedSupports.Count(s=>s.Team==team)),blackoutGeneratorSeconds,
                    missileObservations=new{lateSamples,knownStructureSamples,missileBudgetSamples,missileAffordableSamples,baseRaidSamples},
                    milestones,relayChanges=relayChanges.Select(e=>new{e.Tick,e.Owner}),
                    legacyAirDefensePlacement=sim.LegacyAirDefensePlacement,
                    relayObjective=sim.DiagnosticRelayAssault,
                    buildingClearance=clearance,
                    buildingLayout=sim.Units.Where(u=>u.Building).Select(u=>new{u.Id,u.Team,kind=u.Kind.ToString(),x=u.Position.X,y=u.Position.Y,u.Hp,u.Construction}),
                    airDefense=sim.Units.Where(u=>u.Kind==Kind.Sentinel).Select(u=>new{u.Id,u.Team,x=u.Position.X,y=u.Position.Y,u.Hp,shots=defenseShots.GetValueOrDefault(u.Id)}),
                    groundDefense=sim.Units.Where(u=>u.Kind==Kind.Turret).Select(u=>new{u.Id,u.Team,x=u.Position.X,y=u.Position.Y,u.Hp,shots=defenseShots.GetValueOrDefault(u.Id)}),
                    sim.Finished,winner=sim.Finished?sim.Winner:-1,sim.EndReason,
                    teams=Enumerable.Range(0,2).Select(team=>new{team,sim.Teams[team].Earned,sim.Teams[team].Spent,sim.Teams[team].Produced,
                        units=sim.Units.Where(u=>u.Team==team&&!u.Building).GroupBy(u=>u.Kind).Select(g=>new{kind=g.Key.ToString(),total=g.Count(),alive=g.Count(u=>u.Alive)}),
                        buildings=sim.Units.Where(u=>u.Team==team&&u.Ready&&u.Building).Select(u=>u.Kind.ToString()),
                        active=sim.Units.Where(u=>u.Team==team&&u.Ready&&!u.Building).Select(u=>new{u.Id,kind=u.Kind.ToString(),u.Hp,u.Action,u.Source,u.Reason,u.Target,
                            x=u.Position.X,y=u.Position.Y,goalX=u.Goal.X,goalY=u.Goal.Y,path=u.Path.Count})})}));
            }
            GD.Print($"SKIRMISH_BENCHMARK_COMPLETE: {difficulties.Length*maps.Length*2} matches across {difficulties.Length} difficulties, scripted player versus local-rule opponent, {limit}-second limit; no model or human input");
            tree.Quit();
        }
        catch(Exception error){GD.PrintErr(error);tree.Quit(1);}
    }
    internal static void PlayerCommands(Simulation sim,bool defend,bool siege)
    {
        const int team=0;
        int Count(Kind kind)=>sim.Units.Where(u=>u.Team==team&&u.Alive).Sum(u=>(u.Kind==kind?1:0)+u.Queue.Count(q=>q.Kind==kind));
        var plan=new[]{Kind.PowerPlant,Kind.Refinery,Kind.Barracks,Kind.Factory};
        Kind? need=plan.Where(k=>Count(k)==0).Select(k=>(Kind?)k).FirstOrDefault();
        if(need==null&&sim.Supply(team)<sim.Demand(team)+25&&!sim.Units.Any(u=>u.Team==team&&u.Kind==Kind.PowerPlant&&u.Alive&&!u.Ready))need=Kind.PowerPlant;
        if(need==null&&Count(Kind.Sentinel)==0&&sim.Units.Any(u=>u.Team==1&&u.Ready&&u.Airborne&&sim.CanSee(team,u)))need=Kind.Sentinel;
        if(need==null&&Count(Kind.DroneBay)==0&&
            (siege?sim.Time>=150&&Count(Kind.Factory)>0&&Count(Kind.Harvester)>=2:sim.Time>210&&sim.Teams[team].Credits>900))need=Kind.DroneBay;
        if(need!=null)
        {
            var home=sim.Base(team).Position;
            var anchor=need==Kind.Refinery?sim.Ores.Where(o=>sim.IsExplored(team,o.Position)).OrderBy(o=>o.Position.DistanceSquaredTo(home)).First().Position:
                need==Kind.Sentinel?home+new Vector2(2,0):home+new Vector2(0,2);
            var sites=from x in Enumerable.Range(0,sim.Width) from y in Enumerable.Range(0,sim.Height)
                      let p=new Vector2(x,y) orderby p.DistanceSquaredTo(anchor) select p;
            foreach(var p in sites)if(sim.Build(team,need.Value,p,out _,external:true)){need=null;break;}
        }
        int reserve=need.HasValue?Content.Get(need.Value).Cost:0;
        bool missilePlan=siege&&sim.Time>=180&&sim.Has(team,Kind.Factory)&&Count(Kind.Harvester)>=2&&Count(Kind.Atlas)==0&&
            sim.Units.Any(u=>u.Team!=team&&u.Ready&&u.Building&&sim.CanSee(team,u));
        if(missilePlan)reserve=Math.Max(reserve,Content.Get(Kind.Atlas).Cost);
        foreach(var producer in sim.Units.Where(u=>u.Team==team&&u.Ready&&u.Building&&u.Queue.Count==0)
                    .OrderBy(u=>u.Kind==Kind.Refinery?0:u.Kind==Kind.Factory?1:2).ToArray())
        {
            Kind? recruit=producer.Kind switch
            {
                Kind.Refinery when Count(Kind.Harvester)<2=>Kind.Harvester,
                Kind.Barracks when sim.ReservedMobileCount(team)<sim.ArmyCap=>Count(Kind.Rocket)<4?Kind.Rocket:Kind.Infantry,
                Kind.Factory when sim.ReservedMobileCount(team)<sim.ArmyCap=>missilePlan?Kind.Atlas:Count(Kind.Medic)<1?Kind.Medic:Count(Kind.Artillery)<2?Kind.Artillery:Kind.Tank,
                Kind.DroneBay when sim.ReservedMobileCount(team)<sim.ArmyCap=>siege&&Count(Kind.Wisp)<1?Kind.Wisp:Count(Kind.Kestrel)<1?Kind.Kestrel:Count(Kind.Hornet)<2?Kind.Hornet:null,
                _=>null
            };
            if(recruit!=null)
            {
                if(recruit!=Kind.Harvester&&sim.Teams[team].Credits<Content.Get(recruit.Value).Cost+(recruit is Kind.Atlas or Kind.Wisp?(need.HasValue?Content.Get(need.Value).Cost:0):reserve))continue;
                sim.Enqueue(team,recruit.Value,producer.Id,out _,external:true);
            }
        }
        if(defend&&DefendPlayerBase(sim))return;
        if(sim.Time<150)return;
        var waiting=sim.Units.Where(u=>u.Team==team&&u.Ready&&!u.Building&&u.Armed&&!u.Airborne&&
            (u.Source is "Pending" or "Rally"||defend&&u.Source=="Player"&&u.Action=="hold"&&u.Reason is "Player benchmark regroup" or "Player objective complete")&&u.Hp>=u.MaxHp*.6f&&u.Position.DistanceTo(sim.Base(team).Position)<7).ToArray();
        if(waiting.Length>=6)
            foreach(var unit in waiting)sim.Order(unit,"advance",-1,sim.Base(1).Position,"Player benchmark attack-move",true);
    }
    internal static bool DefendPlayerBase(Simulation sim)
    {
        const string defense="Player benchmark base defense";
        var home=sim.Base(0).Position;
        var threats=sim.Units.Where(u=>u.Team==1&&u.Ready&&!u.Building&&!u.Airborne&&!u.Seaborne&&u.Armed&&
            sim.CanSee(0,u)&&u.Position.DistanceSquaredTo(home)<=49).OrderBy(u=>u.Position.DistanceSquaredTo(home)).ToArray();
        foreach(var guard in sim.Units.Where(u=>u.Team==0&&u.Ready&&u.Reason==defense).ToArray())
            if(!threats.Any(t=>t.Id==guard.Target))sim.Order(guard,"hold",-1,guard.Position,"Player benchmark regroup",true);
        if(threats.Length==0)return false;
        var defenders=sim.Units.Where(u=>u.Team==0&&u.Ready&&u.Kind is Kind.Infantry or Kind.Rocket or Kind.Tank&&
            u.Hp>=u.MaxHp*.6f&&u.Position.DistanceSquaredTo(home)<=100).OrderBy(u=>u.Position.DistanceSquaredTo(home)).Take(8).ToArray();
        foreach(var guard in defenders)
        {
            if(guard.Reason==defense&&threats.Any(t=>t.Id==guard.Target))continue;
            var target=threats.FirstOrDefault(t=>Combat.CanTarget(guard,t)&&
                (guard.Position.DistanceTo(t.Position)<=guard.Range&&sim.ClearWeaponLine(guard,t)||sim.FindPath(guard.Position,t.Position).Count>0));
            if(target!=null)sim.Order(guard,"attack",target.Id,target.Position,defense,true);
        }
        return true;
    }

}
