// SPDX-License-Identifier: GPL-3.0-or-later (see LICENSE)
// StrikeAirAudit.cs — 检查攻击机攻击航线与可见表现。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：AuditStrikeAir。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;
namespace SignalFront;
// `--strike-air-audit` flies the two new aircraft through the real interface: the tech gates, the recruit
// catalog, a bomb pass that leaves the target behind, a gunship that keeps firing, the air defenses that
// counter both, and a drawn frame of each so the art path runs too.
public partial class Main
{
    private async Task AuditStrikeAir()
    {
        // Saved outside the try so the finally block can put the player-facing default back.
        bool previousFocusPause=pauseWhenUnfocused;
        try
        {
            bool headless=OS.GetCmdlineArgs().Any(argument=>argument=="--headless")||DisplayServer.GetName()=="headless";
            async Task DrawFrame()
            {
                if(headless){await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);return;}
                await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            }
            models.Clear();AddModelChoice(RulesOnlyModel);models.Select(0);UpdateMenuAiControls();
            StartMatch();
            await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            if(!running||sim==null)throw new Exception("The strike air audit could not start a match");
            // This audit drives real right-clicks, so a lost window focus must not pause the match under it:
            // losing focus suspends combat, the load step then finds a suspended world, and the gate fails
            // intermittently with no engine error. Every other input-driving render audit disables the same
            // pause; this one was missing it. The player-facing default is restored in the finally block.
            pauseWhenUnfocused=false;
            paused=false;sim.ComputerEnabled=false;sim.Teams[0].Credits=9000;

            // 1. The catalog and the second tech gate. The buildings are placed directly so the audit is about
            // the aircraft rather than about construction; the gate itself is exercised through the real
            // recruitment requirement.
            if(!buildButtons.ContainsKey(Kind.DroneBay))throw new Exception("The drone bay is missing from the catalog");
            Unit Place(Kind kind,Vector2 offset,string name)
            {
                var existing=sim.Units.FirstOrDefault(u=>u.Team==0&&u.Kind==kind);
                if(existing!=null)return existing;
                var built=sim.Spawn(0,kind,sim.Base(0).Position+offset);built.Construction=0;built.Hp=built.MaxHp;built.Revision++;
                if(!built.Ready)throw new Exception($"The audit could not place the {name}");
                return built;
            }
            var bay=Place(Kind.DroneBay,new Vector2(3,2),"drone bay");
            Place(Kind.Refinery,new Vector2(-4,2),"refinery");
            Place(Kind.Barracks,new Vector2(3,6),"barracks");
            // Generation for the two aircraft and the buildings around them.
            for(int i=0;i<4;i++)Place(Kind.PowerPlant,new Vector2(-6-i*2,-2),"power plant");
            sim.RefreshVision();
            string fighterGate=sim.RecruitmentRequirement(0,Kind.Skyhammer,bay.Id);
            if(fighterGate!="Requires completed vehicle factory.")
                throw new Exception($"The fighter should need a factory: {fighterGate}");
            if(sim.RecruitmentRequirement(0,Kind.Marauder,bay.Id)!="")
                throw new Exception("Barracks plus drone bay should be enough for the gunship");
            Place(Kind.Factory,new Vector2(7,2),"factory");
            if(sim.RecruitmentRequirement(0,Kind.Skyhammer,bay.Id)!="")
                throw new Exception("The fighter gate did not open with a factory standing");
            UpdateEconomyUI();
            if(!trainButtons.ContainsKey(Kind.Skyhammer)||!trainButtons.ContainsKey(Kind.Marauder))
                throw new Exception("The strike aircraft are missing from the recruit catalog");

            // 2. A pass: the fighter releases and then leaves the target behind.
            var fighter=sim.Spawn(0,Kind.Skyhammer,sim.Base(0).Position+new Vector2(-8,0));fighter.Construction=0;
            var victim=sim.Spawn(1,Kind.Tank,sim.Base(0).Position+new Vector2(-3,0));victim.Construction=0;
            sim.RefreshVision();
            sim.Order(fighter,"attack",victim.Id,victim.Position,"Audit attack",true);
            // The release is read from the fighter itself: base defenses may chip the tank independently.
            bool released=false;
            for(int tick=0;tick<900&&!released;tick++)
            {
                sim.Tick(1f/30);
                released=fighter.Cooldown>0||sim.Shots.Any(shot=>shot.SourceKind==Kind.Skyhammer);
            }
            if(!released)throw new Exception("The fighter never released its bomb on the run");
            if(fighter.PassUntil<=sim.Time)throw new Exception("The release did not start a pass");
            var heading=fighter.PassHeading;
            float distanceAtRelease=fighter.Position.DistanceTo(victim.Position);
            // The run lasts long enough to carry the fighter past its target before the next one begins.
            for(int tick=0;tick<60;tick++)sim.Tick(1f/30);
            float distanceAfter=fighter.Position.DistanceTo(victim.Position);
            // A pass ends on the far side of what it bombed: a hover would still be short of it.
            if((fighter.Position-victim.Position).Dot(heading)<=0)
                throw new Exception($"The fighter did not fly through on its pass (at {distanceAtRelease:F1} tiles, ended {distanceAfter:F1} on the near side)");
            QueueRedraw();await DrawFrame();

            // 3. A gunship: sustained fire with no minimum range, and it cannot answer air defenses.
            var gunship=sim.Spawn(0,Kind.Marauder,sim.Base(0).Position+new Vector2(-8,6));gunship.Construction=0;
            var target=sim.Spawn(1,Kind.Tank,sim.Base(0).Position+new Vector2(-4,6));target.Construction=0;
            sim.RefreshVision();
            sim.Order(gunship,"attack",target.Id,target.Position,"Audit attack",true);
            int bursts=0;float previous=target.Hp;
            for(int tick=0;tick<300;tick++)
            {
                sim.Tick(1f/30);
                if(target.Hp<previous){bursts++;previous=target.Hp;}
            }
            if(bursts<4)throw new Exception($"The gunship fired only {bursts} bursts; it should sustain fire");
            // The counterplay is checked with the aircraft parked in front of the array: a pass would simply
            // leave its envelope before it could fire.
            var exposedFighter=sim.Spawn(0,Kind.Skyhammer,sim.Base(0).Position+new Vector2(-6,2));exposedFighter.Construction=0;
            var exposedGunship=sim.Spawn(0,Kind.Marauder,sim.Base(0).Position+new Vector2(-6,4));exposedGunship.Construction=0;
            var sentinel=sim.Spawn(1,Kind.Sentinel,sim.Base(0).Position+new Vector2(-6,7));sentinel.Construction=0;
            sim.RefreshVision();
            float fighterHp=exposedFighter.Hp,gunshipHp=exposedGunship.Hp;
            for(int tick=0;tick<240;tick++)sim.Tick(1f/30);
            if(exposedFighter.Hp>=fighterHp&&exposedGunship.Hp>=gunshipHp)
                throw new Exception($"A Sentinel array did not engage the strike aircraft (fighter {exposedFighter.Hp:F0}/{fighterHp:F0}, gunship {exposedGunship.Hp:F0}/{gunshipHp:F0}, range {sentinel.Range:F1})");
            // What neither aircraft can do is fight back against the interceptors that hunt them, which is the
            // whole shape of the role. A Sentinel array sits on the ground, so it is fair game.
            var interceptor=sim.Spawn(1,Kind.Kestrel,sim.Base(0).Position+new Vector2(-6,9));interceptor.Construction=0;
            if(Combat.CanTarget(exposedFighter,interceptor)||Combat.CanTarget(exposedGunship,interceptor))
                throw new Exception("A strike aircraft can attack an interceptor");
            QueueRedraw();await DrawFrame();

            // 6. The lifter: load through the real right-click path, carry troops out of the world, unload.
            var lifter=sim.Spawn(0,Kind.Lifter,sim.Base(0).Position+new Vector2(-8,10));lifter.Construction=0;
            var riders=new Unit[5];
            for(int i=0;i<riders.Length;i++)riders[i]=sim.Spawn(0,Kind.Infantry,sim.Base(0).Position+new Vector2(-8+i%3,11+i/3));
            sim.RefreshVision();
            selected.Clear();selected.Add(lifter.Id);selected.Add(riders[0].Id);selected.Add(riders[1].Id);
            UpdateTransportButton();
            if(!transportButton.Visible)throw new Exception("The unload button is hidden while a lifter is selected");
            if(!transportButton.Disabled)throw new Exception("An empty lifter should not offer to unload");
            if(!TryLoadOnto(lifter))throw new Exception("Right-clicking the lifter did not load the selected troops");
            if(lifter.Passengers.Count!=2)throw new Exception($"The lifter took {lifter.Passengers.Count} of the 2 selected troops");
            // Only this section's riders are counted: the earlier sections left infantry of their own on the map.
            int Standing()=>riders.Count(r=>sim.Units.Contains(r));
            if(Standing()!=riders.Length-2)
                throw new Exception($"Boarded troops are still standing in the world ({Standing()} of {riders.Length} left)");
            selected.Clear();selected.Add(lifter.Id);UpdateTransportButton();
            if(transportButton.Disabled||!transportButton.Text.Contains("2/"))
                throw new Exception($"The unload button does not report the cargo: {transportButton.Text}");
            QueueRedraw();await DrawFrame();
            _UnhandledInput(new InputEventKey{Keycode=Key.U,Pressed=true});
            if(lifter.Passengers.Count!=0)throw new Exception("U did not unload the lifter");
            if(Standing()!=riders.Length)
                throw new Exception($"Unloading did not return the passengers to the world ({Standing()} of {riders.Length})");
            // A full lifter: four is the capacity, and the fifth waits.
            selected.Clear();foreach(var rider in riders.Where(r=>sim.Units.Contains(r)))selected.Add(rider.Id);
            if(!TryLoadOnto(lifter))throw new Exception("The lifter refused a second load");
            if(lifter.Passengers.Count!=Simulation.LifterCapacity)
                throw new Exception($"The lifter carried {lifter.Passengers.Count} instead of {Simulation.LifterCapacity}");
            UpdateTransportButton();
            paused=true;transportButton.EmitSignal(BaseButton.SignalName.Pressed);
            if(lifter.Passengers.Count!=Simulation.LifterCapacity)throw new Exception("Paused unload button changed cargo");
            paused=false;transportButton.EmitSignal(BaseButton.SignalName.Pressed);
            if(lifter.Passengers.Count!=0||Standing()!=riders.Length)throw new Exception("Unload button did not return every passenger");
            selected.Clear();foreach(var rider in riders.Where(r=>sim.Units.Contains(r)))selected.Add(rider.Id);
            if(!TryLoadOnto(lifter))throw new Exception("Cannot reload after button unloading");
            QueueRedraw();await DrawFrame();

            GD.Print($"STRIKE_AIR_AUDIT_DETAILS skyhammer={fighter.Speed:F2} speed/{Combat.Reload(Kind.Skyhammer):F0}s reload/{fighter.MinRange:F1}t min marauder={gunship.Speed:F2} speed/{Combat.Reload(Kind.Marauder):F2}s burst/{gunship.MaxHp:F0}hp pass={distanceAtRelease:F1}t->{distanceAfter:F1}t bursts={bursts}");
            GD.Print($"STRIKE_AIR_AUDIT_DETAILS lifter={Simulation.LifterCapacity} capacity loaded={lifter.Passengers.Count}");
            GD.Print("STRIKE_AIR_AUDIT_OK: gates, catalog, a bomb pass that leaves the target behind, sustained gunship fire, air-defense counterplay, a lifter loading by right-click and unloading by key, and the drawn art path for all three");
            running=false;
            QuitWithAudio();
        }
        catch(Exception error){GD.PrintErr(error);QuitWithAudio(1);}
        finally{pauseWhenUnfocused=previousFocusPause;}
    }
}
