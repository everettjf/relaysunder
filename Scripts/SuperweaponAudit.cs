// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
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
            models.Clear();models.AddItem(RulesOnlyModel);models.Select(0);UpdateMenuAiControls();
            StartMatch();
            await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            if(!running||sim==null)throw new Exception("The superweapon audit could not start a match");
            // The audit talks to the rules directly, so the match must not be in the paused "battle suspended"
            // state where the sidebar deliberately refuses every order.
            paused=false;sim.ComputerEnabled=false;

            // 1. Catalog and gate.
            if(!buildButtons.ContainsKey(Kind.StormConduit))
                throw new Exception("The storm conduit is not in the build catalog");
            sim.Teams[0].Credits=8000;
            // The gate is proven the way a player meets it: refused, then opened by the building it names.
            string gate=sim.BuildRequirement(0,Kind.StormConduit);
            if(gate!="Requires completed vehicle factory.")
                throw new Exception($"The conduit should require a plant: {gate}");
            // The whole tech chain is walked through the real build path - the factory itself needs a barracks -
            // trying the cells around the core until one is free and inside the build area.
            var sites=new[]{new Vector2(3,0),new Vector2(3,3),new Vector2(0,3),new Vector2(-3,0),
                new Vector2(-3,3),new Vector2(3,-3),new Vector2(0,-3),new Vector2(-3,-3)};
            Unit Construct(Kind kind,bool complete=true)
            {
                var requirement=sim.BuildRequirement(0,kind);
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
            if(!sim.IsVisible(0,target))throw new Exception("The audit target is not visible to the player");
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
            if(!sim.Storms.Any(storm=>storm.Team==1))throw new Exception("The computer did not call its charged storm");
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

            GD.Print($"SUPERWEAPON_AUDIT_DETAILS chargeSeconds={Simulation.StormChargeSeconds} radius={Simulation.StormRadius} unitDamage={Simulation.StormUnitDamage} buildingDamage={Simulation.StormBuildingDamage} blackout={Simulation.StormBlackout} buildUp={Simulation.StormBuildUp} duration={Simulation.StormDuration}");
            GD.Print("SUPERWEAPON_AUDIT_OK: gate, charge badge, targeting click, telegraph frame, damage, blackout, save, computer use and the counter");
            running=false;
            QuitWithAudio();
        }
        catch(Exception error){GD.PrintErr(error);QuitWithAudio(1);}
    }
}
