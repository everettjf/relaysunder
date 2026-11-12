// PreviewMapsAudit.cs — 预览版精选战场的完整电脑对局：每张图自由混战，加一对多与团队战，检查发展、交战、结束时间与席位结果。
// 学习顺序：Scripts/Core/Maps.cs（Featured）→ WorldAtlasAudit.cs → 当前审计。
// 使用：--preview-maps-audit [--preview-match=<序号>] [--preview-maps-minutes=<上限分钟>] [--preview-profile]；无头、游戏线程按 30 Hz 推进，规则电脑控制全部席位，不连接外部模型。
// 输出：每局一行 PREVIEW_MATCH 与 .build-cache/preview-maps/<序号>.json；任何席位没有发展、全局没有交战或超时未分胜负即失败。
// 结果是规则电脑之间的对局，不能代替真人平衡验收。
using Godot;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
namespace SignalFront;
internal static class PreviewMapsAudit
{
    /// <summary>One match: the atlas map and each seat's alliance; seats sharing an alliance fight together.</summary>
    internal sealed record PreviewMatch(int Map,string Mode,int[] Alliances);
    internal static IReadOnlyList<PreviewMatch> Matches()
    {
        var list=new List<PreviewMatch>();
        // Every featured map as a free-for-all at its full seat count.
        foreach(int map in Maps.Featured)list.Add(new(map,"ffa",Enumerable.Range(0,Maps.All[map].Players).ToArray()));
        // One against many and team games on the maps whose layouts suit them.
        // The hand-authored maps have two, four or six seats, so one against two stays on Caldera Crown.
        list.Add(new(17,"1v2",new[]{0,1,1}));
        // Frostgate Pass seats run clockwise from the north-west: west (0 and 3) against east (1 and 2).
        list.Add(new(48,"2v2",new[]{0,1,1,0}));
        list.Add(new(49,"1v3",new[]{0,1,1,1}));
        list.Add(new(55,"3v3",new[]{0,1,0,1,0,1}));
        return list;
    }
    internal static void Run(SceneTree tree)
    {
        try
        {
            var args=OS.GetCmdlineUserArgs();
            int? only=args.FirstOrDefault(a=>a.StartsWith("--preview-match="))is{}m?int.Parse(m["--preview-match=".Length..]):null;
            int minutes=args.FirstOrDefault(a=>a.StartsWith("--preview-maps-minutes="))is{}c?int.Parse(c["--preview-maps-minutes=".Length..]):40;
            var folder=ProjectSettings.GlobalizePath("res://.build-cache/preview-maps");Directory.CreateDirectory(folder);
            var matches=Matches();var failures=new List<string>();
            for(int i=0;i<matches.Count;i++)
            {
                if(only is {} o&&o!=i)continue;
                var failure=Play(i,matches[i],minutes,folder);
                if(failure!=null)failures.Add($"#{i} {Maps.All[matches[i].Map].Name} {matches[i].Mode}: {failure}");
            }
            if(failures.Count>0)throw new Exception("Preview map failures:\n"+string.Join("\n",failures));
            GD.Print($"PREVIEW_MAPS_OK {(only==null?matches.Count:1)} computer matches developed every seat, fought and finished within {minutes} minutes");
            tree.Quit();
        }
        catch(Exception e){GD.PrintErr("PREVIEW_MAPS_FAILED "+e);tree.Quit(1);}
    }
    private static string? Play(int number,PreviewMatch match,int minutes,string folder)
    {
        var map=Maps.All[match.Map];
        var seats=match.Alliances.Select((alliance,id)=>new ParticipantConfig(id,alliance,ParticipantController.Computer,Factions.FromChoice(id%3),id,id)).ToArray();
        var config=new MatchParticipants(seats,battlefield:(ParticipantMap)(match.Map-WorldAtlas.FirstIndex+5));
        // The lobby's own construction (ParticipantLobby.StartParticipantMatch) with its default funds.
        var world=new Simulation(participants:config,adaptiveParticipantLayout:true,startingCredits:5000,wideOreFields:true,officeGarrisons:true);
        var developedAt=new float[seats.Length];Array.Fill(developedAt,-1);
        var losses=new int[seats.Length];var alive=new Dictionary<int,int>();
        var clock=Stopwatch.StartNew();long ticks=0;
        // --preview-profile: where each step's time goes (simulation phases plus the computer's own turn), and the
        // per-minute step cost, so a slow map can be traced to a phase and a stage of the match.
        bool profile=OS.GetCmdlineUserArgs().Contains("--preview-profile");
        var phases=new Dictionary<string,double>();var minuteCost=new List<double>();double minuteTotal=0,aiTotal=0;
        if(profile)world.StepMeasured=(phase,ms)=>{if(!phase.StartsWith("alloc:"))phases[phase]=phases.GetValueOrDefault(phase)+ms;};
        for(int tick=0;tick<minutes*60*30&&!world.Finished;tick++,ticks++)
        {
            long before=Stopwatch.GetTimestamp();
            world.TickHybridAi();
            long afterAi=Stopwatch.GetTimestamp();
            world.Tick(1f/30);
            if(profile)
            {
                aiTotal+=Stopwatch.GetElapsedTime(before,afterAi).TotalMilliseconds;
                minuteTotal+=Stopwatch.GetElapsedTime(before).TotalMilliseconds;
                if(tick%1800==1799){minuteCost.Add(minuteTotal/1800);minuteTotal=0;}
            }
            if(tick%30!=0)continue;
            foreach(var seat in seats)
                if(developedAt[seat.Id]<0&&world.Teams[seat.Id].Produced>0&&world.Units.Any(u=>u.Team==seat.Id&&u.Building&&u.Kind!=Kind.Base))
                    developedAt[seat.Id]=world.Time;
            var now=world.Units.Where(u=>u.Alive).ToDictionary(u=>u.Id,u=>u.Team);
            foreach(var (id,team) in alive)if(!now.ContainsKey(id)&&team>=0&&team<losses.Length)losses[team]++;
            alive=now;
        }
        double msPerTick=clock.Elapsed.TotalMilliseconds/Math.Max(1,ticks);
        if(profile)
        {
            GD.Print($"PREVIEW_PROFILE #{number} hybridAi={aiTotal/Math.Max(1,ticks):F2}ms "+string.Join(' ',phases.OrderByDescending(p=>p.Value).Select(p=>$"{p.Key}={p.Value/Math.Max(1,ticks):F2}ms")));
            GD.Print($"PREVIEW_PROFILE_MINUTES #{number} "+string.Join(' ',minuteCost.Select((c,i)=>$"m{i+1}={c:F1}")));
        }
        string? failure=null;
        if(developedAt.Any(t=>t<0||t>360))failure="a seat did not build and produce within six minutes";
        else if(losses.Sum()<20)failure=$"only {losses.Sum()} units were lost; the seats never really fought";
        else if(!world.Finished)failure=$"no result after {minutes} minutes";
        var standing=seats.Select(s=>new
        {
            seat=s.Id,alliance=s.AllianceId,faction=s.Faction.ToString(),
            produced=world.Teams[s.Id].Produced,earned=world.Teams[s.Id].Earned,lost=losses[s.Id],
            developedSeconds=developedAt[s.Id],
            buildings=world.Units.Count(u=>u.Team==s.Id&&u.Alive&&u.Building),army=world.Units.Count(u=>u.Team==s.Id&&u.Alive&&!u.Building),
            active=world.Lifecycle?.IsActive(s.Id)??true
        }).ToArray();
        var report=new
        {
            match=number,map=map.Name,index=match.Map,mode=match.Mode,finished=world.Finished,
            minutes=Math.Round(world.Time/60,1),winningAlliance=world.Lifecycle?.WinningAlliance,
            msPerTick=Math.Round(msPerTick,2),failure,seats=standing
        };
        File.WriteAllText(Path.Combine(folder,$"{number:00}.json"),JsonSerializer.Serialize(report,new JsonSerializerOptions{WriteIndented=true}));
        GD.Print($"PREVIEW_MATCH #{number} {map.Name} {match.Mode} finished={world.Finished} minutes={world.Time/60:F1} winner={world.Lifecycle?.WinningAlliance?.ToString()??"-"} "+
            $"ms/tick={msPerTick:F2} hash={world.WorldHash():x16} produced={string.Join(',',standing.Select(s=>s.produced))} lost={string.Join(',',losses)} {(failure==null?"ok":"FAILED "+failure)}");
        return failure;
    }
}
