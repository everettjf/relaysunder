// CameraRenderFixtures.cs — 构造镜头审计使用的地面、空中与地形负载。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：PrepareGroundAndAirRenderFixtures、CreateTerrainPerformanceFixture。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;

namespace SignalFront;

// 本分文件负责：构造镜头审计使用的地面、空中与地形负载；与同名 partial 类型共享状态。
public partial class Main
{
    private (bool Photon,bool Cruise,bool PointDefense) PrepareGroundAndAirRenderFixtures()
    {
            if(OS.GetCmdlineUserArgs().Contains("--sidebar-render"))
            {
                sim=new Simulation(expandedMap:false){ComputerEnabled=false};selected.Clear();
                sim.Spawn(0,Kind.PowerPlant,new(3,13));sim.Spawn(0,Kind.Refinery,new(7,8));
                sim.Spawn(0,Kind.Barracks,new(6,12));sim.Spawn(0,Kind.Factory,new(8,14));
                sim.Spawn(0,Kind.PowerPlant,new(5,15));
                selected.Add(sim.Units.First(u=>u.Team==0&&u.Kind==Kind.Infantry).Id);
                sim.RefreshVision();lastEvent="Select a unit to command it. Choose BUILD or RECRUIT to expand your force.";
                model=RulesOnlyModel;
            }
            if(OS.GetCmdlineUserArgs().Contains("--production-progress-render"))
            {
                sim.Teams[0].Credits=4000;
                var barracks=sim.Units.First(u=>u.Team==0&&u.Kind==Kind.Barracks);
                selected.Clear();selected.Add(barracks.Id);
                sim.Enqueue(0,Kind.Infantry,barracks.Id,out _);
                barracks.Queue[0].Remaining=Content.Get(Kind.Infantry).Seconds*.4f;
                buildTab.Visible=false;trainTab.Visible=true;
            }
            bool photon=OS.GetCmdlineUserArgs().Contains("--photon-render-audit");
            if(photon)
            {
                sim.MutableUnits.RemoveAll(u=>u.Kind!=Kind.Base);sim.Rocks.Clear();selected.Clear();
                sim.Spawn(0,Kind.PowerPlant,new(7,12));
                sim.Spawn(0,Kind.Refinery,new(11,12));
                var tower=sim.Spawn(0,Kind.PhotonArray,new(8,8));selected.Add(tower.Id);
                if(OS.GetCmdlineUserArgs().Contains("--photon-links"))
                {
                    sim.Spawn(0,Kind.PowerPlant,new(3,15));sim.Spawn(0,Kind.PowerPlant,new(3,18));
                    sim.Spawn(0,Kind.PhotonArray,new(6,8));sim.Spawn(0,Kind.PhotonArray,new(8,5));
                }
                sim.Spawn(1,Kind.Tank,new(12,8));sim.RefreshVision();
                for(int i=0;i<15;i++)sim.Tick(1f/30);
            }
            if(OS.GetCmdlineUserArgs().Contains("--scout-route-render"))
            {
                sim=new Simulation(expandedMap:false){ComputerEnabled=false};sim.MutableUnits.RemoveAll(u=>!u.Building);sim.Rocks.Clear();selected.Clear();
                sim.Spawn(1,Kind.PowerPlant,new(13,9));sim.Spawn(1,Kind.Sentinel,new(10,10));
                var spotter=sim.Spawn(0,Kind.Wisp,new(8,5));sim.Order(spotter,"hold",-1,spotter.Position,"Fixture spotter",true);
                var scout=sim.Spawn(0,Kind.Wisp,new(2,10));scout.AiLevel=1;
                sim.Order(scout,"scout",30002,new(15,16),"Fixture patrol");scout.Source="Rules";scout.RepathAt=0;
                sim.RefreshVision();sim.TickHybridAi();selected.Add(scout.Id);
                if(scout.Path.Count<=1)throw new Exception("Scout render fixture did not produce an anti-air detour");
                camera.Offset+=battleCenter-Project(new(9,10));
                GD.Print($"SCOUT_ROUTE_RENDER waypoints={scout.Path.Count} destination={scout.Goal}");
                var defense=sim.Units.Single(u=>u.Kind==Kind.Sentinel);
                var originalZoom=camera.Zoom;
                foreach(float zoom in new[]{.7f,1f,1.6f})
                {
                    camera.Zoom=zoom;
                    foreach(var local in new[]{new Vector2(0,-48),new Vector2(0,-38),SentinelPoint(-14,0,29),SentinelPoint(13,0,29),new Vector2(0,5)})
                        if(!BattleHit(defense,UnitScreen(defense)+local*zoom))throw new Exception("Sentinel visible architecture is not selectable");
                    if(BattleHit(defense,UnitScreen(defense)+new Vector2(32,-48)*zoom))throw new Exception("Sentinel empty margin steals clicks");
                }
                camera.Zoom=originalZoom;GD.Print("SENTINEL_PICKING_OK: antenna, sensor, magazines, platform; three zoom levels");
                lastEvent="SCOUT ROUTE FIXTURE: selected Tactical patrol avoids observed air defense. Saving disabled.";
            }
            if(OS.GetCmdlineUserArgs().Contains("--interceptor-render"))
            {
                sim.MutableUnits.RemoveAll(u=>u.Kind!=Kind.Base);sim.Rocks.Clear();selected.Clear();
                sim.Spawn(0,Kind.PowerPlant,new(5,11));sim.Spawn(0,Kind.DroneBay,new(7,11));
                var fighter=sim.Spawn(0,Kind.Kestrel,new(9,9));selected.Add(fighter.Id);
                sim.Spawn(1,Kind.Hornet,new(12,9));sim.Spawn(1,Kind.Tank,new(10,12));
                sim.RefreshVision();sim.TickHybridAi();sim.Tick(1f/30);
            }
            bool cruise=OS.GetCmdlineUserArgs().Contains("--cruise-render");
            if(cruise)
            {
                sim.MutableUnits.RemoveAll(u=>u.Kind!=Kind.Base);sim.Rocks.Clear();selected.Clear();
                sim.Spawn(0,Kind.PowerPlant,new(5,15));sim.Spawn(0,Kind.Factory,new(7,15));
                var friendlyTarget=sim.Spawn(0,Kind.Refinery,new(8,8));var hostileTarget=sim.Spawn(1,Kind.Refinery,new(14,12));
                var friendly=sim.Spawn(0,Kind.Atlas,new(6,12));var hostile=sim.Spawn(1,Kind.Atlas,new(15,8));selected.Add(friendly.Id);
                sim.Spawn(0,Kind.Wisp,new(13,10));sim.Spawn(1,Kind.Wisp,new(9,8));
                sim.Order(friendly,"attack",hostileTarget.Id,hostileTarget.Position,"Cruise render",true);
                sim.Order(hostile,"attack",friendlyTarget.Id,friendlyTarget.Position,"Cruise render",true);
                sim.RefreshVision();for(int i=0;i<105;i++)sim.Tick(1f/30);
                if(sim.Shells.Count(s=>s.CruiseMissile)!=2)throw new Exception("Cruise render fixture did not launch both missiles");
            }
            bool pointDefense=OS.GetCmdlineUserArgs().Contains("--point-defense-render");
            if(pointDefense)
            {
                sim.MutableUnits.RemoveAll(u=>u.Kind!=Kind.Base);sim.Rocks.Clear();selected.Clear();
                sim.Spawn(0,Kind.PowerPlant,new(5,13));sim.Spawn(0,Kind.Factory,new(7,15));
                var protectedBuilding=sim.Spawn(0,Kind.Refinery,new(8,8));var defense=sim.Spawn(0,Kind.Aegis,new(8,10));selected.Add(defense.Id);
                float oldZoom=camera.Zoom;
                foreach(float zoom in new[]{.7f,1f,1.6f})
                {
                    camera.Zoom=zoom;
                    foreach(var local in new[]{new Vector2(0,-41),new Vector2(0,-20),new Vector2(17,1)})
                        if(!BattleHit(defense,UnitScreen(defense)+local*zoom))throw new Exception("Aegis visible architecture cannot be selected");
                    if(BattleHit(defense,UnitScreen(defense)+new Vector2(20,-30)*zoom))throw new Exception("Aegis empty side margin consumed a click");
                }
                camera.Zoom=oldZoom;GD.Print("AEGIS_PICKING_OK crown, column, platform and empty margins at three zooms");
                var launcher=sim.Spawn(1,Kind.Atlas,new(14,8));sim.Spawn(1,Kind.Wisp,new(9,8));
                sim.Order(launcher,"attack",protectedBuilding.Id,protectedBuilding.Position,"Interception render",true);sim.RefreshVision();
                for(int i=0;i<180&&sim.Interceptions.Count==0;i++)sim.Tick(1f/30);
                if(sim.Interceptions.Count!=1||protectedBuilding.Hp!=protectedBuilding.MaxHp)throw new Exception("Point defense render failed to intercept real launch");
                buildTab.Visible=true;trainTab.Visible=false;
            }
        return (photon,cruise,pointDefense);
    }
            private Simulation CreateTerrainPerformanceFixture(int index)
            {
                var fixture=new Simulation(index){ComputerEnabled=false};
                bool combatLoad=OS.GetCmdlineUserArgs().Contains("--terrain-performance-combat");
                for(int team=0;team<2;team++)
                for(int x=0;x<fixture.Width;x++)for(int y=0;y<fixture.Height;y++)
                    fixture.Visible[team,x,y]=fixture.Explored[team,x,y]=true;
                for(int team=0;team<2;team++)
                {
                    for(int i=0;i<32;i++)
                    {
                        var position=new Vector2(team==0?10+i%8:fixture.Width-11-i%8,14+i/8*4);
                        // Keep the unit count and spawn pattern fixed while giving the snow
                        // strait an airborne firefight when its land bridges delay tank contact.
                        var unit=fixture.Spawn(team,combatLoad&&i>=24?Kind.Hornet:Kind.Wisp,position);
                        fixture.Order(unit,"advance",-1,new Vector2(team==0?fixture.Width-16:15,18+i/8*4),"Terrain performance",true);
                    }
                    for(int i=0;i<12;i++)
                    {
                        var position=new Vector2(team==0?12+i%4:fixture.Width-13-i%4,27+i/4*3);
                        var unit=fixture.Spawn(team,Kind.Tank,position);
                        fixture.Order(unit,"advance",-1,new Vector2(team==0?fixture.Width-17:16,26+i/4*3),"Terrain performance",true);
                    }
                }
                return fixture;
            }

}
