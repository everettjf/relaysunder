// Walls.cs — 规则 revision 28：围墙段的直线放置，以及电脑部队在被围墙挡住去路时的破墙。
// 学习顺序：Scripts/Simulation/ReadyStructures.cs → Scripts/Simulation/SimulationEconomy.cs → 当前文件。
// 使用方式：PlaceWallLine 由 PlaceWallLineCommand 经 IBattleCommands 调用并写入回放（place-wall）；TickWallBreach 在世界阶段运行，只为电脑方下达不记录的攻击命令，回放时会重新推导。
// 阅读入口：WallLineCells、PlaceWallLine、TickWallBreach。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace SignalFront;

// A wall is a one-cell structure, so it blocks ground movement through the ordinary building-cell rule and needs no
// separate collision. What makes walls usable is laying them as a line: the first segment is the one finished in
// the sidebar, every further segment is paid as it is put down, and the line stops at the first cell that cannot
// take a wall. Walls never extend the construction area, are not shot at in passing, and are not targets for
// support powers or engineers.
public sealed partial class Simulation
{
    public const int MaxWallLine=10;

    /// <summary>The straight cells from one end to the other along the longer axis, at most MaxWallLine long.</summary>
    public static List<Vector2> WallLineCells(Vector2 from,Vector2 to)
    {
        var start=Cell(from);var end=Cell(to);
        int dx=end.X-start.X,dy=end.Y-start.Y;
        var step=Math.Abs(dx)>=Math.Abs(dy)?new Vector2I(Math.Sign(dx),0):new Vector2I(0,Math.Sign(dy));
        int length=Math.Min(MaxWallLine,1+Math.Max(Math.Abs(dx),Math.Abs(dy)));
        var cells=new List<Vector2>(length);
        for(int i=0;i<length;i++){cells.Add(start+step*i);if(step==Vector2I.Zero)break;}
        return cells;
    }

    public bool PlaceWallLine(int team,Vector2 from,Vector2 to,out string message)
    {
        from=Cell(from);to=Cell(to);
        message=PlacementRequirement(team,Kind.Wall,from);if(message!="")return false;
        if(!Rules.Walls){message="Walls are not part of these rules.";return false;}
        if(Recording)Replay.Add(new ReplayEntry(TickIndex,team,"place-wall",Cell(to).Y*Width+Cell(to).X,from.X,from.Y,"Place wall",false){Owner=team});
        var def=Content.Get(Kind.Wall);var economy=Teams[team];int lane=StructureLane(Kind.Wall);
        economy.LaneKind[lane]=-1;economy.LaneRemaining[lane]=0;
        int placed=0;var placedCells=new List<Vector2>();
        foreach(var cell in WallLineCells(from,to))
        {
            if(placed>0)
            {
                if(economy.Credits<def.Cost||BuildSiteRequirement(team,Kind.Wall,cell)!="")break;
                economy.Credits-=def.Cost;economy.Spent+=def.Cost;
            }
            var wall=Spawn(team,Kind.Wall,cell);
            wall.Construction=PlacementBuildup;wall.Hp=wall.MaxHp*(1-.7f*PlacementBuildup/def.Seconds);
            placed++;placedCells.Add(cell);
        }
        RepathAroundStructures(placedCells);
        message=placed==1?GameText.T("Wall placed."):GameText.F("{0} wall segments placed.",placed);
        return true;
    }

    // A computer unit whose route has run out short of its goal looks for a hostile wall in front of it and shoots
    // its way through. Only computer seats breach; a player's units fire on walls when the player says so.
    private void TickWallBreach()
    {
        if(!Rules.Walls||TickIndex%45!=20)return;
        var walls=Units.Where(u=>u.Alive&&u.Kind==Kind.Wall).ToArray();
        if(walls.Length==0)return;
        foreach(var unit in Units.Where(u=>u.Alive&&u.Ready&&!u.Building&&!u.Airborne&&!u.Seaborne&&u.Armed&&IsComputer(u.Team)).OrderBy(u=>u.Id).ToArray())
        {
            if(unit.CurrentAction is UnitAction.Hold||unit.Path.Count>0||pendingRepathGoals.ContainsKey(unit.Id))continue;
            if(Get(unit.Target) is {Kind:Kind.Wall,Alive:true})continue;
            var goal=unit.Goal;
            if(goal.DistanceTo(unit.Position)<4)continue;
            var heading=(goal-unit.Position).Normalized();
            var wall=walls.Where(w=>AreHostile(unit.Team,w.Team)&&CanSee(unit.Team,w)&&w.Position.DistanceTo(unit.Position)<=8&&
                    (w.Position-unit.Position).Normalized().Dot(heading)>.2f)
                .OrderBy(w=>w.Position.DistanceSquaredTo(unit.Position)).ThenBy(w=>w.Id).FirstOrDefault();
            if(wall==null)continue;
            Order(unit,"attack",wall.Id,wall.Position,"Breach wall",false,record:false);
            unit.Source="Rules";
        }
    }
}
