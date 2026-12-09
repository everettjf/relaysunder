// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
// SuperweaponAudit.cs — 构造超级武器充能、预告和命中场景。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：AuditSuperweapon。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;
namespace SignalFront;
// `--superweapon-audit` plays the lightning storm through the real interface instead of only through the rules:
// the catalog entry and its gate, the sidebar badge as it charges, the button and the targeting click, the
// telegraph frame on screen, the damage and the blackout, the computer calling its own storm, and a save that
// keeps the charge. It ends with SUPERWEAPON_AUDIT_OK or the first thing that disagreed.
public partial class Main
{
    private async Task AuditSuperweapon()
    {
        bool priorFocusPreference=pauseWhenUnfocused;
        try
        {
            // A headless run has no renderer, so waiting for a drawn frame would hang: the pixel-level check of
            // the telegraph belongs to the windowed run (the release sweep), and headless still exercises the
            // drawing code itself because QueueRedraw plus a process frame calls _Draw.
            // The flag is read here, on the main thread and before the first await: a continuation can run on a
            // worker thread, where touching the display server is not safe, and the engine rewrites --headless
            // into a display-driver argument, so both spellings are checked.
            bool headless=OS.GetCmdlineArgs().Any(argument=>argument=="--headless")||DisplayServer.GetName()=="headless";
            async Task DrawFrame()
            {
                if(headless){await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);return;}
                await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            }
            // This fixture tests weapon interaction; focus-pause behavior has its own UI audit.
            // A window-manager focus event may arrive after any awaited frame.
            pauseWhenUnfocused=false;
            models.Clear();AddModelChoice(RulesOnlyModel);models.Select(0);UpdateMenuAiControls();
            StartMatch();
            await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            if(!running||sim==null)throw new Exception("The superweapon audit could not start a match");
            // The audit talks to the rules directly, so the match must not be in the paused "battle suspended"
            // state where the sidebar deliberately refuses every order.
            paused=false;sim.ComputerEnabled=false;
            PauseForLostFocus();
            if(paused)throw new Exception("Focus loss suspended the weapon fixture");

            // 1. Catalog and gate.
            if(!buildButtons.ContainsKey(Kind.StormConduit))
                throw new Exception("The storm conduit is not in the build catalog");
            sim.Teams[0].Credits=8000;
            // Faction ownership: each side owns two of the four superweapons and is refused the other two.
            int Units(Kind kind)=>sim.Units.Count(u=>u.Team==0&&u.Kind==kind);
            var ownFaction=sim.Teams[0].Faction;
            bool bastion=ownFaction==Faction.Bastion;
            string ownGate=sim.BuildRequirement(0,bastion?Kind.StormConduit:Kind.MissileSilo);
            string foreignGate=sim.BuildRequirement(0,bastion?Kind.MissileSilo:Kind.StormConduit);
            if(ownGate=="Bastion technology only."||ownGate=="Veil technology only.")
                throw new Exception($"The {ownFaction} player was refused its own superweapon: {ownGate}");
            if(foreignGate!=(bastion?"Veil technology only.":"Bastion technology only."))
                throw new Exception($"The {ownFaction} player was not refused the other faction's superweapon: {foreignGate}");
            // The gate is proven the way a player meets it: refused, then opened by the building it names.
            string gate=sim.BuildRequirement(0,Kind.StormConduit);
            if(gate!="Requires completed vehicle factory.")
                throw new Exception($"The conduit should require a plant: {gate}");
            // The catalog is faction-specific: the player is shown their own superweapons and not the rival's,
            // because a locked row is not something they can work toward. Asserted per faction, on the rendered
            // catalog, so a regression that lists a building the player can never build fails here.
            var catalogOwnership=new (Faction Faction,Kind Own,Kind Foreign)[]
            {
                (Faction.Bastion,Kind.StormConduit,Kind.MissileSilo),
                (Faction.Veil,Kind.MissileSilo,Kind.StormConduit),
                (Faction.Resonance,Kind.SignalSpire,Kind.ChronoChamber),
            };
            foreach(var (faction,own,foreign) in catalogOwnership)
            {
                sim.Teams[0].Faction=faction;UpdateEconomyUI();
                if(!buildButtons[own].Visible)
                    throw new Exception($"The {faction} catalog hid its own superweapon {own}");
                if(buildButtons[foreign].Visible)
                    throw new Exception($"The {faction} catalog still listed the rival superweapon {foreign}");
            }
            sim.Teams[0].Faction=ownFaction;UpdateEconomyUI();
            // The whole tech chain is walked through the real build path - the factory itself needs a barracks -
            // trying the cells around the core until one is free and inside the build area.
            // Search the actual construction area rather than eight old three-cell
            // offsets: wider building spacing can exhaust that tiny sample.
            int radius=(int)MathF.Ceiling(sim.CoreBuildRadius);
            var sites=(from x in Enumerable.Range(-radius,radius*2+1)
                       from y in Enumerable.Range(-radius,radius*2+1)
                       let site=new Vector2(x,y)
                       where site.LengthSquared()<=radius*radius
                       orderby site.LengthSquared(),x,y
                       select site).ToArray();
            Unit Construct(Kind kind,bool complete=true)
            {
                var requirement=sim.BuildRequirement(0,kind);
                // Faction technology is asserted separately below, so a foreign superweapon is placed directly
                // here: the audit is about what the power does, not about how its building was paid for.
                if(requirement=="Bastion technology only."||requirement=="Veil technology only.")
                {
                    var placed=sim.Spawn(0,kind,sim.Base(0).Position+new Vector2(2+Units(kind),4));
                    placed.Construction=0;placed.Hp=placed.MaxHp;placed.Revision++;
                    return placed;
                }
                if(requirement!=""&&requirement!="Insufficient credits.")
                    throw new Exception($"The audit cannot reach the {kind} stage: {requirement}");
                foreach(var site in sites)
                    if(sim.Build(0,kind,sim.Base(0).Position+site,out _))
                    {
                        // The newest one: the start already owns a power plant, and completing that one again
                        // would leave the new building under construction.
                        var building=sim.Units.Last(u=>u.Team==0&&u.Kind==kind);
                        if(complete){building.Construction=0;building.Hp=building.MaxHp;building.Revision++;}
                        return building;
                    }
                throw new Exception($"The audit could not build {kind} anywhere near the core");
            }
            Construct(Kind.Barracks);Construct(Kind.Factory);
            // The conduit draws 150 power, so the audit also builds the generation a player would need: a storm
            // that never charges because the base is short of power is a valid state, not the one under test.
            for(int i=0;i<3;i++)Construct(Kind.PowerPlant);
            gate=sim.BuildRequirement(0,Kind.StormConduit);
            if(gate!=""&&gate!="Insufficient credits.")
                throw new Exception($"The gate did not open with the factory standing: {gate}");
            var conduit=Construct(Kind.StormConduit,complete:false);
            if(conduit.Construction<=0)throw new Exception("A built conduit should start under construction");
            conduit.Construction=0;conduit.Hp=conduit.MaxHp;
            UpdateEconomyUI();
            await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            if(sim.StormConduit(0)==null)throw new Exception("The built conduit is missing");

            // 2. The badge follows the charge.
            sim.Teams[0].StormCharge=0;UpdateStormButton();
            if(!stormButton.Visible)throw new Exception("The storm badge is hidden while a conduit stands");
            // While charging the badge is a readout, not a button: it reports progress and refuses presses.
            if(!stormButton.Disabled)throw new Exception("The storm badge should not be pressable before the charge completes");
            sim.Teams[0].StormCharge=Simulation.StormChargeSeconds/2;UpdateStormButton();
            if(!stormButton.Text.Contains("charging")||stormButton.Text.Contains("READY"))
                throw new Exception($"The charging badge does not report progress: {stormButton.Text}");
            for(int i=0;i<30;i++)sim.Tick(1f/30);
            sim.Teams[0].StormCharge=Simulation.StormChargeSeconds;UpdateStormButton();
            if(stormButton.Disabled||!stormButton.Text.Contains("READY"))
                throw new Exception($"The charged badge is not ready: {stormButton.Text} disabled={stormButton.Disabled} supply={sim.Supply(0)} demand={sim.Demand(0)} conduit={sim.PoweredStormConduit(0)?.Id} plants={sim.Units.Count(u=>u.Team==0&&u.Kind==Kind.PowerPlant&&u.Ready)}");

            // 3. The button starts targeting and a click on the battlefield calls it.
            // The cluster sits near the player\'s own core so the audit can click it on screen: the storm is
            // aimed by hand, and a target outside the viewport is a different (also valid) situation.
            var target=sim.Base(0).Position+new Vector2(6,0);
            var victim=sim.Spawn(1,Kind.PowerPlant,target);
            var troops=sim.Spawn(1,Kind.Infantry,target+new Vector2(1,0));
            sim.Spawn(1,Kind.Tank,target+new Vector2(-1,1));
            sim.RefreshVision();
            stormButton.EmitSignal(Button.SignalName.Pressed);
            if(!targetingStorm)throw new Exception("The storm button did not start targeting");
            mouse=Project(target);
            if(!ViewerVisible(target))throw new Exception("The audit target is not visible to the player");
            StormInput(new InputEventMouseButton{Pressed=true,ButtonIndex=MouseButton.Left,Position=mouse});
            if(sim.Storms.Count!=1||targetingStorm)
                throw new Exception($"The targeting click did not cast the storm ({sim.Storms.Count} strikes, targeting={targetingStorm})");
            if(!lastEvent.Contains("Storm called"))
                throw new Exception($"The feed did not report the call: {lastEvent}");

            // 4. The telegraph draws a frame before anything lands, and nothing is damaged yet.
            float plantHp=victim.Hp,troopHp=troops.Hp;
            QueueRedraw();UpdateEconomyUI();
            await DrawFrame();
            if(stormButton.Disabled!=true)throw new Exception("The badge should be disabled while the storm is uncharged");
            for(int i=0;i<(int)(Simulation.StormBuildUp*30)-6;i++)sim.Tick(1f/30);
            if(victim.Hp!=plantHp||troops.Hp!=troopHp)throw new Exception("The build-up damaged something before it landed");
            QueueRedraw();
            await DrawFrame();

            // 5. The strike lands: damage, blackout, and it clears itself.
            for(int i=0;i<(int)((Simulation.StormDuration+.4f)*30);i++)sim.Tick(1f/30);
            if(victim.Hp>=plantHp)throw new Exception("The strike did not damage the building inside the radius");
            if(troops.Hp>0)throw new Exception("The strike did not destroy the infantry inside the radius");
            if(victim.DisabledUntil<=sim.Time)throw new Exception("The strike did not knock out power inside the radius");
            if(sim.Storms.Count!=0)throw new Exception("The storm did not end");

            // 6. A save keeps the charge and a strike in flight, and the computer uses its own.
            sim.Teams[0].StormCharge=Simulation.StormChargeSeconds;
            if(!sim.CastStorm(0,target,out _))throw new Exception("The audit could not cast a second storm");
            string fixture=ProjectSettings.GlobalizePath("user://superweapon-fixture.cfg");
            SaveGame.WriteAtomic(fixture,sim.Snapshot());
            var restored=Simulation.Restore(SaveGame.Read(fixture));
            try{System.IO.File.Delete(fixture);}catch(Exception){}
            if(restored.Storms.Count!=1||Math.Abs(restored.StormCharge(0)-sim.StormCharge(0))>.01f)
                throw new Exception("The save did not keep the charge and the strike in flight");
            for(int i=0;i<3;i++)sim.Spawn(1,Kind.PowerPlant,sim.Base(1).Position+new Vector2(3+i,3));
            var aiConduit=sim.Spawn(1,Kind.StormConduit,sim.Base(1).Position+new Vector2(-2,2));aiConduit.Construction=0;
            sim.Teams[1].StormCharge=Simulation.StormChargeSeconds;sim.Teams[1].StormChargedAt=sim.Time-10;
            sim.Spawn(0,Kind.Tank,sim.Base(1).Position+new Vector2(2,0));
            sim.Spawn(0,Kind.Tank,sim.Base(1).Position+new Vector2(2,1));
            sim.Spawn(0,Kind.Tank,sim.Base(1).Position+new Vector2(3,0));
            sim.RefreshVision();
            sim.RefreshVision();
            sim.TickComputerStormForTest();
            // The computer only uses the technology its own faction owns: a Bastion computer calls the storm it
            // charged, a Veil one refuses to touch a Bastion superweapon even with the building handed to it.
            if(sim.Teams[1].Faction==Faction.Bastion)
            {
                if(!sim.Storms.Any(storm=>storm.Team==1))throw new Exception("The computer did not call its charged storm");
            }
            else if(sim.Storms.Any(storm=>storm.Team==1))
                throw new Exception("A Veil computer called a Bastion superweapon");
            UpdateEconomyUI();
            await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);

