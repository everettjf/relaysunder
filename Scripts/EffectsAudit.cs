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
            SetProcess(false);pauseWhenUnfocused=false;paused=true;terrainComparisonCapture=true;spectatorOwner=-1;measureDrawSubmission=true;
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
            battleZoom=1.7f;battleOffset=Vector2.Zero;battleOffset=battleCenter-Project(centre);ClampBattleCamera();
            var shots=new System.Collections.Generic.List<string>();
            void Advance(float seconds){int ticks=Math.Max(1,(int)MathF.Round(seconds*30f));for(int i=0;i<ticks;i++)sim.Tick(1f/30);}
            // Rebuild the prop cluster and refill every charge, so each shot starts from the same world. Only the
            // caster a shot needs is spawned: four superweapons at once would out-draw the base's power and every
            // cast would be refused for low power.
            void Stage(params Kind[] casters)
            {
                sim.Storms.Clear();sim.Shells.Clear();sim.Supports.Clear();sim.Fields.Clear();sim.ChronoShifts.Clear();
                sim.Blasts.Clear();sim.Radiation.Clear();sim.Destructions.Clear();sim.BattleScars.Clear();sim.Shots.Clear();
                sim.Units.RemoveAll(u=>u.Kind!=Kind.Base);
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
            async Task Shot(string name)
            {
                var frame=await EffectShot();
                SaveEffectShot(frame,name);
                // The draw callback cost of the frame that was just captured, so an art pass carries its own
                // performance evidence instead of only a picture.
                GD.Print($"EFFECT_COST {name} at {sim.Time:0.00}s drawMs={LastDrawMilliseconds:0.000}");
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
            foreach(var victim in sim.Units.Where(u=>u.Team==1).ToArray())sim.ApplyDamage(victim,victim.MaxHp*3);
            Advance(.35f);await Shot("destruction");
            Advance(2.2f);await Shot("scorch");
            Stage();
            var plant=sim.Units.First(u=>u.Team==1&&u.Kind==Kind.PowerPlant);
            plant.DisabledUntil=sim.Time+8;await Shot("blackout");
            GD.Print($"EFFECTS_AUDIT_OK {shots.Count} captures: {string.Join(", ",shots)}");
            QuitWithAudio();
        }
        catch(Exception e){GD.PrintErr(e);QuitWithAudio(1);}
    }
}
