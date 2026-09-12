using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
namespace SignalFront;
public sealed partial class Simulation
{
    public readonly bool[,,] Visible;
    public readonly bool[,,] Explored;
    private float visionAt;
    private readonly Dictionary<(int Team,int Ore),int> knownOre = new();
    public int KnownOreAmount(int team,Ore ore)=>knownOre.GetValueOrDefault((team,ore.Id),-1);
    public bool IsVisible(int team,Vector2 p)
    {var c=Cell(p);return c.X>=0&&c.Y>=0&&c.X<Width&&c.Y<Height&&Visible[team,c.X,c.Y];}
    public bool IsExplored(int team,Vector2 p)
    {var c=Cell(p);return c.X>=0&&c.Y>=0&&c.X<Width&&c.Y<Height&&Explored[team,c.X,c.Y];}
    public bool CanSee(int team,Unit u)=>u.Team==team||IsVisible(team,u.Position);
    // Ground obstacles do not intersect combat between two airborne units.
    // Cruise missiles arc over rocks; other ground/mixed weapons retain cover.
    public bool ClearWeaponLine(Unit attacker,Unit target)=>(attacker.Kind==Kind.Atlas||attacker.Airborne&&target.Airborne)||ClearShot(attacker.Position,target.Position);
    public bool ClearShot(Vector2 from,Vector2 to)
    {
        int steps=Math.Max(1,(int)(from.DistanceTo(to)*5));
        for(int i=1;i<steps;i++)if(Rocks.Contains(Cell(from.Lerp(to,(float)i/steps))))return false;
        return true;
    }
    public void RefreshVision()
    {
        Array.Clear(Visible);
        foreach(var u in Units.Where(u=>u.Ready))
        {
            // High ground sees one tile further; on the shipped maps every walkable cell is level zero, so
            // this only takes effect on terrain that actually has height.
            float radius=(u.Airborne?6:u.Building?4.5f:u.Kind==Kind.Harvester?3.5f:5.5f)
                +(u.Building?0:Math.Max(0,ElevationAt(Cell(u.Position))-1));
            var center=Cell(u.Position);
            for(int x=Math.Max(0,center.X-6);x<=Math.Min(Width-1,center.X+6);x++)
            for(int y=Math.Max(0,center.Y-6);y<=Math.Min(Height-1,center.Y+6);y++)
            {var p=new Vector2(x,y);if(p.DistanceTo(u.Position)<=radius&&(u.Airborne||ClearShot(u.Position,p))){Visible[u.Team,x,y]=true;Explored[u.Team,x,y]=true;}}
        }
        RevealRelay();
        for(int team=0;team<2;team++)foreach(var ore in Ores)
            if(IsVisible(team,ore.Position))knownOre[(team,ore.Id)]=ore.Amount;
        visionAt=Time+.25f;
    }
}
public partial class Main
{
    private void DrawFogAndMinimap()
    {
        if(!running)return;
        for(int y=0;y<sim.Height;y++)
        {
            int x=0;
            while(x<sim.Width)
            {
                if(sim.Visible[0,x,y]){x++;continue;}
                int start=x;bool explored=sim.Explored[0,x,y];
                while(++x<sim.Width&&!sim.Visible[0,x,y]&&sim.Explored[0,x,y]==explored){}
                var first=Project(new(start,y));var last=Project(new(x-1,y));
                DrawColoredPolygon(new[]{first+new Vector2(0,sim.ExpandedMap?-12:-12.5f),last+new Vector2(sim.ExpandedMap?21:21.5f,0),last+new Vector2(0,sim.ExpandedMap?12:12.5f),first+new Vector2(sim.ExpandedMap?-21:-21.5f,0)},
                    sim.ExpandedMap?new Color(.10f,.15f,.21f,explored?.38f:.58f):
                    explored?new Color(.025f,.045f,.06f,.7f):new Color("19212d"));
            }
        }
        var mapEdge=new[]{Project(new(-.5f,-.5f)),Project(new(sim.Width-.5f,-.5f)),
            Project(new(sim.Width-.5f,sim.Height-.5f)),Project(new(-.5f,sim.Height-.5f)),Project(new(-.5f,-.5f))};
        DrawPolyline(mapEdge,new Color("354151"),1,true);
        foreach(var ore in sim.Ores.Where(o=>sim.IsExplored(0,o.Position)))
        {
            int amount=sim.KnownOreAmount(0,ore);
            WorldLabel(Project(ore.Position)+new Vector2(0,22),amount<0?"?":$"{amount}",12,sim.IsVisible(0,ore.Position)?new Color("e7b967"):new Color("877b62"));
        }
    }
    private int MinimapVisibility(int x,int y)=>!sim.Explored[0,x,y]?(sim.ExpandedMap?(sim.Water.Contains(new(x,y))?5:6):0):(sim.Visible[0,x,y]?2:1)+(sim.Water.Contains(new(x,y))?2:0);
    private void DrawMinimap()
    {
        if(!running)return;
        var corner=minimapOrigin;var cell=minimapCell;
        DrawRect(new Rect2(corner-new Vector2(6,20),new(156,132)),new Color("202732"));
        DrawString(font,corner-new Vector2(0,5),"MAP / CLICK TO VIEW",HorizontalAlignment.Left,-1,12,cyan);
        // Adjacent cells with identical visibility form one rectangle. Keep dynamic
        // markers separate so unit movement never needs a terrain texture upload.
        for(int y=0;y<sim.Height;y++)
        {
            int x=0;
            while(x<sim.Width)
            {
                int start=x,state=MinimapVisibility(x,y);
                while(++x<sim.Width&&MinimapVisibility(x,y)==state){}
                var color=state switch {6=>new Color("303b40"),5=>new Color("173343"),4=>new Color("28799a"),3=>new Color("193c52"),2=>new Color("46546a"),1=>new Color("2c3544"),_=>new Color("0a151d")};
                DrawRect(new Rect2(corner+new Vector2(start,y)*cell,new Vector2(x-start,1)*cell),color);
            }
        }
        foreach(var ore in sim.Ores.Where(o=>sim.KnownOreAmount(0,o)!=0&&sim.IsExplored(0,o.Position)))DrawCircle(corner+ore.Position*cell,2,new Color("e7b967"));
        foreach(var u in sim.Units.Where(u=>u.Alive&&sim.CanSee(0,u))){var position=corner+u.Position*cell;var color=u.Team==0?cyan:red;if(u.Airborne)DrawArc(position,3,0,Mathf.Tau,10,color,1,true);else DrawCircle(position,u.Building?3:2,color);}
        var relayMarker=corner+sim.RelayPosition*cell;
        var relayColor=sim.RelayContested?new Color("e7b967"):sim.RelayOwner==0?cyan:sim.RelayOwner==1?red:muted;
        DrawRect(new Rect2(relayMarker-new Vector2(3,3),new(6,6)),relayColor);
        var center=Unproject(battleCenter);
        if(center.X>=0&&center.Y>=0&&center.X<sim.Width&&center.Y<sim.Height)
            DrawArc(corner+center*cell,4,0,Mathf.Tau,16,Colors.White,1,true);
    }
}