            // 7. Losing the conduit mid-charge is the counter the plan promises.
            for(int i=0;i<3;i++)sim.Spawn(0,Kind.PowerPlant,sim.Base(0).Position+new Vector2(4+i,4));
            var charged=sim.Spawn(0,Kind.StormConduit,sim.Base(0).Position+new Vector2(2,6));charged.Construction=0;
            sim.TickStormChargeForTest(Simulation.StormChargeSeconds);
            if(!sim.StormReady(0))throw new Exception("A charged conduit did not become ready");
            var doomed=sim.PoweredStormConduit(0)!;
            sim.ApplyDamage(doomed,doomed.MaxHp*2);
            sim.TickStormChargeForTest(1f/30);
            if(sim.StormCharge(0)>5||sim.StormReady(0))
                throw new Exception("Destroying the conduit did not take the charge with it");

            // 7b. The keys: V and N belong to the superweapons, and the guard order keeps G. The storm first
            // shipped on G, which silently took the guard order away from the player, so both are checked here.
            selected.Clear();
            var guardUnit=sim.Units.First(u=>u.Alive&&u.Team==0&&!u.Building&&u.Armed);
            selected.Add(guardUnit.Id);
            mouse=new Vector2(BattleRight*.5f,BattleBottom*.5f);
            _UnhandledInput(new InputEventKey{Keycode=Key.G,Pressed=true});
            if(!lastEvent.Contains("Guarding"))
                throw new Exception($"G no longer issues the guard order: {lastEvent}");
            _UnhandledInput(new InputEventKey{Keycode=Key.V,Pressed=true});
            if(!targetingStorm)throw new Exception("V no longer starts the storm targeting");
            _UnhandledInput(new InputEventKey{Keycode=Key.Escape,Pressed=true});
            if(targetingStorm)throw new Exception("Esc did not cancel the storm targeting");
            _UnhandledInput(new InputEventKey{Keycode=Key.N,Pressed=true});
            if(!targetingWarhead)throw new Exception("N no longer starts the warhead targeting");
            _UnhandledInput(new InputEventKey{Keycode=Key.Escape,Pressed=true});
            if(targetingWarhead)throw new Exception("Esc did not cancel the warhead targeting");
            selected.Clear();

