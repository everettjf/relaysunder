// BodySpacingTests.cs — 软体间距回归：步兵、医疗车与矿车不再停在车体内，旧世界保持 0.7 格规则；revision 34 车辆间距 2.1 格。
// 学习顺序：Crowding.cs（SoftSpacing、SoftYieldOrder）→ OverlapAudit.cs → 当前测试。
// 使用：完整自检；固定 30 Hz、游戏线程，不连接模型。
using Godot;
using System;
using System.Linq;
namespace SignalFront;
internal static class BodySpacingTests
{
    private static Simulation World(bool spacing)
    {
        var s=new Simulation(participants:MatchParticipants.FreeForAll(2,true)){ComputerEnabled=false,ParticipantRulesRevision=32,SurfaceMovementRecovery=true,SoftBodySpacing=spacing};
        s.MutableUnits.Clear();s.Rocks.Clear();s.Water.Clear();Array.Clear(s.Elevation);
        s.Spawn(0,Kind.Base,new(3,3));s.Spawn(1,Kind.Base,new(60,60));return s;
    }
    // These cases predate wider vehicle spacing (revision 34); they measure against the base radii.
    private static float Depth(Unit a,Unit b)
    {
        float limit=Simulation.BaseBodyRadius(a)+Simulation.BaseBodyRadius(b);
        return Math.Max(0,(limit-a.Position.DistanceTo(b.Position))/limit);
    }
    internal static void Run(Action<bool,string> check)
    {
        // A soldier standing inside a parked tank steps out; the tank is not shoved.
        foreach(bool spacing in new[]{false,true})
        {
            var s=World(spacing);var tank=s.Spawn(0,Kind.Tank,new(20,20));var soldier=s.Spawn(0,Kind.Infantry,new(20.3f,20.1f));
            s.RefreshVision();var tankAt=tank.Position;
            for(int tick=0;tick<60;tick++)s.Tick(1f/30);
            if(spacing)
            {
                check(Depth(tank,soldier)<=Simulation.SoftOverlapAllowance+.01f,$"soft spacing: soldier leaves the hull to at most the allowed overlap (depth {Depth(tank,soldier):F2})");
                check(tank.Position.DistanceTo(tankAt)<.01f,"soft spacing: the soldier steps aside instead of pushing the tank");
            }
            else check(Depth(tank,soldier)>.35f,$"legacy spacing keeps the historical 0.7 cell soldier rule (depth {Depth(tank,soldier):F2})");
        }
        // Two harvesters parked on the same spot separate; two driving harvesters still filter through each other.
        {
            var s=World(true);var a=s.Spawn(0,Kind.Harvester,new(30,30));var b=s.Spawn(0,Kind.Harvester,new(30.2f,30));
            a.Action=b.Action="hold";s.RefreshVision();
            for(int tick=0;tick<90;tick++)s.Tick(1f/30);
            check(Depth(a,b)<=Simulation.SoftOverlapAllowance+.01f,$"soft spacing: stationary harvesters no longer stack (depth {Depth(a,b):F2})");
            check(s.SoftSpacing(a,b)>.7f&&s.SoftSpacing(a,b)<s.BodyRadius(a)+s.BodyRadius(b),"soft spacing keeps some overlap allowance");
        }
        // Two infantry keep the historical 0.7 cell spacing: the allowance never loosens a tighter rule.
        {
            var s=World(true);var a=s.Spawn(0,Kind.Infantry,new(30,30));var b=s.Spawn(0,Kind.Infantry,new(30,30));
            check(Math.Abs(s.SoftSpacing(a,b)-.7f)<.0001f,"soft spacing never shrinks the soldier-to-soldier distance");
        }
        // Identity, save and replay.
        {
            var off=World(false);var hash=off.WorldHash();off.SoftBodySpacing=true;
            check(hash!=off.WorldHash(),"soft spacing participates in world identity");
            check(!Simulation.Restore(SaveGame.Decode(SaveGame.Encode(World(false).Snapshot()))).SoftBodySpacing,"old archives keep historical spacing");
            var world=World(true);world.Spawn(0,Kind.Tank,new(20,20));world.Spawn(0,Kind.Infantry,new(20.2f,20));world.Spawn(0,Kind.Harvester,new(20,20.4f));
            var restored=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(world.Snapshot())));
            check(restored.SoftBodySpacing,"save restores soft spacing");
            for(int tick=0;tick<120;tick++){world.Tick(1f/30);restored.Tick(1f/30);}
            check(world.WorldHash()==restored.WorldHash(),"soft spacing resumes the identical trajectory after a save");
            var (_,report)=ReplayRunner.RecordAndVerify("soft-body-spacing",()=>
            {
                var s=World(true);s.Spawn(0,Kind.Tank,new(20,20));s.Spawn(0,Kind.Infantry,new(20.2f,20));s.Spawn(0,Kind.Infantry,new(20.1f,20.3f));return s;
            },300,(s,tick)=>
            {
                if(tick is 0 or 150)new BattleSession{World=s}.Orders.Issue(0,s.Units.Where(u=>u.Team==0&&!u.Building).Select(u=>u.Id).ToHashSet(),tick==0?new(26,24):new(18,22),-1,-1,false,false,false);
            },_=>{},hybridRuleLayer:false);
            check(report.Contains("REPLAY_MATCH_OK"),"soft spacing replays exactly: "+report);
        }
        // Revision 34: ground combat vehicles keep 2.1 cells between centres; older worlds keep 1.7.
        foreach(var (revision,flag,wide) in new[]{(33,false,false),(34,false,true),(33,true,true)})
        {
            var s=World(true);s.ParticipantRulesRevision=revision;s.WideVehicleSpacing=flag;
            var a=s.Spawn(0,Kind.Tank,new(20,20));var b=s.Spawn(0,Kind.Artillery,new(21,20));var harvester=s.Spawn(0,Kind.Harvester,new(30,30));
            var ship=new Unit{Kind=Kind.Tidebreaker};s.RefreshVision();
            for(int tick=0;tick<90;tick++)s.Tick(1f/30);
            float gap=a.Position.DistanceTo(b.Position);string world=$"revision {revision}{(flag?" with the 0.12 opt-in":"")}";
            check(s.Rules.WideVehicleSpacing==wide,$"{world}: wide vehicle spacing {(wide?"applies":"does not apply")}");
            check(wide?gap>=2.09f:gap>=1.69f&&gap<1.9f,$"{world}: two parked vehicles settle {gap:F2} cells apart");
            check(s.BodyRadius(harvester)==.85f&&s.BodyRadius(ship)==.75f,$"{world}: harvesters and ships keep their radii");
        }
        {
            var narrow=World(true);var hash=narrow.WorldHash();narrow.WideVehicleSpacing=true;
            check(hash!=narrow.WorldHash(),"wide vehicle spacing participates in world identity");
            var restored=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(narrow.Snapshot())));
            check(restored.WideVehicleSpacing&&!Simulation.Restore(SaveGame.Decode(SaveGame.Encode(World(true).Snapshot()))).WideVehicleSpacing,
                "saves keep wide vehicle spacing, and worlds without it load without it");
            var (_,report)=ReplayRunner.RecordAndVerify("wide-vehicle-spacing",()=>
            {
                var s=World(true);s.WideVehicleSpacing=true;for(int i=0;i<6;i++)s.Spawn(0,Kind.Tank,new(18+i%3,18+i/3));return s;
            },300,(s,tick)=>
            {
                if(tick is 0 or 150)new BattleSession{World=s}.Orders.Issue(0,s.Units.Where(u=>u.Team==0&&!u.Building).Select(u=>u.Id).ToHashSet(),tick==0?new(28,26):new(18,22),-1,-1,false,false,false);
            },_=>{},hybridRuleLayer:false);
            check(report.Contains("REPLAY_MATCH_OK"),"wide vehicle spacing replays exactly: "+report);
        }
    }
}
