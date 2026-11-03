// ParticipantStressAudit.cs — 运行多参与者模拟压力场景，并构造/验证原生测试复用的驻军负载。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text.Json;

namespace SignalFront;
// CPU baseline only: rendering, providers and real-time frame pacing are deliberately
// outside this fixture. Protected units preserve a sustained six-owner population.
public static class ParticipantStressAudit
{
    public static void Run(SceneTree tree)
    {
        try
        {
            if(OS.GetCmdlineUserArgs().Contains("--stress-offices"))
            {VerifyStressOffices();tree.Quit();return;}
            var results=new System.Collections.Generic.List<object>();
            // --stress-map=<atlas index> plays the fixture on that atlas map, and --stress-mixed gives each owner the
            // native audit's mixed army (40 ground, 16 air, 8 sea at capacity 64) placed on land and water nearest
            // the relay, so the headless step cost of the sea/land/air workload can be measured and compared.
            var mapArg=OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith("--stress-map="));
            int mapIndex=mapArg==null?-1:int.Parse(mapArg["--stress-map=".Length..]);
            if(mapIndex!=-1&&(mapIndex<WorldAtlas.FirstIndex||mapIndex>=Maps.All.Length))throw new Exception("Stress map must be an atlas map");
            bool mixed=OS.GetCmdlineUserArgs().Contains("--stress-mixed");
            if(mixed&&mapIndex<0)throw new Exception("Mixed stress requires an atlas map with water");
            foreach(int capacity in new[]{32,64})
            {
                int seats=mapIndex<0?6:Maps.All[mapIndex].Players;
                var config=new MatchParticipants(MatchParticipants.FreeForAll(seats,false).Players.Select(p=>p with{RuleSet=(RuleSet)(p.Id%4)}),
                    battlefield:mapIndex<0?ParticipantMap.Convergence:(ParticipantMap)(mapIndex-WorldAtlas.FirstIndex+5));
                // --stress-idle leaves the armies standing where they spawn instead of advancing on the relay: the
                // sight cache only pays for units that stand still, and --stress-no-sight-cache is its paired control.
                bool idle=OS.GetCmdlineUserArgs().Contains("--stress-idle");
                var sim=new Simulation(participants:config)
                {LinearWeaponTargetsForAudit=OS.GetCmdlineUserArgs().Contains("--stress-linear-targets"),
                 SightCacheForAudit=!OS.GetCmdlineUserArgs().Contains("--stress-no-sight-cache"),
                 // --stress-body-spacing measures the soft body spacing new matches use (OverlapAudit), on the same armies.
                 SoftBodySpacing=OS.GetCmdlineUserArgs().Contains("--stress-body-spacing")};
                // --stress-rules=<revision> runs the fixture under that participant rule revision (the plain
                // constructor leaves it at its archived default), so two revisions of a rule can be compared on
                // the same armies, orders and tick count; the result records which one was used.
                const string rulesFlag="--stress-rules";
                if(OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith(rulesFlag+"=")) is {} rulesArg)
                {
                    if(!int.TryParse(rulesArg[(rulesFlag.Length+1)..],out int revision)||revision<0||revision>32)throw new Exception(rulesFlag+" must name a participant rule revision between 0 and 32");
                    sim.ParticipantRulesRevision=revision;
                }
                sim.MutableUnits.RemoveAll(u=>!u.Building);
                Kind[] kinds={Kind.Infantry,Kind.Tank,Kind.Rocket,Kind.Artillery};
                var anchor=sim.RelayPosition;
                var ground=mapIndex<0?Array.Empty<Vector2>():(from x in Enumerable.Range(1,sim.Width-2) from y in Enumerable.Range(1,sim.Height-2)
                    let cell=new Vector2I(x,y) where sim.Terrain(cell)&&sim.ElevationAt(cell)==0
                    orderby ((Vector2)cell).DistanceSquaredTo(anchor),x,y select (Vector2)cell).Take(seats*capacity*2).ToArray();
                var water=sim.Water.OrderBy(cell=>((Vector2)cell).DistanceSquaredTo(anchor)).ThenBy(c=>c.X).ThenBy(c=>c.Y).Select(cell=>(Vector2)cell).ToArray();
                if(mapIndex>=0&&(ground.Length<seats*capacity||mixed&&water.Length<seats*8))throw new Exception("Stress fixture lacks legal ground/water capacity");
                int groundSlot=0,seaSlot=0;
                for(int owner=0;owner<seats;owner++)
                {
                    var home=sim.Base(owner).Position;
                    for(int i=0;i<capacity;i++)
                    {
                        var kind=mixed&&i>=capacity-8?Kind.Tidebreaker:mixed&&i>=capacity-24?(i%2==0?Kind.Hornet:Kind.Wisp):i<2?Kind.Harvester:kinds[i%kinds.Length];
                        bool sea=kind==Kind.Tidebreaker,air=kind is Kind.Wisp or Kind.Hornet;
                        var position=mapIndex<0?home+new Vector2(i%8-4,i/8-4):sea?water[seaSlot++]:air?anchor+new Vector2((i-(capacity-24))%4*2-3,owner*2-seats):ground[groundSlot++];
                        var unit=sim.Spawn(owner,kind,position);
                        unit.Construction=0;
                        var target=mapIndex<0?sim.RelayPosition:sea?water[(seaSlot+seats*8)%water.Length]:ground[(owner*17+capacity)%ground.Length];
                        if(unit.Kind!=Kind.Harvester&&!idle)sim.Order(unit,"advance",-1,target,"Stress fixture",false);
                    }
                }
                var ms=new double[1800];var aiMs=new double[1800];var samples=new System.Collections.Generic.List<object>();
                int minimumMobile=int.MaxValue,maximumMobile=0;
                using var process=Process.GetCurrentProcess();
                var stepPhases=new System.Collections.Generic.Dictionary<string,(double Total,double Max,int Calls)>();
                sim.StepMeasured=(phase,elapsedMs)=>{var value=stepPhases.GetValueOrDefault(phase);stepPhases[phase]=(value.Total+elapsedMs,Math.Max(value.Max,elapsedMs),value.Calls+1);};
                long allocatedBefore=GC.GetTotalAllocatedBytes();
                for(int tick=0;tick<ms.Length+120;tick++)
                {
                    foreach(var unit in sim.Units)if(unit.Alive)unit.Hp=100000000;
                    long start=Stopwatch.GetTimestamp();sim.TickHybridAi();double aiElapsed=Stopwatch.GetElapsedTime(start).TotalMilliseconds;sim.Tick(1f/30);
                    double elapsed=Stopwatch.GetElapsedTime(start).TotalMilliseconds;
                    if(tick>=120)
                    {
                        ms[tick-120]=elapsed;aiMs[tick-120]=aiElapsed;
                        int count=sim.Units.Count(u=>u.Alive&&!u.Building);minimumMobile=Math.Min(minimumMobile,count);maximumMobile=Math.Max(maximumMobile,count);
                    }
                    if(tick%300==0)
                    {
                        process.Refresh();
                        samples.Add(new{tick,gameSeconds=sim.Time,managedBytes=GC.GetTotalMemory(false),residentBytes=process.WorkingSet64,pendingPaths=sim.Units.Count(u=>sim.PathPending(u)),sim.PathSearches,sim.PathExpansions});
                    }
                    if(sim.Finished)throw new Exception("Protected stress fixture ended unexpectedly");
                }
                Array.Sort(ms);
                double Quantile(double q)=>ms[Math.Clamp((int)Math.Ceiling(q*ms.Length)-1,0,ms.Length-1)];
                var result=new{capacity,owners=seats,mapIndex,mixed,initialAir=sim.Units.Count(u=>u.Alive&&u.Airborne),initialSea=sim.Units.Count(u=>u.Alive&&u.Seaborne),
                    linearTargets=sim.LinearWeaponTargetsForAudit,idle,sightCache=sim.SightCacheForAudit,measuredTicks=ms.Length,warmupTicks=120,minimumMobile,maximumMobile,
                    meanMs=ms.Average(),meanAiMs=aiMs.Average(),meanSimulationMs=ms.Average()-aiMs.Average(),p95Ms=Quantile(.95),p99Ms=Quantile(.99),maxMs=ms[^1],over33msPercent=100.0*ms.Count(value=>value>1000.0/30)/ms.Length,
                    allocatedBytes=GC.GetTotalAllocatedBytes()-allocatedBefore,memory=samples,damage=sim.CombatDamage.Values.Sum(),
                    // Deferred-request wait distribution in simulated seconds (see SimulationPathfinding.RecordPathWait), so
                    // a budget change is judged on how long an army actually waits for routes, not only on tick cost.
                    pathWait=new{rulesRevision=sim.ParticipantRulesRevision,computations=sim.RepathComputations,samples=sim.PathWaitSamples,
                        p50Seconds=sim.PathWaitQuantile(.5),p95Seconds=sim.PathWaitQuantile(.95),p99Seconds=sim.PathWaitQuantile(.99),maxSeconds=sim.PathWaitMaxSeconds},
                    stepPhasesIncludingWarmup=stepPhases.OrderByDescending(p=>p.Value.Total).Select(p=>new{phase=p.Key,totalMs=p.Value.Total,maxMs=p.Value.Max,calls=p.Value.Calls,meanMs=p.Value.Total/p.Value.Calls}),
                    hash=sim.WorldHash()};
                results.Add(result);GD.Print(JsonSerializer.Serialize(result));
                if(minimumMobile<capacity*seats)throw new Exception("Stress fixture lost required mobile population");
            }
            Directory.CreateDirectory(".build-cache");
            File.WriteAllText(".build-cache/participant-stress-results.json",JsonSerializer.Serialize(new{scope="Headless six-owner CPU baseline; protected mixed ground armies, no models or rendering",results},new JsonSerializerOptions{WriteIndented=true}));
            GD.Print("PARTICIPANT_STRESS_OK");tree.Quit();
        }
        catch(Exception e){GD.PrintErr(e);tree.Quit(1);}
    }
    // Fixture construction only, on the game thread. It moves existing soldiers to
    // doors without creating extra army population; not a natural tactical decision.
    internal static OfficeGarrison[] SelectStressOffices(Simulation world,Vector2 anchor)
    {
        if(!world.OfficeGarrisonsEnabled)throw new ArgumentException("Office stress requires enabled office rules");
        var groups=new[]{2,4,6}.Select(capacity=>world.Offices.Where(o=>o.Plot.Capacity==capacity).OrderBy(o=>o.Plot.Id).ToArray()).ToArray();
        if(groups.Any(g=>g.Length==0))throw new ArgumentException($"Office stress map {world.MapIndex} ({world.Map.Name}) needs capacities 2/4/6");
        OfficeGarrison[]? best=null;float bestScore=float.PositiveInfinity;
        // Three independently nearest plots can straddle a river and leave one
        // building clipped offscreen. Prefer a compact projected cluster instead.
        foreach(var a in groups[0])foreach(var b in groups[1])foreach(var c in groups[2])
        {
            var pa=BattleCameraTransform.Project(a.Plot.Position,Vector2.Zero);
            var pb=BattleCameraTransform.Project(b.Plot.Position,Vector2.Zero);
            var pc=BattleCameraTransform.Project(c.Plot.Position,Vector2.Zero);
            float width=Math.Max(pa.X,Math.Max(pb.X,pc.X))-Math.Min(pa.X,Math.Min(pb.X,pc.X));
            float height=Math.Max(pa.Y,Math.Max(pb.Y,pc.Y))-Math.Min(pa.Y,Math.Min(pb.Y,pc.Y));
            var center=(a.Plot.Position+b.Plot.Position+c.Plot.Position)/3;
            float score=width*width+height*height+center.DistanceSquaredTo(anchor)*.01f;
            if(score<bestScore){bestScore=score;best=new[]{a,b,c};}
        }
        return best!;
    }
    internal static Vector2 StressOfficeAnchor(OfficeGarrison[] sites)=>
        sites.Select(o=>o.Plot.Position+((Vector2)o.Plot.Footprint-Vector2.One)*.5f).Aggregate(Vector2.Zero,(a,b)=>a+b)/sites.Length;
    internal static void StageStressOffices(Simulation world,OfficeGarrison[] sites)
    {
        float[] health={1,.55f,.2f};
        for(int i=0;i<sites.Length;i++)
        {
            var site=sites[i];int owner=i%world.Teams.Length;
            var crew=world.Units.Where(u=>u.Ready&&u.Team==owner&&u.Kind is Kind.Infantry or Kind.Rocket)
                .OrderBy(u=>u.Id).Take(site.Plot.Capacity).ToArray();
            if(crew.Length!=site.Plot.Capacity)throw new Exception("Office stress lacks existing infantry capacity");
            foreach(var soldier in crew)
            {
                soldier.Position=site.Plot.Entrance;
                soldier.Cooldown=0;
                world.Order(soldier,"hold",-1,soldier.Position,"Protected office stress",true,record:false);
                if(!site.TryEnter(soldier,world.MutableUnits))throw new Exception("Office stress crew transfer failed");
            }
            site.SetDiagnosticHealthFloor(health[i%health.Length]);
        }
        // The main army gathers near the camera center, which may leave the three
        // spaced buildings without nearby targets. Place one existing opponent at
        // each door so every garrison contributes real weapon events to the load.
        var pressureIds=new System.Collections.Generic.HashSet<int>();
        foreach(var site in sites)
        {
            var target=world.Units.Where(u=>u.Ready&&!u.Building&&!u.Airborne&&!u.Seaborne&&u.Team!=site.Owner&&!pressureIds.Contains(u.Id))
                .OrderByDescending(u=>u.Kind==Kind.Tank).ThenBy(u=>u.Id).FirstOrDefault()
                ??throw new Exception("Office stress lacks an existing ground opponent");
            pressureIds.Add(target.Id);target.Position=site.Plot.Entrance;
            world.Order(target,"hold",-1,target.Position,"Protected office stress opponent",true,record:false);
        }
        world.RefreshVision();
    }
    internal static int OfficeStressPopulation(Simulation world)=>world.Units.Count(u=>u.Alive&&!u.Building)+
        world.Offices.Sum(o=>o.Occupants.Count(u=>u.Alive));
    private static void VerifyStressOffices()
    {
        var results=new System.Collections.Generic.List<object>();
        foreach(int map in new[]{21,31})
        {
            int seats=Maps.All[map].Players;
            var config=new MatchParticipants(MatchParticipants.FreeForAll(seats,false).Players,
                battlefield:(ParticipantMap)(map-WorldAtlas.FirstIndex+5));
            var world=new Simulation(participants:config,officeGarrisons:true){ComputerEnabled=false};
            world.MutableUnits.RemoveAll(u=>!u.Building);
            for(int owner=0;owner<seats;owner++)for(int i=0;i<64;i++)
            {
                var soldier=world.Spawn(owner,Kind.Infantry,world.Base(owner).Position);
                soldier.Hp=100000000;soldier.Cooldown=1000;
            }
            var sites=SelectStressOffices(world,world.RelayPosition);StageStressOffices(world,sites);
            if(OfficeStressPopulation(world)!=seats*64||sites.Sum(o=>o.Occupants.Count)!=12)
                throw new Exception("Office fixture changed the army population");
            foreach(var site in sites)
            {
                float health=site.Health;
                if(site.ResolveDamage(site.Plot.MaximumHealth*2).Length!=0||site.Health!=health)
                    throw new Exception("Protected office lost its damage stage or crew");
            }
            world.RefreshVision();
            var fired=new System.Collections.Generic.HashSet<int>();
            for(int tick=0;tick<120;tick++)
            {
                world.Tick(1f/30);
                foreach(var shot in world.Shots)if(shot.SourceOfficeId>0)fired.Add(shot.SourceOfficeId);
            }
            if(sites.Any(o=>!fired.Contains(o.Plot.Id)||!o.Alive||o.Occupants.Count!=o.Plot.Capacity)||OfficeStressPopulation(world)!=seats*64)
                throw new Exception("Office fixture failed sustained occupancy, firing or population");
            results.Add(new{map,seats,population=OfficeStressPopulation(world),anchor=StressOfficeAnchor(sites).ToString(),
                sites=sites.Select(o=>new{id=o.Plot.Id,capacity=o.Plot.Capacity,crew=o.Occupants.Count,health=o.Health,fired=fired.Contains(o.Plot.Id)}).ToArray()});
        }
        Directory.CreateDirectory(".build-cache");
        File.WriteAllText(".build-cache/office-stress-fixture.json",JsonSerializer.Serialize(new{scope="Headless fixture validation, not rendering or performance",results},new JsonSerializerOptions{WriteIndented=true}));
        GD.Print("OFFICE_STRESS_FIXTURE_OK maps=2 capacities=2/4/6 health=100/55/20% sustained firing and army population");
    }
}
