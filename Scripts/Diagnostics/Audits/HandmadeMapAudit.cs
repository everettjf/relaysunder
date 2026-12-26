// HandmadeMapAudit.cs — 检查十张手工地图的对称与公平（各出生点到中继、矿点和邻居的地面路程，矿点品级，桥梁与科技点），并导出俯视设计图。
// 学习顺序：Scripts/Core/Maps/MapCanvas.cs → Scripts/Core/Maps/HandmadeMaps.cs → WorldAtlasAudit.cs → 当前诊断。
// 使用方式：用 DiagnosticHost.tscn 运行 --handmade-map-audit（无头）；--handmade-only=<序号> 选图，--handmade-dump=<目录> 另存 PNG（默认 .build-cache/handmade），--handmade-matches=<分钟> 追加电脑对局。只读地图定义和独立的模拟实例，不写存档。
// 阅读入口：Run、Verify、Dump、Match。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
namespace SignalFront;

/// <summary>检查手工地图的公平性并导出俯视设计图。</summary>
internal static class HandmadeMapAudit
{
    private static readonly Vector2I[] Directions={Vector2I.Left,Vector2I.Right,Vector2I.Up,Vector2I.Down};
    internal static int FirstIndex=>Maps.All.Length-HandmadeMaps.Briefs.Length;

