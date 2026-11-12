// FactionMatrixAudit.cs — 无头运行三阵营自然电脑对局矩阵，记录胜负、时长、兵力构成与超级武器实际施放次数。
// 学习顺序：Scripts/Simulation/SimulationDirector.cs → Scripts/Simulation/Superweapons.cs → 当前诊断。
// 使用方式：开发构建 --faction-matrix-audit（无头）；--matrix-minutes=<n> 设定单场上限（默认 25），--matrix-maps=<a,b> 选择
//           ParticipantMap 序号（默认 0,5），--matrix-revision=<n> 用更早的规则版本作对照，--matrix-skip-mirrors 跳过镜像局，--matrix-only-mirrors 只打镜像局，--matrix-swap-spawns 交换两方出生点，--matrix-style=<RuleSet> 让双方采用同一性格；结果写入 .build-cache/faction-matrix.json。
// 阅读入口：Run、Play。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace SignalFront;
// Read-only observation of deterministic computer-versus-computer matches under the current rules. Every ordered
// pair of factions is played, so each pairing appears with both spawn assignments. A fixed opening is not a win
// rate: the table shows whether one faction wins from either seat, how long matches last and whether the
// superweapon chain (build, charge, cast) is reached at all.
public static class FactionMatrixAudit
{
    private sealed record Result(string Map,string First,string Second,string Winner,double Seconds,int[] Peak,int[] Casts,int[] Superweapons,int[] Earned,string Reason,int[] Damage,int[] Lost,int[] LowPowerSeconds,int[] FirstCharged,string Leader,int WinnerSeat);