            // 8. The tactical warhead: the second power, whose counter is missile defense rather than a raid.
            // Two superweapons plus the tech chain draw more than the base generates, and a storm or warhead
            // that cannot charge because of a power shortage is a valid state rather than the one under test.
            for(int i=0;i<4;i++)sim.Spawn(0,Kind.PowerPlant,sim.Base(0).Position+new Vector2(6+i,6));
            Construct(Kind.MissileSilo);
            var silo=sim.MissileSilo(0)??throw new Exception("The built missile silo is missing");
            sim.Teams[0].NukeCharge=Simulation.NukeChargeSeconds/2;UpdateWarheadButton();
            if(!warheadButton.Visible)throw new Exception("The warhead badge is hidden while a silo stands");
            if(!warheadButton.Disabled||!warheadButton.Text.Contains("charging"))
                throw new Exception($"The warhead badge should report progress and refuse presses: {warheadButton.Text}");
            sim.Teams[0].NukeCharge=Simulation.NukeChargeSeconds;UpdateWarheadButton();
            if(warheadButton.Disabled||!warheadButton.Text.Contains("READY"))
                throw new Exception($"The charged warhead badge is not ready: {warheadButton.Text}");

            // 8a. A defended target: the computer's own team defends, and the missile is shot down.
            // The defended point is near the player's own core so the audit can click it on screen; the
            // defending Aegis belongs to the other team, which is what makes it an interception.
            var defended=sim.Base(0).Position+new Vector2(-6,4);
            var defender=sim.Spawn(1,Kind.Tank,defended);
            for(int i=0;i<3;i++)sim.Spawn(1,Kind.PowerPlant,defended+new Vector2(3+i,3));
            var interceptor=sim.Spawn(1,Kind.Aegis,defended+new Vector2(1,1));interceptor.Construction=0;
            sim.RefreshVision();
            warheadButton.EmitSignal(Button.SignalName.Pressed);
            if(!targetingWarhead)throw new Exception("The warhead button did not start targeting");
            mouse=Project(defended);
            WarheadInput(new InputEventMouseButton{Pressed=true,ButtonIndex=MouseButton.Left,Position=mouse});
            if(!sim.Shells.Any(shell=>shell.Warhead)||targetingWarhead)
                throw new Exception("The targeting click did not launch the warhead");
            if(!lastEvent.Contains("Warhead launched"))
                throw new Exception($"The feed did not report the launch: {lastEvent}");
            bool engaged=false;
            for(int i=0;i<(int)((Simulation.NukeFlightSeconds+.5f)*30);i++)
            {sim.Tick(1f/30);if(sim.Interceptions.Count>0)engaged=true;}
            if(!engaged)throw new Exception("Missile defense never engaged the warhead");
            if(sim.Radiation.Count!=0)throw new Exception("An intercepted warhead still left radiation");
            if(defender.Hp<=0)throw new Exception("An intercepted warhead still destroyed the target");

