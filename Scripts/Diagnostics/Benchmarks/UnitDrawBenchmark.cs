// UnitDrawBenchmark.cs — 测量原生单位绘制负载。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：AuditUnitDrawBenchmark。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;
namespace SignalFront;
// `--unit-draw-benchmark` freezes 384 mixed mobile units on screen and measures what the game spends to submit
// them: wall-frame latency, the `Main._Draw` callback, and the engine's draw-call count. The simulation does
// not advance, the camera does not move and the units never die, so two builds can be compared number for
// number. `--tank-atlas-benchmark` already does this for tanks alone; this one covers the mix, because the
// per-unit cost of a submission is nearly flat and the frame is therefore decided by how many submissions each
// kind needs - the rifle squad alone is twenty-one line strokes.
public partial class Main
{
    private async Task AuditUnitDrawBenchmark()
    {
        try
        {
            SetProcess(false);pauseWhenUnfocused=false;paused=true;terrainComparisonCapture=true;spectatorOwner=-1;
            metrics.measureDrawSubmission=true;metrics.profileUnitDrawing=true;metrics.unitDrawTotals.Clear();
            models.Clear();AddModelChoice(RulesOnlyModel);models.Select(0);UpdateMenuAiControls();
            StartMatch();
            await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            if(!running||sim==null)throw new Exception("The unit draw benchmark could not start a match");
            sim.ComputerEnabled=false;
            sim.Rocks.Clear();sim.Water.Clear();
            var centre=new Vector2(MathF.Floor(sim.Width*.5f),MathF.Floor(sim.Height*.5f));
            // A 16-wide grid of the four mobile arms, each third one moving so the stride, tread and recoil
            // paths are exercised rather than only the standing pose.
            Kind[] kinds={Kind.Infantry,Kind.Rocket,Kind.Tank,Kind.Artillery};
            sim.MutableUnits.RemoveAll(u=>u.Kind!=Kind.Base);
            for(int i=0;i<384;i++)
            {
                int col=i%16,row=i/16;
                var unit=sim.Spawn(i%2, kinds[i%4],centre+new Vector2((col-7.5f)*1.5f+(row%2)*.5f,(row-11.5f)*1.1f));
                unit.Facing=Vector2.FromAngle(i%16*Mathf.Tau/16);
                if(i%3==0)unit.Path.Add(unit.Position+Vector2.Right);
            }
            sim.RefreshVision();
            // The zoom is a parameter: a detail gate only pays off below the zoom that turns it off, so the
            // benchmark has to be able to measure the view the player actually zooms out to.
            var zoomArg=OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith("--unit-draw-zoom="));
            float zoom=zoomArg==null?1f:float.Parse(zoomArg["--unit-draw-zoom=".Length..],System.Globalization.CultureInfo.InvariantCulture);
            if(zoom<.2f||zoom>2.5f)throw new Exception($"Unit draw zoom {zoom} is outside the camera's range");
            camera.Zoom=zoom;camera.Offset=Vector2.Zero;camera.Offset=battleCenter-Project(centre);ClampBattleCamera();
            int expected=sim.Units.Count(u=>u.Alive&&!u.Building);
            if(expected!=384)throw new Exception($"The benchmark fixture lost units: {expected} of 384");
            using var shot=await EffectShot();
            SaveEffectShot(shot,"unit-draw-benchmark");
            var rounds=new System.Collections.Generic.List<object>();
            var perKind=new System.Collections.Generic.Dictionary<Kind,(double Ms,long Draws)>();
            for(int round=0;round<3;round++)
            {
                metrics.unitDrawTotals.Clear();
                for(int warm=0;warm<20;warm++){QueueRedraw();await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);}
                var frames=new System.Collections.Generic.List<double>();
                var draws=new System.Collections.Generic.List<double>();
                var callbacks=new System.Collections.Generic.List<double>();
                for(int frame=0;frame<120;frame++)
                {
                    long start=System.Diagnostics.Stopwatch.GetTimestamp();
                    QueueRedraw();
                    await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                    frames.Add(System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMilliseconds);
                    draws.Add(Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame));
                    callbacks.Add(LastDrawMilliseconds);
                }
                foreach(var pair in metrics.unitDrawTotals)
                {
                    perKind.TryGetValue(pair.Key,out var prior);
                    perKind[pair.Key]=(prior.Ms+pair.Value.Milliseconds,prior.Draws+pair.Value.Draws);
                }
                frames.Sort();draws.Sort();callbacks.Sort();
                rounds.Add(new{round,frames=frames.Count,frameMeanMs=frames.Average(),frameP95Ms=frames[(int)(frames.Count*.95)],
                    drawCallbackMeanMs=callbacks.Average(),drawCallbackP95Ms=callbacks[(int)(callbacks.Count*.95)],
                    drawCallsMean=draws.Average(),drawCallsMax=draws[^1]});
                GD.Print($"UNIT_DRAW_ROUND {round} frameMean={frames.Average():F2} p95={frames[(int)(frames.Count*.95)]:F2} "+
                    $"callbackMean={callbacks.Average():F2} drawCalls={draws.Average():F0}");
            }
            var kindsReport=perKind.Select(pair=>new{kind=pair.Key.ToString(),units=pair.Value.Draws,
                usPerUnit=pair.Value.Draws==0?0:pair.Value.Ms/pair.Value.Draws*1000}).OrderByDescending(v=>v.usPerUnit).ToArray();
            var result=new{scope="384 frozen mixed mobile units, paused simulation, fixed camera; UI and draw submission only",
                resolution=GetWindow().Size.ToString(),zoom=camera.Zoom,rounds,kinds=kindsReport};
            System.IO.Directory.CreateDirectory(".build-cache");
            System.IO.File.WriteAllText(".build-cache/unit-draw-benchmark.json",System.Text.Json.JsonSerializer.Serialize(result,new System.Text.Json.JsonSerializerOptions{WriteIndented=true}));
            GD.Print($"UNIT_DRAW_ZOOM {zoom:F2}");
            GD.Print("UNIT_DRAW_KINDS "+string.Join(", ",kindsReport.Select(k=>$"{k.kind}={k.usPerUnit:F1}us")));
            GD.Print("UNIT_DRAW_BENCHMARK_OK");
            QuitWithAudio();
        }
        catch(Exception e){GD.PrintErr(e);QuitWithAudio(1);}
    }
}
