// WallTests.cs — 验证 revision 28 围墙：直线铺设与逐段付费、阻挡行走、不被顺带攻击、显式攻击、电脑破墙、建造范围、间距、旧规则隔离、存档与回放。
// 学习顺序：Scripts/Simulation/Walls.cs → 当前测试。
// 使用方式：自检入口以固定模拟步运行，不连接模型。
using Godot;
using System;
using System.Linq;
namespace SignalFront;
internal static class WallTests
{
    private static Simulation World(int revision,bool computer=false)
    {
        var s=new Simulation(participants:MatchParticipants.FreeForAll(2,true)){ComputerEnabled=computer,ParticipantRulesRevision=revision};
        s.Teams[0].Credits=5000;return s;
    }
    private static void Step(Simulation s,int ticks){for(int i=0;i<ticks;i++)s.Tick(1f/30);}
    // The first cell, scanning outward from the core, where a five-segment line along X fits.
    private static Vector2 LineSite(Simulation s)
    {
        var core=s.Base(0).Position;
        for(int r=3;r<9;r++)for(int dy=-r;dy<=r;dy++)for(int dx=-r;dx<=r;dx++)
        {
            var start=(Vector2)Simulation.Cell(core+new Vector2(dx,dy));
            if(Enumerable.Range(0,5).All(i=>s.BuildSiteRequirement(0,Kind.Wall,start+new Vector2(i,0))==""))return start;
        }
        throw new Exception("No wall line site beside the core");
    }
    private static void ReadyWall(Simulation s)
    {
        if(!s.Units.Any(u=>u.Team==0&&u.Kind==Kind.PowerPlant))s.Spawn(0,Kind.PowerPlant,s.Base(0).Position+new Vector2(-4,-4));
        if(!s.PrepareStructure(0,Kind.Wall,out var message))throw new Exception(message);
        Step(s,(int)(Content.Get(Kind.Wall).Seconds*30)+2);
    }

    internal static void Run(Action<bool,string> check)
    {
        var old=World(27);Step(old,2);old.Spawn(0,Kind.PowerPlant,old.Base(0).Position+new Vector2(-4,-4));
        check(old.BuildRequirement(0,Kind.Wall)!=""&&!old.Rules.Walls,"wall: revision 27 has no walls");

        var s=World(28);Step(s,2);ReadyWall(s);
        var start=LineSite(s);float credits=s.Teams[0].Credits;
        check(s.PlaceWallLine(0,start,start+new Vector2(4,0),out var placedMessage),"wall: a ready wall lays a line: "+placedMessage);
        var walls=s.Units.Where(u=>u.Kind==Kind.Wall).ToArray();
        check(walls.Length==5&&s.Teams[0].Credits==credits-4*Content.Get(Kind.Wall).Cost&&s.Teams[0].LaneKind[1]==-1,
            $"wall: five segments, four of them paid on placement ({walls.Length} walls, ${credits-s.Teams[0].Credits} charged)");
        check(walls.All(w=>!s.Walkable(Simulation.Cell(w.Position))),"wall: wall cells block ground movement");
        check(!s.BuildAreas(0).Any(a=>walls.Any(w=>w.Position==a.Center)),"wall: walls do not extend the construction area");
        check(Simulation.WallLineCells(Vector2.Zero,new Vector2(30,2)).Count==Simulation.MaxWallLine,"wall: a line is capped at ten segments");
        var factory=s.Spawn(0,Kind.Factory,s.Base(0).Position+new Vector2(-6,6));
        check(s.BuildSiteRequirement(0,Kind.Wall,factory.Position+new Vector2(2,0))!=""&&s.BuildingSeparation(Kind.Wall,Kind.Wall)<1&&s.BuildingSeparation(Kind.Wall,Kind.PowerPlant)<2,"wall: walls join each other but keep a lane around producers");

        // A line stops at the first cell it cannot take, and when the money runs out.
        var t=World(28);Step(t,2);ReadyWall(t);var site=LineSite(t);
        t.Teams[0].Credits=Content.Get(Kind.Wall).Cost*2;
        t.PlaceWallLine(0,site,site+new Vector2(4,0),out _);
        check(t.Units.Count(u=>u.Kind==Kind.Wall)==3&&t.Teams[0].Credits==0,"wall: a line stops when the credits run out");

        // Units do not shoot walls in passing, but do when told to.
        Step(s,40);
        var wall=walls[2];
        var tank=s.Spawn(1,Kind.Tank,wall.Position+new Vector2(0,2.2f));
        s.Order(tank,"hold",-1,tank.Position,"Test hold",true);
        float before=wall.Hp;Step(s,150);
        check(wall.Hp>=before-.01f,"wall: an enemy tank beside a wall does not fire on it unprompted");
        s.Order(tank,"attack",wall.Id,wall.Position,"Test attack",true);
        Step(s,30*40);
        check(!wall.Alive||wall.Hp<before-1,"wall: an explicit attack order damages the wall");

        ulong hash=s.WorldHash();
        var restored=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(s.Snapshot())));
        check(restored.WorldHash()==hash&&restored.Units.Count(u=>u.Kind==Kind.Wall)==s.Units.Count(u=>u.Kind==Kind.Wall),"wall: walls survive save and load");

        // A computer tank boxed in by player walls shoots its way out toward its goal.
        var ai=World(28,computer:true);Step(ai,2);
        var pen=ai.Base(1).Position+(ai.Base(0).Position-ai.Base(1).Position).Normalized()*9;
        var penCell=(Vector2)Simulation.Cell(pen);
        foreach(var dx in new[]{-1,0,1})foreach(var dy in new[]{-1,0,1})
            if(dx!=0||dy!=0)ai.Spawn(0,Kind.Wall,penCell+new Vector2(dx,dy));
        var prisoner=ai.Spawn(1,Kind.Tank,penCell);
        ai.Order(prisoner,"move",-1,ai.Base(0).Position,"Advance",false,record:false);prisoner.Source="Rules";
        Step(ai,30*45);
        var penWalls=ai.Units.Where(u=>u.Kind==Kind.Wall&&u.Team==0).ToArray();
        check(penWalls.Length<8||penWalls.Any(w=>w.Hp<w.MaxHp-1),$"wall: a walled-in computer unit breaches a wall ({8-penWalls.Length} destroyed)");

        var (log,report)=ReplayRunner.RecordAndVerify("wall-line",()=>{var w=World(28);w.Spawn(0,Kind.PowerPlant,w.Base(0).Position+new Vector2(-4,-4));return w;},600,(world,tick)=>
        {
            var commands=new BattleCommands(world);
            if(tick==2){commands.Execute(new PrepareStructureCommand(0,Kind.Wall),out _);}
            if(tick==120){var at=LineSite(world);commands.Execute(new PlaceWallLineCommand(0,at,at+new Vector2(4,0)),out _);}
        },_=>{},hybridRuleLayer:false);
        check(report.Contains("REPLAY_MATCH_OK")&&log.Entries.Any(e=>e.Action=="place-wall"),"wall: wall lines replay exactly: "+report);
    }
}