    internal static void Run(SceneTree tree)
    {
        try
        {
            string folder=OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith("--handmade-dump="))?["--handmade-dump=".Length..]??".build-cache/handmade";
            float minutes=float.Parse(OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith("--handmade-matches="))?["--handmade-matches=".Length..]??"0",System.Globalization.CultureInfo.InvariantCulture);
            string? only=OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith("--handmade-only="))?["--handmade-only=".Length..];
            System.IO.Directory.CreateDirectory(folder);
            var failures=new List<string>();
            for(int index=FirstIndex;index<Maps.All.Length;index++)
            {
                if(only!=null&&!only.Split(',').Contains((index-FirstIndex+1).ToString()))continue;
                var world=Create(index,false);
                world.Tick(1f/30);
                failures.AddRange(Verify(index,world));
                Dump(index,world,folder);
                if(minutes>0)failures.AddRange(Match(index,minutes));
            }
            if(failures.Count>0)throw new Exception(string.Join("\n",failures));
            GD.Print($"HANDMADE_MAPS_OK {HandmadeMaps.Briefs.Length} maps; symmetric routes, ore, bridges and tech sites");
            tree.Quit();
        }
        catch(Exception e){GD.PrintErr("HANDMADE_MAPS_FAILED "+e);tree.Quit(1);}
    }

    private static Simulation Create(int index,bool computer)
    {
        var map=Maps.All[index];
        var players=MatchParticipants.FreeForAll(map.Players,false).Players.Select(p=>p with
            {Controller=ParticipantController.Computer,Faction=(Faction)(1+p.Id%3),Difficulty=OpponentDifficulty.Veteran}).ToArray();
        return new Simulation(participants:new MatchParticipants(players,battlefield:(ParticipantMap)(5+index-WorldAtlas.FirstIndex)),
            adaptiveParticipantLayout:true,startingCredits:5000,wideOreFields:true,officeGarrisons:true){ComputerEnabled=computer};
    }

    // Ground distance from one cell to every reachable cell, by the terrain and height rule units walk by.
    // Eight directions with a diagonal costing 1.4, in tenths, so a route's length depends little on its heading.
    private static Dictionary<Vector2I,int> Steps(Simulation world,Vector2 from)
    {
        var start=Simulation.Cell(from);var best=new Dictionary<Vector2I,int>{[start]=0};
        var queue=new PriorityQueue<Vector2I,int>();queue.Enqueue(start,0);
        while(queue.TryDequeue(out var cell,out int cost))
        {
            if(cost>best[cell])continue;
            for(int dy=-1;dy<=1;dy++)for(int dx=-1;dx<=1;dx++)
            {
                if(dx==0&&dy==0)continue;
                var next=cell+new Vector2I(dx,dy);
                if(!world.Terrain(next)||!world.HeightStep(cell,next))continue;
                if(dx!=0&&dy!=0)
                {
                    var a=cell+new Vector2I(dx,0);var b=cell+new Vector2I(0,dy);
                    if(!world.Terrain(a)||!world.Terrain(b)||!world.HeightStep(cell,a)||!world.HeightStep(a,next)||!world.HeightStep(cell,b)||!world.HeightStep(b,next))continue;
                }
                int total=cost+(dx!=0&&dy!=0?14:10);
                if(best.TryGetValue(next,out int known)&&known<=total)continue;
                best[next]=total;queue.Enqueue(next,total);
            }
        }
        return best.ToDictionary(p=>p.Key,p=>(p.Value+5)/10);
    }

    private static IEnumerable<string> Verify(int index,Simulation world)
    {
        var map=Maps.All[index];int n=map.Players;var problems=new List<string>();
        void Require(bool ok,string reason){if(!ok)problems.Add($"{map.Name}: {reason}");}
        // Rounded sixth-turns differ by a cell or two along a hundred-cell route; mirrors must agree exactly.
        // Mirrors agree to the cell, apart from the relay and tech sites, which sit on one side of an even-sized
        // map's centre line. Rounded sixth-turns add a few percent.
        float tolerance=n==6?1.08f:1.0001f;
        var steps=map.Spawns!.Select(s=>Steps(world,s)).ToArray();
        int Route(int owner,Vector2 to)=>steps[owner].GetValueOrDefault(Simulation.Cell(to),-1);
        bool Even(int[] values)=>values.All(v=>v>0)&&values.Max()<=values.Min()*tolerance+3;
        var relay=Enumerable.Range(0,n).Select(o=>Route(o,map.Relay!.Value)).ToArray();
        Require(Even(relay),"relay routes differ: "+string.Join(",",relay));
        int fields=map.Ore.Length/n;
        Require(map.Ore.Length==fields*n,"ore fields are not a multiple of the seats");
        var grades=new List<string>();
        for(int field=0;field<fields;field++)
        {
            var route=Enumerable.Range(0,n).Select(o=>Route(o,map.Ore[field*n+o])).ToArray();
            Require(Even(route),$"routes to ore field {field} differ: "+string.Join(",",route));
            var grade=Enumerable.Range(0,n).Select(o=>world.Ores[field*n+o].Grade).Distinct().ToArray();
            Require(grade.Length==1,$"ore field {field} has mixed grades");
            grades.Add($"{grade[0]}@{route[0]}");
        }
        Require(world.Ores[0].Grade==OreGrade.Standard&&world.Ores.Any(o=>o.Grade==OreGrade.Rich)&&world.Ores.Any(o=>o.Grade==OreGrade.Poor),"needs standard home, poor natural and rich forward fields");
        if(map.Name=="Ironjaw Strait")
        {
            // The forward pair should reward a fleet without putting the opening mine in gun range.
            var coastal=world.Ores.Where(o=>MathF.Abs(o.Position.Y-100)<.1f&&
                (MathF.Abs(o.Position.X-88)<.1f||MathF.Abs(o.Position.X-151)<.1f)).ToArray();
            Require(coastal.Length==2,"both seats need a coastal forward deposit");
            foreach(var ore in coastal)
                Require(world.Water.Any(cell=>world.SeaWalkable(cell)&&((Vector2)cell).DistanceTo(ore.Position)<=7.1f&&
                    world.ClearShot(cell,ore.Position)),"forward deposit lacks a clear frigate firing position: "+ore.Position);
            foreach(var ore in world.Ores.Where(o=>o.Position.X<45||o.Position.X>194).Take(2))
                Require(!world.Water.Any(cell=>((Vector2)cell).DistanceTo(ore.Position)<=7.1f),
                    "home mining starts in frigate range: "+ore.Position);
        }
        // Every seat sees the same set of distances to its rivals.
        var rivals=Enumerable.Range(0,n).Select(o=>Enumerable.Range(0,n).Where(x=>x!=o).Select(x=>Route(o,map.Spawns[x])).OrderBy(v=>v).ToArray()).ToArray();
        for(int rank=0;rank<n-1;rank++)Require(Even(rivals.Select(r=>r[rank]).ToArray()),$"distance to rival {rank} differs: "+string.Join(",",rivals.Select(r=>r[rank])));
        Require(rivals[0][0]>=90,"nearest rival is closer than 90 steps");
        if(n>2)Require(world.Bridges.Count==0,$"{world.Bridges.Count} bridges on a map that cannot share three fairly");
        else
        {
            // Each bridge must be the image of a bridge under the map's own symmetry (or its own image).
            bool mirrored=MathF.Abs(map.Spawns[0].Y-map.Spawns[1].Y)<.01f;
            Vector2 Image(Vector2 p)=>mirrored?new(map.Width-1-p.X,p.Y):new(map.Width-1-p.X,map.Height-1-p.Y);
            Require(world.Bridges.All(b=>world.Bridges.Any(o=>o.Center.DistanceTo(Image(b.Center))<1.5f)),"bridges are not symmetric: "+string.Join(" ",world.Bridges.Select(b=>b.Center)));
            var roadEnds=(map.Roads??Array.Empty<Vector2[]>())
                .SelectMany(road=>new[]{Simulation.Cell(road[0]),Simulation.Cell(road[^1])}).ToHashSet();
            Require(world.Bridges.Count==2,"expected a pair of bridge shortcuts");
            foreach(var bridge in world.Bridges)
                Require(roadEnds.Contains(bridge.EndA)&&roadEnds.Contains(bridge.EndB),
                    $"road approaches do not meet both banks of bridge {bridge.EndA}–{bridge.EndB}");
        }
        var derricks=world.TechSites.Where(t=>t.Kind==TechKind.OilDerrick).Select(t=>t.Position).ToArray();
        var nearest=Enumerable.Range(0,n).Select(o=>derricks.Select(d=>Route(o,d)).Where(v=>v>0).DefaultIfEmpty(-1).Min()).ToArray();
        // A derrick stands on one side of its field, chosen cell by cell, so allow the width of a field.
        Require(derricks.Length<n||nearest.All(v=>v>0)&&nearest.Max()<=nearest.Min()*tolerance+12,"derrick routes differ: "+string.Join(",",nearest));
        Require(derricks.Length==Math.Min(n,6),"not one derrick per seat");
        Require(map.Style==TerrainStyle.Oil||world.Offices.Count>=n*2,"fewer than two garrison buildings per seat");
        // The relay and every field must be reachable with every bridge down: bridges are shortcuts, never the only road.
        var dry=new HashSet<Vector2I>{Simulation.Cell(map.Spawns[0])};var frontier=new Queue<Vector2I>(dry);
        while(frontier.TryDequeue(out var cell))foreach(var d in Directions)
        {var next=cell+d;if(world.Terrain(next)&&!world.BridgeDeckAt(next)&&world.HeightStep(cell,next)&&dry.Add(next))frontier.Enqueue(next);}
        Require(dry.Contains(Simulation.Cell(map.Relay!.Value))&&map.Ore.All(o=>dry.Contains(Simulation.Cell(o)))&&map.Spawns.All(p=>dry.Contains(Simulation.Cell(p))),"something is reachable only over a bridge");
        Require(map.Ramps!.Length>0&&map.Ramps.Length<=map.Plateaus!.Sum(p=>p.Width)/3,"high ground needs ramps, and cliffs between them");
        GD.Print($"HANDMADE_MAP {index} {map.Name} seats={n} size={map.Width}x{map.Height} relay={relay[0]} rivals={string.Join("/",rivals[0])} ore={string.Join(" ",grades)} "+
            $"bridges={string.Join("|",world.Bridges.Select(b=>$"{b.EndA}-{b.EndB}"))} derricks={derricks.Length}@{nearest[0]} offices={world.Offices.Count} buildings={map.Landscape!.Count(o=>o.Kind>=LandscapeObjectKind.Apartment)} "+
            $"trees={map.Landscape!.Count(o=>o.Kind<LandscapeObjectKind.Apartment)} water={map.Water!.Length} high={map.Plateaus!.Sum(p=>p.Width)} ramps={map.Ramps.Length} problems={problems.Count}");
        return problems;
    }

    // Three pixels a cell, drawn from the same data the simulation reads; this is a design sheet, not game art.
    private static void Dump(int index,Simulation world,string folder)
    {
        var map=Maps.All[index];const int s=3;
        var image=Image.CreateEmpty(map.Width*s,map.Height*s,false,Image.Format.Rgb8);
        var ground=new Color("#"+map.GroundA);var wet=(map.Wetlands??Array.Empty<Vector2I>()).ToHashSet();
        var scenery=new Dictionary<Vector2I,Color>();
        var garrisons=world.Offices.Select(o=>o.Plot.Position).ToHashSet();
        foreach(var item in map.Landscape!)
        {
            var colour=item.Kind<LandscapeObjectKind.Apartment?new Color("2f6b3a"):garrisons.Contains(item.Position)?new Color("d9534f"):
                item.Kind is LandscapeObjectKind.Warehouse or LandscapeObjectKind.TankFarm?new Color("8a7f72"):new Color("c9c2b8");
            var origin=Simulation.Cell(item.Position);
            for(int dx=0;dx<item.Footprint.X;dx++)for(int dy=0;dy<item.Footprint.Y;dy++)scenery[origin+new Vector2I(dx,dy)]=colour;
        }
        void Fill(Vector2I cell,Color colour){for(int y=0;y<s;y++)for(int x=0;x<s;x++)image.SetPixel(cell.X*s+x,cell.Y*s+y,colour);}
        void Spot(Vector2 at,float radius,Color colour)
        {
            for(int y=(int)((at.Y-radius)*s);y<=(at.Y+radius+1)*s;y++)for(int x=(int)((at.X-radius)*s);x<=(at.X+radius+1)*s;x++)
                if(x>=0&&y>=0&&x<map.Width*s&&y<map.Height*s&&new Vector2(x/(float)s-.5f,y/(float)s-.5f).DistanceTo(at)<=radius)image.SetPixel(x,y,colour);
        }
        for(int y=0;y<map.Height;y++)for(int x=0;x<map.Width;x++)
        {
            var cell=new Vector2I(x,y);int level=world.ElevationAt(cell);
            var colour=world.Water.Contains(cell)?new Color("2d5f8f"):scenery.TryGetValue(cell,out var item)?item:world.Rocks.Contains(cell)?new Color("3b3836"):
                world.IsRamp(cell)?new Color("e09a3a"):level>0?ground.Lightened(.18f*level+.12f):wet.Contains(cell)?ground.Lerp(new Color("2d7f7f"),.45f):ground;
            Fill(cell,colour);
        }
        foreach(var road in map.Roads!)for(int i=1;i<road.Length;i++)
        {
            int count=(int)(road[i-1].DistanceTo(road[i])*s);
            for(int k=0;k<=count;k++){var p=road[i-1].Lerp(road[i],k/(float)Math.Max(1,count));int px=(int)((p.X+.5f)*s),py=(int)((p.Y+.5f)*s);if(px>=0&&py>=0&&px<map.Width*s&&py<map.Height*s)image.SetPixel(px,py,new Color("5a5046"));}
        }
        foreach(var bridge in world.Bridges)foreach(var cell in bridge.Deck)Fill(cell,new Color("8b5a2b"));
        foreach(var ore in world.Ores)Spot(ore.Position,ore.FieldRadius>0?ore.FieldRadius:2,ore.Grade switch{OreGrade.Rich=>new Color("ffd21f"),OreGrade.Poor=>new Color("9c8a3c"),_=>new Color("d8b83a")});
        foreach(var site in world.TechSites)Spot(site.Position,1.5f,site.Kind==TechKind.OilDerrick?new Color("111111"):new Color("ffffff"));
        Spot(map.Relay!.Value,2.5f,new Color("e83ad6"));
        for(int i=0;i<map.Spawns!.Length;i++){Spot(map.Spawns[i],3.5f,new Color("ffffff"));Spot(map.Spawns[i],2.2f,Color.FromHsv(i/(float)map.Players,.8f,.9f));}
        string path=System.IO.Path.Combine(folder,$"{index-FirstIndex+1:00}-{map.Name.Replace(' ','-').ToLowerInvariant()}.png");
        image.SavePng(path);
    }

    // One computer free-for-all per map: every seat has to build, mine and fight, or the layout is starving someone.
    private static IEnumerable<string> Match(int index,float minutes)
    {
        var map=Maps.All[index];var world=Create(index,true);var problems=new List<string>();
        int limit=(int)(minutes*60*30);
        for(int tick=0;tick<limit&&!world.Finished;tick++){world.TickHybridAi();world.Tick(1f/30);}
        var teams=world.Teams;
        for(int owner=0;owner<map.Players;owner++)
            if(teams[owner].Produced<8||!world.Units.Any(u=>u.Team==owner&&u.Building&&u.Kind!=Kind.Base)&&world.Base(owner).Alive)
                problems.Add($"{map.Name}: seat {owner} did not develop (produced {teams[owner].Produced})");
        if(teams.Sum(t=>t.Lost)==0)problems.Add(map.Name+": nobody fought");
        GD.Print($"HANDMADE_MATCH {index} {map.Name} seconds={world.Time:F0} finished={world.Finished} produced={string.Join(",",teams.Select(t=>t.Produced))} "+
            $"lost={string.Join(",",teams.Select(t=>t.Lost))} credits={string.Join(",",teams.Select(t=>t.Credits))} alive={string.Join(",",Enumerable.Range(0,map.Players).Select(o=>world.Base(o).Alive?1:0))}");
        return problems;
    }
}
