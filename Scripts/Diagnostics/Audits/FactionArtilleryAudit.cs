// FactionArtilleryAudit.cs — 检查火炮点击、战斗与阵营素材表现。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：AuditArtilleryPicking、AuditArtilleryBattle、AuditFactionArtillery。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
namespace SignalFront;

// 本分文件负责：检查火炮点击、战斗与阵营素材表现；与同名 partial 类型共享状态。
public partial class Main
{
    private int AuditArtilleryPicking()
    {
        int samples=0;
        foreach(float zoom in new[]{.85f,1.4f})
        {
            camera.Zoom=zoom;
            foreach(var unit in sim.Units.Where(u=>u.Kind==Kind.Artillery).GroupBy(u=>u.Faction).Select(g=>g.First()))
            {
                var atlas=factionArtilleryAtlases[unit.Faction];
                using var hull=atlas.Hull.GetImage();using var turret=atlas.Turret.GetImage();
                foreach(float age in new[]{0f,.14f,.3f})
                for(int h=0;h<16;h++)
                for(int t=0;t<16;t++)
                {
                    unit.Path.Clear();unit.Path.Add(unit.Position+Vector2.FromAngle(h*Mathf.Tau/16)*3);
                    unit.Facing=Vector2.FromAngle(t*Mathf.Tau/16);
                    unit.LastVisualShotAt=sim.Time-age;
                    ulong before=sim.WorldHash();
                    for(int y=8;y<atlas.Frame;y+=16)
                    for(int x=8;x<atlas.Frame;x+=16)
                    {
                        var recoil=-TankArtPoint(Vector2.FromAngle(t*Mathf.Tau/16),Mathf.Clamp(1-age/.28f,0,1)*3,0);
                        var turretPixel=new Vector2(x+.1f,y+.1f)-recoil/atlas.LogicalSize*atlas.Frame;
                        bool turretSolid=turretPixel.X>=0&&turretPixel.Y>=0&&turretPixel.X<atlas.Frame&&turretPixel.Y<atlas.Frame
                            &&turret.GetPixel(t%atlas.Columns*atlas.Frame+(int)turretPixel.X,t/atlas.Columns*atlas.Frame+(int)turretPixel.Y).A>=.15f;
                        bool solid=hull.GetPixel(h%atlas.Columns*atlas.Frame+x,h/atlas.Columns*atlas.Frame+y).A>=.15f
                            ||turretSolid;
                        var point=UnitScreen(unit)+(new Vector2(x+.1f,y+.1f)/atlas.Frame-Vector2.One*.5f)*atlas.LogicalSize*zoom;
                        if(FactionArtilleryHit(unit,point)!=solid)throw new Exception("Artillery layer picking mismatch");
                        if(solid&&PickBattleUnit(new[]{unit},point)!=unit)throw new Exception("Visible artillery cannot be selected");
                        samples++;
                    }
                    if(sim.WorldHash()!=before)throw new Exception("Picking changed simulation");
                }
                unit.Path.Clear();
            }
        }
        return samples;
    }
    private async Task AuditArtilleryBattle()
    {
        sim=new Simulation(participants:sim.Participants){ComputerEnabled=false,ParticipantRulesRevision=12};
        terrainGeometry.Invalidate();
        sim.MutableUnits.RemoveAll(u=>u.Kind!=Kind.Base);
        for(int owner=0;owner<3;owner++)sim.Base(owner).Position=new Vector2(5+owner*20,5);
        var guns=new Unit[3];var targets=new Unit[3];var bystanders=new Unit[3];var captured=new bool[3];
        for(int owner=0;owner<3;owner++)
        {
            var start=new Vector2(22+owner*7,38-owner*7);
            guns[owner]=sim.Spawn(owner,Kind.Artillery,start);
            targets[owner]=sim.Spawn((owner+1)%3,Kind.Harvester,start+new Vector2(4,0));
            bystanders[owner]=sim.Spawn((owner+1)%3,Kind.Harvester,start+new Vector2(4,.4f));
            sim.Order(bystanders[owner],"hold",-1,bystanders[owner].Position,"Artillery audit",true);
            sim.Order(targets[owner],"hold",-1,targets[owner].Position,"Artillery audit",true);
            sim.Order(guns[owner],"attack",targets[owner].Id,targets[owner].Position,"Artillery audit",true);
        }
        sim.RefreshVision();camera.Zoom=1;camera.Offset=Vector2.Zero;
        var focus=Project(new Vector2(31,31));camera.Zoom=1.4f;camera.Offset=battleCenter-focus*camera.Zoom;
        var reference=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(sim.Snapshot())));
        for(int tick=0;tick<120;tick++)
        {
            sim.Tick(1f/30);reference.Tick(1f/30);
            if(sim.WorldHash()!=reference.WorldHash()){
                System.IO.File.WriteAllText(".build-cache/artillery-live-state.json",SaveGame.Encode(sim.Snapshot()));
                System.IO.File.WriteAllText(".build-cache/artillery-restored-state.json",SaveGame.Encode(reference.Snapshot()));
                throw new Exception($"Artillery battle save/render divergence tick {tick}");
            }
            for(int owner=0;owner<3;owner++)
            {
                var gun=guns[owner];
                if(captured[owner]||gun.LastVisualShotAt!=sim.Time)continue;
                bool rail=gun.Faction==Faction.Veil;
                bool fired=rail?sim.Shots.Any(s=>s.SourceKind==Kind.Artillery&&s.SourceFaction==Faction.Veil&&s.At==sim.Time)&&targets[owner].Hp<targets[owner].MaxHp:
                    sim.Shells.Any(s=>s.Team==owner&&s.Fired==sim.Time&&s.SourceFaction==gun.Faction);
                if(gun.Deployed<1.25f||!fired)throw new Exception("Artillery recoil does not match faction weapon fire");
                if(rail&&bystanders[owner].Hp!=bystanders[owner].MaxHp)throw new Exception("Precision rail incorrectly splashes adjacent target");
                if(ArtilleryRecoil(gun,16).LengthSquared()<1)throw new Exception("Artillery launch lacks recoil");
                captured[owner]=true;
                ulong before=sim.WorldHash();
                using var shot=await TerrainShot();SaveTerrainShot(shot,$"artillery-live-shot-{owner}");
                if(sim.WorldHash()!=before)throw new Exception("Artillery battle rendering changed simulation");
            }
        }
        if(captured.Any(x=>!x)||targets.Any(u=>u.Hp>=u.MaxHp))throw new Exception("Artillery live battle missing launch or impact");
        for(int owner=0;owner<3;owner++)
            if((bystanders[owner].Hp<bystanders[owner].MaxHp)!=(guns[owner].Faction!=Faction.Veil))throw new Exception("Faction artillery impact shape mismatch");
        using(var impact=await TerrainShot())SaveTerrainShot(impact,"artillery-live-impact");
        sim.ParticipantRulesRevision=13;
        var pulseGun=guns.Single(u=>u.Faction==Faction.Resonance);
        var pulseVictim=sim.Spawn((pulseGun.Team+1)%3,Kind.Tank,pulseGun.Position+new Vector2(4,0));
        sim.Order(pulseVictim,"hold",-1,pulseVictim.Position,"Pulse feedback audit",true);
        sim.Order(pulseGun,"attack",pulseVictim.Id,pulseVictim.Position,"Pulse feedback audit",true);
        pulseGun.Cooldown=0;sim.RefreshVision();
        for(int tick=0;tick<100&&!sim.ArtilleryPulseActive(pulseVictim);tick++)sim.Tick(1f/30);
        if(!sim.ArtilleryPulseActive(pulseVictim))throw new Exception("No actual artillery disruption for visual audit");
        selected.Clear();selected.Add(pulseVictim.Id);
        camera.Zoom=1;camera.Offset=Vector2.Zero;var pulseFocus=Project(pulseVictim.Position);
        camera.Zoom=1.4f;camera.Offset=battleCenter-pulseFocus*camera.Zoom;
        ulong pulseHash=sim.WorldHash();
        using(var pulse=await TerrainShot())SaveTerrainShot(pulse,"artillery-pulse-active");
        if(sim.WorldHash()!=pulseHash)throw new Exception("Pulse feedback changed simulation state");
        pulseGun.DisabledUntil=sim.Time+10;
        if(sim.ArtilleryPulseActive(pulseVictim))throw new Exception("Disabled artillery retained disruption");
        using(var ended=await TerrainShot())SaveTerrainShot(ended,"artillery-pulse-source-disabled");
        GD.Print("ARTILLERY_PULSE_FEEDBACK_OK actual impact, selected victim range and timer, source disable cancellation, render hash unchanged");
        GD.Print("FACTION_ARTILLERY_BATTLE_OK three faction weapons, precision single target versus shell splash, actual recoil, 120 save/render hash matches");
    }
    private async Task AuditFactionArtillery()
    {
        try
        {
            models.Clear();AddModelChoice(RulesOnlyModel);models.Select(0);
            StartParticipantMatch(new MatchParticipants(MatchParticipants.FreeForAll(3,false).Players.Select(p=>p with{Faction=Factions.FromChoice(p.Id)})));
            if(!running)throw new Exception("Artillery audit did not enter a running match");
            SetProcess(false);pauseWhenUnfocused=false;paused=true;terrainComparisonCapture=true;spectatorOwner=-1;
            sim.ComputerEnabled=false;sim.MutableUnits.RemoveAll(u=>!u.Building);sim.Ores.Clear();sim.Rocks.Clear();selected.Clear();
            for(int owner=0;owner<3;owner++)
            for(int direction=0;direction<16;direction++)
            {
                int col=direction%8,row=owner*2+direction/8;
                var tank=sim.Spawn(owner,Kind.Artillery,new Vector2(18+col*2+row*3,36-col*2+row*3));
                tank.Facing=Vector2.FromAngle(direction*Mathf.Tau/16);
                if(TankDirectionIndex(tank.Facing,16)!=direction)throw new Exception("Artillery heading quantization failed");
            }
            if(factionArtilleryAtlases.Count!=3)throw new Exception("Missing faction artillery atlas");
            sim.RefreshVision();terrainGeometry.Invalidate();
            camera.Zoom=1;camera.Offset=Vector2.Zero;var center=Project(new Vector2(32.5f,36.5f));
            camera.Offset=battleCenter-center;UpdateEconomyUI();
            ulong hash=sim.WorldHash();
            foreach(bool atlas in new[]{false,true})
            {
                factionArtilleryAtlasEnabled=atlas;
                long draws=artilleryArtDrawCount;
                using var shot=await TerrainShot();
                if(artilleryArtDrawCount-draws<48)throw new Exception("Artillery capture did not draw expected units");SaveTerrainShot(shot,atlas?"faction-artillery-atlas":"faction-artillery-procedural");
                if(sim.WorldHash()!=hash)throw new Exception("Rendering changed artillery simulation state");
            }
            camera.Zoom=1;camera.Offset=Vector2.Zero;center=Project(new Vector2(32.5f,36.5f));
            camera.Zoom=1.4f;camera.Offset=battleCenter-center*camera.Zoom;
            using(var near=await TerrainShot())SaveTerrainShot(near,"faction-artillery-near");
            camera.Zoom=1;camera.Offset=battleCenter-center;
            int samples=AuditArtilleryPicking();
            await AuditArtilleryBattle();
            GD.Print($"FACTION_ARTILLERY_AUDIT_OK {samples} alpha samples, independent hull and turret, three factions, sixteen directions, unchanged simulation under rendering");QuitWithAudio();
        }
        catch(Exception e){GD.PrintErr("FACTION_ARTILLERY_AUDIT_FAILED "+e);QuitWithAudio(1);}
    }
}