            // 8b. An undefended target: the blast, the radiation and the consumed charge.
            var openTarget=sim.Base(0).Position+new Vector2(8,4);
            var victim2=sim.Spawn(1,Kind.Tank,openTarget);
            sim.Teams[0].NukeCharge=Simulation.NukeChargeSeconds;sim.RefreshVision();
            if(!sim.CastWarhead(0,openTarget,out string launchMessage))
                throw new Exception($"The audit could not launch at an open target: {launchMessage}");
            QueueRedraw();UpdateEconomyUI();
            await DrawFrame();
            for(int i=0;i<(int)((Simulation.NukeFlightSeconds+.3f)*30);i++)sim.Tick(1f/30);
            if(victim2.Hp>0)throw new Exception("The warhead did not destroy the target in the open");
            if(sim.Radiation.Count!=1)throw new Exception("The blast did not leave a radiation zone");
            if(sim.Blasts.Count==0)throw new Exception("The blast was not recorded for the explosion pass");
            UpdateWarheadButton();
            if(!warheadButton.Disabled)throw new Exception("The warhead badge should be uncharged after firing");

            // 9. Chrono shift and the Aegis field: the last two powers, button and key paths included.
            // Four superweapon buildings plus the tech chain: the base needs real generation for all of them.
            for(int i=0;i<6;i++)sim.Spawn(0,Kind.PowerPlant,sim.Base(0).Position+new Vector2(10+i,6));
            Construct(Kind.ChronoChamber);Construct(Kind.FieldEmitter);
            sim.Teams[0].ChronoCharge=Simulation.ChronoChargeSeconds;sim.Teams[0].FieldCharge=Simulation.FieldChargeSeconds;
            for(int i=0;i<4;i++)sim.Spawn(0,Kind.Infantry,sim.Base(0).Position+new Vector2(1+i,1));
            UpdateChronoFieldButtons();
            if(!chronoButton.Visible||!fieldButton.Visible)
                throw new Exception("The chrono and field badges are hidden while their buildings stand");
            if(chronoButton.Disabled||fieldButton.Disabled)
                throw new Exception("The charged chrono and field badges should be pressable");
            var shiftTarget=sim.Base(0).Position+new Vector2(6,6);
            sim.RefreshVision();
            _UnhandledInput(new InputEventKey{Keycode=Key.T,Pressed=true});
            if(!targetingChrono)throw new Exception("T did not start the chrono targeting");
            mouse=Project(shiftTarget);
            ChronoFieldInput(new InputEventMouseButton{Pressed=true,ButtonIndex=MouseButton.Left,Position=mouse});
            if(sim.ChronoShifts.Count!=1||targetingChrono)
                throw new Exception($"The chrono click did not shift ({sim.ChronoShifts.Count} shifts, targeting={targetingChrono})");
            QueueRedraw();await DrawFrame();
            for(int i=0;i<(int)((Simulation.ChronoBuildUp+.2f)*30);i++)sim.Tick(1f/30);
            // The arrival is reported in the event notice, while the feed keeps the call itself.
            if(!sim.Notice.Contains("Chrono shift complete"))
                throw new Exception($"The notice did not report the arrival: {sim.Notice}");
            var domeTarget=sim.Base(0).Position+new Vector2(-5,-4);
            var guarded=sim.Spawn(0,Kind.Tank,domeTarget);
            // The ticks that carried the chrono build-up also let the engine adopt the new emitter, which resets
            // its charge once; the fixture charges it again here rather than pretending the reset did not happen.
            sim.Teams[0].FieldCharge=Simulation.FieldChargeSeconds;
            sim.RefreshVision();
            fieldButton.EmitSignal(Button.SignalName.Pressed);
            if(!targetingField)throw new Exception("The field button did not start targeting");
            mouse=Project(domeTarget);
            ChronoFieldInput(new InputEventMouseButton{Pressed=true,ButtonIndex=MouseButton.Left,Position=mouse});
            if(sim.Fields.Count!=1)throw new Exception($"The field click did not raise the dome: {lastEvent} targeting={targetingField} terrain={sim.Terrain(Simulation.Cell(domeTarget))} visible={ViewerVisible(domeTarget)}");
            sim.ApplyDamage(guarded,300);
            if(guarded.Hp!=guarded.MaxHp)throw new Exception("The dome did not absorb the damage");
            QueueRedraw();await DrawFrame();

            GD.Print($"SUPERWEAPON_AUDIT_DETAILS storm={Simulation.StormChargeSeconds}s/{Simulation.StormRadius}t/{Simulation.StormUnitDamage}d warhead={Simulation.NukeChargeSeconds}s/{Simulation.NukeFlightSeconds}s flight/{Simulation.NukeRadius}t/{Simulation.NukeCenterDamage}d radiation={Simulation.RadiationSeconds}s chrono={Simulation.ChronoChargeSeconds}s/{Simulation.ChronoBuildUp}s build-up field={Simulation.FieldChargeSeconds}s/{Simulation.FieldDuration}s dome/{Simulation.FieldRadius}t");
            GD.Print("SUPERWEAPON_AUDIT_OK: all four powers - gates, charge badges, targeting clicks and keys, telegraph frames, storm damage and blackout, warhead flight with missile-defense interception, blast and radiation, chrono arrival, field immunity, save, computer use and every counter");
            running=false;
            QuitWithAudio();
        }
        catch(Exception error){GD.PrintErr(error);QuitWithAudio(1);}
        finally{pauseWhenUnfocused=priorFocusPreference;}
    }
}
