// OverlapAudit.cs — 量化地面/海面单位车体重叠程度，比较自然对局与密集交战夹具。
// 学习顺序：Scripts/Simulation/Crowding.cs → ParticipantStressAudit.cs → 当前诊断。
// 使用方式：开发构建 --overlap-audit（无头）；--overlap-minutes=<n> 调整自然对局时长，
//           --overlap-legacy-spacing 在同一构建中关闭 SoftBodySpacing 作为对照。
// 阅读入口：Run、Measure。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace SignalFront;
// Read-only measurement on the game thread. Overlap is penetration over the sum of the two body
// radii: 0 is touching, 0.25 means the centres are a quarter closer than the bodies allow, 1 is
// coincident. Airborne units are excluded; sea and land are compared within their own layer.
public static class OverlapAudit
{
    internal sealed class Tally
    {
        public long Samples,Pairs,Over25,Over50;public double Max;
        public void Add(double p){Pairs++;if(p>.25)Over25++;if(p>.5)Over50++;Max=Math.Max(Max,p);}
        public object Report()=>new{samples=Samples,overlappingPairs=Pairs,over25PerSample=Samples==0?0:(double)Over25/Samples,
            over50PerSample=Samples==0?0:(double)Over50/Samples,max=Math.Round(Max,3)};
    }
    internal static readonly Dictionary<string,int> HarvesterSites=new();
    static bool Solid(Unit u)=>!u.Airborne&&!Content.IsInfantry(u.Kind)&&u.Kind is not (Kind.Harvester or Kind.Medic);
    static string Category(Unit a,Unit b)
    {
        static string Class(Unit u)=>Solid(u)?(u.Seaborne?"ship":"vehicle"):Content.IsInfantry(u.Kind)?"infantry":"service";
        string relation=a.Team==b.Team?"friendly":"hostile";
        var pair=new[]{Class(a),Class(b)};Array.Sort(pair,StringComparer.Ordinal);
        return $"{relation}:{pair[0]}-{pair[1]}";
    }
    internal static void Measure(Simulation sim,Dictionary<string,Tally> tallies)
    {
        var buckets=new Dictionary<Vector2I,List<Unit>>();
        foreach(var u in sim.Units)
        {
            if(!u.Alive||!u.Ready||u.Building||u.Airborne)continue;
            var key=new Vector2I((int)MathF.Floor(u.Position.X/2),(int)MathF.Floor(u.Position.Y/2));
            if(!buckets.TryGetValue(key,out var list))buckets[key]=list=new();
            list.Add(u);
        }
        foreach(var tally in tallies.Values)tally.Samples++;
        foreach(var (key,list) in buckets)
            foreach(var a in list)
                for(int y=-1;y<=1;y++)for(int x=-1;x<=1;x++)
                {
                    if(!buckets.TryGetValue(key+new Vector2I(x,y),out var other))continue;
                    foreach(var b in other)
                    {
                        if(b.Id<=a.Id||a.Seaborne!=b.Seaborne)continue;
                        float limit=Simulation.BodyRadius(a)+Simulation.BodyRadius(b);
                        float distance=a.Position.DistanceTo(b.Position);
                        if(distance>=limit)continue;
                        string category=Category(a,b);
                        if(a.Kind==Kind.Harvester&&b.Kind==Kind.Harvester&&(limit-distance)/limit>.5f)
                        {
                            bool nearRefinery=sim.Units.Any(r=>r.Alive&&r.Kind==Kind.Refinery&&r.Team==a.Team&&r.Position.DistanceTo(a.Position)<3.5f);
                            string where=nearRefinery?"refinery":sim.Ores.Any(o=>o.Position.DistanceTo(a.Position)<Math.Max(2.5f,o.FieldRadius+1))?"ore":"route";
                            string state=(a.Path.Count>0?"moving":"still")+"/"+(b.Path.Count>0?"moving":"still");
                            HarvesterSites[where+":"+state]=HarvesterSites.GetValueOrDefault(where+":"+state)+1;
                        }
                        if(!tallies.TryGetValue(category,out var tally))
                        {tallies[category]=tally=new Tally{Samples=tallies.Count==0?1:tallies.Values.First().Samples};}
                        tally.Add((limit-distance)/limit);
                    }
                }
    }
    public static void Run(SceneTree tree)
    {
        try
        {
            var args=OS.GetCmdlineUserArgs();
            int minutes=int.Parse(args.FirstOrDefault(a=>a.StartsWith("--overlap-minutes="))?.Split('=',2)[1]??"8");
            bool legacy=args.Contains("--overlap-legacy-spacing");
            // --overlap-rotation=<n> rotates the spawn slots, so an economy comparison can span several matches.
            int rotation=int.Parse(args.FirstOrDefault(a=>a.StartsWith("--overlap-rotation="))?.Split('=',2)[1]??"0");
            bool naturalOnly=args.Contains("--overlap-natural-only");
            var results=new List<object>();
            // Natural matches: computer players on the adaptive layout, the configuration players get.
            foreach(int seats in new[]{4,6})
            {
                var config=new MatchParticipants(MatchParticipants.FreeForAll(seats,false).Players.Select(p=>p with{Faction=Factions.FromChoice(p.Id%3),SpawnSlot=(p.SpawnSlot+rotation)%seats}));
                var sim=new Simulation(participants:config,adaptiveParticipantLayout:true,startingCredits:3000,wideOreFields:true,officeGarrisons:true){SoftBodySpacing=!legacy};
                var tallies=new Dictionary<string,Tally>();int peakMobile=0;var earned=new List<float>();
                for(int tick=0;tick<minutes*60*30&&!sim.Finished;tick++)
                {
                    sim.TickHybridAi();sim.Tick(1f/30);
                    // Harvest income every game minute: spacing must not cost the economy its harvester flow.
                    if((tick+1)%1800==0)earned.Add(sim.Teams.Sum(t=>t.Earned));
                    if(tick%15==0){Measure(sim,tallies);peakMobile=Math.Max(peakMobile,sim.Units.Count(u=>u.Alive&&!u.Building));}
                }
                var report=new{fixture=$"natural-{seats}",gameSeconds=Math.Round(sim.Time),peakMobile,earnedPerMinute=earned,earnedByOwner=sim.Teams.Select(t=>t.Earned).ToArray(),surfaceRecovery=sim.SurfaceMovementRecovery,softBodySpacing=sim.SoftBodySpacing,
                    categories=tallies.OrderBy(t=>t.Key).ToDictionary(t=>t.Key,t=>t.Value.Report()),hash=sim.WorldHash()};
                results.Add(report);GD.Print(JsonSerializer.Serialize(report));
            }
            // Dense brawl: six protected 48-unit ground armies spawned around the relay and ordered onto it.
            if(!naturalOnly)
            {
                var config=new MatchParticipants(MatchParticipants.FreeForAll(6,false).Players);
                var sim=new Simulation(participants:config,adaptiveParticipantLayout:true){SoftBodySpacing=!legacy};
                sim.MutableUnits.RemoveAll(u=>!u.Building);
                Kind[] kinds={Kind.Infantry,Kind.Tank,Kind.Rocket,Kind.Artillery};
                for(int owner=0;owner<6;owner++)
                {
                    var home=sim.Base(owner).Position;
                    for(int i=0;i<48;i++)
                    {
                        var unit=sim.Spawn(owner,kinds[i%kinds.Length],home+new Vector2(i%8*2-8,i/8*2-6));unit.Construction=0;
                        sim.Order(unit,"advance",-1,sim.RelayPosition,"Overlap fixture",false);
                    }
                }
                var tallies=new Dictionary<string,Tally>();
                for(int tick=0;tick<90*30;tick++)
                {
                    foreach(var unit in sim.Units)if(unit.Alive)unit.Hp=100000000;
                    sim.TickHybridAi();sim.Tick(1f/30);
                    if(tick>=30*30&&tick%15==0)Measure(sim,tallies);
                }
                var report=new{fixture="brawl-6x48",gameSeconds=Math.Round(sim.Time),surfaceRecovery=sim.SurfaceMovementRecovery,softBodySpacing=sim.SoftBodySpacing,
                    categories=tallies.OrderBy(t=>t.Key).ToDictionary(t=>t.Key,t=>t.Value.Report()),hash=sim.WorldHash()};
                results.Add(report);GD.Print(JsonSerializer.Serialize(report));
            }
            Directory.CreateDirectory(".build-cache");
            File.WriteAllText(legacy?".build-cache/overlap-audit-legacy.json":".build-cache/overlap-audit.json",JsonSerializer.Serialize(results,new JsonSerializerOptions{WriteIndented=true}));
            GD.Print("HARVESTER_SITES "+JsonSerializer.Serialize(HarvesterSites));GD.Print("OVERLAP_AUDIT_OK");tree.Quit();
        }
        catch(Exception e){GD.PrintErr(e);tree.Quit(1);}
    }
}