    public static void Run(SceneTree tree)
    {
        var args=OS.GetCmdlineUserArgs();
        string Value(string name,string fallback)=>args.FirstOrDefault(a=>a.StartsWith(name+"="))?[(name.Length+1)..]??fallback;
        float minutes=float.Parse(Value("--matrix-minutes","25"),System.Globalization.CultureInfo.InvariantCulture);
        var maps=Value("--matrix-maps","0,5").Split(',').Select(int.Parse).ToArray();
        var style=Enum.Parse<RuleSet>(Value("--matrix-style","Balanced"),true);
        // --matrix-revision=<n> replays the matrix under an earlier participant revision for an A/B comparison;
        // --matrix-skip-mirrors leaves out same-faction matches.
        int revision=int.Parse(Value("--matrix-revision","0"));
        bool mirrors=!args.Contains("--matrix-skip-mirrors");bool onlyMirrors=args.Contains("--matrix-only-mirrors");
        // --matrix-pair=<First>/<Second> plays one ordered pairing only (for --matrix-trace).
        string pair=Value("--matrix-pair","");
        var factions=Factions.Playable.ToArray();
        var results=new List<Result>();
        // --matrix-fairness prints, for each map, how far each start is from its ore and stops: the distance to the
        // nearest fields, the ore within 30 cells and the route length to the nearest three fields.
        if(args.Contains("--matrix-fairness"))
        {
            foreach(int map in maps)
            {
                var players=MatchParticipants.FreeForAll(2,false).Players.Select(p=>p with{Controller=ParticipantController.Computer}).ToArray();
                var world=new Simulation(participants:new MatchParticipants(players,battlefield:(ParticipantMap)map),adaptiveParticipantLayout:true){ComputerEnabled=false};
                for(int team=0;team<2;team++)
                {
                    var home=world.Base(team).Position;
                    var fields=world.Ores.OrderBy(o=>o.Position.DistanceTo(home)).ToArray();
                    var start=world.Units.First(u=>u.Team==team&&u.Kind==Kind.Harvester).Position;
                    string routes=string.Join("/",fields.Take(4).Select(o=>{var path=world.FindPath(start,world.Approach(o.Position,start));float length=0;var at=start;foreach(var point in path){length+=at.DistanceTo(point);at=point;}return path.Count==0?"none":length.ToString("0");}));
                    GD.Print($"FAIRNESS {(ParticipantMap)map} team={team} base={home} fields={world.Ores.Count} nearest={string.Join("/",fields.Take(6).Select(o=>o.Position.DistanceTo(home).ToString("0.0")))} "+
                        $"amounts={string.Join("/",fields.Take(6).Select(o=>((int)o.Amount).ToString()))} within30={fields.Where(o=>o.Position.DistanceTo(home)<=30).Sum(o=>(long)o.Amount)} routes={routes} relay={world.RelayPosition.DistanceTo(home):0.0}");
                }
            }
            tree.Quit();return;
        }
        foreach(int map in maps)
            foreach(var first in factions)
                foreach(var second in factions)
                {
                    if(onlyMirrors&&first!=second)continue;
                    if(first==second&&!mirrors||pair!=""&&pair!=$"{first}/{second}")continue;
                    var result=Play((ParticipantMap)map,first,second,minutes,style,revision);
                    results.Add(result);
                    GD.Print($"MATRIX {result.Map} {result.First}/{result.Second} winner={result.Winner} seat={result.WinnerSeat} t={result.Seconds:0} peak={string.Join("/",result.Peak)} casts={string.Join("/",result.Casts)} superweapons={string.Join("/",result.Superweapons)} reason={result.Reason} damage={string.Join("/",result.Damage)} lost={string.Join("/",result.Lost)} lowPower={string.Join("/",result.LowPowerSeconds)} charged={string.Join("/",result.FirstCharged)} leader={result.Leader}");
                }
        var wins=factions.ToDictionary(f=>f.ToString(),f=>results.Count(r=>r.Winner==f.ToString()&&r.First!=r.Second));
        var played=factions.ToDictionary(f=>f.ToString(),f=>results.Count(r=>r.First!=r.Second&&(r.First==f.ToString()||r.Second==f.ToString())));
        GD.Print("MATRIX_SUMMARY "+string.Join(" ",factions.Select(f=>$"{f}={wins[f.ToString()]}/{played[f.ToString()]}"))+
            $" leaders={string.Join(",",factions.Select(f=>f+":"+results.Count(r=>r.Leader==f.ToString()&&r.First!=r.Second)))} timeouts={results.Count(r=>r.Winner=="timeout")} casts={results.Sum(r=>r.Casts.Sum())} seat0={results.Count(r=>r.Winner==r.First&&r.First!=r.Second)}/{results.Count(r=>r.First!=r.Second&&r.Winner!="timeout")}");
        string path=ProjectSettings.GlobalizePath("res://.build-cache/faction-matrix.json");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path,JsonSerializer.Serialize(new{minutes,style=style.ToString(),wins,played,results},new JsonSerializerOptions{WriteIndented=true}));
        GD.Print("FACTION_MATRIX_OK "+path);
        tree.Quit();
    }

    private static Result Play(ParticipantMap map,Faction first,Faction second,float minutes,RuleSet style,int revision)
    {
        // --matrix-swap-spawns gives owner 0 the second spawn slot: a seat advantage that follows the owner id
        // survives the swap, one that follows the starting position moves to the other owner.
        bool swap=OS.GetCmdlineUserArgs().Contains("--matrix-swap-spawns");
        // --matrix-credits=<n> changes the starting credits: a different deterministic match of the same pairing.
        int credits=int.Parse(OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith("--matrix-credits="))?["--matrix-credits=".Length..]??"5000");
        var players=MatchParticipants.FreeForAll(2,false).Players.Select(p=>p with
            {Controller=ParticipantController.Computer,Faction=p.Id==0?first:second,Difficulty=OpponentDifficulty.Veteran,RuleSet=style,SpawnSlot=swap?1-p.SpawnSlot:p.SpawnSlot}).ToArray();
        var world=new Simulation(participants:new MatchParticipants(players,battlefield:map),adaptiveParticipantLayout:true,startingCredits:credits);
        if(revision>0){world.ParticipantRulesRevision=revision;if(revision<35)world.CombinedArms=false;}
        var seen=new HashSet<object>(ReferenceEqualityComparer.Instance);
        int[] peak={0,0},casts={0,0},superweapons={0,0},lowPower={0,0},charged={-1,-1},lost={0,0};
        var counted=new HashSet<int>();var owners=new Dictionary<int,int>();
        int limit=(int)(minutes*60*30);bool trace=OS.GetCmdlineUserArgs().Contains("--matrix-trace");
        for(int tick=0;tick<limit&&!world.Finished;tick++)
        {
            // The unit-level rules run before each step, exactly as a rules-only match does.
            world.TickHybridAi();world.Tick(1f/30);
            foreach(var storm in world.Storms)if(seen.Add(storm))casts[storm.Team]++;
            foreach(var shift in world.ChronoShifts)if(seen.Add(shift))casts[shift.Team]++;
            foreach(var field in world.Fields)if(seen.Add(field))casts[field.Team]++;
            foreach(var shell in world.Shells)if(shell.Warhead&&seen.Add(shell))casts[shell.Team]++;
            foreach(var support in world.Supports)if(support.Superweapon&&seen.Add(support))casts[support.Team]++;
            foreach(var loss in world.Destructions)if(loss.Kind!=Kind.Wall&&counted.Add(loss.Id)&&owners.TryGetValue(loss.Id,out int owner))lost[owner]++;
            if(tick%30!=0)continue;
            foreach(var unit in world.Units)owners[unit.Id]=unit.Team;
            for(int team=0;team<2;team++)
            {
                if(world.Efficiency(team)<1)lowPower[team]++;
                if(charged[team]<0&&(world.StormReady(team)||world.NukeReady(team)||world.ChronoReady(team)||world.FieldReady(team)))charged[team]=(int)world.Time;
            }
            // --matrix-trace prints what each side's mobile units are doing every two minutes.
            if(trace&&tick%3600==0&&tick>0)
                for(int team=0;team<2;team++)
                    GD.Print($"TRACE t={(int)world.Time} team={team} credits={(int)world.Teams[team].Credits} earned={world.Teams[team].Earned} buildings={string.Join(",",world.Units.Where(u=>u.Alive&&u.Team==team&&u.Building&&u.Kind!=Kind.Wall).GroupBy(u=>u.Kind).Select(g=>g.Count()+""+g.Key))} "+string.Join(" | ",world.Units.Where(u=>u.Alive&&u.Team==team&&!u.Building)
                        .GroupBy(u=>$"{u.Kind}:{u.Action}:{u.Source}:{(u.Reason.Length>38?u.Reason[..38]:u.Reason)}").OrderByDescending(g=>g.Count()).Take(7).Select(g=>$"{g.Count()}x {g.Key}")));
            if(trace&&tick%900==0&&tick>0)
                foreach(var h in world.Units.Where(u=>u.Alive&&u.Kind==Kind.Harvester))
                    GD.Print($"HARVESTER t={(int)world.Time} team={h.Team} id={h.Id} pos={h.Position} cargo={h.Cargo} target={h.Target} path={h.Path.Count} goal={h.Goal} source={h.Source} reason={h.Reason} next={(h.Path.Count>0?h.Path[0].ToString():"-")} near={string.Join(",",world.Units.Where(u=>u.Alive&&u!=h&&u.Position.DistanceTo(h.Position)<4).Select(u=>$"{u.Kind}@{u.Position.X:0.0},{u.Position.Y:0.0}{(u.Ready?"":"*")}"))}");
            if(tick%60!=0)continue;
            for(int team=0;team<2;team++)
            {
                peak[team]=Math.Max(peak[team],world.MobileCount(team));
                superweapons[team]=Math.Max(superweapons[team],world.Units.Count(u=>u.Alive&&u.Ready&&u.Team==team&&u.Building&&
                    (world.Teams[team].StormConduit==u.Id||world.Teams[team].NukeSilo==u.Id||world.Teams[team].ChronoChamber==u.Id||world.Teams[team].FieldEmitter==u.Id||u.Kind==Kind.SignalSpire)));
            }
        }
        // Damage dealt to the other side over the whole match: the measure that still separates two sides when the
        // match itself runs into relay overtime and both cores fall on the same tick.
        int[] damage={(int)world.CombatDamage.GetValueOrDefault((0,1)),(int)world.CombatDamage.GetValueOrDefault((1,0))};
        string winner=!world.Finished?"timeout":world.Winner is 0 or 1?(world.Winner==0?first:second).ToString():"draw("+world.Winner+")";
        return new(map.ToString(),first.ToString(),second.ToString(),winner,Math.Round(world.Time,1),peak,casts,superweapons,new[]{world.Teams[0].Earned,world.Teams[1].Earned},world.EndReason,
            damage,lost,lowPower,charged,damage[0]>damage[1]*1.15f?first.ToString():damage[1]>damage[0]*1.15f?second.ToString():"even",world.Finished&&world.Winner is 0 or 1?world.Winner:-1);
    }
}
