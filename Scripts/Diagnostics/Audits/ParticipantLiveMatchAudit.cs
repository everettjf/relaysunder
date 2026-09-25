// ParticipantLiveMatchAudit.cs — 运行多参与者真实服务对局并记录结果。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace SignalFront;
/// <summary>运行多参与者真实服务对局并记录结果。</summary>
public static class ParticipantLiveMatchAudit
{
    public static async Task Run(SceneTree tree)
    {
        try
        {
            var config=new MatchParticipants(MatchParticipants.FreeForAll(6,false).Players.Select(p=>p with
            {
                RuleSet=(RuleSet)(p.Id%4),
                Model=new(){ProfileId=p.Id<4?(p.Id%2==0?"ollama-live":"compatible-live"):"",
                    Roles=p.Id<4?ModelRole.Strategy|ModelRole.Tactics:ModelRole.None}
            }));
            using var ollama=new ParticipantModelClient(new("ollama-live",ModelService.Ollama,"http://127.0.0.1:11434","qwen3:4b-instruct-2507-q4_K_M"){TimeoutSeconds=20,MaxOutputTokens=512});
            using var compatible=new ParticipantModelClient(new("compatible-live",ModelService.Compatible,"http://127.0.0.1:11434/v1","qwen2.5:3b"){TimeoutSeconds=20,MaxOutputTokens=512});
            var sim=new Simulation(participants:config);
            var log=new ReplayLog{Version=2,CreatedUtc=DateTime.UtcNow.ToString("O"),InitialSnapshot=SaveGame.Encode(sim.Snapshot()),Model="Ollama Qwen3 4B + compatible Qwen2.5 3B",HybridRuleLayer=true};
            sim.Recording=true;
            using var runtime=new ParticipantModelRuntime(sim,new[]{ollama,compatible});
            var clock=Stopwatch.StartNew();double previous=clock.Elapsed.TotalSeconds,accumulator=0;float nextReport=30;
            GD.Print("PARTICIPANT_LIVE_MATCH_STARTED realtime=1 owners=6 modeled=4 rulesOnly=2 globalConcurrency=2");
            while(!sim.Finished&&sim.Time<1200&&clock.Elapsed.TotalSeconds<1800)
            {
                double now=clock.Elapsed.TotalSeconds;accumulator+=Math.Min(.1,now-previous);previous=now;
                while(accumulator>=1.0/30&&!sim.Finished)
                {
                    if(sim.TickIndex%30==0&&(log.Hashes.Count==0||log.Hashes[^1].Tick!=sim.TickIndex))log.Hashes.Add((sim.TickIndex,sim.WorldHash()));
                    sim.TickHybridAi();sim.Tick(1f/30);accumulator-=1.0/30;
                }
                runtime.Tick();
                if(sim.Time>=nextReport)
                {
                    GD.Print(JsonSerializer.Serialize(new{checkpoint=(int)nextReport,wallSeconds=Math.Round(clock.Elapsed.TotalSeconds,1),
                        owners=runtime.States.Select(s=>new{s.Owner,s.Requests,s.Applied,s.Rejected,s.Failures,s.Tokens,s.Status,alive=sim.Lifecycle!.IsActive(s.Owner),units=sim.MobileCount(s.Owner)})}));
                    nextReport+=30;
                }
                if(!sim.Finished)await Task.Delay(8);
            }
            runtime.Dispose();sim.Recording=false;
            if(log.Hashes.Count>0&&log.Hashes[^1].Tick==sim.TickIndex)log.Hashes.RemoveAt(log.Hashes.Count-1);
            log.Hashes.Add((sim.TickIndex,sim.WorldHash()));log.Entries=sim.Replay.ToList();
            log.MatchFinished=sim.Finished;log.Winner=sim.Winner;log.FinalTicks=sim.TickIndex;log.EndReason=sim.EndReason;
            string directory=ProjectSettings.GlobalizePath("res://.build-cache");Directory.CreateDirectory(directory);
            string replayPath=Path.Combine(directory,"participant-live-match-replay.json");ReplayIO.Save(log,replayPath);
            bool economies=sim.Teams.All(e=>e.Earned>0&&e.Produced>0);
            bool combat=Enumerable.Range(0,6).All(owner=>sim.CombatDamage.Any(d=>d.Key.Attacker==owner&&d.Value>0));
            bool modelParticipation=Enumerable.Range(0,4).All(owner=>log.Entries.Any(e=>e.Owner==owner&&e.ModelOrder)&&log.Entries.Any(e=>e.Owner==owner&&e.Strategy!=null));
            string replayError="";bool replayVerified=false;
            try
            {
                var replay=new ReplaySession(ReplayIO.Load(replayPath));
                while(!replay.Finished)replay.Step();
                replayVerified=replay.Verified&&replay.Sim.WorldHash()==sim.WorldHash();
                if(!replayVerified)replayError=replay.Status;
            }
            catch(Exception e){replayError=e.Message;}
            var result=new{scope="Real-time local model mixed six-owner match",sim.Finished,sim.Winner,sim.Time,wallSeconds=clock.Elapsed.TotalSeconds,
                economies,combat,modelParticipation,replayVerified,replayError,replayPath,hash=sim.WorldHash(),hashSamples=log.Hashes.Count,
                profiles=new[]{ollama.Profile,compatible.Profile},
                owners=runtime.States.Select(s=>new{s.Owner,s.Requests,s.Applied,s.Rejected,s.Failures,s.Tokens,s.UsageKnown,s.LastLatency,
                    earned=sim.Teams[s.Owner].Earned,produced=sim.Teams[s.Owner].Produced,
                    strategies=log.Entries.Count(e=>e.Owner==s.Owner&&e.Strategy!=null),tactics=log.Entries.Count(e=>e.Owner==s.Owner&&e.ModelOrder)}).ToArray()};
            string json=JsonSerializer.Serialize(result,new JsonSerializerOptions{WriteIndented=true});
            File.WriteAllText(Path.Combine(directory,"participant-live-match-results.json"),json);GD.Print(json);
            bool passed=sim.Finished&&economies&&combat&&modelParticipation&&replayVerified;
            GD.Print(passed?"PARTICIPANT_LIVE_MATCH_OK":"PARTICIPANT_LIVE_MATCH_FAILED");tree.Quit(passed?0:1);
        }
        catch(Exception e){GD.PrintErr("PARTICIPANT_LIVE_MATCH_FAILED "+e);tree.Quit(1);}
    }
}
