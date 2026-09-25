// EffectsAudit.cs — 构造并截图检查战斗特效。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：SaveEffectShot、EffectShot、AuditEffects。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;
namespace SignalFront;
// `--effects-audit` renders every area and superweapon effect through the real drawing code and saves one
// capture per state, so an art change is judged on pixels instead of prose. It is a visual harness, not a rule
// gate: the rule suites own behaviour, this one owns what the player sees. Run it in a window with
// `--capture-dir=<dir>`; the states are deterministic, so two runs over one tree produce the same frames.
//
// Every fixture is built at the map centre on cleared ground, with the same prop cluster, so captures from
// two different trees can be laid side by side and compared without the terrain moving underneath them.
public partial class Main
{
    private void SaveEffectShot(Image image,string name)
    {
        var outputArg=OS.GetCmdlineUserArgs().FirstOrDefault(arg=>arg.StartsWith("--capture-dir=",StringComparison.Ordinal));
        var directory=outputArg==null?ProjectSettings.GlobalizePath("res://.build-cache"):System.IO.Path.GetFullPath(outputArg["--capture-dir=".Length..]);
        System.IO.Directory.CreateDirectory(directory);
        var path=System.IO.Path.Combine(directory,name+".png");
        if(image.SavePng(path)!=Error.Ok)throw new Exception($"Could not save effect capture {name}");
        GD.Print($"EFFECT_FRAME {name} {image.GetSize()}");
    }
    private async Task<Image> EffectShot()
    {
        // The window has to be focused for the compositor to keep producing frames: an occluded window never
        // reaches FramePostDraw, and the capture would wait forever rather than fail.
        for(int settle=0;settle<3;settle++)
        {
            QueueRedraw();
            GetWindow().GrabFocus();
            await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
        }
        var image=GetViewport().GetTexture().GetImage();
        if(image==null||image.IsEmpty())throw new Exception("Renderer returned no effect image");
        return image;
    }
    private async Task AuditEffects()
    {
        try
        {
            SetProcess(false);pauseWhenUnfocused=false;paused=true;terrainComparisonCapture=true;spectatorOwner=-1;metrics.measureDrawSubmission=true;
            models.Clear();AddModelChoice(RulesOnlyModel);models.Select(0);UpdateMenuAiControls();
            StartMatch();
            await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            if(!running||sim==null)throw new Exception("The effects audit could not start a match");
            sim.ComputerEnabled=false;
            // A clean, uniform stage: no rock or water so the ground never competes with the effect, and one fixed
            // centre for every capture.
            sim.Rocks.Clear();sim.Water.Clear();
            var centre=new Vector2(MathF.Floor(sim.Width*.5f),MathF.Floor(sim.Height*.5f));
            // Same order as ResetBattleCamera: Project already contains the current offset, so it is cleared
            // first and the new one is derived from the unshifted projection.
            camera.Zoom=1.7f;camera.Offset=Vector2.Zero;camera.Offset=battleCenter-Project(centre);ClampBattleCamera();
            var shots=new System.Collections.Generic.List<string>();
            void Advance(float seconds){int ticks=Math.Max(1,(int)MathF.Round(seconds*30f));for(int i=0;i<ticks;i++)sim.Tick(1f/30);}
            // Rebuild the prop cluster and refill every charge, so each shot starts from the same world. Only the
            // caster a shot needs is spawned: four superweapons at once would out-draw the base's power and every
            // cast would be refused for low power.
            void Stage(params Kind[] casters)
            {
                sim.Storms.Clear();sim.Shells.Clear();sim.Supports.Clear();sim.Fields.Clear();sim.ChronoShifts.Clear();
                sim.Blasts.Clear();sim.Radiation.Clear();sim.Destructions.Clear();sim.BattleScars.Clear();sim.Shots.Clear();
                sim.MutableUnits.RemoveAll(u=>u.Kind!=Kind.Base);
                sim.Teams[0].Credits=20000;sim.Teams[0].SupportReadyAt=0;
                sim.Teams[0].StormCharge=Simulation.StormChargeSeconds;sim.Teams[0].StormChargedAt=sim.Time;
                sim.Teams[0].NukeCharge=Simulation.NukeChargeSeconds;sim.Teams[0].NukeChargedAt=sim.Time;
                sim.Teams[0].ChronoCharge=Simulation.ChronoChargeSeconds;sim.Teams[0].ChronoChargedAt=sim.Time;
                sim.Teams[0].FieldCharge=Simulation.FieldChargeSeconds;sim.Teams[0].FieldChargedAt=sim.Time;
                for(int i=0;i<6;i++)sim.Spawn(0,Kind.PowerPlant,centre+new Vector2(-17+i*2.4f,8));
                sim.Spawn(0,Kind.Factory,centre+new Vector2(-10,9));
                foreach(var kind in casters)
                {
                    var at=kind switch
                    {
                        Kind.StormConduit=>new Vector2(-11,-7),Kind.MissileSilo=>new Vector2(-14,-3),
                        Kind.ChronoChamber=>new Vector2(-14,2),Kind.FieldEmitter=>new Vector2(-14,5),
                        Kind.SignalSpire=>new Vector2(-11,-11),_=>new Vector2(-9,-9)
                    };
                    var caster=sim.Spawn(0,kind,centre+at);
                    if(kind==Kind.SignalSpire)caster.SignalCharge=Simulation.SignalChargeSeconds;
                }
                // Inside its own six-tile air vision, so the marked centre is a legal, visible target.
                sim.Spawn(0,Kind.Wisp,centre+new Vector2(0,-3.5f));
                for(int i=0;i<6;i++)sim.Spawn(1,Kind.Infantry,centre+new Vector2(i%3-1.1f,i/3-.6f));
                sim.Spawn(1,Kind.Tank,centre+new Vector2(-1.9f,1.5f));
                sim.Spawn(1,Kind.Tank,centre+new Vector2(1.9f,1.5f));
                sim.Spawn(1,Kind.PowerPlant,centre+new Vector2(0,2.8f));
                sim.Spawn(1,Kind.Refinery,centre+new Vector2(0,-3f));
                sim.RefreshVision();
            }
            // A clean arena for weapon fire: two units facing each other and nothing else, so a tracer is the
            // only thing on the ground under review.
            // The arena is offset from the map centre: the centre of these maps is the relay, and a duel fought
            // on top of a neutral structure is not a clean look at a weapon.
            var arena=centre+new Vector2(0,6);
            void Duel(Kind attacker,Kind target,float gap)
            {
                sim.Storms.Clear();sim.Shells.Clear();sim.Supports.Clear();sim.Fields.Clear();sim.ChronoShifts.Clear();
                sim.Blasts.Clear();sim.Radiation.Clear();sim.Destructions.Clear();sim.BattleScars.Clear();sim.Shots.Clear();
                sim.MutableUnits.RemoveAll(u=>u.Kind!=Kind.Base);
                // The attacker sits exactly `gap` tiles from the target, so a range check in the fixture is the
                // separation the weapon actually has to reach.
                sim.Spawn(0,attacker,arena-new Vector2(gap,0));
                sim.Spawn(1,target,arena);
                // Vision for the arena: without it the attacker never acquires anything and no shot is fired.
                sim.Spawn(0,Kind.Wisp,arena+new Vector2(0,-3.5f));
                // Power: a full-power building weapon (the photon array) charges at a crawl on base supply alone,
                // so the arrays sit behind the camera where they cannot enter the frame.
                sim.Spawn(0,Kind.PowerPlant,arena+new Vector2(-11,-6));
                sim.Spawn(0,Kind.PowerPlant,arena+new Vector2(-13,-6));
                sim.RefreshVision();
            }
            // Run the duel forward until the attacker has actually fired, then let the shot fly for a couple of
            // ticks so a travelling tracer is caught in the air rather than at the muzzle.
            // `match` exists because not every weapon stamps SourceKind on its shot: the photon array marks its
            // beam with Photon instead, so a duel waits on whatever identifies that weapon's own shot.
            async Task FireShot(string name,Kind attacker,Kind target,float gap,float flight=.05f,int maxTicks=150,System.Func<Shot,bool>? match=null)
            {
                Duel(attacker,target,gap);
                match??=(s=>s.SourceKind==attacker);
                bool fired=false;
                for(int i=0;i<maxTicks;i++)
                {
                    sim.Tick(1f/30);
                    if(sim.Shots.Any(match)){fired=true;break;}
                }
                // A duel that never fires would otherwise capture a stale frame and look like a missing effect.
                if(!fired)throw new Exception($"The {attacker} duel never fired at {gap} tiles");
                Advance(flight);await Shot(name);
                // And the mark it leaves: the hit is the part a player judges the weapon by.
                Advance(.09f);
                if(sim.Shots.Any(match))await Shot(name+"-hit");
            }
            // Delayed ordnance lives in Shells with its own flight time, so it is caught in flight instead.
            async Task FireShell(string name,Kind attacker,Kind target,float gap,System.Func<bool> inFlight,float flight,int maxTicks=400)
            {
                Duel(attacker,target,gap);
                bool fired=false;
                for(int i=0;i<maxTicks;i++)
                {
                    sim.Tick(1f/30);
                    if(inFlight()){fired=true;break;}
                }
                if(!fired)throw new Exception($"The {attacker} never launched at {gap} tiles");
                Advance(flight);
                await Shot(name);
            }
            async Task Shot(string name)
            {
                var frame=await EffectShot();
                SaveEffectShot(frame,name);
                // The draw callback cost of the frame that was just captured, so an art pass carries its own
                // performance evidence instead of only a picture.
                GD.Print($"EFFECT_COST {name} at {sim.Time:0.00}s drawMs={LastDrawMilliseconds:0.000} shots={sim.Shots.Count} shells={sim.Shells.Count}");
                shots.Add(name);
            }
            // 1. Lightning storm: telegraph, then the strikes as they walk around the marker.
            Stage(Kind.StormConduit);
            if(!sim.CastStorm(0,centre,out string stormMessage))throw new Exception($"The storm was refused: {stormMessage}");
            Advance(1.6f);await Shot("storm-telegraph");
            Advance(1.6f);await Shot("storm-strike-1");
            Advance(1.5f);await Shot("storm-strike-2");
            Advance(3.0f);await Shot("storm-strike-late");
            // 2. Warhead: the countdown ring in flight, the blast, the radiation it leaves behind.
            Stage(Kind.MissileSilo);
            if(!sim.CastWarhead(0,centre,out string warheadMessage))throw new Exception($"The warhead was refused: {warheadMessage}");
            Advance(4f);await Shot("warhead-inbound");
            Advance(4.2f);await Shot("warhead-blast");
            Advance(2.5f);await Shot("warhead-radiation");
            // 3. Aegis field: the dome that makes everything inside it immune.
            Stage(Kind.FieldEmitter);
            if(!sim.CastField(0,centre,out string fieldMessage))throw new Exception($"The field was refused: {fieldMessage}");
            Advance(.4f);await Shot("field-rise");
            Advance(1.2f);await Shot("field-dome");
            // 4. Chrono shift: the marked arrival and the units that will move.
            Stage(Kind.ChronoChamber);
            // The shift moves the owner's own ground units, so the fixture needs some inside its range.
            for(int i=0;i<4;i++)sim.Spawn(0,Kind.Tank,centre+new Vector2(-6.5f+i*1.4f,-6));
            sim.RefreshVision();
            if(!sim.CastChrono(0,centre,out string chronoMessage))throw new Exception($"The chrono shift was refused: {chronoMessage}");
            Advance(1f);await Shot("chrono-mark");
            // The shift resolves on its own clock and leaves the list, so the arrival has to be captured just
            // before it lands rather than after: an empty frame would look like a missing effect.
            Advance(.9f);await Shot("chrono-arrival");
            // 5. Signal storm: the warning ring and the suppression field it leaves.
            Stage(Kind.SignalSpire);
            if(!sim.CastSignalStorm(0,centre,out string signalMessage))throw new Exception($"The signal storm was refused: {signalMessage}");
            Advance(1.2f);await Shot("signal-warning");
            Advance(2.6f);await Shot("signal-suppression");
            // 6. Support strike: the warning and the shells arriving.
            Stage(Kind.Factory);
            if(!sim.CastSupport(0,centre,out string supportMessage))throw new Exception($"Support was refused: {supportMessage}");
            Advance(1.2f);await Shot("support-warning");
            Advance(2.0f);await Shot("support-impact");
            // 7. The shared vocabulary the effects have to agree with: destruction, scorch and blackout.
            Stage();
            // Never the command core: killing it ends the match and Tick stops advancing, which would leave
            // every later capture a frozen frame.
            foreach(var victim in sim.Units.Where(u=>u.Team==1&&u.Kind!=Kind.Base).ToArray())sim.ApplyDamage(victim,victim.MaxHp*3);
            Advance(.35f);await Shot("destruction");
            Advance(2.2f);await Shot("scorch");
            Stage();
            var plant=sim.Units.First(u=>u.Team==1&&u.Kind==Kind.PowerPlant);
            plant.DisabledUntil=sim.Time+8;await Shot("blackout");
            // 8. Direct fire, one duel per weapon family: the layer the player watches all match. These are
            // small, fast marks, so the camera moves in for them; the area effects above are framed wider.
            camera.Zoom=2.8f;camera.Offset=Vector2.Zero;camera.Offset=battleCenter-Project(arena);ClampBattleCamera();
            GD.Print($"EFFECT_ARENA screen={Project(arena)} attacker={Project(arena-Vector2.Right*3f)}");
            await FireShot("shot-rifle",Kind.Infantry,Kind.Infantry,2.2f);
            await FireShot("shot-tank",Kind.Tank,Kind.Tank,2.2f);
            await FireShot("shot-rocket",Kind.Rocket,Kind.Tank,2.4f);
            await FireShot("shot-turret",Kind.Turret,Kind.Tank,3.4f);
            await FireShot("shot-strafe",Kind.Hornet,Kind.Tank,2.2f);
            await FireShot("shot-gunship",Kind.Marauder,Kind.Tank,3f);
            await FireShot("shot-interceptor",Kind.Kestrel,Kind.Hornet,3f);
            await FireShot("shot-flak",Kind.Sentinel,Kind.Hornet,4.5f);
            await FireShot("shot-photon",Kind.PhotonArray,Kind.Tank,3.4f,0.05f,600,s=>s.Photon);
            await FireShell("shot-artillery",Kind.Artillery,Kind.Tank,4.5f,()=>sim.Shells.Any(v=>!v.CruiseMissile&&!v.Warhead),.55f);
            await FireShell("shot-cruise",Kind.Atlas,Kind.Tank,8f,()=>sim.Shells.Any(v=>v.CruiseMissile),1.1f);
            // 9. The same fire at the zoom the game is actually played at, which is what decides whether a mark
            // is readable in a real battle rather than only under a magnifying glass. Several weapons fire at
            // once here, so the frame also shows that the families stay distinguishable side by side.
            camera.Zoom=DefaultBattleZoom;camera.Offset=Vector2.Zero;camera.Offset=battleCenter-Project(arena);ClampBattleCamera();
            Duel(Kind.Tank,Kind.Tank,2.6f);
            sim.Spawn(0,Kind.Tank,arena+new Vector2(-3.4f,-1.6f));
            sim.Spawn(0,Kind.Rocket,arena+new Vector2(-4.2f,1.8f));
            sim.Spawn(0,Kind.Marauder,arena+new Vector2(-3.4f,3.2f));
            sim.Spawn(1,Kind.Tank,arena+new Vector2(-1f,1.6f));
            sim.Spawn(1,Kind.Infantry,arena+new Vector2(1.6f,-1.4f));
            sim.Spawn(1,Kind.Sentinel,arena+new Vector2(2.4f,1.2f));
            sim.RefreshVision();
            for(int i=0;i<150&&!sim.Shots.Any(v=>v.SourceKind==Kind.Tank);i++)sim.Tick(1f/30);
            Advance(.12f);
            await Shot("firefight-play-zoom");
            GD.Print($"EFFECTS_AUDIT_OK {shots.Count} captures: {string.Join(", ",shots)}");
            QuitWithAudio();
        }
        catch(Exception e){GD.PrintErr(e);QuitWithAudio(1);}
    }
}
