// ReplayTests.cs — 回归验证回放确定性的正常路径与边界条件。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
using System.Linq;
using Godot;
namespace SignalFront;
// The world hash and the replay round trip: the hash must be a pure function of simulated state, and a
// recorded match must reproduce exactly, with a deliberately changed input reported as a tick.
public static class ReplayTests
{
    /// <summary>回归验证回放确定性的正常路径与边界条件；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static void Run(Action<bool,string> check)
    {
        var timeline=new Rect2(10,0,100,5);
        int zoom=ReplayTimelineGeometry.Span(3600,1);
        int view=ReplayTimelineGeometry.ViewStart(3600,zoom,1800);
        check(zoom==1800&&view==900&&ReplayTimelineGeometry.TickAt(60,timeline,3600,zoom,view)==1800,
            "replay: zoomed timeline maps its center to the playhead");
        check(ReplayTimelineGeometry.XForTick(900,timeline,zoom,view)==10&&
            ReplayTimelineGeometry.XForTick(2700,timeline,zoom,view)==110&&
            ReplayTimelineGeometry.TickAt(-100,timeline,3600,zoom,view)==view,
            "replay: timeline endpoints and out-of-bounds clicks stay inside the visible window");
        var world=new Simulation(expandedMap:false){ComputerEnabled=false};
        world.Rocks.Clear();world.Water.Clear();
        world.Spawn(0,Kind.Tank,new(8,8));world.Spawn(1,Kind.Tank,new(20,8));
        world.RefreshVision();
        for(int i=0;i<30;i++)world.Tick(1f/30);
        ulong first=world.WorldHash();
        var rebuilt=new Simulation(expandedMap:false){ComputerEnabled=false};
        rebuilt.Rocks.Clear();rebuilt.Water.Clear();
        rebuilt.Spawn(0,Kind.Tank,new(8,8));rebuilt.Spawn(1,Kind.Tank,new(20,8));
        rebuilt.RefreshVision();
        for(int i=0;i<30;i++)rebuilt.Tick(1f/30);
        check(first==rebuilt.WorldHash(),"replay: equal worlds hash equally");
        var restored=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(world.Snapshot())));
        check(restored.WorldHash()==first,"replay: a restored world hashes like the live one");
        restored.Get(restored.Units.First(u=>u.Team==0).Id)!.Position+=new Vector2(1,0);
        check(restored.WorldHash()!=first,"replay: a moved unit changes the hash");
        restored.Get(restored.Units.First(u=>u.Team==0).Id)!.Position-=new Vector2(1,0);
        check(restored.WorldHash()==first,"replay: undoing the move restores the hash");

        // A short scripted match: rule AI plus a scripted player order every second.
        Simulation Create()=>new Simulation(expandedMap:false){ComputerEnabled=true};
        Action<Simulation> ruleTick=sim=>sim.TickHybridAi();
        Action<Simulation,int> script=(sim,tick)=>
        {
            if(tick>0&&tick%30==0)CombinedArmsPlayer.Tick(sim,true,false);
            // The scripted player waits until minute five, so the fixture also issues explicit player
            // orders, which is what the recorded stream has to reproduce.
            if(tick>0&&tick%150==0)
            {
                var unit=sim.Units.Where(u=>u.Team==0&&u.Ready&&!u.Building).OrderBy(u=>u.Kind==Kind.Infantry?0:1).ThenBy(u=>u.Id).FirstOrDefault();
                if(unit!=null)sim.Order(unit,"move",-1,new Vector2(10+tick%3,9),"Fixture patrol",true);
            }
        };
        int ticks=45*30;
        var (log,report)=ReplayRunner.RecordAndVerify("fixture",Create,ticks,script,ruleTick);
        check(log.Entries.Count>=3,"replay: scripted player orders are recorded ("+log.Entries.Count+" entries)");
        check(report.Contains("REPLAY_MATCH_OK"),"replay: a recorded match reproduces exactly ("+report+")");
        var diverged=ReplayRunner.Verify(log,Create,ticks,ruleTick,orderOffset:1);
        check(diverged.StartsWith("REPLAY_DIVERGED",StringComparison.Ordinal)&&diverged.Contains("tick="),
            "replay: a changed input is reported as a divergent tick ("+diverged+")");
    }
}
