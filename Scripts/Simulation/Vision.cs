// Vision.cs — 维护探索、当前视野与武器视线，区分空中和地面阻挡。
// 学习顺序：Scripts/Simulation.cs → 当前文件 → Scripts/Simulation/RuleCapabilities.cs。
// 使用方式：从 Simulation 的调用点进入；修改状态、遍历顺序或规则门槛时同步检查快照和回放。
// 阅读入口：ClearShot、RefreshVision。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
namespace SignalFront;
// 本分文件负责：维护探索、当前视野与武器视线，区分空中和地面阻挡；与同名 partial 类型共享状态。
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
    // Ground obstacles do not intersect the fire of anything flying over them. An aircraft shoots over
    // rock at surface targets exactly as it already did at other aircraft; only a unit on the ground
    // keeps terrain cover, in both directions. Cruise missiles arc over rocks.
    public bool ClearWeaponLine(Unit attacker,Unit target)=>(attacker.Kind==Kind.Atlas||attacker.Airborne)||ClearShot(attacker.Position,target.Position);
    public bool ClearShot(Vector2 from,Vector2 to)
    {
        int steps=Math.Max(1,(int)(from.DistanceTo(to)*5));
        for(int i=1;i<steps;i++)if(Rocks.Contains(Cell(from.Lerp(to,(float)i/steps))))return false;
        return true;
    }
    public void RefreshVision()
    {
        // Capture changes seen during the previous interval before a scout leaves or dies.
        RememberOfficeStates();
        Array.Clear(Visible);
        foreach(var u in Units.Where(u=>u.Ready))
        {
            // H2/H3 extends sight by one/two cells. Scan the full radius, including the H3 rim.
            float radius=(u.Airborne?6:u.Kind==Kind.Wall?1.5f:u.Building?4.5f:u.Kind==Kind.Harvester?3.5f:5.5f)
                +(u.Building?0:Math.Max(0,ElevationAt(Cell(u.Position))-1));
            var center=Cell(u.Position);
            int scanRadius=Mathf.CeilToInt(radius);
            for(int x=Math.Max(0,center.X-scanRadius);x<=Math.Min(Width-1,center.X+scanRadius);x++)
            for(int y=Math.Max(0,center.Y-scanRadius);y<=Math.Min(Height-1,center.Y+scanRadius);y++)
            {if(Visible[u.Team,x,y])continue;var p=new Vector2(x,y);if(p.DistanceTo(u.Position)<=radius&&(u.Airborne||ClearShot(u.Position,p))){Visible[u.Team,x,y]=true;Explored[u.Team,x,y]=true;}}
        }
        RevealOffices();
        RevealRelay();
        if(Participants is {SharedAllianceVision:true})
            for(int viewer=0;viewer<Teams.Length;viewer++)
            for(int owner=0;owner<Teams.Length;owner++)
            {
                if(viewer==owner||!AreAllied(viewer,owner))continue;
                for(int x=0;x<Width;x++)for(int y=0;y<Height;y++)
                {Visible[viewer,x,y]|=Visible[owner,x,y];Explored[viewer,x,y]|=Explored[owner,x,y];}
            }
        RememberOfficeStates(); // Include newly revealed and alliance-shared sight.
        for(int team=0;team<Teams.Length;team++)foreach(var ore in Ores)
            if(IsVisible(team,ore.Position))knownOre[(team,ore.Id)]=ore.Amount;
        visionAt=Time+.25f;
    }
}
