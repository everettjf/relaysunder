// AircraftPerformanceAudit.cs — 采样飞行器场景的帧成本与模型任务表现。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：AuditAircraftPerformance。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Text.Json;
namespace SignalFront;

// 本分文件负责：采样飞行器场景的帧成本与模型任务表现；与同名 partial 类型共享状态。
public partial class Main
{
    private async Task AuditAircraftPerformance()
    {
        try
        {
            if(DisplayServer.GetName()=="headless")throw new Exception("Aircraft benchmark requires native rendering");
            models.Clear();AddModelChoice(RulesOnlyModel);models.Select(0);
            StartParticipantMatch(new MatchParticipants(MatchParticipants.FreeForAll(3,false).Players.Select(p=>p with{Faction=Factions.FromChoice(p.Id)})));
            SetProcess(false);pauseWhenUnfocused=false;paused=true;terrainComparisonCapture=true;spectatorOwner=-1;
            sim.ComputerEnabled=false;sim.MutableUnits.RemoveAll(u=>u.Kind!=Kind.Base);selected.Clear();
            for(int owner=0;owner<3;owner++)
            {
                var victim=sim.Spawn((owner+1)%3,Kind.Harvester,new Vector2(27+owner*5,32-owner*5));
                victim.Hp=100000000;sim.Order(victim,"hold",-1,victim.Position,"Protected benchmark target",true);
                for(int i=0;i<128;i++)
                {
                    int col=i%16,row=i/16;
                    var plane=sim.Spawn(owner,Kind.Hornet,new Vector2(17+col*.9f+row*.5f,28-col*.9f+row*.5f+owner*7));
                    sim.Order(plane,"move",-1,victim.Position,"Benchmark approach",true);
                }
            }
            sim.RefreshVision();string initial=SaveGame.Encode(sim.Snapshot());
            camera.Zoom=1;camera.Offset=Vector2.Zero;var center=Project(new Vector2(31,27));camera.Offset=battleCenter-center;
            terrainGeometry.Invalidate();GetWindow().GrabFocus();
            if(droneBodyBakeTask!=null)await droneBodyBakeTask;
            var rounds=new List<object>();ulong? expectedHash=null;
            foreach(bool atlas in new[]{false,true,true,false})
            {
                sim=Simulation.Restore(SaveGame.Decode(initial));factionAircraftAtlasEnabled=atlas;
                var frames=new List<double>();var shots=new HashSet<Shot>();int focused=0;float distance=0;
                var starts=sim.Units.Where(u=>u.Kind==Kind.Hornet).ToDictionary(u=>u.Id,u=>u.Position);
                for(int frame=0;frame<360;frame++)
                {
                    long start=Stopwatch.GetTimestamp();long beforeDraw=aircraftArtDrawCount;
                    sim.Tick(1f/30);UpdateEconomyUI();QueueRedraw();
                    await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                    double ms=Stopwatch.GetElapsedTime(start).TotalMilliseconds;
                    if(aircraftArtDrawCount-beforeDraw<384)throw new Exception("Benchmark failed to render 384 aircraft");
                    if(frame>=60){frames.Add(ms);if(GetWindow().HasFocus())focused++;}
                    foreach(var shot in sim.Shots.Where(s=>s.SourceKind==Kind.Hornet))shots.Add(shot);
                }
                foreach(var plane in sim.Units.Where(u=>u.Kind==Kind.Hornet))distance+=plane.Position.DistanceTo(starts[plane.Id]);
                ulong hash=sim.WorldHash();if(expectedHash!=null&&hash!=expectedHash)throw new Exception("Old/new aircraft rendering changed combat outcome");expectedHash=hash;
                if(distance<100||shots.Count<384)throw new Exception("Benchmark lacks actual movement or combat");
                frames.Sort();double Q(double q)=>frames[Math.Clamp((int)Math.Ceiling(frames.Count*q)-1,0,frames.Count-1)];
                var result=new{atlas,frames=frames.Count,meanMs=frames.Average(),p95Ms=Q(.95),p99Ms=Q(.99),maxMs=frames[^1],
                    focusedPercent=100.0*focused/frames.Count,simulationSeconds=sim.Time,shots=shots.Count,totalTravel=distance,hash,
                    textureBytes=Performance.GetMonitor(Performance.Monitor.RenderTextureMemUsed),drawCalls=Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame)};
                rounds.Add(result);GD.Print("AIRCRAFT_PERFORMANCE_ROUND "+JsonSerializer.Serialize(result));
            }
            var path=ProjectSettings.GlobalizePath("res://docs/playtests/aircraft-atlas/performance.json");
            System.IO.File.WriteAllText(path,JsonSerializer.Serialize(new{scope="384 Hornets, protected ground targets, one fixed simulation tick plus UI/render per frame, ABBA; 60 warmup + 300 measured frames each; both asset sets resident; not real-time long-match acceptance",resolution=GetWindow().Size.ToString(),rounds},new JsonSerializerOptions{WriteIndented=true}));
            GD.Print("AIRCRAFT_PERFORMANCE_OK matched initial saves and final world hashes");QuitWithAudio();
        }
        catch(Exception e){GD.PrintErr("AIRCRAFT_PERFORMANCE_FAILED "+e);QuitWithAudio(1);}
    }
}
