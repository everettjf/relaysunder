// MovementRecoveryTests.cs — 窄口、转向、连续改令及存档/回放回归，对照旧行为和显式恢复开关。
// 学习顺序：VehicleMotion.cs → SimulationPathfinding.cs → Crowding.cs → 当前测试。
// 使用：--movement-recovery-audit 或完整自检；固定 30 Hz、游戏线程，不连接模型。
using Godot;
using System;
using System.Linq;
namespace SignalFront;
internal static class MovementRecoveryTests
{
    // Isolated synchronous command cost, including formation assignment and initial
    // route requests. No frame/GPU time or model traffic; compare sequential runs.
    internal static void CommandBenchmark()
    {
        foreach(int count in new[]{64,128,256})
        {
            var s=new Simulation(customMap:CustomMap.Blank(320,240),participants:MatchParticipants.FreeForAll(2,true)){ComputerEnabled=false,ModernControls=true,SurfaceMovementRecovery=true};
            s.MutableUnits.Clear();s.Rocks.Clear();s.Water.Clear();Array.Clear(s.Elevation);
            s.Spawn(0,Kind.Base,new(3,3));s.Spawn(1,Kind.Base,new(310,230));
            var ids=Enumerable.Range(0,count).Select(i=>s.Spawn(0,Kind.Tank,new(80+i%16*2,90+i/16*2)).Id).ToHashSet();
            s.RefreshVision();var commands=new BattleSession{World=s}.Orders;
            for(int order=0;order<4;order++)
            {
                long allocated=GC.GetAllocatedBytesForCurrentThread();var clock=System.Diagnostics.Stopwatch.StartNew();
                var result=commands.Issue(0,ids,new(160+order%2*2,120),-1,-1,false,false,false);
                clock.Stop();
                if(result.Accepted!=count)throw new Exception("Formation benchmark refused units");
                GD.Print($"FORMATION_COMMAND units={count} order={order} ms={clock.Elapsed.TotalMilliseconds:F3} bytes={GC.GetAllocatedBytesForCurrentThread()-allocated}");
            }
        }
        GD.Print("FORMATION_COMMAND_OK");
    }
    private static Simulation World(bool recovery,bool diagonal=false)
    {
        var s=new Simulation(participants:MatchParticipants.FreeForAll(2,true)){ComputerEnabled=false,ParticipantRulesRevision=32,SurfaceMovementRecovery=recovery,EightWayRoutes=diagonal};
        s.MutableUnits.Clear();s.Rocks.Clear();s.Water.Clear();Array.Clear(s.Elevation);
        s.Spawn(0,Kind.Base,new(3,3));s.Spawn(1,Kind.Base,new(60,60));return s;
    }
    private static void Passage(bool recovery,bool diagonal,int count,int gap,bool reverse,bool horizontal,Action<bool,string> check)
    {
        var s=World(recovery,diagonal);
        Vector2 At(float x,float y)=>horizontal?new(y,x):new(x,y);
        var tanks=Enumerable.Range(0,count).Select(i=>s.Spawn(0,Kind.Tank,At(reverse?36-i%5*2:16+i%5*2,18+i/5*2))).ToArray();
        for(int y=0;y<(horizontal?s.Width:s.Height);y++)if(y<18||y>=18+gap)s.Rocks.Add(horizontal?new(y,26):new(26,y));
        s.RefreshVision();var result=new BattleSession{World=s}.Orders.Issue(0,tanks.Select(u=>u.Id).ToHashSet(),At(reverse?20:32,20),-1,-1,false,false,false);
        float worstPenetration=0;int allCrossedAt=-1,allParkedAt=-1;
        for(int tick=0;tick<2400;tick++)
        {
            s.Tick(1f/30);
            if(allCrossedAt<0&&tanks.All(u=>{int c=horizontal?Simulation.Cell(u.Position).Y:Simulation.Cell(u.Position).X;return reverse?c<26:c>26;}))allCrossedAt=tick+1;
            if(tanks.All(u=>u.Path.Count==0)) {if(allParkedAt<0)allParkedAt=tick+1;} else allParkedAt=-1;
            if(tick%30==0)
                for(int i=0;i<tanks.Length;i++)for(int j=i+1;j<tanks.Length;j++)
                    worstPenetration=Math.Max(worstPenetration,Simulation.BodyRadius(tanks[i])+Simulation.BodyRadius(tanks[j])-tanks[i].Position.DistanceTo(tanks[j].Position));
        }
        int crossed=tanks.Count(u=>{int cell=horizontal?Simulation.Cell(u.Position).Y:Simulation.Cell(u.Position).X;return reverse?cell<26:cell>26;});
        int moving=tanks.Count(u=>u.Path.Count>0);
        GD.Print($"MOVEMENT_RECOVERY recovery={recovery} diagonal={diagonal} count={count} gap={gap} reverse={reverse} horizontal={horizontal} accepted={result.Accepted} crossed={crossed}/{count} moving={moving} worstPenetration={worstPenetration:F4} crossedTick={allCrossedAt} parkedTick={allParkedAt}");
        if(crossed<count)GD.Print("RECOVERY_REMAINING "+string.Join(";",tanks.Where(u=>{int cell=horizontal?Simulation.Cell(u.Position).Y:Simulation.Cell(u.Position).X;return reverse?cell>=26:cell<=26;}).Select(u=>$"{u.Id} p={u.Position} goal={u.Goal} action={u.Action} path={string.Join(",",u.Path.Take(3))}")));
        if(moving>0)GD.Print("RECOVERY_UNSETTLED "+string.Join(";",tanks.Where(u=>u.Path.Count>0).Select(u=>$"{u.Id} p={u.Position} goal={u.Goal} distance={u.Position.DistanceTo(u.Goal):F3}")));
        check(result.Accepted==count,"all group commands accepted");
        check(tanks.All(u=>s.Terrain(Simulation.Cell(u.Position))),"no hull enters rock or water");
        if(recovery)
        {
            check(crossed==count,$"all {count} hull centres cross the actual wall cell");
            check(worstPenetration<.18f,"crowd separation retains body spacing");
            check(moving==0,"all arrived vehicles finish their movement order");
            var parked=tanks.Select(u=>u.Position).ToArray();
            for(int tick=0;tick<150;tick++)s.Tick(1f/30);
            check(tanks.Where((u,i)=>u.Position.DistanceTo(parked[i])>.08f).Count()==0,"settled group stays still for five seconds");
        }
    }
    internal static void Run(Action<bool,string> check)
    {
        foreach(bool diagonal in new[]{false,true})
        {
            Passage(false,diagonal,20,4,false,false,check);
            foreach(var scenario in new[]{(20,4,false,false),(20,4,true,false),(20,4,false,true),(10,4,false,false),(40,6,false,false),(64,8,false,false)})
                Passage(true,diagonal,scenario.Item1,scenario.Item2,scenario.Item3,scenario.Item4,check);
        }
        var world=World(true);var tank=world.Spawn(0,Kind.Tank,new(20,20));world.RefreshVision();
        var orders=new BattleSession{World=world}.Orders;
        for(int i=0;i<100;i++)orders.Issue(0,new System.Collections.Generic.HashSet<int>{tank.Id},new(25+i%2,24),-1,-1,false,false,false);
        check(tank.Orders.Count==0&&tank.Source=="Player","replacement commands retain player control and no queue");
        var restored=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(world.Snapshot())));
        check(restored.SurfaceMovementRecovery,"save restores recovery option");
        for(int tick=0;tick<180;tick++){world.Tick(1f/30);restored.Tick(1f/30);}
        check(world.WorldHash()==restored.WorldHash(),"save resumes the identical trajectory and hash");
        var legacy=World(false);var legacyHash=legacy.WorldHash();legacy.SurfaceMovementRecovery=true;
        check(legacyHash!=legacy.WorldHash(),"recovery option participates in world identity");
        check(!Simulation.Restore(SaveGame.Decode(SaveGame.Encode(World(false).Snapshot()))).SurfaceMovementRecovery,"old archives remain on historical movement");
        var (log,report)=ReplayRunner.RecordAndVerify("surface-recovery",()=>
        {
            var s=World(true);s.Spawn(0,Kind.Tank,new(20,20));s.Spawn(0,Kind.Tank,new(22,20));return s;
        },450,(s,tick)=>
        {
            if(tick is 0 or 120 or 240)new BattleSession{World=s}.Orders.Issue(0,s.Units.Where(u=>u.Team==0&&!u.Building).Select(u=>u.Id).ToHashSet(),tick==120?new(18,28):new(28,24),-1,-1,false,false,false);
        },_=>{},hybridRuleLayer:false);
        check(report.Contains("REPLAY_MATCH_OK"),"recovery commands replay exactly: "+report);
        check(log.Entries.Any(e=>e.FormationAnchor!=null),"group replay records the original area goal");
        int anchored=log.Entries.FindIndex(e=>e.FormationAnchor!=null);var recorded=log.Entries[anchored];
        string digest=ReplayIO.ComputeDigest(log);log.Entries[anchored]=recorded with{FormationAnchor=recorded.FormationAnchor+Vector2.Right};
        check(ReplayIO.ComputeDigest(log)!=digest,"replay digest covers the area goal");log.Entries[anchored]=recorded;
        var waiting=World(true);var arrival=waiting.Spawn(0,Kind.Tank,new(20.2f,20));var parkedFriend=waiting.Spawn(0,Kind.Tank,new(22,20));
        parkedFriend.FormationAnchor=new(22,20);parkedFriend.Source="Player";
        var waitingCommands=new BattleCommands(waiting);
        waitingCommands.Execute(new PlayerUnitOrder(0,arrival.Id,UnitAction.Move,-1,new(28,20),"area arrival",FormationAnchor:new(22,20)),out _);
        waiting.Tick(1f/30);
        check(arrival.FormationWait>0&&arrival.Path.Count>0,"area parking requires sustained contact, not one passing touch");
        var waitingCopy=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(waiting.Snapshot())));
        check(waitingCopy.Get(arrival.Id)!.FormationAnchor==arrival.FormationAnchor&&waitingCopy.Get(arrival.Id)!.FormationWait==arrival.FormationWait,"save preserves area intent and partial arrival wait");
        for(int tick=0;tick<180;tick++){waiting.Tick(1f/30);waitingCopy.Tick(1f/30);}
        check(waiting.WorldHash()==waitingCopy.WorldHash(),"area arrival resumes with identical trajectory and hash");
        check(!waitingCommands.Execute(new PlayerUnitOrder(0,arrival.Id,UnitAction.Move,-1,new(28,20),"invalid anchor",FormationAnchor:new(float.NaN,20)),out _),"nonfinite area goal is refused before mutation");
        waitingCommands.Execute(new PlayerUnitOrder(0,arrival.Id,UnitAction.Move,-1,new(28,20),"replacement"),out _);
        check(arrival.FormationAnchor==null&&arrival.FormationWait==0,"replacement clears the previous area and wait");
        var guardWorld=World(true);var guard=guardWorld.Spawn(0,Kind.Tank,new(22,20));var passer=guardWorld.Spawn(0,Kind.Tank,new(18,20));
        var guardCommands=new BattleCommands(guardWorld);guardCommands.Execute(new PlayerControlCommand(0,guard.Id,PlayerControl.Guard),out _);
        var guardAt=guard.Position;
        new BattleSession{World=guardWorld}.Orders.Issue(0,new System.Collections.Generic.HashSet<int>{passer.Id},new(28,20),-1,-1,false,false,false);
        for(int tick=0;tick<300;tick++)guardWorld.Tick(1f/30);
        check(guard.Guarding&&guard.Position.DistanceTo(guardAt)<.01f,"fixed guard is not recruited into the idle yield chain");
        var pose=new UnitPoseCache();var view=World(true);var v=view.Spawn(0,Kind.Tank,new(20,20));
        pose.CaptureBeforeTick(view);view.Tick(1f/30);pose.BeginFrame(view,1,1f/60);
        check(!pose.IsDisplacing(v),"stationary hull has no decorative tread motion");
        float parkedDistance=pose.TravelDistance(v);
        pose.BeginFrame(view,1,1f/60);
        check(pose.TravelDistance(v)==parkedDistance,"stationary display frames do not advance tread phase");
        new BattleSession{World=view}.Orders.Issue(0,new System.Collections.Generic.HashSet<int>{v.Id},new(28,20),-1,-1,false,false,false);
        bool observed=false;
        for(int tick=0;tick<30;tick++){pose.CaptureBeforeTick(view);view.Tick(1f/30);pose.BeginFrame(view,1,1f/60);observed|=pose.IsDisplacing(v);}
        check(observed,"actual displacement animates tread highlights");
        float drivenDistance=pose.TravelDistance(v);
        check(drivenDistance>parkedDistance,"tread phase accumulates real distance");
        pose.BeginFrame(view,1,1f/60);
        check(pose.TravelDistance(v)==drivenDistance,"repeated presentation frame does not double-count distance");
        pose.CaptureBeforeTick(view);v.Position+=new Vector2(10,0);view.Tick(1f/30);pose.BeginFrame(view,1,1f/60);
        check(!pose.IsDisplacing(v),"teleport does not masquerade as driven motion");
        check(Math.Abs(pose.TravelDistance(v)-drivenDistance)<.001f,"teleport adds no tread distance");
        foreach(string cue in SoundSynthesis.CombatCues)
        {
            var variants=Enumerable.Range(0,SoundSynthesis.CombatVariants).Select(i=>SoundSynthesis.Pcm(cue,i)).ToArray();
            check(variants.All(bytes=>bytes.Length>0&&bytes.Length%2==0),"combat PCM contains complete 16-bit samples: "+cue);
            check(variants.Select(Convert.ToBase64String).Distinct().Count()==SoundSynthesis.CombatVariants,"combat cue variants differ: "+cue);
            check(variants[2].SequenceEqual(SoundSynthesis.Pcm(cue,2)),"combat variant synthesis is reproducible: "+cue);
            int peak=0;double squares=0;int samples=0;
            foreach(var bytes in variants)for(int i=0;i<bytes.Length;i+=2)
            {
                int sample=(short)(bytes[i]|bytes[i+1]<<8);peak=Math.Max(peak,Math.Abs(sample));squares+=(double)sample*sample;samples++;
            }
            check(peak>0&&peak<short.MaxValue&&Math.Sqrt(squares/samples)>70,"combat PCM is audible and not clipped: "+cue);
        }
    }
}
