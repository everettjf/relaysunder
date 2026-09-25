// FactionAircraftAudit.cs — 检查阵营飞行器图集、战斗和支援表现。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：AuditFactionAircraft、AuditMobileRepair、AuditRepairLinks、AuditAirFocusImpact。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;
namespace SignalFront;

// 本分文件负责：检查阵营飞行器图集、战斗和支援表现；与同名 partial 类型共享状态。
public partial class Main
{
    private async Task AuditFactionAircraft()
    {
        try
        {
            models.Clear();AddModelChoice(RulesOnlyModel);models.Select(0);
            StartParticipantMatch(new MatchParticipants(MatchParticipants.FreeForAll(3,false).Players.Select(p=>p with{Faction=Factions.FromChoice(p.Id)})));
            if(!running||factionAircraftAtlases.Count!=3)throw new Exception("Aircraft audit setup failed");
            SetProcess(false);pauseWhenUnfocused=false;paused=true;terrainComparisonCapture=true;spectatorOwner=-1;
            sim.ComputerEnabled=false;sim.MutableUnits.RemoveAll(u=>!u.Building);sim.Ores.Clear();sim.Rocks.Clear();selected.Clear();
            if(OS.GetCmdlineUserArgs().Contains("--visual-lineup-review"))
            {
                await WaitForWindowMode(Window.ModeEnum.Windowed);GetWindow().Size=new(1280,800);
                InstallVisualReviewFilter();
                if(OS.GetCmdlineUserArgs().Contains("--ownership-review"))await AuditOwnershipMarkers();
                else if(OS.GetCmdlineUserArgs().Contains("--building-library-review"))await AuditBuildingLibrary();
                else await AuditAircraftBattleAndLineup();
                GD.Print("VISUAL_LINEUP_REVIEW_OK requested native review fixture completed");
                QuitWithAudio();return;
            }
            for(int owner=0;owner<3;owner++)
            for(int direction=0;direction<16;direction++)
            {
                int col=direction%8,row=owner*2+direction/8;
                var unit=sim.Spawn(owner,Kind.Hornet,new Vector2(18+col*2+row*3,36-col*2+row*3));
                unit.Facing=Vector2.FromAngle(direction*Mathf.Tau/32);
            }
            sim.RefreshVision();terrainGeometry.Invalidate();
            camera.Zoom=1;camera.Offset=Vector2.Zero;var center=Project(new Vector2(32.5f,36.5f));
            camera.Offset=battleCenter-center;UpdateEconomyUI();
            foreach(bool atlas in new[]{false,true})
            {
                factionAircraftAtlasEnabled=atlas;ulong hash=sim.WorldHash();long draws=aircraftArtDrawCount;
                using var shot=await TerrainShot();
                if(aircraftArtDrawCount-draws<48||sim.WorldHash()!=hash)throw new Exception("Aircraft render coverage or simulation isolation failed");
                SaveTerrainShot(shot,atlas?"aircraft-atlas-front":"aircraft-procedural-front");
            }
            int samples=0;
            foreach(float zoom in new[]{.85f,1.4f})
            {
                camera.Zoom=zoom;camera.Offset=battleCenter-center*zoom;
                foreach(var unit in sim.Units.Where(u=>u.Kind==Kind.Hornet))
                for(int direction=0;direction<32;direction++)
                {
                    unit.Facing=Vector2.FromAngle(direction*Mathf.Tau/32);
                    var atlas=factionAircraftAtlases[unit.Faction];var mask=atlas.Body.GetImage();
                    for(int y=8;y<atlas.Frame;y+=16)
                    for(int x=8;x<atlas.Frame;x+=16)
                    {
                        bool solid=mask.GetPixel(direction%atlas.Columns*atlas.Frame+x,direction/atlas.Columns*atlas.Frame+y).A>=.15f;
                        var point=UnitScreen(unit)+(new Vector2(x+.1f,y+.1f)/atlas.Frame-Vector2.One*.5f)*atlas.LogicalSize*zoom;
                        if(FactionAircraftHit(unit,point)!=solid)throw new Exception("Aircraft alpha picking mismatch");
                        if(solid&&PickBattleUnit(new[]{unit},point)!=unit)throw new Exception("Visible aircraft pixel cannot be selected");
                        samples++;
                    }
                    mask.Dispose();
                }
            }
            int index=0;
            foreach(var unit in sim.Units.Where(u=>u.Kind==Kind.Hornet))unit.Facing=Vector2.FromAngle((16+index++%16)*Mathf.Tau/32);
            camera.Zoom=1;camera.Offset=battleCenter-center;
            using(var rear=await TerrainShot())SaveTerrainShot(rear,"aircraft-atlas-rear");
            camera.Zoom=1.4f;camera.Offset=battleCenter-center*1.4f;
            using(var near=await TerrainShot())SaveTerrainShot(near,"aircraft-atlas-near");
            await AuditAircraftBattleAndLineup();
            await AuditFragmentationImpact();
            await AuditAirFocusImpact();
            await AuditRepairLinks();
            await AuditMobileRepair();
            await AuditRepairAtlas();await AuditHarvesterAtlas();
            // Every rendered body carries the same contract as the Hornet: each playable faction must own
            // an atlas for each kind, and a drawn frame must exist for every visible unit.
            // Without this the procedural fallback would hide a missing or mis-keyed atlas.
            int strikeBodies=0;
            foreach(var kind in RenderedBodies)
            {
                foreach(var faction in Factions.Playable)
                    if(!factionRenderedBodies.ContainsKey((faction,kind)))
                        throw new Exception($"{kind} atlas missing for {faction}");
                sim.MutableUnits.RemoveAll(u=>u.Kind==kind);
                for(int owner=0;owner<3;owner++)
                for(int direction=0;direction<16;direction++)
                {
                    int col=direction%8,row=owner*2+direction/8;
                    var unit=sim.Spawn(owner,kind,new Vector2(18+col*2+row*3,36-col*2+row*3));
                    unit.Facing=Vector2.FromAngle(direction*Mathf.Tau/32);
                }
                sim.RefreshVision();
                long before=aircraftArtDrawCount;
                using var shot=await TerrainShot();
                int expected=sim.Units.Count(u=>u.Alive&&u.Kind==kind&&CanView(u));
                if(aircraftArtDrawCount-before<expected)
                    throw new Exception($"{kind} rendered {aircraftArtDrawCount-before} bodies for {expected} visible units");
                SaveTerrainShot(shot,$"strike-{kind.ToString().ToLowerInvariant()}-atlas");
                strikeBodies+=expected;
            }
            GD.Print($"FACTION_AIRCRAFT_AUDIT_OK three factions, 32 directions, {samples} alpha samples, {strikeBodies} rendered bodies, simulation isolated");QuitWithAudio();
        }
        catch(Exception e){GD.PrintErr("FACTION_AIRCRAFT_AUDIT_FAILED "+e);QuitWithAudio(1);}
    }
    private async Task AuditMobileRepair()
    {
        sim=new Simulation(participants:sim.Participants){ComputerEnabled=false,ParticipantRulesRevision=19};
        sim.Rocks.Clear();sim.MutableUnits.RemoveAll(u=>u.Kind!=Kind.Base);
        for(int owner=0;owner<3;owner++)sim.Base(owner).Position=new(5+owner*20,5);
        var rover=sim.Spawn(1,Kind.Medic,new(20,20));var target=sim.Spawn(1,Kind.Tank,new(22,20));target.Hp-=60;
        sim.Teams[1].Credits=100;sim.Order(target,"move",-1,new(28,20),"Player convoy",true);
        sim.Order(rover,"repair",target.Id,target.Position,"Player escort repair",true);sim.RefreshVision();
        var reference=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(sim.Snapshot())));
        camera.Zoom=1;camera.Offset=Vector2.Zero;var focus=Project(new Vector2(24,20));camera.Zoom=1.4f;camera.Offset=battleCenter-focus*camera.Zoom;
        terrainGeometry.Invalidate();selected.Clear();selected.Add(rover.Id);bool movingHeal=false;
        for(int tick=0;tick<150;tick++)
        {
            var before=rover.Position;sim.Tick(1f/30);reference.Tick(1f/30);
            if(sim.WorldHash()!=reference.WorldHash())throw new Exception("Mobile repair save mismatch");
            movingHeal|=rover.Position.DistanceTo(before)>.001f&&sim.Shots.Any(s=>s.Heal&&s.At==sim.Time);
            if(tick is 0 or 60 or 120)
            {
                ulong hash=sim.WorldHash();using var frame=await TerrainShot();SaveTerrainShot(frame,$"mobile-repair-{tick}");
                if(sim.WorldHash()!=hash)throw new Exception("Mobile repair rendering changed world");
            }
        }
        if(!movingHeal||rover.Position.X<=23||target.Position.X<=25||target.Hp<=target.MaxHp-60||rover.Source!="Player")
            throw new Exception("Mobile repair lacks movement healing or player control");
        GD.Print("MOBILE_REPAIR_NATIVE_OK moving target and rover, actual heal during movement, player control, 150 saved ticks and render hashes");
    }
    private async Task AuditRepairLinks()
    {
        sim=new Simulation(participants:sim.Participants){ComputerEnabled=false,ParticipantRulesRevision=18};
        sim.Rocks.Clear();sim.MutableUnits.RemoveAll(u=>u.Kind!=Kind.Base);
        for(int owner=0;owner<3;owner++)sim.Base(owner).Position=new(5+owner*20,5);
        var rover=sim.Spawn(2,Kind.Medic,new(20.8f,20));var primary=sim.Spawn(2,Kind.Tank,new(22,20));
        var extras=new[]{sim.Spawn(2,Kind.Tank,new(22,19)),sim.Spawn(2,Kind.Tank,new(22,21))};
        foreach(var unit in extras.Append(primary))unit.Hp-=30;
        sim.Teams[2].Credits=20;sim.Order(rover,"repair",primary.Id,primary.Position,"Native links",true);sim.RefreshVision();
        var reference=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(sim.Snapshot())));
        sim.Tick(1f/30);reference.Tick(1f/30);
        if(primary.Hp!=primary.MaxHp-21||extras.Any(u=>u.Hp!=u.MaxHp-25.5f)||sim.Teams[2].Credits!=14||
            sim.Shots.Count(s=>s.Heal&&s.SourceKind==Kind.Medic&&s.SourceFaction==Faction.Resonance)!=2)throw new Exception("Native repair links health cost or visual events mismatch");
        camera.Zoom=1;camera.Offset=Vector2.Zero;var focus=Project(primary.Position);
        camera.Zoom=1.4f;camera.Offset=battleCenter-focus*camera.Zoom;selected.Clear();selected.Add(rover.Id);
        terrainGeometry.Invalidate();ulong hash=sim.WorldHash();
        using(var frame=await TerrainShot())SaveTerrainShot(frame,"repair-links-active");
        if(sim.WorldHash()!=hash||hash!=reference.WorldHash())throw new Exception("Repair links save/render mismatch");
        GD.Print("REPAIR_LINKS_NATIVE_OK actual primary and two extra heals, exact credits, two tagged links, save/render unchanged");
    }
    private async Task AuditAirFocusImpact()
    {
        sim=new Simulation(participants:sim.Participants){ComputerEnabled=false,ParticipantRulesRevision=16};
        sim.Rocks.Clear();sim.MutableUnits.RemoveAll(u=>u.Kind!=Kind.Base);
        for(int owner=0;owner<3;owner++)sim.Base(owner).Position=new(5+owner*20,5);
        var artillery=sim.Spawn(2,Kind.Artillery,new(20,20));
        var victim=sim.Spawn(0,Kind.Tank,new(24,20));
        var aircraft=sim.Spawn(2,Kind.Hornet,new(23,19));
        foreach(var unit in sim.Units)unit.Cooldown=100;artillery.Cooldown=0;artillery.Deployed=2;
        sim.Order(victim,"hold",-1,victim.Position,"Air focus target",true);
        sim.Order(artillery,"attack",victim.Id,victim.Position,"Air focus artillery",true);sim.RefreshVision();
        var reference=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(sim.Snapshot())));
        int checks=0;
        for(int tick=0;tick<80&&!sim.ArtilleryPulseActive(victim);tick++)
        {
            sim.Tick(1f/30);reference.Tick(1f/30);checks++;
            if(sim.WorldHash()!=reference.WorldHash())throw new Exception("Air focus shell save mismatch");
        }
        if(!sim.ArtilleryPulseActive(victim)||!sim.ResonanceFocusActive(aircraft,victim))throw new Exception("Actual shell did not enable aircraft focus");
        float hp=victim.Hp,expected=Combat.Damage(aircraft,victim)*1.5f*(sim.StationaryArmored(victim)?.8f:1);
        aircraft.Cooldown=0;reference.Get(aircraft.Id)!.Cooldown=0;
        sim.Order(aircraft,"attack",victim.Id,victim.Position,"Air focus aircraft",true);
        reference.Order(reference.Get(aircraft.Id)!,"attack",victim.Id,victim.Position,"Air focus aircraft",true);
        sim.Tick(1f/30);reference.Tick(1f/30);checks++;
        if(Mathf.Abs(hp-victim.Hp-expected)>.001f||sim.WorldHash()!=reference.WorldHash())throw new Exception("Air focus actual shot damage or save mismatch");
        camera.Zoom=1;camera.Offset=Vector2.Zero;var focus=Project(aircraft.Position);
        camera.Zoom=1.4f;camera.Offset=battleCenter-focus*camera.Zoom;selected.Clear();selected.Add(aircraft.Id);
        terrainGeometry.Invalidate();ulong hash=sim.WorldHash();
        using(var shot=await TerrainShot())SaveTerrainShot(shot,"air-focus-active");
        if(sim.WorldHash()!=hash)throw new Exception("Air focus rendering mutated world");
        artillery.DisabledUntil=sim.Time+10;
        if(sim.ResonanceFocusActive(aircraft,victim))throw new Exception("Aircraft focus survived source disable");
        using(var ended=await TerrainShot())SaveTerrainShot(ended,"air-focus-source-disabled");
        GD.Print($"AIR_FOCUS_NATIVE_OK actual artillery impact then aircraft shot, +50% before armor, source counter, {checks} save checks, rendering unchanged");
    }
    private async Task AuditFragmentationImpact()
    {
        sim=new Simulation(participants:sim.Participants){ComputerEnabled=false,ParticipantRulesRevision=15};
        sim.Rocks.Clear();sim.MutableUnits.RemoveAll(u=>u.Kind!=Kind.Base);
        for(int owner=0;owner<3;owner++)sim.Base(owner).Position=new(5+owner*20,5);
        var gun=sim.Spawn(0,Kind.Hornet,new(20,20));
        var target=sim.Spawn(1,Kind.Harvester,new(22,20));
        var nearby=sim.Spawn(1,Kind.Infantry,new(22,20.4f));
        var ally=sim.Spawn(0,Kind.Infantry,new(22,19.6f));
        foreach(var unit in sim.Units)unit.Cooldown=100;gun.Cooldown=0;
        sim.Order(gun,"attack",target.Id,target.Position,"Native fragmentation",true);sim.RefreshVision();
        var reference=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(sim.Snapshot())));
        sim.Tick(1f/30);reference.Tick(1f/30);
        if(gun.Faction!=Faction.Bastion||nearby.Hp!=nearby.MaxHp-4||ally.Hp!=ally.MaxHp||target.Hp>=target.MaxHp)
            throw new Exception("Native fragmentation target damage mismatch");
        if(!sim.Shots.Any(s=>s.SourceKind==Kind.Hornet&&s.SourceFaction==Faction.Bastion&&s.From==s.To))
            throw new Exception("Fragmentation visual event absent");
        camera.Zoom=1;camera.Offset=Vector2.Zero;var focus=Project(target.Position);
        camera.Zoom=1.4f;camera.Offset=battleCenter-focus*camera.Zoom;
        terrainGeometry.Invalidate();selected.Clear();selected.Add(gun.Id);
        ulong hash=sim.WorldHash();
        using(var shot=await TerrainShot())SaveTerrainShot(shot,"fragmentation-impact");
        if(hash!=sim.WorldHash()||hash!=reference.WorldHash())throw new Exception("Fragmentation save/render mismatch");
        GD.Print("FRAGMENTATION_NATIVE_OK actual shot, nearby enemy half damage, friendly immune, impact effect, save/render hash unchanged");
    }
    private async Task AuditAircraftBattleAndLineup()
    {
        sim.MutableUnits.RemoveAll(u=>u.Kind!=Kind.Base);sim.Shots.Clear();
        for(int owner=0;owner<3;owner++)
        {
            var home=new Vector2(24+owner*8,36-owner*8);
            sim.Base(owner).Position=home;
            sim.Spawn(owner,Kind.Factory,home+new Vector2(4,4));
            sim.Spawn(owner,new[]{Kind.StormConduit,Kind.MissileSilo,Kind.SignalSpire}[owner],home+new Vector2(9,9));
            sim.Spawn(owner,Kind.Tank,home+new Vector2(2,-2)).Facing=Vector2.Right;
            sim.Spawn(owner,Kind.Hornet,home+new Vector2(5,-1)).Facing=Vector2.Right;
        }
        sim.RefreshVision();camera.Zoom=1;camera.Offset=Vector2.Zero;
        // Leave room for the spectator panel in the compact review window.
        var reviewInset=OS.GetCmdlineUserArgs().Contains("--visual-lineup-review")?new Vector2(140,0):Vector2.Zero;
        var focus=Project(new Vector2(36,32));
        foreach(float zoom in OS.GetCmdlineUserArgs().Contains("--visual-zoom-sweep")?new[]{.2f,.85f,1f,1.4f,2.5f}:new[]{.85f,1.4f})
        {
            camera.Zoom=zoom;camera.Offset=battleCenter-focus*zoom+reviewInset;
            string view=zoom==.85f?"normal":zoom==1.4f?"near":zoom.ToString("0.00",System.Globalization.CultureInfo.InvariantCulture);
            using var lineup=await TerrainShot();SaveTerrainShot(lineup,"fifteen-samples-"+view);
        }
        // Start a valid fresh world: removing ore from a presentation fixture leaves exploration memory intentionally unsuitable for saves.
        sim=new Simulation(participants:sim.Participants){ComputerEnabled=false,ParticipantRulesRevision=14};
        terrainGeometry.Invalidate();
        // Genuine simulation ticks: movement, air-to-ground fire, then hostile anti-air.
        sim.MutableUnits.RemoveAll(u=>u.Kind!=Kind.Base);sim.Shots.Clear();
        for(int owner=0;owner<3;owner++)sim.Base(owner).Position=new Vector2(5+owner*20,5);
        var aircraft=new Unit[3];var victims=new Unit[3];var starts=new Vector2[3];
        for(int owner=0;owner<3;owner++)
        {
            starts[owner]=new Vector2(23+owner*6,36-owner*6);
            aircraft[owner]=sim.Spawn(owner,Kind.Hornet,starts[owner]);
            victims[owner]=sim.Spawn((owner+1)%3,Kind.Harvester,starts[owner]+new Vector2(3,3));
            sim.Order(victims[owner],"hold",-1,victims[owner].Position,"Aircraft audit",true);
            sim.Order(aircraft[owner],"move",-1,starts[owner]+new Vector2(2,2),"Aircraft audit",true);
        }
        sim.RefreshVision();camera.Zoom=1.4f;camera.Offset=battleCenter-focus*1.4f+reviewInset;
        var reference=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(sim.Snapshot())));
        var fired=new bool[3];var moved=new bool[3];var hurt=new bool[3];int hashChecks=0;
        var orbitStarts=new Vector2[3];var orbitRadii=new float[3];
        for(int tick=0;tick<450;tick++)
        {
            if(tick==60)
            {
                for(int owner=0;owner<3;owner++)
                {
                    sim.Order(aircraft[owner],"attack",victims[owner].Id,victims[owner].Position,"Orbit audit",true);
                    reference.Order(reference.Get(aircraft[owner].Id)!,"attack",victims[owner].Id,victims[owner].Position,"Orbit audit",true);
                    orbitStarts[owner]=aircraft[owner].Position;
                    orbitRadii[owner]=aircraft[owner].Position.DistanceTo(victims[owner].Position);
                }
            }
            if(tick==120)
            {
                for(int owner=0;owner<3;owner++)
                {
                    bool orbit=aircraft[owner].Faction==Faction.Veil;
                    if((aircraft[owner].Position.DistanceTo(orbitStarts[owner])>.1f)!=orbit||
                        Mathf.Abs(aircraft[owner].Position.DistanceTo(victims[owner].Position)-orbitRadii[owner])>.02f)
                        throw new Exception($"Aircraft faction orbit motion or range mismatch owner={owner} revision={sim.ParticipantRulesRevision} displacement={aircraft[owner].Position.DistanceTo(orbitStarts[owner])} radius={aircraft[owner].Position.DistanceTo(victims[owner].Position)} initial={orbitRadii[owner]}");
                }
                GD.Print("VEIL_ORBIT_NATIVE_OK actual attack orders, only Veil circles, preserved range");
            }
            if(tick==150)
            {
                for(int owner=0;owner<3;owner++)
                {
                    var position=aircraft[owner].Position+new Vector2(1,0);
                    sim.Spawn((owner+1)%3,Kind.Sentinel,position);
                    reference.Spawn((owner+1)%3,Kind.Sentinel,position);
                }
            }
            sim.Tick(1f/30);reference.Tick(1f/30);
            if(sim.WorldHash()!=reference.WorldHash())throw new Exception($"Aircraft battle save/render divergence at tick {tick}");
            hashChecks++;
            for(int owner=0;owner<3;owner++)
            {
                moved[owner]|=aircraft[owner].Position.DistanceTo(starts[owner])>.5f;
                hurt[owner]|=aircraft[owner].Hp<aircraft[owner].MaxHp;
                fired[owner]|=sim.Shots.Any(s=>s.SourceKind==Kind.Hornet&&s.SourceFaction==aircraft[owner].Faction&&s.FromAir&&!s.ToAir);
            }
            if(tick is 30 or 120 or 165 or 300)
            {
                ulong before=sim.WorldHash();using var frame=await TerrainShot();SaveTerrainShot(frame,$"aircraft-battle-{tick}");
                if(before!=sim.WorldHash())throw new Exception("Aircraft battle capture altered simulation");
            }
        }
        if(moved.Any(x=>!x)||fired.Any(x=>!x)||hurt.Any(x=>!x)||victims.Any(u=>u.Hp>=u.MaxHp)||aircraft.Any(u=>u.Alive))
            throw new Exception($"Aircraft battle missing behavior: moved={string.Join(',',moved)} fired={string.Join(',',fired)} hurt={string.Join(',',hurt)} alive={aircraft.Count(u=>u.Alive)}");
        GD.Print($"FACTION_AIRCRAFT_BATTLE_OK three factions moved, fired, damaged ground and were destroyed by anti-air; {hashChecks} save/render hash matches");
    }

}
