// RotationRenderAudit.cs — 在旋转视角下检查单位和地形表现。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：AuditRotationRendering。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;
namespace SignalFront;
// 本分文件负责：在旋转视角下检查单位和地形表现；与同名 partial 类型共享状态。
public partial class Main
{
    // Prepared hills isolate endpoint elevation; effects come from fixture actors
    // using current rules, normal attack commands, deployment and damage timing.
    private async Task AuditElevatedProjectiles(Func<string,Task> capture)
    {
        int captures=0;
        foreach(var faction in Factions.Playable)
        foreach(var kind in new[]{Kind.Artillery,Kind.Atlas})
        foreach(bool highSource in new[]{true,false})
        {
            sim=new Simulation(playerFaction:faction,expandedMap:false){ComputerEnabled=false,ParticipantRulesRevision=20};
            sim.MutableUnits.RemoveAll(u=>u.Kind!=Kind.Base);sim.Rocks.Clear();selected.Clear();
            Array.Clear(sim.Elevation);
            var source=new Vector2(6,8);var target=new Vector2(12,8);
            var hill=Simulation.Cell(highSource?source:target);
            for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++)sim.SetElevation(hill+new Vector2I(x,y),2);
            var shooter=sim.Spawn(0,kind,source);var enemy=sim.Spawn(1,Kind.Refinery,target);
            void Reveal(){for(int owner=0;owner<sim.Teams.Length;owner++)for(int x=0;x<sim.Width;x++)for(int y=0;y<sim.Height;y++)sim.Visible[owner,x,y]=sim.Explored[owner,x,y]=true;}
            Reveal();RefreshTerrainStyle();selected.Add(shooter.Id);
            if(!new BattleCommands(sim).Execute(new PlayerUnitOrder(0,shooter.Id,UnitAction.Attack,enemy.Id,enemy.Position,"Elevated projectile audit"),out var reason))
                throw new Exception("Elevated attack rejected: "+reason);
            float hp=enemy.Hp;Shot? direct=null;Shell? observed=null;
            for(int tick=0;tick<180&&observed==null&&direct==null;tick++)
            {sim.Tick(1f/30);Reveal();observed=sim.Shells.FirstOrDefault(s=>s.Team==0&&s.SourceFaction==faction&&s.CruiseMissile==(kind==Kind.Atlas));
                direct=sim.Shots.FirstOrDefault(s=>s.SourceKind==Kind.Artillery&&s.SourceFaction==faction&&s.From==shooter.Position);}
            if(observed==null&&direct==null)throw new Exception($"No actual elevated launch: {faction}/{kind}/{highSource}");
            var shell=observed;
            var launchFrom=shell?.From??direct!.From;
            var launchTo=shell?.To??direct!.To;
            Vector2 At(float t)=>kind==Kind.Artillery?SiegeProjectilePoint(shell!,t):CruiseProjectilePoint(shell!,t);
            foreach(float zoom in new[]{.8f,1.5f})
            {
                camera.Zoom=zoom;camera.Offset=Vector2.Zero;camera.Offset=battleCenter-SurfacePoint((source+target)*.5f);
                var muzzle=kind==Kind.Artillery?FactionSiegeMuzzle(launchTo-launchFrom,faction):new Vector2(0,-18);
                if(shell!=null&&(At(0).DistanceTo(SurfacePoint(shell.From)+muzzle)>.01f||At(1).DistanceTo(SurfacePoint(shell.To))>.01f))
                    throw new Exception("Projectile endpoints disagree with elevated surfaces");
                if(direct!=null&&ShotMuzzle(direct).DistanceTo(SurfacePoint(direct.From)+muzzle)>.01f)
                    throw new Exception("Precision artillery muzzle disagrees with elevated surface");
                ulong hash=sim.WorldHash();UpdateEconomyUI();lastEvent=$"ELEVATED FIRE / {faction} / {kind}";
                await capture($"elevated-{faction}-{kind}-{(highSource?"source":"target")}-{zoom:F1}");captures++;
                if(hash!=sim.WorldHash())throw new Exception("Elevated projectile rendering mutated world");
            }
            while(shell!=null&&sim.Time<shell.Impact+.05f){sim.Tick(1f/30);Reveal();}
            if(enemy.Hp>=hp)throw new Exception("Actual elevated projectile did not damage target");
            GD.Print($"ELEVATED_PROJECTILE_OK faction={faction} kind={kind} highSource={highSource} from={shell?.From??direct!.From} to={shell?.To??direct!.To} direct={direct!=null} damage={hp-enemy.Hp:F1}");
        }
        GD.Print($"ELEVATED_PROJECTILE_RENDER_OK fixtures=12 captures={captures} real launches and impacts, two zooms, surface endpoints/hash");
    }

    // Charged silos and hills are prepared fixtures. The power command owns launch,
    // fixed ticks own impact; deleting silos mid-flight tests independent rendering.
    private async Task AuditElevatedWarheads(Func<string,Task> capture)
    {
        int captures=0;
        foreach(var faction in Factions.Playable)
        foreach(bool highSource in new[]{true,false})
        {
            sim=new Simulation(playerFaction:faction,expandedMap:false){ComputerEnabled=false,ParticipantRulesRevision=20};
            sim.MutableUnits.RemoveAll(u=>u.Kind!=Kind.Base);sim.Rocks.Clear();selected.Clear();Array.Clear(sim.Elevation);
            var source=new Vector2(6,8);var target=new Vector2(16,8);
            var hill=Simulation.Cell(highSource?source:target);
            for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++)sim.SetElevation(hill+new Vector2I(x,y),2);
            var silo=sim.Spawn(0,Kind.MissileSilo,source);
            var second=sim.Spawn(0,Kind.MissileSilo,new Vector2(4,12));
            for(int i=0;i<5;i++)sim.Spawn(0,Kind.PowerPlant,new Vector2(2+i*2,17));
            var enemy=sim.Spawn(1,Kind.Refinery,target);float hp=enemy.Hp;
            void Reveal(){for(int owner=0;owner<sim.Teams.Length;owner++)for(int x=0;x<sim.Width;x++)for(int y=0;y<sim.Height;y++)sim.Visible[owner,x,y]=sim.Explored[owner,x,y]=true;}
            sim.Tick(1f/30);Reveal();RefreshTerrainStyle();
            sim.Teams[0].NukeCharge=Simulation.NukeChargeSeconds;
            if(!new BattleCommands(sim).Execute(new PowerCommand(0,BattlePower.Warhead,target),out var reason))
                throw new Exception("Elevated warhead rejected: "+reason);
            var missile=sim.Shells.Single(s=>s.Warhead);
            foreach(string phase in new[]{"launch","flight-without-silos","impact"})
            {
                if(phase=="flight-without-silos")
                {
                    while(sim.Time<missile.Fired+Simulation.NukeFlightSeconds*.5f){sim.Tick(1f/30);Reveal();}
                    sim.MutableUnits.RemoveAll(u=>u.Id==silo.Id||u.Id==second.Id);
                    if(!sim.Shells.Contains(missile))throw new Exception("Warhead missing mid-flight");
                }
                if(phase=="impact")
                {
                    while(sim.Time<missile.Impact+.05f){sim.Tick(1f/30);Reveal();}
                    if(sim.Shells.Contains(missile)||enemy.Hp>=hp||sim.Blasts.Count==0)
                        throw new Exception("Warhead did not resolve normal blast damage");
                }
                foreach(float zoom in new[]{.8f,1.5f})
                {
                    camera.Zoom=zoom;camera.Offset=Vector2.Zero;camera.Offset=battleCenter-SurfacePoint((source+target)*.5f);
                    if(CruiseProjectilePoint(missile,0).DistanceTo(SurfacePoint(source)+new Vector2(0,-61))>.01f||
                        CruiseProjectilePoint(missile,1).DistanceTo(SurfacePoint(target))>.01f)
                        throw new Exception("Warhead surface endpoints differ");
                    EffectBasis(target,out var effectCenter,out _,out _);
                    if(effectCenter.DistanceTo(SurfacePoint(target))>.01f)throw new Exception("Blast center missed elevated ground");
                    ulong hash=sim.WorldHash();UpdateEconomyUI();lastEvent=$"WARHEAD / {faction} / {phase}";
                    await capture($"warhead-{faction}-{(highSource?"source":"target")}-{phase}-{zoom:F1}");captures++;
                    if(hash!=sim.WorldHash())throw new Exception("Warhead rendering mutated world");
                }
            }
            GD.Print($"ELEVATED_WARHEAD_OK faction={faction} highSource={highSource} damage={hp-enemy.Hp:F1}");
        }
        GD.Print($"ELEVATED_WARHEAD_RENDER_OK fixtures=6 captures={captures} launch, flight without silos, impact");
    }

    // Real launch commands and interception ticks; hills/charge are prepared setup.
    private async Task AuditInterceptionTrajectories(Func<string,Task> capture)
    {
        int captures=0;
        foreach(var faction in Factions.Playable)
        foreach(bool warhead in new[]{false,true})
        foreach(bool highSource in new[]{false,true})
        {
            sim=new Simulation(playerFaction:faction,expandedMap:false){ComputerEnabled=false,ParticipantRulesRevision=20};
            sim.MutableUnits.RemoveAll(u=>u.Kind!=Kind.Base);sim.Rocks.Clear();selected.Clear();Array.Clear(sim.Elevation);
            var source=new Vector2(12,8);var target=new Vector2(6,8);
            var hill=Simulation.Cell(highSource?source:target);
            for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++)sim.SetElevation(hill+new Vector2I(x,y),2);
            var victim=sim.Spawn(0,Kind.Refinery,target);var defense=sim.Spawn(0,Kind.Aegis,new Vector2(8,10));
            for(int owner=0;owner<2;owner++)for(int i=0;i<5;i++)sim.Spawn(owner,Kind.PowerPlant,new Vector2(2+i*2,owner==0?16:19));
            var launcher=sim.Spawn(1,warhead?Kind.MissileSilo:Kind.Atlas,source);
            void Reveal(){for(int owner=0;owner<sim.Teams.Length;owner++)for(int x=0;x<sim.Width;x++)for(int y=0;y<sim.Height;y++)sim.Visible[owner,x,y]=sim.Explored[owner,x,y]=true;}
            sim.Tick(1f/30);Reveal();RefreshTerrainStyle();float hp=victim.Hp;
            // Recover from a prepared disable window to exercise mid-flight as well as launch-time hits.
            if(highSource)defense.DisabledUntil=sim.Time+10000;
            BattleCommand command=warhead?new PowerCommand(1,BattlePower.Warhead,target):
                new PlayerUnitOrder(1,launcher.Id,UnitAction.Attack,victim.Id,target,"Interception trajectory audit");
            if(warhead)sim.Teams[1].NukeCharge=Simulation.NukeChargeSeconds;
            if(!new BattleCommands(sim).Execute(command,out var reason))throw new Exception("Missile launch rejected: "+reason);
            for(int i=0;i<360&&sim.Interceptions.Count==0;i++)
            {
                if(highSource&&sim.Shells.FirstOrDefault(s=>s.Team==1) is {} flying)
                    defense.DisabledUntil=flying.Fired+(warhead?4:1.3f);
                sim.Tick(1f/30);Reveal();
            }
            var hit=sim.Interceptions.SingleOrDefault()??throw new Exception("No real interception");
            if(highSource&&hit.Progress<.3f)throw new Exception("Expected mid-flight interception");
            if(hit.Missile.Warhead!=warhead||sim.Shells.Contains(hit.Missile))throw new Exception("Wrong intercepted projectile");
            foreach(float zoom in new[]{.8f,1.5f})
            {
                camera.Zoom=zoom;camera.Offset=Vector2.Zero;camera.Offset=battleCenter-SurfacePoint((source+target)*.5f);
                if(InterceptionImpact(hit).DistanceTo(CruiseProjectilePoint(hit.Missile,hit.Progress))>.001f)
                    throw new Exception("Interception does not meet displayed missile");
                ulong hash=sim.WorldHash();UpdateEconomyUI();lastEvent=$"INTERCEPTION / {faction} / warhead={warhead}";
                await capture($"interception-{faction}-{(warhead?"warhead":"atlas")}-{(highSource?"source":"target")}-{zoom:F1}");captures++;
                if(hash!=sim.WorldHash())throw new Exception("Interception rendering mutated world");
            }
            sim.MutableUnits.RemoveAll(u=>u.Id==launcher.Id);
            while(sim.Time<hit.Missile.Impact+.1f){sim.Tick(1f/30);Reveal();}
            if(victim.Hp!=hp||sim.Blasts.Count>0||sim.Radiation.Count>0)throw new Exception("Intercepted projectile still caused impact");
            GD.Print($"INTERCEPTION_TRAJECTORY_OK faction={faction} warhead={warhead} highSource={highSource} progress={hit.Progress:F3}");
        }
        GD.Print($"INTERCEPTION_TRAJECTORY_RENDER_OK fixtures=12 captures={captures}");
    }

    // Normal attacks in prepared open terrain/water; eight headings cover a full turn.
    private Task AuditNavalMuzzles(Func<string,Task> capture)=>AuditMobileMuzzles(capture,new[]{Kind.Tidebreaker},"naval");
    private Task AuditAirMuzzles(Func<string,Task> capture)=>AuditMobileMuzzles(capture,new[]{Kind.Marauder,Kind.Kestrel},"air");
    private Task AuditStrikeMuzzles(Func<string,Task> capture)=>AuditMobileMuzzles(capture,new[]{Kind.Hornet,Kind.Skyhammer},"strike");
    private async Task AuditMobileMuzzles(Func<string,Task> capture,Kind[] kinds,string label)
    {
        int captures=0;
        foreach(var faction in Factions.Playable)
        foreach(var kind in kinds)
        {
            var found=kind==Kind.Hornet?factionAircraftAtlases.TryGetValue(faction,out var atlas):factionRenderedBodies.TryGetValue((faction,kind),out atlas);
            if(!found||atlas!.MuzzleOffsets?.Length!=atlas.Directions)
                throw new Exception($"{kind} atlas lacks authored muzzle points");
            for(int direction=0;direction<8;direction++)
            {
                sim=new Simulation(playerFaction:faction,expandedMap:false){ComputerEnabled=false,ParticipantRulesRevision=20};
                sim.MutableUnits.RemoveAll(u=>u.Kind!=Kind.Base);sim.Rocks.Clear();selected.Clear();Array.Clear(sim.Elevation);
                if(kind==Kind.Tidebreaker)for(int x=2;x<sim.Width-2;x++)for(int y=2;y<sim.Height-2;y++)sim.Water.Add(new(x,y));
                var source=new Vector2(10,10);var aim=Vector2.FromAngle(direction*Mathf.Tau/8);
                var ship=sim.Spawn(0,kind,source);var target=sim.Spawn(1,kind==Kind.Kestrel?Kind.Wisp:kind==Kind.Tidebreaker?Kind.Tidebreaker:Kind.Refinery,source+aim*3);
                target.Cooldown=1000;float hp=target.Hp;
                void Reveal(){for(int owner=0;owner<sim.Teams.Length;owner++)for(int x=0;x<sim.Width;x++)for(int y=0;y<sim.Height;y++)sim.Visible[owner,x,y]=sim.Explored[owner,x,y]=true;}
                Reveal();RefreshTerrainStyle();selected.Add(ship.Id);
                if(!new BattleCommands(sim).Execute(new PlayerUnitOrder(0,ship.Id,UnitAction.Attack,target.Id,target.Position,"Naval muzzle audit"),out var reason))throw new Exception(reason);
                Shot? shot=null;
                for(int tick=0;tick<180&&shot==null;tick++)
                {sim.Tick(1f/30);Reveal();shot=sim.Shots.FirstOrDefault(s=>s.SourceKind==kind&&s.SourceFaction==faction&&s.From.DistanceTo(ship.Position)<1);}
                if(shot==null||target.Hp>=hp)throw new Exception("No damaging naval shot");
                if(TankDirectionIndex(ship.Facing,atlas.Directions)!=TankDirectionIndex(shot.To-shot.From,atlas.Directions))throw new Exception("Naval hull aim differs from firing pose");
                camera.Zoom=1.5f;camera.Offset=Vector2.Zero;camera.Offset=battleCenter-SurfacePoint((source+target.Position)*.5f);
                var muzzle=ShotMuzzle(shot);
                var expected=(ship.Airborne?Project(shot.From)+new Vector2(0,-25):SurfacePoint(shot.From))+atlas.MuzzleOffsets![TankDirectionIndex(shot.To-shot.From,atlas.Directions)];
                if(muzzle.DistanceTo(expected)>.001f)throw new Exception("Naval tracer missed authored muzzle");
                var oldPosition=ship.Position;var oldFacing=ship.Facing;
                ship.Position+=Vector2.One;ship.Facing=-ship.Facing;
                if(ShotMuzzle(shot)!=muzzle)throw new Exception("Naval tracer follows subsequent ship pose");
                ship.Position=oldPosition;ship.Facing=oldFacing;
                ulong hash=sim.WorldHash();UpdateEconomyUI();lastEvent=$"MUZZLE / {faction} / {kind} / {direction}";
                await capture($"{label}-muzzle-{faction}-{kind}-{direction}");captures++;
                if(hash!=sim.WorldHash())throw new Exception("Naval rendering mutated world");
                if(kind==Kind.Skyhammer)
                {
                    if(ship.PassUntil<=sim.Time)throw new Exception("Strike aircraft did not begin exit pass");
                    for(int tick=0;tick<4;tick++){sim.Tick(1f/30);Reveal();}
                    await capture($"strike-impact-{faction}-{direction}");captures++;
                    while(sim.Time<shot.At+1.7f){sim.Tick(1f/30);Reveal();}
                    if(ship.Position.DistanceTo(shot.From)<1)throw new Exception("Strike aircraft did not leave release point");
                    await capture($"strike-exit-{faction}-{direction}");captures++;
                }
            }
        }
        GD.Print($"{label.ToUpperInvariant()}_MUZZLE_RENDER_OK fixtures={Factions.Playable.Count*kinds.Length*8} captures={captures} actual shots, eight headings, immutable launch pose");
    }

    // Set up actors only, then let fixed-step combat produce every captured shot and
    // interception. No synthetic effects or forced charge/cooldown states enter this audit.
    private async Task AuditDefenseCombatRendering(Func<string,Task> capture)
    {
        int captures=0;
        foreach(var faction in Factions.Playable)
        foreach(var kind in new[]{Kind.PhotonArray,Kind.Sentinel,Kind.Aegis})
        {
            sim=new Simulation(playerFaction:faction,expandedMap:false){ComputerEnabled=false};
            sim.MutableUnits.RemoveAll(u=>u.Kind!=Kind.Base);sim.Rocks.Clear();selected.Clear();model=RulesOnlyModel;
            foreach(var point in new[]{new Vector2(2,13),new Vector2(5,15),new Vector2(2,17)})
                sim.Spawn(0,Kind.PowerPlant,point);
            var defense=sim.Spawn(0,kind,kind==Kind.Aegis?new Vector2(8,10):new Vector2(8,8));
            Unit enemy;
            if(kind==Kind.PhotonArray)
            {
                sim.Spawn(0,kind,new Vector2(8,6));sim.Spawn(0,kind,new Vector2(8,10));
                enemy=sim.Spawn(1,Kind.Tank,new Vector2(12,8));
            }
            else if(kind==Kind.Sentinel)enemy=sim.Spawn(1,Kind.Hornet,new Vector2(12,8));
            else
            {
                var target=sim.Spawn(0,Kind.Refinery,new Vector2(8,8));
                enemy=sim.Spawn(1,Kind.Atlas,new Vector2(14,8));
                sim.RefreshVision();
                if(!new BattleCommands(sim).Execute(new PlayerUnitOrder(1,enemy.Id,UnitAction.Attack,target.Id,target.Position,"Defense combat render"),out var reason))
                    throw new Exception("Atlas attack setup failed: "+reason);
            }
            selected.Add(defense.Id);sim.RefreshVision();
            async Task CaptureState(string state)
            {
                ulong before=sim.WorldHash();
                foreach(float zoom in new[]{.8f,2f})
                {
                    camera.Zoom=zoom;camera.Offset=Vector2.Zero;camera.Offset=battleCenter-Project(new Vector2(10,9));
                    lastEvent=$"ACTUAL DEFENSE COMBAT / {faction} / {kind} / {state}";
                    await capture($"defense-combat-{faction}-{kind}-{state}-{zoom:F1}");captures++;
                    if(sim.WorldHash()!=before)throw new Exception("Defense combat capture mutated simulation");
                }
            }
            bool charged=false,launched=false,fired=false;
            for(int tick=0;tick<360&&!fired;tick++)
            {
                sim.Tick(1f/30);
                if(sim.Supply(0)<sim.Demand(0))throw new Exception("Defense fixture lost full power");
                if(kind==Kind.PhotonArray&&!charged&&defense.PhotonCharge>=.45f)
                {charged=true;await CaptureState("charging");}
                if(kind==Kind.Aegis&&!launched&&sim.Shells.Any(shell=>shell.CruiseMissile&&shell.Team==enemy.Team&&shell.From==enemy.Position))
                {launched=true;await CaptureState("missile-launched");}
                if(kind==Kind.Aegis&&sim.Interceptions.Count>0)
                {
                    if(!launched||sim.Interceptions.Any(hit=>hit.SourceFaction!=faction))
                        throw new Exception("Interception did not follow a real faction launch");
                    fired=true;await CaptureState("intercepted");
                }
                if(kind==Kind.Sentinel&&sim.Shots.Any(shot=>shot.SourceKind==kind&&shot.SourceFaction==faction))
                {fired=true;await CaptureState("fired");}
                if(kind==Kind.PhotonArray&&sim.Shots.Any(shot=>shot.Photon&&!shot.PhotonLink&&shot.From==defense.Position))
                {
                    var links=sim.Shots.Where(shot=>shot.PhotonLink&&shot.To==defense.Position).ToArray();
                    if(!charged||links.Length!=2||links.Any(shot=>shot.SourceFaction!=faction||shot.TargetFaction!=faction))
                        throw new Exception("Photon volley missing charge or contributor launch facts");
                    fired=true;await CaptureState("linked-volley");
                }
            }
            if(!fired)throw new Exception($"Defense did not fire naturally: {faction}/{kind}");
            GD.Print($"DEFENSE_COMBAT_OK faction={faction} kind={kind} time={sim.Time:F3} charged={charged} missileLaunched={launched}");
        }
        GD.Print($"DEFENSE_COMBAT_RENDER_OK fixtures=9 captures={captures}; fixed-step generated effects, not performance acceptance");
    }

    // Isolated role sheets ensure every faction body is actually on screen. This fixture
    // changes poses on the game thread; it does not claim natural combat or valid naval terrain.
    private async Task AuditFactionRosterRendering(Func<string,Task> capture)
    {
        metrics.missingBodyRenderers=new();
        sim=new Simulation(2){ComputerEnabled=false,Time=100};
        sim.MutableUnits.RemoveAll(u=>u.Kind!=Kind.Base);sim.Rocks.Clear();selected.Clear();model=RulesOnlyModel;
        for(int x=0;x<sim.Width;x++)for(int y=0;y<sim.Height;y++)
            sim.Visible[0,x,y]=sim.Explored[0,x,y]=true;
        bool healthReview=OS.GetCmdlineUserArgs().Contains("--static-building-health-render");
        var roster=healthReview||OS.GetCmdlineUserArgs().Contains("--static-building-render")
            ?new[]{Kind.Aegis,Kind.Sentinel,Kind.PhotonArray,Kind.Shipyard,Kind.ChronoChamber,Kind.FieldEmitter}
            :Content.Troops.Concat(new[]{Kind.Turret,Kind.Sentinel,Kind.PhotonArray,Kind.Aegis}).ToArray();
        bool weaponReview=OS.GetCmdlineUserArgs().Contains("--static-weapon-render");
        if(weaponReview)roster=new[]{Kind.PhotonArray,Kind.Sentinel,Kind.Aegis};
        int poses=0,captures=0;
        foreach(var kind in roster)
        {
            sim.MutableUnits.RemoveAll(u=>u.Kind!=Kind.Base);
            var actors=Factions.Playable.Where(faction=>FactionRoster.Get(faction,kind).Available).Select((faction,index)=>
            {
                var unit=sim.Spawn(index%2,kind,new Vector2(14+index*3,16-index*3));
                unit.Faction=faction;
                if(kind==Kind.Harvester)unit.Cargo=160;
                return unit;
            }).ToArray();
            foreach(float zoom in new[]{.8f,2f})
            {
                camera.Zoom=zoom;camera.Offset=Vector2.Zero;
                camera.Offset=battleCenter-Project(new(17,13));
                for(int direction=0;direction<16;direction++)
                {
                    if(healthReview)
                    {
                        selected.Clear();
                        foreach(var actor in actors)
                        {
                            actor.Hp=actor.MaxHp*(direction<4?1:direction<8?.5f:direction<12?.2f:.5f);
                            if(direction<12)selected.Add(actor.Id);
                        }
                    }
                    foreach(var actor in actors)actor.Facing=Vector2.FromAngle(direction*Mathf.Tau/16);
                    lastEvent=$"ROSTER / {kind} / Bastion · Veil · Resonance / {direction}/16 / {zoom:F1}";
                    if(weaponReview)
                    {
                        sim.Shots.Clear();sim.Interceptions.Clear();
                        foreach(var actor in actors)
                        {
                            var target=actor.Position+actor.Facing*3;
                            if(kind==Kind.Aegis)sim.Interceptions.Add(new(actor.Position,new Shell(1,target,target,sim.Time-.5f,sim.Time+.5f,true),sim.Time,actor.Faction));
                            else sim.Shots.Add(new(actor.Position,target,false,sim.Time,ToAir:kind==Kind.Sentinel,
                                Photon:kind==Kind.PhotonArray,SourceKind:kind,SourceFaction:actor.Faction));
                            if(kind==Kind.PhotonArray)actor.PhotonCharge=.6f;
                            if(!BuildingWeaponOffset(kind,actor.Faction,Vector2.Zero).IsFinite())
                                throw new Exception("Invalid static weapon anchor");
                        }
                    }
                    ulong before=sim.WorldHash();
                    QueueRedraw();await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                    if(metrics.missingBodyRenderers.Count>0)
                        throw new Exception("Missing roster body: "+string.Join(",",metrics.missingBodyRenderers));
                    foreach(var actor in actors)
                    {
                        var point=UnitScreen(actor);
                        if(!point.IsFinite()||!new Rect2(30,100,BattleRight-60,GetViewportRect().Size.Y-200).HasPoint(point))
                            throw new Exception($"Roster actor outside review area: {kind}/{actor.Faction} at {point}");
                    }
                    if(direction==0&&actors.All(actor=>factionBuildingGroundPivots.ContainsKey(FactionRoster.Get(actor.Faction,kind).ArtId)))
                    foreach(var actor in actors)
                    {
                        var (texture,bounds)=BuildingSprite(kind,actor.Faction);
                        using var pixels=texture!.GetImage();
                        int checkedPixels=0;
                        for(int y=0;y<pixels.GetHeight();y+=8)for(int x=0;x<pixels.GetWidth();x+=8)
                        {
                            if(pixels.GetPixel(x,y).A<.5f)continue;
                            var local=bounds.Position+new Vector2(x+.25f,y+.25f)/pixels.GetSize()*bounds.Size;
                            if(!BattleHit(actor,UnitScreen(actor)+local*camera.Zoom))
                                throw new Exception($"Rendered defense pixel cannot be picked: {kind}/{actor.Faction}/{x},{y}");
                            checkedPixels++;
                        }
                        if(checkedPixels<5)throw new Exception("Defense sprite alpha coverage missing");
                        GD.Print($"DEFENSE_ALPHA_PICK_OK kind={kind} faction={actor.Faction} zoom={zoom:F1} pixels={checkedPixels}");
                    }
                    if(direction%4==0){await capture($"roster-{kind}-{zoom:F1}-{direction:D2}");captures++;}
                    if(sim.WorldHash()!=before)throw new Exception("Roster render mutated world");
                    poses+=actors.Length;
                }
            }
            GD.Print($"FACTION_ROSTER_ROLE_OK kind={kind} factions={actors.Length} headings=16 zooms=2");
        }
        GD.Print($"FACTION_ROSTER_RENDER_OK roles={roster.Length} poses={poses} captures={captures}; isolated poses, not combat or performance acceptance");
    }

    private async Task AuditRotationRendering(Func<string,Task> capture)
    {
        metrics.missingBodyRenderers=new();
        sim=new Simulation(2){ComputerEnabled=false,Time=100};
        sim.MutableUnits.RemoveAll(u=>!u.Building);sim.Rocks.Clear();selected.Clear();model=RulesOnlyModel;
        var roster=Content.Troops.Concat(new[]{Kind.Turret,Kind.Sentinel,Kind.PhotonArray,Kind.Aegis}).ToArray();
        var actors=new System.Collections.Generic.List<Unit>();int index=0;
        foreach(int team in new[]{0,1})foreach(var kind in roster)
        {
            var unit=sim.Spawn(team,kind,new Vector2(6+index%6*4,5+index/6*4));index++;
            if(kind==Kind.Harvester)unit.Cargo=160;
            actors.Add(unit);
        }
        for(int x=0;x<sim.Width;x++)for(int y=0;y<sim.Height;y++)sim.Visible[0,x,y]=sim.Explored[0,x,y]=true;
        camera.Zoom=1.5f;camera.Offset=Vector2.Zero;camera.Offset=battleCenter-Project(new(17,13));
        lastEvent="ROTATION REVIEW / all mobile roles and procedural defenses / both teams";
        async Task Heading(float angle)
        {
            foreach(var unit in actors)unit.Facing=Vector2.FromAngle(angle);
            QueueRedraw();await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            if(metrics.missingBodyRenderers.Count>0)
                throw new Exception("Missing unit body render dispatch: "+string.Join(", ",metrics.missingBodyRenderers));
        }
        await Heading(0);await capture("rotation-zero");
        for(int degree=0;degree<360;degree++)await Heading(Mathf.DegToRad(degree));
        // Exact edge-on turret walls plus small neighborhoods. Integer-degree
        // sweeps alone miss most of these six-sided prism alignments.
        Vector2[] rim={new(-9,-6),new(7,-6),new(12,0),new(7,6),new(-9,6),new(-12,0)};
        int critical=0;
        foreach(float zoom in new[]{.4f,.8f,1.6f,2.5f})
        {
            camera.Zoom=zoom;camera.Offset=Vector2.Zero;camera.Offset=battleCenter-Project(new(17,13));
            for(int i=0;i<rim.Length;i++)
            {
                var edge=rim[(i+1)%rim.Length]-rim[i];
                float angle=Mathf.Atan2(edge.X-edge.Y,edge.X+edge.Y);
                foreach(float turn in new[]{0f,Mathf.Pi})foreach(float epsilon in new[]{-.0001f,-.00001f,0f,.00001f,.0001f})
                {await Heading(angle+turn+epsilon);critical++;}
            }
        }
        camera.Zoom=1.5f;camera.Offset=Vector2.Zero;camera.Offset=battleCenter-Project(new(17,13));
        await Heading(Mathf.Pi/4);await capture("rotation-diagonal");
        // The full roster extends beyond a small window. Isolate strike aircraft
        // so their appearance is inspectable, not just present in the actor list.
        sim.MutableUnits.RemoveAll(u=>u.Kind!=Kind.Base&&!new[]{Kind.Skyhammer,Kind.Marauder,Kind.Lifter}.Contains(u.Kind));
        var aircraft=sim.Units.Where(u=>!u.Building).ToArray();
        for(int i=0;i<aircraft.Length;i++)
        {
            aircraft[i].Position=new Vector2(13+i%3*3,11+i/3*4);
            aircraft[i].PassUntil=sim.Time+10;
        }
        camera.Zoom=2.5f;camera.Offset=Vector2.Zero;camera.Offset=battleCenter-Project(new(16,13));
        for(int turn=0;turn<4;turn++)
        {await Heading(turn*Mathf.Pi/2);await capture($"strike-air-heading-{turn}");}
        foreach(var transport in aircraft.Where(u=>u.Kind==Kind.Lifter))
        {
            var troops=Enumerable.Range(0,4).Select(_=>sim.Spawn(transport.Team,Kind.Infantry,transport.Position)).ToArray();
            if(!sim.LoadTransport(transport.Team,transport,troops,out var reason))
                throw new Exception("Loaded transport render setup failed: "+reason);
        }
        for(int turn=0;turn<4;turn++)
        {await Heading(turn*Mathf.Pi/2);await capture($"strike-air-loaded-{turn}");}
        // Isolated support/defense sheet keeps both teams visible in small windows.
        sim.MutableUnits.RemoveAll(u=>u.Kind!=Kind.Base);actors.Clear();
        var reviewKinds=new[]{Kind.Infantry,Kind.Rocket,Kind.Turret,Kind.Sentinel,Kind.PhotonArray,Kind.Aegis};
        for(int team=0;team<2;team++)for(int role=0;role<reviewKinds.Length;role++)
        {
            var actor=sim.Spawn(team,reviewKinds[role],new Vector2(12+role*2,9+team*4));
            actors.Add(actor);
        }
        camera.Zoom=1.8f;camera.Offset=Vector2.Zero;camera.Offset=battleCenter-Project(new(17,11));
        for(int turn=0;turn<4;turn++)
        {await Heading(turn*Mathf.Pi/2);await capture($"infantry-defense-heading-{turn}");}
        sim=new Simulation(3,expandedMap:true){ComputerEnabled=false};
        sim.MutableUnits.RemoveAll(u=>!u.Building);selected.Clear();
        var airKinds=new[]{Kind.Wisp,Kind.Hornet,Kind.Kestrel,Kind.Skyhammer,Kind.Marauder,Kind.Lifter};
        var formation=Enumerable.Range(0,64).Select(i=>sim.Spawn(0,airKinds[i%6],new Vector2(35+i%8*1.25f,20+i/8*1.25f))).ToArray();
        var slots=sim.FormationSlots(formation,new Vector2(48,30));
        foreach(var actor in formation)sim.Order(actor,"move",-1,slots[actor.Id],"Player formation review",true);
        for(int tick=0;tick<1200;tick++)sim.Tick(1f/30);
        if(formation.Any(u=>u.Path.Count>0||u.Position.DistanceTo(slots[u.Id])>=.35f))
            throw new Exception("Native formation review did not arrive through actual movement");
        foreach(var actor in formation)selected.Add(actor.Id);
        foreach(float zoom in new[]{1f,1.8f})
        {
            camera.Zoom=zoom;camera.Offset=Vector2.Zero;camera.Offset=battleCenter-Project(new(48,30));
            await capture($"air-formation-{zoom:F1}");
        }
        GD.Print("AIR_FORMATION_RENDER_OK 64 aircraft, six roles, actual formation movement, selected at two zooms");
        GD.Print($"ROTATION_RENDER_OK roles={roster.Length} teams=2 headings=360 criticalViews={critical}; actual rendered coverage, check engine log for errors");
    }
}
