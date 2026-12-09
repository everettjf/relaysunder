// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
// Transport.cs — 处理步兵登机、离机、降落位置和电脑运输任务。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：LoadTransport、UnloadTransport、LandingSpot、TickComputerTransport。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
namespace SignalFront;
// The Lifter is the transport the plan calls for: it carries up to four infantry-class units over water, cliffs
// and walls. Carried units are taken out of `Units` rather than flagged, so every rule that walks the world -
// vision, targeting, damage, pathfinding, the minimap - simply cannot see them, which is what "inside the
// transport" has to mean. They keep their ids, come back with their health and orders, and are lost if the
// lifter is destroyed. No random numbers: loading and unloading are deterministic.
public sealed partial class Simulation
{
    public const int LifterCapacity=4;
    private static bool CanRide(Unit unit)=>Content.IsInfantry(unit.Kind);
    public int PassengerCount(int team)=>Units.Where(u=>u.Team==team&&u.Kind==Kind.Lifter).Sum(u=>u.Passengers.Count);
    public bool LoadTransport(int team,Unit transport,IEnumerable<Unit> troops,out string message)
    {
        if(Finished||transport.Team!=team||transport.Kind!=Kind.Lifter||!transport.Ready||!Units.Contains(transport))
        {message=GameText.T("Select a ready lifter to load.");return false;}
        var riders=troops.Where(u=>u.Alive&&u.Team==team&&CanRide(u)&&!u.Building&&Units.Contains(u)).Distinct().OrderBy(u=>u.Id).ToArray();
        if(riders.Length==0){message=GameText.T("Only infantry and rocket teams can board a lifter.");return false;}
        int room=LifterCapacity-transport.Passengers.Count;
        if(room<=0){message=GameText.T("The lifter is full.");return false;}
        var boarding=riders.Take(room).ToArray();
        foreach(var rider in boarding){officeEntries.Remove(rider.Id);officeAttacks.Remove(rider.Id);MutableUnits.Remove(rider);transport.Passengers.Add(rider);rider.Revision++;}
        transport.Revision++;
        message=GameText.F("Loaded {0} of {1}. Cargo {2}/{3}.",boarding.Length,riders.Length,transport.Passengers.Count,LifterCapacity);
        if(team==LocalHumanOwner)Notice=message;
        return true;
    }
    public bool UnloadTransport(Unit transport,out string message)
    {
        if(Finished||transport.Kind!=Kind.Lifter||!transport.Ready||!Units.Contains(transport)||transport.Passengers.Count==0)
        {message=GameText.T("Select a loaded lifter to unload.");return false;}
        var dropped=new List<Unit>();
        foreach(var rider in transport.Passengers.ToArray())
        {
            var landing=LandingSpot(transport.Team,transport.Position,dropped.Count);
            if(landing==null)continue;
            rider.Position=landing.Value;rider.Goal=landing.Value;rider.Path.Clear();rider.RepathAt=Time+.5f;
            rider.Revision++;MutableUnits.Add(rider);dropped.Add(rider);transport.Passengers.Remove(rider);
        }
        if(dropped.Count==0){message=GameText.T("No clear ground to unload onto.");return false;}
        transport.Revision++;
        message=GameText.F("Unloaded {0} units.",dropped.Count);
        if(transport.Team==LocalHumanOwner)Notice=message;
        return true;
    }
    // Unloading spreads the passengers over the nearest walkable ground, so a drop over water or rock does not
    // silently swallow them.
    private Vector2? LandingSpot(int team,Vector2 from,int index)
    {
        for(int ring=1;ring<=4;ring++)
        {
            for(int step=0;step<ring*8;step++)
            {
                float angle=(index*4+step)*Mathf.Tau/(ring*8);
                var candidate=from+Vector2.FromAngle(angle)*ring;
                var cell=Cell(candidate);
                if(!Terrain(cell)||Water.Contains(cell))continue;
                if(!Walkable(cell))continue;
                var landing=new Vector2(cell.X+.5f,cell.Y+.5f);
                if(Units.Any(u=>u.Alive&&!u.Airborne&&u.Position.DistanceTo(landing)<.5f))continue;
                return landing;
            }
        }
        return null;
    }
    // The computer uses a lifter as a simple airlift: idle infantry board a lifter standing near them, and a
    // loaded lifter drops its cargo once it is within reach of a visible enemy.
    private void TickComputerTransport(int team=1)
    {
        var lifters=Units.Where(u=>u.Team==team&&u.Kind==Kind.Lifter&&u.Ready).ToArray();
        foreach(var lifter in lifters)
        {
            if(lifter.Passengers.Count==0)
            {
                var waiting=Units.Where(u=>u.Team==team&&u.Alive&&CanRide(u)&&u.Action=="hold"
                    &&u.Position.DistanceTo(lifter.Position)<=6f).Take(LifterCapacity).ToArray();
                if(waiting.Length>=2)LoadTransport(team,lifter,waiting,out _);
                continue;
            }
            bool overEnemy=Units.Any(u=>u.Alive&&AreHostile(u.Team,team)&&CanSee(team,u)&&u.Position.DistanceTo(lifter.Position)<=8f);
            if(overEnemy)UnloadTransport(lifter,out _);
        }
    }
    internal void TickComputerTransportForTest()=>TickComputerTransport();
}
