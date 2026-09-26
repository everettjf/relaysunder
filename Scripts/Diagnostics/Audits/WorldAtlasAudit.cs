// WorldAtlasAudit.cs — 检查世界图集地图的生成、发展空间与战斗条件。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：Run、VerifyDevelopment、Verify、VerifyCombat。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
namespace SignalFront;
/// <summary>检查世界图集地图的生成、发展空间与战斗条件。</summary>
internal static class WorldAtlasAudit
{
    internal static void Run(SceneTree tree)
    {
        try{Verify();VerifyDevelopment();tree.Quit();}
        catch(Exception e){GD.PrintErr("WORLD_ATLAS_FAILED "+e);tree.Quit(1);}
    }
    private static void VerifyDevelopment()
    {
        foreach(int index in new[]{13,18,24})
        {
            var map=Maps.All[index];
            var setup=new MatchParticipants(MatchParticipants.FreeForAll(map.Players,false).Players,battlefield:(ParticipantMap)(index-WorldAtlas.FirstIndex+5));
            var world=new Simulation(participants:setup,adaptiveParticipantLayout:true,startingCredits:5000,wideOreFields:true);
            for(int tick=0;tick<5400&&!world.Finished;tick++){world.TickHybridAi();world.Tick(1f/30);}
            foreach(var seat in setup.Players)
                if(world.Teams[seat.Id].Produced==0||!world.Units.Any(u=>u.Team==seat.Id&&u.Building&&u.Kind!=Kind.Base))
                    throw new Exception(map.Name+": computer did not develop owner "+seat.Id);
            GD.Print($"ATLAS_DEVELOPMENT_OK {map.Name} owners={map.Players} seconds={world.Time:F0} produced={string.Join(',',world.Teams.Select(t=>t.Produced))}");
        }
    }
    internal static void Verify()
    {
            VerifyPedestrianLayouts();
            VerifyRoadsideLayouts();
            int total=0;var navalFailures=new List<string>();
            for(int index=WorldAtlas.FirstIndex;index<Maps.All.Length;index++)
            {
                var map=Maps.All[index];
                void Require(bool ok,string reason){if(!ok)throw new Exception(map.Name+": "+reason);}
                Require(map.Width*map.Height>=96*72*5,"less than five times old largest area");
                Require(map.Spawns?.Length==map.Players,"spawn count");
                var config=new MatchParticipants(MatchParticipants.FreeForAll(map.Players).Players,battlefield:(ParticipantMap)(5+index-WorldAtlas.FirstIndex));
                var sim=new Simulation(index,participants:config){ComputerEnabled=false};
                var seen=new HashSet<Vector2I>();var queue=new Queue<Vector2I>();
                var start=Simulation.Cell(map.Spawns![0]);seen.Add(start);queue.Enqueue(start);
                var directions=new[]{Vector2I.Left,Vector2I.Right,Vector2I.Up,Vector2I.Down};
                while(queue.TryDequeue(out var p))foreach(var direction in directions)
                {var next=p+direction;if(sim.Terrain(next)&&sim.HeightStep(p,next)&&seen.Add(next))queue.Enqueue(next);}
                Require(map.Spawns.All(s=>seen.Contains(Simulation.Cell(s))),"disconnected bases");
                Require(map.Ore.All(s=>seen.Contains(Simulation.Cell(s))),"unreachable mineral field");
                Require(seen.Contains(Simulation.Cell(map.Relay!.Value)),"unreachable relay");
                Require(map.Water?.Length>400,"naval water absent");
                var remaining=new HashSet<Vector2I>(sim.Water);int sharedSea=0,largestSea=0;
                while(remaining.Count>0)
                {
                    var component=new List<Vector2I>();var seaQueue=new Queue<Vector2I>();
                    var seed=remaining.First();remaining.Remove(seed);seaQueue.Enqueue(seed);
                    while(seaQueue.TryDequeue(out var cell))
                    {component.Add(cell);foreach(var direction in directions)if(remaining.Remove(cell+direction))seaQueue.Enqueue(cell+direction);}
                    largestSea=Math.Max(largestSea,component.Count);
                    if(component.Count<300)continue;
                    int owners=map.Spawns.Count(s=>component.Any(c=>s.DistanceSquaredTo(c)<60*60));
                    sharedSea=Math.Max(sharedSea,owners);
                    if(owners>=2)
                    {
                        var destination=component.OrderByDescending(c=>((Vector2)c).DistanceSquaredTo(seed)).First();
                        Require(sim.FindPath(seed,destination,sea:true).Count>0,"shared water cannot be navigated");
                    }
                }
                if(sharedSea<2)navalFailures.Add(map.Name);
                GD.Print($"ATLAS_NAVAL_OK {map.Name} sharedOwners={sharedSea} largestWater={largestSea}");
                Require(map.Landscape!.Count(o=>o.Kind>=LandscapeObjectKind.Apartment)>=30,"insufficient city buildings");
                Require(map.Landscape!.Any(o=>o.Kind is LandscapeObjectKind.Pine or LandscapeObjectKind.Broadleaf),"forest absent");
                Require(map.Plateaus!.Length>0,"hills absent");
                Require(sim.Ores.Take(map.Players).All(o=>o.Grade==OreGrade.Standard),"unequal opening ore grades");
                var wealth=Enumerable.Range(0,map.Players).Select(owner=>sim.Ores.Where((o,i)=>i%map.Players==owner).Sum(o=>o.Amount)).ToArray();
                Require(wealth.Distinct().Count()==1,"authored resource allotments differ");
                var aircraft=sim.Spawn(0,Kind.Wisp,map.Spawns[0]);
                Require(sim.CanMoveTo(aircraft,sim.Water.First())&&sim.CanMoveTo(aircraft,sim.Rocks.First()),"aircraft cannot cross sea or city footprints");
                for(int tick=0;tick<600;tick++)sim.Tick(1f/30);
                Require(Enumerable.Range(0,map.Players).All(owner=>sim.Teams[owner].Credits>1200||sim.Units.Any(u=>u.Team==owner&&u.Kind==Kind.Harvester&&u.Cargo>0)),"starting harvesters failed to collect resources");
                var restored=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(sim.Snapshot())));
                Require(restored.Width==sim.Width&&restored.Teams.Length==map.Players&&restored.WorldHash()==sim.WorldHash(),"save round trip changed world");
                VerifyCombat(index,config,Require);
                GD.Print($"ATLAS_MAP_OK {index} {map.Name} players={map.Players} size={map.Width}x{map.Height} connected={seen.Count} sea={map.Water!.Length} buildings={map.Landscape!.Count(o=>o.Kind>=LandscapeObjectKind.Apartment)} trees={map.Landscape!.Count(o=>o.Kind<=LandscapeObjectKind.Broadleaf)} heightRuns={map.Plateaus.Length}");
                total++;
            }
            if(navalFailures.Count>0)throw new Exception("No shared naval theater: "+string.Join(", ",navalFailures));
            if(total!=WorldAtlas.Briefs.Length||total<33)throw new Exception("Atlas must include all original-map remasters");
            GD.Print($"WORLD_ATLAS_OK {total} maps; 2–6 owners; ground connectivity and snapshot equality");
    }
    // Independently flood the final collision grid, then check every perimeter cell.
    // This detects later tree placement, shore pinches and sealed courtyards, not just
    // non-overlapping rectangles. Runtime unit-radius/path tests follow version wiring.
    private static void VerifyPedestrianLayouts()
    {
        const int revision=3;
        var maps=WorldAtlas.Build(revision);
        foreach(var map in maps)
        {
            var blocked=new HashSet<Vector2I>(map.Rocks.Concat(map.Water??Array.Empty<Vector2I>()));
            var heights=new Dictionary<Vector2I,int>();
            foreach(var plateau in map.Plateaus!)
                for(int y=plateau.Y;y<plateau.Y+plateau.Height;y++)
                for(int x=plateau.X;x<plateau.X+plateau.Width;x++)heights[new(x,y)]=plateau.Level;
            var seen=new HashSet<Vector2I>();var queue=new Queue<Vector2I>();
            var start=Simulation.Cell(map.Spawns![0]);seen.Add(start);queue.Enqueue(start);
            while(queue.TryDequeue(out var cell))foreach(var d in new[]{Vector2I.Left,Vector2I.Right,Vector2I.Up,Vector2I.Down})
            {
                var next=cell+d;
                if(next.X<0||next.Y<0||next.X>=map.Width||next.Y>=map.Height||blocked.Contains(next)||
                    Math.Abs(heights.GetValueOrDefault(cell)-heights.GetValueOrDefault(next))>1||!seen.Add(next))continue;
                queue.Enqueue(next);
            }
            int buildings=0;
            foreach(var item in map.Landscape!.Where(o=>o.Kind>=LandscapeObjectKind.Apartment))
            {
                var origin=Simulation.Cell(item.Position);
                // Deliberately don't call the generator's perimeter helper in this assertion.
                for(int y=origin.Y-1;y<=origin.Y+item.Footprint.Y;y++)
                for(int x=origin.X-1;x<=origin.X+item.Footprint.X;x++)
                {
                    if(x>=origin.X&&x<origin.X+item.Footprint.X&&y>=origin.Y&&y<origin.Y+item.Footprint.Y)continue;
                    var point=new Vector2I(x,y);
                    if(blocked.Contains(point)||heights.GetValueOrDefault(point)!=0||!seen.Contains(point))
                        throw new Exception($"{map.Name}: unusable pedestrian gap {point} at {origin}");
                }
                buildings++;
            }
            if(buildings<30||map.LayoutRevision!=revision||map.Spawns.Any(p=>!seen.Contains(Simulation.Cell(p)))||
                map.Ore.Any(p=>!seen.Contains(Simulation.Cell(p)))||!seen.Contains(Simulation.Cell(map.Relay!.Value)))
                throw new Exception(map.Name+": pedestrian layout lost city density or strategic connectivity");
            int mapIndex=WorldAtlas.FirstIndex+Array.IndexOf(maps,map);
            var sim=new Simulation(mapIndex,atlasLayoutRevision:revision){ComputerEnabled=false};
            var plot=map.Landscape!.First(o=>o.Kind>=LandscapeObjectKind.Apartment);
            var originPoint=plot.Position+new Vector2(-1,-1);
            var destination=plot.Position+new Vector2(plot.Footprint.X,-1);
            var soldier=sim.Spawn(0,Kind.Infantry,originPoint);
            if(!sim.CanMoveTo(soldier,destination)||sim.FindPath(originPoint,destination).Count==0)
                throw new Exception(map.Name+": soldier cannot plan alley traversal");
            sim.Order(soldier,"move",-1,destination,"Pedestrian passage",true);
            for(int tick=0;tick<300;tick++)sim.Tick(1f/30);
            if(soldier.Position.DistanceTo(destination)>.75f)
                throw new Exception($"{map.Name}: soldier blocked in alley {soldier.Position} -> {destination}");
            var snapshot=sim.Snapshot();
            var restored=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(snapshot)));
            if(snapshot.Version!=8||restored.AtlasLayoutRevision!=revision||restored.WorldHash()!=sim.WorldHash())
                throw new Exception(map.Name+": current layout save mismatch");
            snapshot.AtlasLayoutRevision=4;
            bool rejected=false;
            try{SaveGame.Decode(SaveGame.Encode(snapshot));}catch(System.IO.InvalidDataException){rejected=true;}
            if(!rejected)throw new Exception("Unknown atlas layout accepted");
            GD.Print($"ATLAS_PEDESTRIAN_OK {map.Name} buildings={buildings} connected={seen.Count} soldier-traversal/current-save/invalid-version");
        }
    }
    private static void VerifyRoadsideLayouts()
    {
        for(int index=WorldAtlas.FirstIndex;index<Maps.All.Length;index++)
        {
            var map=Maps.All[index];var previous=Maps.Get(index,true,2);
            var added=map.Landscape!.Except(previous.Landscape!).ToArray();
            if(map.Style==TerrainStyle.Oil)
            {if(added.Length!=0)throw new Exception("Oil tank district acquired office strongpoints");continue;}
            if(added.Length<map.Players||added.Length>map.Players*3)
                throw new Exception($"{map.Name}: missing or excessive roadside offices ({added.Length})");
            if(!previous.Landscape!.All(map.Landscape!.Contains))
                throw new Exception(map.Name+": roadside addition moved historical scenery");
            var s=new Simulation(index,officeGarrisons:true){ComputerEnabled=false};
            foreach(var item in added)
            {
                var office=s.Offices.Single(o=>o.Plot.Position==item.Position);
                var roadPoints=map.Roads!.SelectMany(road=>road.Zip(road.Skip(1))).Select(pair=>
                {
                    var delta=pair.Second-pair.First;
                    return pair.First+delta*Math.Clamp((office.Plot.Entrance-pair.First).Dot(delta)/MathF.Max(.001f,delta.LengthSquared()),0,1);
                }).OrderBy(p=>p.DistanceSquaredTo(office.Plot.Entrance)).ToArray();
                var position=(Vector2)Simulation.Cell(roadPoints[0]);
                var soldier=s.Spawn(0,Kind.Infantry,position);s.RefreshVision();
                if(!s.CanMoveTo(soldier,position)||s.ObserveOffice(0,office.Plot.Id)?.Visible!=true||
                    !s.EnterOffice(soldier,office.Plot.Id,out _))
                    throw new Exception($"{map.Name}: roadside office not discoverable/reachable at {item.Position}");
                for(int tick=0;tick<360&&!office.Occupants.Contains(soldier);tick++)s.Tick(1f/30);
                if(!office.Occupants.Contains(soldier))throw new Exception(map.Name+": roadside soldier never reaches office");
            }
            // The continuous road center retains three cells of obstacle clearance; sample
            // every half-cell independently of placement to catch diagonal corners too.
            foreach(var road in map.Roads!)foreach(var pair in road.Zip(road.Skip(1)))
            {
                int steps=(int)MathF.Ceiling(pair.First.DistanceTo(pair.Second)*2);
                for(int step=0;step<=steps;step++)
                {
                    var point=pair.First.Lerp(pair.Second,step/(float)Math.Max(1,steps));
                    foreach(var item in added)
                    for(int x=0;x<item.Footprint.X;x++)for(int y=0;y<item.Footprint.Y;y++)
                        if(point.DistanceTo(item.Position+new Vector2(x,y))<2.99f)
                            throw new Exception(map.Name+": roadside footprint narrowed main road");
                }
            }
            GD.Print($"ATLAS_ROADSIDE_OK map={index} offices={added.Length} road-sight/actual-entry/clearance/unchanged-old-scenery");
        }
    }
    private static void VerifyCombat(int index,MatchParticipants config,Action<bool,string> require)
    {
        Unit? tank=null,ship=null,hostileShip=null,plane=null,target=null;Vector2 origin=default;
        Simulation Create()
        {
            var world=new Simulation(index,participants:config){ComputerEnabled=false};
            var map=Maps.All[index];origin=map.Spawns![0]+new Vector2(0,4);
            tank=world.Spawn(0,Kind.Tank,origin);
            var water=world.Water.First(c=>Enumerable.Range(-3,7).All(x=>Enumerable.Range(-3,7).All(y=>world.SeaWalkable(c+new Vector2I(x,y)))));
            ship=world.Spawn(0,Kind.Tidebreaker,water);hostileShip=world.Spawn(1,Kind.Tidebreaker,water+new Vector2I(3,0));
            plane=world.Spawn(0,Kind.Hornet,map.Relay!.Value+new Vector2(0,4));
            target=world.Spawn(1,Kind.Tank,map.Relay.Value+new Vector2(2,4));
            world.RefreshVision();return world;
        }
        var (_,report)=ReplayRunner.RecordAndVerify("atlas combat",Create,240,(world,tick)=>
        {
            if(tick!=0)return;
            world.Order(tank!,"move",-1,Maps.All[index].Ore[config.Players.Count],"Atlas road transit",true);
            world.Order(ship!,"attack",hostileShip!.Id,hostileShip.Position,"Atlas naval engagement",true);
            world.Order(plane!,"attack",target!.Id,target.Position,"Atlas air strike",true);
        },_=>{},hybridRuleLayer:false);
        require(tank!.Position.DistanceTo(origin)>2,"armored column failed to leave its starting road");
        require(hostileShip!.Hp<hostileShip.MaxHp,"naval weapons failed to damage hostile vessel");
        require(target!.Hp<target.MaxHp,"aircraft failed to strike ground target");
        require(report.Contains("REPLAY_MATCH_OK"),report);
        GD.Print("ATLAS_COMBAT_REPLAY_OK "+Maps.All[index].Name+" "+report);
    }
}
