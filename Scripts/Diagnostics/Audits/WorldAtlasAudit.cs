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
