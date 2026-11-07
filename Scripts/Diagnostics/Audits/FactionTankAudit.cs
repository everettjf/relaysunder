// FactionTankAudit.cs — 检查各阵营坦克图集与方向绘制。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：AuditFactionTanks。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
namespace SignalFront;

// 本分文件负责：检查各阵营坦克图集与方向绘制；与同名 partial 类型共享状态。
public partial class Main
{
    private async Task AuditFactionTanks()
    {
        try
        {
            models.Clear();AddModelChoice(RulesOnlyModel);models.Select(0);
            StartParticipantMatch(new MatchParticipants(MatchParticipants.FreeForAll(3,false).Players.Select(p=>p with{Faction=Factions.FromChoice(p.Id)})));
            if(!running)throw new Exception("Tank audit did not enter a running match");
            SetProcess(false);pauseWhenUnfocused=false;paused=true;terrainComparisonCapture=true;spectatorOwner=-1;
            sim.ComputerEnabled=false;sim.MutableUnits.RemoveAll(u=>!u.Building);sim.Ores.Clear();sim.Rocks.Clear();selected.Clear();
            for(int owner=0;owner<3;owner++)
            for(int direction=0;direction<16;direction++)
            {
                int col=direction%8,row=owner*2+direction/8;
                var tank=sim.Spawn(owner,Kind.Tank,new Vector2(18+col*2+row*3,36-col*2+row*3));
                tank.Facing=Vector2.FromAngle(direction*Mathf.Tau/16);
                if(TankDirectionIndex(tank.Facing,16)!=direction)throw new Exception("Tank heading quantization failed");
            }
            if(factionTankAtlases.Count!=3)throw new Exception("Missing faction tank atlas");
            sim.RefreshVision();terrainGeometry.Invalidate();
            camera.Zoom=1;camera.Offset=Vector2.Zero;var center=Project(new Vector2(32.5f,36.5f));
            camera.Offset=battleCenter-center;UpdateEconomyUI();
            ulong hash=sim.WorldHash();
            foreach(bool atlas in new[]{false,true})
            {
                factionTankAtlasEnabled=atlas;
                long draws=tankArtDrawCount;
                using var shot=await TerrainShot();
                if(tankArtDrawCount-draws<48)throw new Exception("Tank capture did not draw expected units");SaveTerrainShot(shot,atlas?"faction-tanks-atlas":"faction-tanks-procedural");
                if(sim.WorldHash()!=hash)throw new Exception("Rendering changed tank simulation state");
            }
            camera.Zoom=1;camera.Offset=Vector2.Zero;center=Project(new Vector2(32.5f,36.5f));
            camera.Zoom=1.4f;camera.Offset=battleCenter-center*camera.Zoom;
            using(var near=await TerrainShot())SaveTerrainShot(near,"faction-tanks-near");
            camera.Zoom=1;camera.Offset=battleCenter-center;
            selected.Clear();selected.Add(sim.Units.First(u=>u.Kind==Kind.Tank&&u.Faction==Faction.Bastion).Id);
            foreach(float progress in new[]{.75f,1.5f})
            {
                foreach(var tank in sim.Units.Where(u=>u.Kind==Kind.Tank))tank.BraceTimer=progress;
                ulong before=sim.WorldHash();using var armor=await TerrainShot();SaveTerrainShot(armor,progress<1?"tank-armor-setting":"tank-armor-ready");
                if(sim.WorldHash()!=before)throw new Exception("Armor feedback changed simulation");
            }
            selected.Clear();
            // Exercise independent hull/turret heading and firing feedback without advancing the simulation.
            foreach(var tank in sim.Units.Where(u=>u.Kind==Kind.Tank))
            {
                tank.Path.Add(tank.Position+Vector2.Right);tank.Cooldown=Combat.Reload(tank);tank.LastVisualShotAt=sim.Time;
                sim.Shots.Add(new(tank.Position,tank.Position+tank.Facing*2,false,sim.Time,SourceKind:Kind.Tank,SourceFaction:tank.Faction));
            }
            using var aimed=await TerrainShot();SaveTerrainShot(aimed,"faction-tanks-moving-fire");
            if(OS.GetCmdlineUserArgs().Contains("--tank-atlas-benchmark"))
            {
                sim.MutableUnits.RemoveAll(u=>!u.Building);sim.Shots.Clear();
                for(int i=0;i<384;i++)
                {
                    int col=i%16,row=i/16;
                    var tank=sim.Spawn(i%3,Kind.Tank,new Vector2(8+col*1.25f+row*.9f,28-col*1.25f+row*.9f));
                    tank.Facing=Vector2.FromAngle(i%16*Mathf.Tau/16);
                }
                camera.Offset=Vector2.Zero;center=Project(new Vector2(27.5f,28.5f));camera.Offset=battleCenter-center;
                sim.RefreshVision();var rounds=new List<object>();
                foreach(bool atlas in new[]{false,true,true,false})
                {
                    factionTankAtlasEnabled=atlas;
                    for(int i=0;i<30;i++){QueueRedraw();await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);}
                    var timings=new List<double>();
                    for(int i=0;i<180;i++)
                    {
                        long draws=tankArtDrawCount;
                        long start=System.Diagnostics.Stopwatch.GetTimestamp();UpdateEconomyUI();QueueRedraw();
                        await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                        if(tankArtDrawCount-draws<384)throw new Exception($"Tank benchmark only drew {tankArtDrawCount-draws} tanks");
                        timings.Add(System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMilliseconds);
                    }
                    timings.Sort();
                    rounds.Add(new{atlas,frames=timings.Count,meanMs=timings.Average(),p95Ms=timings[(int)(timings.Count*.95)],
                        p99Ms=timings[(int)(timings.Count*.99)],textureBytes=Performance.GetMonitor(Performance.Monitor.RenderTextureMemUsed),
                        drawCalls=Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame)});
                    GD.Print($"TANK_ATLAS_ROUND atlas={atlas} mean={timings.Average():F2} p95={timings[(int)(timings.Count*.95)]:F2}");
                }
                System.IO.File.WriteAllText(System.IO.Path.Combine(ProjectSettings.GlobalizePath("res://.build-cache"),"tank-atlas-benchmark.json"),
                    System.Text.Json.JsonSerializer.Serialize(new{scope="384 frozen tanks, UI and draw, ABBA; excludes simulation and model work",resolution=GetWindow().Size.ToString(),rounds},new System.Text.Json.JsonSerializerOptions{WriteIndented=true}));
            }
            // Full rosters can leave small windows at high zoom. Isolate all three
            // factions and retain every direction at each supported review zoom.
            sim=new Simulation(participants:new MatchParticipants(MatchParticipants.FreeForAll(3,false).Players.Select(p=>p with{Faction=Factions.FromChoice(p.Id)})))
                {ComputerEnabled=false,Time=10};
            sim.MutableUnits.RemoveAll(u=>!u.Building);sim.Rocks.Clear();sim.Ores.Clear();selected.Clear();
            var isolated=Enumerable.Range(0,3).Select(owner=>sim.Spawn(owner,Kind.Tank,new Vector2(20+owner*3,26-owner*3))).ToArray();
            terrainGeometry.Invalidate();factionTankAtlasEnabled=true;
            foreach(float zoom in new[]{.4f,.8f,1.2f,2.5f})
            {
                camera.Zoom=zoom;camera.Offset=Vector2.Zero;camera.Offset=battleCenter-Project(isolated[1].Position);
                for(int direction=0;direction<16;direction++)
                {
                    foreach(var tank in isolated)
                    {
                        tank.Facing=Vector2.FromAngle(direction*Mathf.Tau/16);
                        tank.Path.Clear();tank.Path.Add(tank.Position+Vector2.Right);
                        tank.LastVisualShotAt=sim.Time-1;
                        // An off-center heading must use the same discrete atlas
                        // pose. Launch coordinates stay fixed after later movement.
                        var launch=new Shot(tank.Position,tank.Position+Vector2.FromAngle(direction*Mathf.Tau/16+.05f)*2,
                            false,sim.Time,SourceKind:Kind.Tank,SourceFaction:tank.Faction);
                        // The atlas may carry more headings than this sixteen-step sweep (32 since 0.12.0).
                        var muzzles=factionTankMuzzles[tank.Faction];
                        var expected=SurfacePoint(launch.From)+muzzles[TankDirectionIndex(launch.To-launch.From,muzzles.Length)]+
                            new Vector2(0,-TankHover(tank.Faction,launch.From,launch.At));
                        if(ShotMuzzle(launch).DistanceTo(expected)>.001f)throw new Exception("Tank muzzle differs from baked direction anchor");
                        var position=tank.Position;var facing=tank.Facing;float at=sim.Time;
                        tank.Position+=Vector2.One;tank.Facing=-facing;sim.Time+=.2f;
                        if(ShotMuzzle(launch).DistanceTo(expected)>.001f)throw new Exception("Tank tracer followed later shooter pose/time");
                        tank.Position=position;tank.Facing=facing;sim.Time=at;
                    }
                    sim.RefreshVision();ulong before=sim.WorldHash();
                    using var view=await TerrainShot();
                    SaveTerrainShot(view,$"tank-three-factions-{zoom:F1}-{direction:00}");
                    if(sim.WorldHash()!=before)throw new Exception("Isolated tank rotation changed simulation");
                    foreach(var tank in isolated)
                        if(!new Rect2(48,48,BattleRight-96,BattleBottom-96).HasPoint(UnitScreen(tank)))
                            throw new Exception("Isolated tank is outside the review viewport");
                }
            }
            GD.Print("TANK_THREE_FACTION_ROTATION_OK 16 turret headings, fixed hull, four zooms, three on-screen factions; 64 captures");
            foreach(int direction in new[]{0,4,8,12})
            {
                sim.Shots.Clear();
                foreach(var tank in isolated)
                {
                    tank.Facing=Vector2.FromAngle(direction*Mathf.Tau/16+.05f);tank.LastVisualShotAt=sim.Time;
                    sim.Shots.Add(new(tank.Position,tank.Position+tank.Facing*2,false,sim.Time,SourceKind:Kind.Tank,SourceFaction:tank.Faction));
                }
                ulong before=sim.WorldHash();using var firing=await TerrainShot();SaveTerrainShot(firing,$"tank-muzzle-{direction:00}");
                if(sim.WorldHash()!=before)throw new Exception("Tank muzzle rendering changed world hash");
            }
            GD.Print("TANK_MUZZLE_OK three factions, sixteen off-center headings, immutable launch pose/time, four firing captures");
            sim=new Simulation(playerFaction:Faction.Resonance){ComputerEnabled=false,ParticipantRulesRevision=8,Time=3};
            sim.Rocks.Clear();sim.Ores.Clear();sim.MutableUnits.RemoveAll(u=>!u.Building);
            var focusTank=sim.Spawn(0,Kind.Tank,new(12,12));
            var focusTarget=sim.Spawn(1,Kind.Tank,new(14,12));
            var focusSource=sim.Spawn(0,Kind.Factory,new(10,10));
            sim.Spawn(0,Kind.PowerPlant,new(9,10));sim.Spawn(0,Kind.PowerPlant,new(9,11));
            sim.Supports.Add(new(0,focusSource.Id,focusTarget.Position,Faction.Resonance,2.5f));
            sim.RefreshVision();selected.Clear();selected.Add(focusTank.Id);factionTankAtlasEnabled=true;
            camera.Zoom=1.4f;camera.Offset=Vector2.Zero;camera.Offset=battleCenter-Project(focusTank.Position);
            terrainGeometry.Invalidate();
            foreach(bool enabled in new[]{true,false})
            {
                focusSource.DisabledUntil=enabled?0:sim.Time+10;
                if(sim.ResonanceFocusActive(focusTank,focusTarget)!=enabled)throw new Exception("Focus feedback fixture does not match mechanics");
                ulong before=sim.WorldHash();using var focusShot=await TerrainShot();SaveTerrainShot(focusShot,enabled?"tank-focus-active":"tank-focus-disabled");
                if(sim.WorldHash()!=before)throw new Exception("Focus rendering changed combat state");
            }
            sim=new Simulation(participants:new MatchParticipants(MatchParticipants.FreeForAll(2,true).Players.Select(p=>p with{Faction=p.Id==0?Faction.Veil:Faction.Bastion}))){ComputerEnabled=false,ParticipantRulesRevision=10,Time=200};
            sim.Rocks.Clear();sim.MutableUnits.RemoveAll(u=>!u.Building);
            var strider=sim.Spawn(0,Kind.Tank,new(12,12));var opponent=sim.Spawn(1,Kind.Tank,new(14,12));opponent.Hp=opponent.MaxHp;
            sim.Order(strider,"attack",opponent.Id,opponent.Position,"Skirmish audit",true);
            sim.Order(opponent,"hold",-1,opponent.Position,"Skirmish audit",true);sim.RefreshVision();
            var continuation=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(sim.Snapshot())));
            selected.Clear();selected.Add(strider.Id);camera.Zoom=1.4f;camera.Offset=Vector2.Zero;camera.Offset=battleCenter-Project(strider.Position);
            terrainGeometry.Invalidate();float initialDistance=strider.Position.DistanceTo(opponent.Position),initialHp=opponent.Hp;
            using(var opening=await TerrainShot())SaveTerrainShot(opening,"veil-skirmish-opening");
            for(int tick=1;tick<=120;tick++)
            {
                sim.Tick(1f/30);continuation.Tick(1f/30);
                if(sim.WorldHash()!=continuation.WorldHash())throw new Exception("Skirmish native continuation diverged after load");
                if(tick%30==0)
                {
                    ulong before=sim.WorldHash();using var combat=await TerrainShot();SaveTerrainShot(combat,"veil-skirmish-"+tick);
                    if(sim.WorldHash()!=before)throw new Exception("Skirmish native rendering changed state");
                }
            }
            if(!strider.Alive||strider.Position.DistanceTo(opponent.Position)<initialDistance+.5f||opponent.Hp>=initialHp)
                throw new Exception("Native skirmish did not combine backward movement with weapon damage");
            GD.Print($"VEIL_SKIRMISH_NATIVE_OK initialGap={initialDistance} finalGap={strider.Position.DistanceTo(opponent.Position)} damage={initialHp-opponent.Hp} ticks=120");
            GD.Print("FACTION_TANK_AUDIT_OK three factions, sixteen directions, unchanged simulation under rendering");QuitWithAudio();
        }
        catch(Exception e){GD.PrintErr("FACTION_TANK_AUDIT_FAILED "+e);QuitWithAudio(1);}
    }
}
