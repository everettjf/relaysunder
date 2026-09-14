// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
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
    private static bool CanRide(Unit unit)=>unit.Kind is Kind.Infantry or Kind.Rocket;
    public int PassengerCount(int team)=>Units.Where(u=>u.Team==team&&u.Kind==Kind.Lifter).Sum(u=>u.Passengers.Count);
    public bool LoadTransport(int team,Unit transport,IEnumerable<Unit> troops,out string message)
    {
        if(Finished||transport.Team!=team||transport.Kind!=Kind.Lifter||!transport.Ready||!Units.Contains(transport))
        {message=Loc.T("Select a ready lifter to load.");return false;}
        var riders=troops.Where(u=>u.Alive&&u.Team==team&&CanRide(u)&&!u.Building&&Units.Contains(u)).Distinct().OrderBy(u=>u.Id).ToArray();
        if(riders.Length==0){message=Loc.T("Only infantry and rocket teams can board a lifter.");return false;}
        int room=LifterCapacity-transport.Passengers.Count;
        if(room<=0){message=Loc.T("The lifter is full.");return false;}
        var boarding=riders.Take(room).ToArray();
        foreach(var rider in boarding){Units.Remove(rider);transport.Passengers.Add(rider);rider.Revision++;}
        transport.Revision++;
        message=Loc.F("Loaded {0} of {1}. Cargo {2}/{3}.",boarding.Length,riders.Length,transport.Passengers.Count,LifterCapacity);
        if(team==0)Notice=message;
        return true;
    }
    public bool UnloadTransport(Unit transport,out string message)
    {
        if(Finished||transport.Kind!=Kind.Lifter||!transport.Ready||!Units.Contains(transport)||transport.Passengers.Count==0)
        {message=Loc.T("Select a loaded lifter to unload.");return false;}
        var dropped=new List<Unit>();
        foreach(var rider in transport.Passengers.ToArray())
        {
            var landing=LandingSpot(transport.Team,transport.Position,dropped.Count);
            if(landing==null)continue;
            rider.Position=landing.Value;rider.Goal=landing.Value;rider.Path.Clear();rider.RepathAt=Time+.5f;
            rider.Revision++;Units.Add(rider);dropped.Add(rider);transport.Passengers.Remove(rider);
        }
        if(dropped.Count==0){message=Loc.T("No clear ground to unload onto.");return false;}
        transport.Revision++;
        message=Loc.F("Unloaded {0} units.",dropped.Count);
        if(transport.Team==0)Notice=message;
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
public partial class Main
{
    private bool transportHintShown;
    // Right-clicking a friendly lifter with infantry selected loads them; the sidebar button or U unloads.
    private bool TransportInput(InputEvent e)
    {
        if(!running||BattleSuspended||sim.Finished||IsParticipantSpectator||replaySession!=null)return false;
        if(e is InputEventKey key&&key.Pressed&&!key.Echo&&key.Keycode==Key.U)
        {
            UnloadSelectedTransport();
            return true;
        }
        return false;
    }
    private void UnloadSelectedTransport()
    {
        if(!running||BattleSuspended||sim.Finished||IsParticipantSpectator||replaySession!=null)return;
        var lifter=sim.Units.FirstOrDefault(u=>u.Alive&&u.Team==0&&u.Kind==Kind.Lifter&&selected.Contains(u.Id));
        if(lifter==null)return;
        sim.UnloadPlayerTransport(lifter,out string message);lastEvent=message;UpdateTransportButton();
    }
    // Called from the order path when the player right-clicks a friendly lifter.
    private bool TryLoadOnto(Unit lifter)
    {
        if(!running||BattleSuspended||sim.Finished||IsParticipantSpectator||replaySession!=null)return false;
        var troops=sim.Units.Where(u=>selected.Contains(u.Id)&&u.Id!=lifter.Id).ToArray();
        if(!sim.LoadPlayerTransport(0,lifter,troops,out string message)){lastEvent=message;return false;}
        selected.Clear();selected.Add(lifter.Id);
        lastEvent=message;
        if(!transportHintShown){transportHintShown=true;lastEvent=message+" "+Loc.T("Press U to unload.");}
        return true;
    }
    private void UpdateTransportButton()
    {
        if(transportButton==null)return;
        var lifter=sim.Units.FirstOrDefault(u=>u.Alive&&u.Team==0&&u.Kind==Kind.Lifter&&selected.Contains(u.Id));
        transportButton.Visible=running&&lifter!=null;
        if(lifter==null)return;
        transportButton.Text=Loc.F("Unload [U] / cargo {0}/{1}",lifter.Passengers.Count,Simulation.LifterCapacity);
        transportButton.Disabled=lifter.Passengers.Count==0||BattleSuspended||sim.Finished;
    }
    private Button transportButton=null!;
    private void SetupTransportButton()
    {
        transportButton=ButtonAt(ui,"Unload [U]",new(205,275),new(300,32),UnloadSelectedTransport);
        transportButton.Visible=false;
        transportButton.TooltipText=Loc.T("Right-click a friendly lifter with infantry to load them (up to four). Press U to unload them onto the nearest clear ground. A lifter is unarmed: if it is shot down the passengers are lost with it.");
    }
    // A twin-rotor airlift silhouette, with the cargo bay open while it carries troops.
    private void DrawLifter(Unit u,Vector2 p,Color color)
    {
        var body=new Color("d2c6ac");var dark=new Color("29383e");
        var nose=new Vector2(u.Facing.X-u.Facing.Y,(u.Facing.X+u.Facing.Y)*.57f).Normalized();
        var side=new Vector2(-nose.Y,nose.X);
        Vector2 P(float x,float y)=>p+nose*x+side*y;
        DrawColoredPolygon(new[]{P(18,0),P(12,-5),P(-12,-5),P(-17,-3),P(-17,3),P(-12,5),P(12,5)},dark);
        DrawColoredPolygon(new[]{P(16,0),P(10,-3.5f),P(-12,-3.5f),P(-15,0),P(-12,3.5f),P(10,3.5f)},body);
        DrawMultiline(new[]{P(-10,-4),P(7,-4),P(-10,4),P(7,4)},color,1.5f,true);
        DrawMultiline(new[]{p-side*17,p+side*17},dark,3,true);
        DrawMultiline(new[]{p-side*4,p-side*15},new Color("9b907b"),2.4f,true);
        DrawMultiline(new[]{p+side*4,p+side*15},new Color("9b907b"),2.4f,true);
        foreach(var rotor in new[]{p-side*17,p+side*17})
        {
            DrawCircle(rotor,6,new Color("1b2731"));
            DrawArc(rotor,5.6f,0,Mathf.Tau,20,new Color("d9ceb7"),1.2f,true);
            DrawLine(rotor-new Vector2(4,0),rotor+new Vector2(4,0),new Color("5c6f7d"),.9f,true);
        }
        DrawLine(p-nose*6,p+nose*10,new Color("18232c"),2,true);
        if(u.Passengers.Count>0)
        {
            // The bay glows amber while it carries troops and shows their number as pips.
            DrawColoredPolygon(new[]{P(-9,-2),P(-3,-2),P(-3,2),P(-9,2)},new Color("ffd19a"));
            for(int i=0;i<u.Passengers.Count;i++)
                DrawCircle(p-side*6+side*i*3.4f+nose*2,1.4f,new Color("ffd19a"));
        }
        DrawCircle(p+nose*15,1.3f,color.Lightened(.35f));
    }
}
