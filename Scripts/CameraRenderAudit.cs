using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
namespace SignalFront;
public partial class Main
{
    private bool measureDrawSubmission;
    // Main-thread allocation accounting by phase, enabled by --profile-allocations.
    private bool profileAllocations;
    private long allocProcessSim,allocProcessUi,allocProcessOther,allocDraw,allocFrames;
    private long allocDrawUnits,allocDrawFog;
    private long allocUiAudio,allocUiAlert,allocUiEconomy,allocUiSupport,allocUiAi;
    private long allocEconomyHeader,allocEconomyTrain,allocEconomyBuild,allocEconomyDetails;
    private double drawSubmissionMilliseconds;
    private int drawSubmissionCount;
    private Vector4 drawPhaseMilliseconds;
    private bool profileUnitDrawing;
    private readonly System.Collections.Generic.Dictionary<Kind,(double Milliseconds,int Draws)> unitDrawTotals=new();
    private readonly System.Collections.Generic.Dictionary<Kind,long> unitAllocTotals=new();
    private async Task AuditCameraRendering()
    {
        try
        {
            StartAirControlsFixture();SetProcess(false);pauseWhenUnfocused=false;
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
                sim.Units.RemoveAll(u=>u.Kind!=Kind.Base);sim.Rocks.Clear();selected.Clear();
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
                sim=new Simulation(expandedMap:false){ComputerEnabled=false};sim.Units.RemoveAll(u=>!u.Building);sim.Rocks.Clear();selected.Clear();
                sim.Spawn(1,Kind.PowerPlant,new(13,9));sim.Spawn(1,Kind.Sentinel,new(10,10));
                var spotter=sim.Spawn(0,Kind.Wisp,new(8,5));sim.Order(spotter,"hold",-1,spotter.Position,"Fixture spotter",true);
                var scout=sim.Spawn(0,Kind.Wisp,new(2,10));scout.AiLevel=1;
                sim.Order(scout,"scout",30002,new(15,16),"Fixture patrol");scout.Source="Rules";scout.RepathAt=0;
                sim.RefreshVision();sim.TickHybridAi();selected.Add(scout.Id);
                if(scout.Path.Count<=1)throw new Exception("Scout render fixture did not produce an anti-air detour");
                battleOffset+=battleCenter-Project(new(9,10));
                GD.Print($"SCOUT_ROUTE_RENDER waypoints={scout.Path.Count} destination={scout.Goal}");
                var defense=sim.Units.Single(u=>u.Kind==Kind.Sentinel);
                var originalZoom=battleZoom;
                foreach(float zoom in new[]{.7f,1f,1.6f})
                {
                    battleZoom=zoom;
                    foreach(var local in new[]{new Vector2(0,-48),new Vector2(0,-38),SentinelPoint(-14,0,29),SentinelPoint(13,0,29),new Vector2(0,5)})
                        if(!BattleHit(defense,UnitScreen(defense)+local*zoom))throw new Exception("Sentinel visible architecture is not selectable");
                    if(BattleHit(defense,UnitScreen(defense)+new Vector2(32,-48)*zoom))throw new Exception("Sentinel empty margin steals clicks");
                }
                battleZoom=originalZoom;GD.Print("SENTINEL_PICKING_OK: antenna, sensor, magazines, platform; three zoom levels");
                lastEvent="SCOUT ROUTE FIXTURE: selected Tactical patrol avoids observed air defense. Saving disabled.";
            }
            if(OS.GetCmdlineUserArgs().Contains("--interceptor-render"))
            {
                sim.Units.RemoveAll(u=>u.Kind!=Kind.Base);sim.Rocks.Clear();selected.Clear();
                sim.Spawn(0,Kind.PowerPlant,new(5,11));sim.Spawn(0,Kind.DroneBay,new(7,11));
                var fighter=sim.Spawn(0,Kind.Kestrel,new(9,9));selected.Add(fighter.Id);
                sim.Spawn(1,Kind.Hornet,new(12,9));sim.Spawn(1,Kind.Tank,new(10,12));
                sim.RefreshVision();sim.TickHybridAi();sim.Tick(1f/30);
            }
            bool cruise=OS.GetCmdlineUserArgs().Contains("--cruise-render");
            if(cruise)
            {
                sim.Units.RemoveAll(u=>u.Kind!=Kind.Base);sim.Rocks.Clear();selected.Clear();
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
                sim.Units.RemoveAll(u=>u.Kind!=Kind.Base);sim.Rocks.Clear();selected.Clear();
                sim.Spawn(0,Kind.PowerPlant,new(5,13));sim.Spawn(0,Kind.Factory,new(7,15));
                var protectedBuilding=sim.Spawn(0,Kind.Refinery,new(8,8));var defense=sim.Spawn(0,Kind.Aegis,new(8,10));selected.Add(defense.Id);
                float oldZoom=battleZoom;
                foreach(float zoom in new[]{.7f,1f,1.6f})
                {
                    battleZoom=zoom;
                    foreach(var local in new[]{new Vector2(0,-41),new Vector2(0,-20),new Vector2(17,1)})
                        if(!BattleHit(defense,UnitScreen(defense)+local*zoom))throw new Exception("Aegis visible architecture cannot be selected");
                    if(BattleHit(defense,UnitScreen(defense)+new Vector2(20,-30)*zoom))throw new Exception("Aegis empty side margin consumed a click");
                }
                battleZoom=oldZoom;GD.Print("AEGIS_PICKING_OK crown, column, platform and empty margins at three zooms");
                var launcher=sim.Spawn(1,Kind.Atlas,new(14,8));sim.Spawn(1,Kind.Wisp,new(9,8));
                sim.Order(launcher,"attack",protectedBuilding.Id,protectedBuilding.Position,"Interception render",true);sim.RefreshVision();
                for(int i=0;i<180&&sim.Interceptions.Count==0;i++)sim.Tick(1f/30);
                if(sim.Interceptions.Count!=1||protectedBuilding.Hp!=protectedBuilding.MaxHp)throw new Exception("Point defense render failed to intercept real launch");
                buildTab.Visible=true;trainTab.Visible=false;
            }
            bool naval=OS.GetCmdlineUserArgs().Contains("--naval-render");
            if(naval)
            {
                sim=new Simulation(2,expandedMap:false){ComputerEnabled=false,Time=250};selected.Clear();
                sim.Units.RemoveAll(u=>!u.Building);
                sim.Spawn(0,Kind.PowerPlant,new(4,10));sim.Spawn(0,Kind.Factory,new(4,8));
                var yard=sim.Spawn(0,Kind.Shipyard,new(1,5));
                var ship=sim.Spawn(0,Kind.Tidebreaker,new(9,3));selected.Add(ship.Id);
                sim.Spawn(0,Kind.Tidebreaker,new(6,3));sim.Spawn(0,Kind.Wisp,new(12,5));
                sim.Spawn(1,Kind.Tidebreaker,new(13,3));sim.Spawn(1,Kind.Shipyard,new(21,5));
                sim.RefreshVision();sim.TickHybridAi();sim.Tick(1f/30);
                if(OS.GetCmdlineUserArgs().Contains("--shipyard-render")){selected.Clear();selected.Add(yard.Id);battleOffset+=battleCenter-Project(yard.Position);}
                lastEvent="NAVAL RENDER FIXTURE: coastal combat and recruit list. Saving disabled.";
            }
            bool nativeResolution=OS.GetCmdlineUserArgs().Contains("--native-resolution");
            if(OS.GetCmdlineUserArgs().Contains("--frigate-headings-render"))
            {
                sim=new Simulation(2,expandedMap:false){ComputerEnabled=false};sim.Units.RemoveAll(u=>!u.Building);selected.Clear();
                for(int i=0;i<8;i++)
                {
                    var ship=sim.Spawn(0,Kind.Tidebreaker,new(3+i%4*4,1+i/4*2));
                    ship.Facing=Vector2.Right.Rotated(i*Mathf.Pi/4);
                }
                sim.RefreshVision();battleOffset+=battleCenter-Project(new(9,2));
                lastEvent="NAVAL ART REVIEW / eight headings / saving disabled";
            }
            if(OS.GetCmdlineUserArgs().Contains("--armor-render"))
            {
                sim=new Simulation(expandedMap:false){ComputerEnabled=false};selected.Clear();sim.Rocks.Clear();
                sim.Units.RemoveAll(u=>!u.Building);
                for(int i=0;i<8;i++)
                {
                    var tank=sim.Spawn(i%2,Kind.Tank,new(6+i%4*2,5+i/4*3));
                    tank.Facing=Vector2.Right.Rotated(i*Mathf.Pi/4);
                    if(i==0)selected.Add(tank.Id);
                }
                sim.RefreshVision();battleOffset+=battleCenter-Project(new(9,6));
                lastEvent="ARMOR RENDER FIXTURE: eight headings, both teams. Saving disabled.";
            }
            if(OS.GetCmdlineUserArgs().Contains("--factory-render")||OS.GetCmdlineUserArgs().Contains("--barracks-render")||OS.GetCmdlineUserArgs().Contains("--drone-bay-render"))
            {
                var factionOption=OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith("--building-faction="));
                var artFaction=factionOption==null?Faction.Legacy:Enum.Parse<Faction>(factionOption.Split('=',2)[1]);
                sim=new Simulation(playerFaction:artFaction,enemyFaction:artFaction,expandedMap:false){ComputerEnabled=false};selected.Clear();
                sim.Units.RemoveAll(u=>!u.Building);sim.Rocks.Clear();
                sim.Spawn(0,Kind.PowerPlant,new(5,11));
                sim.Spawn(0,Kind.Refinery,new(7,13));
                var structure=OS.GetCmdlineUserArgs().Contains("--drone-bay-render")?Kind.DroneBay:OS.GetCmdlineUserArgs().Contains("--barracks-render")?Kind.Barracks:Kind.Factory;
                var factory=sim.Spawn(0,structure,new(8,10));selected.Add(factory.Id);
                if(OS.GetCmdlineUserArgs().Contains("--construction-render")){factory.Construction=Content.Get(structure).Seconds*.5f;factory.Hp=factory.MaxHp*.5f;}
                sim.Spawn(1,structure,new(12,8));
                sim.Spawn(0,Kind.Wisp,new(11,11));
                sim.RefreshVision();battleOffset+=battleCenter-Project(factory.Position);
                lastEvent="BUILDING RENDER FIXTURE: production architecture. Saving disabled.";
            }
            bool performance=OS.GetCmdlineUserArgs().Contains("--render-performance");
            bool fullArmies=OS.GetCmdlineUserArgs().Contains("--full-armies");
            bool tempestPerformance=OS.GetCmdlineUserArgs().Contains("--tempest-performance");
            if(performance&&fullArmies)
            {
                bool expandedTheater=OS.GetCmdlineUserArgs().Contains("--expanded-theater");
                sim=SwarmBenchmark.FullArmyFixture(OS.GetCmdlineUserArgs().Contains("--autonomous-scouts"),OS.GetCmdlineUserArgs().Contains("--defense-heavy"),expandedTheater,OS.GetCmdlineUserArgs().Contains("--strike-air-workload"));selected.Clear();
                if(expandedTheater){battleOffset=Vector2.Zero;battleOffset=battleCenter-Project(new(48,27));}
            }
            else if(performance&&!naval)
            {
                sim=SwarmBenchmark.Fixture(64).Sim;selected.Clear();
                foreach(var drone in sim.Units.Where(u=>u.Team==0&&u.Airborne))
                    sim.Order(drone,"move",-1,new Vector2(13,8),"Render benchmark",true);
            }
            if(performance&&tempestPerformance)
            {
                sim=new Simulation(5,Faction.Bastion,Faction.Veil);selected.Clear();
                for(int i=0;i<5400;i++)
                {
                    if(i%90==0)CombinedArmsPlayer.Tick(sim,true);
                    sim.TickHybridAi();sim.Tick(1f/30);
                }
                ResetBattleCamera();
            }
            // macOS may finish the launch fullscreen transition after _Ready.
            await ToSignal(GetTree().CreateTimer(1),SceneTreeTimer.SignalName.Timeout);
            if(nativeResolution)GetWindow().Mode=Window.ModeEnum.Fullscreen;
            else {GetWindow().Mode=Window.ModeEnum.Windowed;GetWindow().Size=new(1280,800);}
            await ToSignal(GetTree().CreateTimer(1),SceneTreeTimer.SignalName.Timeout);
            if(!nativeResolution){GetWindow().Size=new(1280,800);}
            for(int i=0;i<10;i++){QueueRedraw();await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);}
            if(naval||cruise||OS.GetCmdlineUserArgs().Contains("--interceptor-render"))
            {
                buildTab.Visible=false;trainTab.Visible=true;
                await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                var scroll=(ScrollContainer)trainButtons[Kind.Kestrel].GetParent().GetParent();
                scroll.ScrollVertical=10000;
                await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            }
            UpdateEconomyUI();
            static bool Near(Color a,Color b,float tolerance)
                =>Mathf.Abs(a.R-b.R)<tolerance&&Mathf.Abs(a.G-b.G)<tolerance&&Mathf.Abs(a.B-b.B)<tolerance;
            async Task Capture(string name)
            {
                UpdateEconomyUI();
                QueueRedraw();
                await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                if(pointDefense)
                {
                    var buildScroll=(ScrollContainer)buildList.GetParent();buildScroll.ScrollVertical=(int)buildScroll.GetVScrollBar().MaxValue;QueueRedraw();
                }
                if(naval||cruise||OS.GetCmdlineUserArgs().Contains("--interceptor-render"))
                {
                    var recruitScroll=(ScrollContainer)trainButtons[Content.Troops.Last()].GetParent().GetParent();
                    recruitScroll.ScrollVertical=(int)recruitScroll.GetVScrollBar().MaxValue;QueueRedraw();
                }
                await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                if(naval||cruise||OS.GetCmdlineUserArgs().Contains("--interceptor-render"))
                {
                    var last=trainButtons[Content.Troops.Last()];var clip=((Control)last.GetParent().GetParent()).GetGlobalRect();
                    if(!clip.Encloses(last.GetGlobalRect()))throw new Exception("Final recruit row is not fully visible in rendered capture");
                }
                if(pointDefense&&!((Control)buildList.GetParent()).GetGlobalRect().Encloses(buildButtons[Kind.Aegis].GetGlobalRect()))throw new Exception("Aegis build row is clipped");
                if(OS.GetCmdlineUserArgs().Contains("--expanded-map-render")||OS.GetCmdlineUserArgs().Contains("--mining-traffic-render")||OS.GetCmdlineUserArgs().Contains("--expansion-recovery-render"))
                {
                    // A capture resumed from FramePostDraw can precede the next queued
                    // canvas update. Advance full frames after changing maps/cameras.
                    for(int settle=0;settle<3;settle++)
                    {
                        await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);QueueRedraw();
                        await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                    }
                    GD.Print($"EXPANDED_VIEW {name} center={Unproject(battleCenter)} coreScreen={Project(sim.Base(0).Position)}");
                }
                using var frame=GetViewport().GetTexture().GetImage();
                if(frame==null||frame.IsEmpty())throw new Exception("Renderer returned no image");
                if(nativeResolution)
                {
                    var pixels=GetWindow().Size;
                    var expected=(Vector2)pixels;
                    GD.Print($"NATIVE_PIXELS window={pixels} render={frame.GetSize()} expectedContent={expected}");
                    if(((Vector2)frame.GetSize()).DistanceTo(expected)>2)throw new Exception("Render does not fill native window resolution");
                }
                var outputArg=OS.GetCmdlineUserArgs().FirstOrDefault(arg=>arg.StartsWith("--capture-dir=",StringComparison.Ordinal));
                var directory=outputArg==null?ProjectSettings.GlobalizePath("res://.build-cache"):System.IO.Path.GetFullPath(outputArg["--capture-dir=".Length..]);
                System.IO.Directory.CreateDirectory(directory);
                var path=System.IO.Path.Combine(directory,name+".png");
                if(frame.SavePng(path)!=Error.Ok)throw new Exception("Could not save rendered frame");
                GD.Print($"CAMERA_FRAME {name} zoom={battleZoom:F3} size={frame.GetSize()}");
            }
            if(OS.GetCmdlineUserArgs().Contains("--rotation-render-audit"))
            {await AuditRotationRendering(Capture);QuitWithAudio();return;}
            if(OS.GetCmdlineUserArgs().Contains("--coastal-space-render"))
            {await AuditCoastalSpace(Capture);QuitWithAudio();return;}
            if(OS.GetCmdlineUserArgs().Contains("--review-ui-render"))
            {await AuditReviewInterface(Capture);QuitWithAudio();return;}
            if(OS.GetCmdlineUserArgs().Contains("--menu-render"))
            {
                // Home screen review: both pages, the tab switch and the quit path through real buttons.
                running=false;paused=false;ShowMenu();SetProcess(false);
                models.Clear();AddModelChoice(RulesOnlyModel);models.Select(0);UpdateMenuAiControls();start.Disabled=false;
                connection.Text=Loc.T("Rules-only skirmish is ready. A local model is optional.");
                _Process(0);
                // Captures stall if the window is unfocused while the frame callbacks are awaited.
                GetWindow().GrabFocus();
                for(int settle=0;settle<3;settle++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                if(menuQuickPage==null||!menuQuickPage.Visible||menuAdvancedPage.Visible)throw new Exception("Home screen did not open on quick start");
                SelectMenuTab(false);
                await Capture("menu-quick");
                if(OS.GetCmdlineUserArgs().Contains("--overlay-render"))
                {
                    ToggleAudioSettings();
                    await Capture("overlay-settings");
                    // Close without saving: rendering must not change player preferences.
                    audioSettings.Visible=false;paused=settingsWasPaused;
                    ShowModelProvider();
                    await Capture("overlay-provider");
                    providerDialog.Hide();
                    ShowManualPage(0);ToggleFieldManual();
                    await Capture("overlay-manual");
                    ToggleFieldManual();
                    // The normal menu audit below still exercises quit cancellation.
                }
                SelectMenuTab(true);
                await Capture("menu-advanced");
                SelectMenuTab(false);
                if(!start.Visible||!quitMenuButton.Visible)throw new Exception("Home screen lost its start or quit action");
                quitDialog.Hide();
                quitMenuButton.EmitSignal(Button.SignalName.Pressed);
                for(int settle=0;settle<4&&!quitDialog.Visible;settle++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                if(!quitDialog.Visible||!quitDialog.DialogText.Contains("Quit Signal Front"))throw new Exception("Home screen quit button did not ask for confirmation");
                quitDialog.EmitSignal(ConfirmationDialog.SignalName.Canceled);quitDialog.Hide();
                for(int settle=0;settle<3;settle++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                if(!menu.Visible||running)throw new Exception("Cancelling the quit dialog left the home screen");
                await Capture("menu-quick-after-quit-cancel");
                if(OS.GetCmdlineUserArgs().Contains("--menu-fit-render"))
                {
                    var originalLanguage=Loc.Language;
                    GetWindow().Mode=Window.ModeEnum.Windowed;
                    await ToSignal(GetTree().CreateTimer(.5),SceneTreeTimer.SignalName.Timeout);
                    foreach(var size in new[]{new Vector2I(1280,800),new Vector2I(1920,1080),new Vector2I(1920,810)})
                    {
                        GetWindow().Size=size;
                        for(int settle=0;settle<8;settle++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                        foreach(var language in new[]{GameLanguage.English,GameLanguage.SimplifiedChinese})
                        {
                            Loc.SetLanguage(language,ui);RefreshMenuLanguage();SelectMenuTab(false);_Process(0);
                            await Capture($"menu-{size.X}x{size.Y}-{language}");
                            if(!new Rect2(Vector2.Zero,ScreenSize).Encloses(menu.GetGlobalRect()))throw new Exception("Menu leaves viewport at "+size);
                            if(OS.GetCmdlineUserArgs().Contains("--overlay-render")&&size.Y==800)
                            {
                                ToggleAudioSettings();
                                await Capture($"settings-{language}");
                                audioSettings.Visible=false;paused=settingsWasPaused;
                                ShowModelProvider();await Capture($"provider-{language}");providerDialog.Hide();
                                ShowManualPage(0);ToggleFieldManual();
                                await Capture($"manual-{language}");ToggleFieldManual();
                            }
                        }
                    }
                    Loc.SetLanguage(originalLanguage,ui);RefreshMenuLanguage();SelectMenuTab(false);
                }
                GD.Print("MENU_RENDER_OK quick/advanced pages captured, tab switch isolated, quit asks for confirmation and cancels back to the home screen");
                QuitWithAudio();return;
            }
            if(OS.GetCmdlineUserArgs().Contains("--map-picker-render"))
            {
                running=false;ShowMenu();SetProcess(false);
                // Captures stall if the window is unfocused while frame callbacks are awaited.
                GetWindow().GrabFocus();
                // Selecting the first map in the list must not change the match until it is confirmed.
                int original=mapChoice.Selected;
                for(int index=0;index<Maps.All.Length;index++)
                {
                    ShowMapPicker();
                    if(!mapPicker.Visible||!menu.Visible)throw new Exception("Map picker did not open over the home screen");
                    var prior=sim;
                    _UnhandledInput(new InputEventKey{Keycode=Key.F9,Pressed=true});
                    if(sim!=prior||!mapPicker.Visible)throw new Exception("Map picker leaked load shortcut");
                    mapPickerRows[index].EmitSignal(Button.SignalName.Pressed);
                    if(pickerPending!=index||pickerPreview.Map!=Maps.All[index])throw new Exception("Map picker did not preview the clicked map");
                    if(mapChoice.Selected!=original)throw new Exception("Browsing the map list changed the match before confirmation");
                    if(!pickerStats.Text.Contains($"{Maps.All[index].Width} x {Maps.All[index].Height}"))throw new Exception("Map picker stats do not describe the previewed map");
                    GetWindow().GrabFocus();
                    await Capture($"map-picker-{index}");
                    // The briefing has to show the terrain the map actually carries. A flat fill passed every
                    // structural check in this fixture while showing a player nothing, so the shapes are
                    // counted in the rendered preview against the same palette the preview draws with.
                    using(var shot=GetViewport().GetTexture().GetImage())
                    {
                        if(shot==null||shot.IsEmpty())throw new Exception("Renderer returned no image");
                        float shotScale=shot.GetWidth()/(float)ScreenSize.X;
                        var rect=pickerPreview.GetGlobalRect();
                        int x0=(int)(rect.Position.X*shotScale),y0=(int)(rect.Position.Y*shotScale);
                        int x1=(int)(rect.End.X*shotScale),y1=(int)(rect.End.Y*shotScale);
                        var map=Maps.All[index];
                        bool water=map.Water is{Length:>0};
                        int raised=map.Rocks.Length+(map.Plateaus??System.Array.Empty<Plateau>()).Sum(plateau=>plateau.Width*plateau.Height);
                        var (deep,shelf)=TerrainPalette.Water(map.Style);
                        // The exact shades the preview paints, with a tight tolerance: a coastal map's land is
                        // close to its own deep-water tone, and a loose match counted the ground as sea, which
                        // made this half of the check pass with the water switched off entirely.
                        var shades=new[]{shelf,shelf.Lerp(deep,.55f),deep,deep.Darkened(.20f)};
                        var crest=TerrainPalette.Rock(map.Style).Lightened(.22f);
                        var accent=TerrainPalette.Accent(map.Style);
                        int waterPixels=0,crestPixels=0,groundPixels=0,accentPixels=0;
                        for(int y=y0;y<y1;y+=2)
                        for(int x=x0;x<x1;x+=2)
                        {
                            var c=shot.GetPixel(x,y);
                            if(shades.Any(shade=>Near(c,shade,.045f)))waterPixels++;
                            if(Near(c,crest,.12f))crestPixels++;
                            if(Near(c,TerrainPalette.Ground(map.Style),.16f))groundPixels++;
                            if(Near(c,accent,.10f))accentPixels++;
                        }
                        if(groundPixels<400)throw new Exception($"Map {index} preview does not draw its ground: {groundPixels} pixels");
                        if(water&&waterPixels<400)
                            throw new Exception($"Map {index} preview hides its {map.Water!.Length} water tiles: {waterPixels} water pixels");
                        if(raised>=20&&crestPixels<40)
                            throw new Exception($"Map {index} preview hides its {raised} raised tiles: {crestPixels} crest pixels");
                    }
                    _UnhandledInput(new InputEventKey{Keycode=Key.Escape,Pressed=true});
                    if(mapPicker.Visible||!menu.Visible||running)throw new Exception("Map picker failed to close back to the home screen");
                }
                // Confirming applies the browsed map and closes the page.
                ShowMapPicker();
                mapPickerRows[3].EmitSignal(Button.SignalName.Pressed);
                MapPickerConfirm();
                if(mapPicker.Visible||mapChoice.Selected!=3||!mapEntryButton.Text.Contains(Maps.All[3].Name))
                    throw new Exception("Confirming a map did not apply it to the home screen");
                mapChoice.Select(original);SyncMapEntry();
                GD.Print($"MAP_PICKER_OK {Maps.All.Length} actual maps, list-driven preview, confirm applies and cancel closes");
                QuitWithAudio();return;
            }
            if(OS.GetCmdlineUserArgs().Contains("--expanded-map-render"))
            {
                SetProcessInput(false);SetProcessUnhandledInput(false);
                models.Clear();AddModelChoice(RulesOnlyModel);models.Select(0);
                for(int map=0;map<Maps.All.Length;map++)
                {
                    mapChoice.Select(map);StartMatch();SetProcess(false);selected.Add(sim.Base(0).Id);
                    await Capture($"expanded-{map}-opening");
                    float next=0;
                    while(sim.Time<150&&!sim.Finished)
                    {
                        if(sim.Time>=next){CombinedArmsPlayer.Tick(sim,true);next=sim.Time+3;}
                        sim.TickHybridAi();sim.Tick(1f/30);
                    }
                    ResetBattleCamera();
                    if(Math.Abs(battleZoom-DefaultBattleZoom)>.001f)throw new Exception("Expanded map did not reset to the default tile view");
                    await Capture($"expanded-{map}-base");
                    battleZoom=sim.Width>48?.4f:.75f;battleOffset=Vector2.Zero;battleOffset=battleCenter-Project(sim.RelayPosition);
                    await Capture($"expanded-{map}-overview");
                    foreach(var corner in new[]{Vector2.Zero,new Vector2(sim.Width-1,0),new Vector2(sim.Width-1,sim.Height-1),new Vector2(0,sim.Height-1)})
                    {
                        CameraInput(new InputEventMouseButton{ButtonIndex=MouseButton.Left,Pressed=true,Position=minimapOrigin+corner*minimapCell});
                        if(Unproject(battleCenter).DistanceTo(corner)>.02f)throw new Exception("Expanded minimap corner navigation failed");
                    }
                    battleOffset+=new Vector2(100000,100000);ClampBattleCamera();
                    if(!sim.InAirBounds(Unproject(battleCenter)))throw new Exception("Expanded camera escaped world bounds");
                    ResetBattleCamera();
                    if(Project(sim.Base(0).Position+new Vector2(3,0)).DistanceTo(battleCenter)>.02f)throw new Exception("Expanded camera did not return home");
                }
                GD.Print($"EXPANDED_MAP_RENDER_OK {Maps.All.Length} maps: native opening, paid 150-second bases, overview, minimap corners and pan clamp");
                QuitWithAudio();return;
            }
            if(OS.GetCmdlineUserArgs().Contains("--mining-traffic-render"))
            {
                SetProcessInput(false);SetProcessUnhandledInput(false);airControlsFixture=false;
                sim=new Simulation(2);sim.Ores[1].Position=new(40,19);
                var miner=sim.Units.Single(u=>u.Team==1&&u.Kind==Kind.Harvester);
                miner.Position=new(40,18);sim.Order(miner,"harvest",sim.Ores[1].Id,sim.Ores[1].Position,"Manual mining traffic audit",true);
                sim.RefreshVision();selected.Clear();selected.Add(miner.Id);model=RulesOnlyModel;
                battleZoom=2.5f;battleOffset=Vector2.Zero;battleOffset=battleCenter-Project(new(39,18));
                foreach(int seconds in new[]{30,32,34,60,150})
                {
                    while(sim.Time<seconds){sim.TickHybridAi();sim.Tick(1f/30);}
                    // Diagnostic observer only. No additional units or economic gifts.
                    // The real opponent still makes decisions with its own normal fog.
                    for(int x=34;x<45;x++)for(int y=12;y<25;y++)sim.Visible[0,x,y]=sim.Explored[0,x,y]=true;
                    lastEvent="TRAFFIC DIAGNOSTIC / opposing mining trips / original coastal layout";
                    await Capture($"mining-traffic-{seconds}");
                    GD.Print($"MINING_TRAFFIC_FRAME time={sim.Time:F2} earned={sim.Teams[1].Earned} miners="+
                        string.Join(";",sim.Units.Where(u=>u.Team==1&&u.Alive&&u.Kind==Kind.Harvester).Select(u=>$"{u.Id}:{u.Position}:cargo={u.Cargo}:path={u.Path.Count}:{u.Source}")));
                }
                if(sim.Teams[1].Earned<1600||miner.Source!="Player"||!float.IsPositiveInfinity(miner.LockUntil))throw new Exception("Native mining traffic did not recover or changed manual ownership");
                GD.Print("MINING_TRAFFIC_RENDER_OK original geometry, paid economy, manual assignment preserved");
                QuitWithAudio();return;
            }
            if(OS.GetCmdlineUserArgs().Contains("--expansion-recovery-render"))
            {
                SetProcessInput(false);SetProcessUnhandledInput(false);airControlsFixture=false;
                sim=ExpansionRecoveryTests.Fixture();selected.Clear();selected.Add(sim.Base(1).Id);model=RulesOnlyModel;
                battleZoom=1.2f;battleOffset=Vector2.Zero;battleOffset=battleCenter-Project(new(32,18));
                foreach(int elapsed in new[]{0,1,15,80,180})
                {
                    while(sim.Time<400+elapsed&&!sim.Finished){sim.TickHybridAi();sim.Tick(1f/30);}
                    // Observer overlay for this diagnostic only; team 1 retains its
                    // normal vision, resources, build rules and ordinary unit orders.
                    for(int x=20;x<48;x++)for(int y=8;y<30;y++)sim.Visible[0,x,y]=sim.Explored[0,x,y]=true;
                    lastEvent=$"RECOVERY DIAGNOSTIC / enemy credits ${(int)sim.Teams[1].Credits} / ore delivered ${sim.Teams[1].Earned}";
                    await Capture($"expansion-recovery-{elapsed}");
                    GD.Print($"EXPANSION_RECOVERY_FRAME elapsed={sim.Time-400:F2} credits={sim.Teams[1].Credits} earned={sim.Teams[1].Earned} factory={sim.Has(1,Kind.Factory)} refineries="+
                        string.Join(";",sim.Units.Where(u=>u.Team==1&&u.Alive&&u.Kind==Kind.Refinery).Select(u=>$"{u.Position}:construction={u.Construction}")));
                }
                if(sim.Teams[1].Earned<320||!sim.Has(1,Kind.Factory))throw new Exception("Native recovery did not restore income and vehicle production");
                GD.Print("EXPANSION_RECOVERY_RENDER_OK paid salvage, construction, renewed deliveries and operational factory");
                QuitWithAudio();return;
            }
            if(OS.GetCmdlineUserArgs().Contains("--refinery-rally-render"))
            {
                sim=new Simulation(expandedMap:false){ComputerEnabled=false};sim.Rocks.Clear();sim.Units.RemoveAll(u=>!u.Building);
                sim.Ores.Clear();sim.Ores.Add(new(10000,new(3,6)));sim.Ores.Add(new(10001,new(7,8)));
                var refinery=sim.Spawn(0,Kind.Refinery,new(3,8));sim.Spawn(0,Kind.PowerPlant,new(5,12));
                sim.RefreshVision();selected.Clear();selected.Add(refinery.Id);model=RulesOnlyModel;
                battleZoom=1.5f;battleOffset=Vector2.Zero;battleOffset+=battleCenter-Project(new(5,8));
                if(!EconomyInput(new InputEventMouseButton{Pressed=true,ButtonIndex=MouseButton.Right,Position=Project(new(7,8))})||refinery.MiningRally!=10001)
                    throw new Exception("Native refinery ore assignment failed");
                await Capture("refinery-ore-rally");
                if(!queueInfo.Text.Contains("Ore rally set"))throw new Exception("Refinery assignment status missing");
                EconomyInput(new InputEventMouseButton{Pressed=true,ButtonIndex=MouseButton.Right,Position=Project(refinery.Position)});
                await Capture("refinery-auto-rally");
                if(refinery.MiningRally!=-1||!queueInfo.Text.Contains("Auto mining"))throw new Exception("Native automatic mining reset failed");
                GD.Print("REFINERY_RALLY_RENDER_OK native ore assignment, empty-queue marker and automatic reset");
            }
            if(OS.GetCmdlineUserArgs().Contains("--defense-coverage-render"))
            {
                sim=new Simulation(1,expandedMap:false){ComputerEnabled=false};sim.Units.RemoveAll(u=>!u.Building);selected.Clear();model=RulesOnlyModel;
                var generator=sim.Spawn(0,Kind.PowerPlant,new(0,13));sim.Spawn(0,Kind.Barracks,new(0,7));
                var tower=sim.Spawn(0,Kind.Turret,new(5,13));selected.Add(tower.Id);
                for(int x=0;x<sim.Width;x++)for(int y=0;y<sim.Height;y++)sim.Visible[0,x,y]=sim.Explored[0,x,y]=true;
                battleZoom=1.6f;battleOffset=Vector2.Zero;battleOffset+=battleCenter-Project(new(7,11));
                await Capture("defense-coverage-selected");
                if(!showDefenseCoverage||!coverageCells.Any(c=>c.Cell==new Vector2I(5,10)&&!c.Clear))throw new Exception("Selected turret lacks ridge warning");
                placing=Kind.Turret;mouse=Project(new(6,9));await Capture("defense-coverage-placement");
                if(coverageOrigin!=new Vector2(6,9)||!showDefenseCoverage)throw new Exception("Placement coverage did not follow cursor");
                placing=null;tower.Kind=Kind.PhotonArray;generator.DisabledUntil=sim.Time+20;await Capture("defense-coverage-low-power");
                if(defenseCoverageActive)throw new Exception("Unpowered photon coverage appears active");
                selected.Clear();await Capture("defense-coverage-cleared");
                if(showDefenseCoverage)throw new Exception("Deselected coverage persists");
                GD.Print("DEFENSE_COVERAGE_RENDER_OK selected, placement, terrain occlusion, low power, deselection");QuitWithAudio();return;
            }
            if(OS.GetCmdlineUserArgs().Contains("--fog-render"))
            {
                sim=new Simulation(){ComputerEnabled=false};sim.RefreshVision();
                battleZoom=1.4f;battleOffset=Vector2.Zero;battleOffset+=battleCenter-Project(sim.Base(0).Position+new Vector2(5,0));
                ulong hash=sim.WorldHash();
                foreach(bool smooth in new[]{false,true})
                {
                    smoothFogEnabled=smooth;await Capture(smooth?"fog-smooth":"fog-legacy");
                    if(sim.WorldHash()!=hash)throw new Exception("Fog rendering changed simulation");
                }
                int cells=0;
                async System.Threading.Tasks.Task VerifyFog(string name)
                {
                    ulong before=sim.WorldHash();await Capture(name);
                    if(sim.WorldHash()!=before)throw new Exception("Fog update mutated simulation");
                    using var pixels=fogOverlay!.GetImage();
                    using var mapPixels=minimapTerrain!.GetImage();
                    if(mapPixels.GetWidth()!=sim.Width||mapPixels.GetHeight()!=sim.Height)throw new Exception("Stale minimap dimensions");
                    if(pixels.GetWidth()!=sim.Width||pixels.GetHeight()!=sim.Height)throw new Exception("Stale fog dimensions");
                    for(int y=0;y<sim.Height;y++)for(int x=0;x<sim.Width;x++)
                    {
                        float alpha=ViewerCellVisible(x,y)?0:FogColor(ViewerCellExplored(x,y)).A;
                        if(Mathf.Abs(pixels.GetPixel(x,y).A-alpha)>1f/255+.0001f)throw new Exception("Stale fog visibility pixel");
                        int mapState=!ViewerCellExplored(x,y)?(sim.ExpandedMap?(sim.Water.Contains(new(x,y))?5:6):0):(ViewerCellVisible(x,y)?2:1)+(sim.Water.Contains(new(x,y))?2:0);
                        if(MinimapVisibility(x,y,ViewOwner)!=mapState)throw new Exception("Minimap observer state changed");
                        string[] originalColors={"0a151d","2c3544","46546a","193c52","28799a","173343","303b40"};
                        if(!mapPixels.GetPixel(x,y).IsEqualApprox(new Color(originalColors[mapState])))throw new Exception("Stale minimap terrain or vision pixel");
                        cells++;
                    }
                }
                foreach(bool expanded in new[]{false,true})
                for(int map=0;map<(expanded?Maps.All.Length:Maps.LegacyCount);map++)
                {
                    sim=new Simulation(map,expandedMap:expanded){ComputerEnabled=false};
                    sim.RefreshVision();await VerifyFog($"fog-map-{expanded}-{map}");
                    var scout=sim.Spawn(0,Kind.Wisp,sim.Base(0).Position+new Vector2(8,0));
                    sim.RefreshVision();await VerifyFog($"fog-reveal-{expanded}-{map}");
                    scout.Hp=0;sim.RefreshVision();await VerifyFog($"fog-memory-{expanded}-{map}");
                }
                sim=new Simulation(participants:MatchParticipants.FreeForAll(3,false)){ComputerEnabled=false};sim.RefreshVision();
                foreach(int owner in new[]{0,1,2,-1,0})
                {spectatorOwner=owner;await VerifyFog($"fog-viewer-{owner}");}
                foreach(bool shared in new[]{false,true})
                {
                    var players=MatchParticipants.FreeForAll(3,false).Players.Select(p=>p with{AllianceId=p.Id<2?0:1});
                    sim=new Simulation(participants:new MatchParticipants(players,shared)){ComputerEnabled=false};
                    sim.Units.RemoveAll(u=>!u.Building);
                    for(int owner=0;owner<3;owner++)sim.Base(owner).Position=new Vector2(5+owner*20,5);
                    var scout=sim.Spawn(1,Kind.Wisp,new Vector2(20,32));
                    var enemy=sim.Spawn(2,Kind.Harvester,new Vector2(34,32));
                    sim.Order(enemy,"hold",-1,enemy.Position,"Fog sharing audit",true);
                    sim.Order(scout,"move",-1,new Vector2(34,32),"Fog sharing audit",true);
                    sim.RefreshVision();spectatorOwner=0;
                    if(CanView(enemy))throw new Exception("Unscouted enemy visible before scouting");
                    var start=scout.Position;
                    for(int tick=0;tick<240;tick++)
                    {
                        sim.Tick(1f/30);
                        if(tick%60==59)await VerifyFog($"fog-moving-{shared}-{tick}");
                    }
                    if(scout.Position.DistanceTo(start)<8||!sim.CanSee(1,enemy))throw new Exception("Scout failed to reveal target through movement");
                    if(CanView(enemy)!=shared)throw new Exception("Shared vision leaked or failed to reveal enemy");
                    scout.Hp=0;sim.RefreshVision();
                    if(CanView(enemy)||ViewerCellVisible(34,32)||ViewerCellExplored(34,32)!=shared)throw new Exception("Shared vision memory or enemy hiding failed");
                    await VerifyFog($"fog-alliance-memory-{shared}");
                }
                GD.Print($"FOG_RENDER_OK legacy/smooth, maps, reveal/memory, spectator switching, moving scout and alliance isolation, {cells} alpha checks, simulation unchanged");QuitWithAudio();return;
            }
            if(OS.GetCmdlineUserArgs().Contains("--infantry-art-render"))
            {
                sim=new Simulation(expandedMap:false){ComputerEnabled=false};sim.Units.Clear();sim.Rocks.Clear();selected.Clear();model=RulesOnlyModel;
                sim.Spawn(0,Kind.Base,new(2,2));sim.Spawn(1,Kind.Base,new(21,20));
                sim.Spawn(0,Kind.Barracks,new(3,3));
                foreach(var kind in new[]{Kind.Infantry,Kind.Rocket})foreach(int heading in Enumerable.Range(0,8))
                {
                    var unit=sim.Spawn(heading%2,kind,new(7+heading%4*2.5f,7+heading/4*2.5f+(kind==Kind.Rocket?6:0)));
                    unit.Facing=Vector2.FromAngle(heading*Mathf.Pi/4);
                    if(heading==0)selected.Add(unit.Id);
                }
                for(int x=0;x<sim.Width;x++)for(int y=0;y<sim.Height;y++)sim.Visible[0,x,y]=sim.Explored[0,x,y]=true;
                trainTab.Visible=true;buildTab.Visible=false;battleZoom=2;battleOffset=Vector2.Zero;battleOffset+=battleCenter-Project(new(11,11));
                lastEvent="INFANTRY ART REVIEW / rifles and launchers / eight headings / both teams";
                await Capture("infantry-headings");
                battleZoom=1;battleOffset=Vector2.Zero;battleOffset+=battleCenter-Project(new(11,11));
                await Capture("infantry-normal");
                foreach(var faction in Factions.Playable)
                {
                    foreach(var soldier in sim.Units.Where(u=>u.Kind is Kind.Infantry or Kind.Rocket))soldier.Faction=faction;
                    battleZoom=2;battleOffset=Vector2.Zero;battleOffset+=battleCenter-Project(new(11,11));
                    await Capture($"infantry-{faction}-near");
                    battleZoom=1;battleOffset=Vector2.Zero;battleOffset+=battleCenter-Project(new(11,11));
                    await Capture($"infantry-{faction}-normal");
                }
                foreach(var unit in sim.Units.Where(u=>u.Kind is Kind.Infantry or Kind.Rocket))
                {
                    unit.Hp*=.7f;unit.Path.Add(unit.Position+unit.Facing);
                    sim.Shots.Add(new(unit.Position,unit.Position+unit.Facing*1.5f,false,sim.Time,SourceKind:unit.Kind));
                }
                sim.Time+=.035f;battleZoom=2;battleOffset=Vector2.Zero;battleOffset+=battleCenter-Project(new(11,11));
                await Capture("infantry-fire-wounded");
                foreach(float zoom in new[]{.7f,1f,2f})
                {
                    battleZoom=zoom;
                    foreach(var unit in sim.Units.Where(u=>u.Kind is Kind.Infantry or Kind.Rocket))
                        if(PickBattleUnit(sim.Units,UnitScreen(unit)+new Vector2(0,-17)*zoom)?.Id!=unit.Id)
                            throw new Exception("Infantry helmet selection failed");
                }
                GD.Print("INFANTRY_ART_RENDER_OK both roles, eight headings, both teams, two zooms, wounded firing and helmet selection at three zooms");QuitWithAudio();return;
            }
            if(OS.GetCmdlineUserArgs().Contains("--placement-hint-render"))
            {
                sim=new Simulation(expandedMap:false){ComputerEnabled=false};sim.Rocks.Clear();selected.Clear();model=RulesOnlyModel;
                placing=Kind.PowerPlant;
                foreach(var point in new[]{new Vector2(3,13),sim.Base(0).Position,new Vector2(15,15)})
                {
                    battleOffset=Vector2.Zero;battleOffset+=battleCenter-Project(point);mouse=Project(point);
                    var reason=sim.CanBuild(0,placing.Value,Simulation.Cell(Unproject(mouse)));
                    var hint=PlacementHint()??throw new Exception("Missing placement hint");
                    if(hint.Valid!=(reason.Length==0)||reason.Length>0&&hint.Text!=reason)throw new Exception("Placement reason differs from build validation");
                    await Capture(reason.Length==0?"placement-valid":point==sim.Base(0).Position?"placement-occupied":"placement-range");
                }
                var exposedPoint=new Vector2(3,13);var attacker=sim.Spawn(1,Kind.Tank,new(6,13));sim.RefreshVision();
                battleOffset=Vector2.Zero;battleOffset+=battleCenter-Project(exposedPoint);mouse=Project(exposedPoint);
                var exposedHint=PlacementHint()??throw new Exception("Missing exposed placement hint");
                if(!exposedHint.Valid||!exposedHint.Exposed||!exposedHint.Text.Contains("Exposed to enemy fire"))throw new Exception("Exposed construction must remain allowed with warning");
                await Capture("placement-exposed");
                sim.Visible[0,6,13]=false;
                if(PlacementHint()?.Exposed!=false)throw new Exception("Construction warning reveals hidden attacker");
                await Capture("placement-unseen");
                mouse=MinimapPanel.GetCenter();if(PlacementHint()!=null)throw new Exception("Hint covers minimap");
                mouse=new Vector2(BattleRight+20,250);if(PlacementHint()!=null)throw new Exception("Hint covers sidebar");
                placing=null;if(PlacementHint()!=null)throw new Exception("Cancelled hint persists");
                GD.Print("PLACEMENT_HINT_RENDER_OK valid, occupied, range, exposed, unseen, minimap, sidebar and cancellation");QuitWithAudio();return;
            }
            if(OS.GetCmdlineUserArgs().Contains("--opening-guidance-render"))
            {
                sim=new Simulation(expandedMap:false){ComputerEnabled=false};sim.Rocks.Clear();selected.Clear();model=RulesOnlyModel;
                Unit Place(Kind kind,Vector2 point)
                {
                    if(!sim.Build(0,kind,point,out var error))throw new Exception(error);
                    var building=sim.Units.Last(u=>u.Team==0&&u.Kind==kind);selected.Clear();selected.Add(building.Id);return building;
                }
                void Complete(Unit unit){unit.Construction=0;unit.Hp=unit.MaxHp;}
                var power=Place(Kind.PowerPlant,new(3,13));sim.Tick(2);lastEvent="Power plant construction in progress.";
                await Capture("opening-power-building");Complete(power);
                var refinery=Place(Kind.Refinery,new(5,8));lastEvent="Refinery construction in progress.";
                await Capture("opening-refinery-building");Complete(refinery);
                var barracks=Place(Kind.Barracks,new(7,11));lastEvent="Barracks construction in progress.";
                await Capture("opening-barracks-building");Complete(barracks);
                power.DisabledUntil=sim.Time+20;Place(Kind.PowerPlant,new(0,15));lastEvent="Additional power plant construction in progress.";
                await Capture("opening-power-recovery");
                GD.Print("OPENING_GUIDANCE_RENDER_OK pending construction and low-power recovery");QuitWithAudio();return;
            }
            if(OS.GetCmdlineUserArgs().Contains("--clearance-layout-render"))
            {
                var layoutArg=OS.GetCmdlineUserArgs().First(a=>a.StartsWith("--layout-json="));
                using var layouts=System.Text.Json.JsonDocument.Parse(System.IO.File.ReadAllText(layoutArg["--layout-json=".Length..]));
                foreach(var layout in layouts.RootElement.EnumerateArray())
                {
                    sim=new Simulation(2,expandedMap:false){ComputerEnabled=false};sim.Units.RemoveAll(u=>!u.Building);selected.Clear();
                    foreach(var item in layout.GetProperty("buildings").EnumerateArray())
                    {
                        var kind=Enum.Parse<Kind>(item.GetProperty("kind").GetString()!);
                        if(kind!=Kind.Base)sim.Spawn(0,kind,new(item.GetProperty("x").GetSingle(),item.GetProperty("y").GetSingle()));
                    }
                    buildingArtScale=1;sim.RefreshVision();battleZoom=1.2f;battleOffset=Vector2.Zero;battleOffset+=battleCenter-Project(new(5,10));
                    await Capture("clearance-"+layout.GetProperty("clearance").GetString());
                }
                GD.Print("CLEARANCE_LAYOUT_RENDER_OK actual proposed build positions, original art size, same camera");
            }
            if(OS.GetCmdlineUserArgs().Contains("--building-cycle-render"))
            {
                sim=new Simulation(expandedMap:false){ComputerEnabled=false};sim.Units.RemoveAll(u=>!u.Building);sim.Rocks.Clear();selected.Clear();
                var rear=sim.Spawn(0,Kind.Factory,new(8,9));var front=sim.Spawn(0,Kind.PowerPlant,new(8,10));sim.RefreshVision();
                battleZoom=2;battleOffset+=battleCenter-Project(new(8,9));
                var point=(from x in Enumerable.Range(-45,91) from y in Enumerable.Range(-70,71)
                    let p=UnitScreen(front)+new Vector2(x,y)*battleZoom where BattleHit(front,p)&&BattleHit(rear,p) select p).First();
                void Click(bool alternate)
                {
                    _UnhandledInput(new InputEventMouseButton{Position=point,ButtonIndex=MouseButton.Left,Pressed=true,AltPressed=alternate});
                    _UnhandledInput(new InputEventMouseButton{Position=point,ButtonIndex=MouseButton.Left,Pressed=false,AltPressed=alternate});
                }
                Click(false);if(!selected.SetEquals(new[]{front.Id}))throw new Exception("Native front selection failed");await Capture("building-cycle-front");
                Click(true);if(!selected.SetEquals(new[]{rear.Id}))throw new Exception("Native rear selection failed");await Capture("building-cycle-rear");
                GD.Print("BUILDING_CYCLE_RENDER_OK normal front and Option-selected rear through real input");
            }
            if(OS.GetCmdlineUserArgs().Contains("--dense-base-render"))
            {
                sim=new Simulation(2,expandedMap:false){ComputerEnabled=false};sim.Units.RemoveAll(u=>!u.Building);selected.Clear();
                foreach(var entry in new[]{(Kind.PowerPlant,2,12),(Kind.Refinery,1,6),(Kind.Barracks,0,12),(Kind.Factory,2,14),
                    (Kind.PowerPlant,4,12),(Kind.Refinery,5,15),(Kind.DroneBay,0,10),(Kind.Shipyard,5,5),(Kind.PowerPlant,0,14)})
                    sim.Spawn(0,entry.Item1,new(entry.Item2,entry.Item3));
                sim.RefreshVision();battleZoom=1.5f;battleOffset+=battleCenter-Project(new(3,10));
                buildingArtScale=1;await Capture("dense-base-original");
                buildingArtScale=.82f;await Capture("dense-base-compact");
                GD.Print("DENSE_BASE_COMPARISON_OK same native layout with shared drawing/picking bounds");
            }
            if(OS.GetCmdlineUserArgs().Contains("--command-feedback-render"))
            {
                sim=new Simulation(expandedMap:false){ComputerEnabled=false};sim.Units.RemoveAll(u=>!u.Building);sim.Rocks.Clear();selected.Clear();
                var tank=sim.Spawn(0,Kind.Tank,new Vector2(7,10));selected.Add(tank.Id);
                battleZoom=1.5f;battleOffset+=battleCenter-Project(new Vector2(9,10));sim.RefreshVision();
                var goal=new Vector2(8,8);
                _UnhandledInput(new InputEventMouseButton{Position=Project(goal),ButtonIndex=MouseButton.Right,Pressed=true});
                _UnhandledInput(new InputEventMouseButton{Position=Project(goal),ButtonIndex=MouseButton.Right,Pressed=false});
                if(commandFeedbackUntil<=sim.Time||commandFeedbackAttack||commandFeedbackPosition.DistanceTo(goal)>.01f||tank.Action!="move")throw new Exception("Move input did not confirm destination");
                sim.Time+=.25f;await Capture("command-move");
                var enemy=sim.Spawn(1,Kind.Infantry,new Vector2(9,10));sim.RefreshVision();
                _UnhandledInput(new InputEventMouseButton{Position=UnitScreen(enemy),ButtonIndex=MouseButton.Right,Pressed=true});
                _UnhandledInput(new InputEventMouseButton{Position=UnitScreen(enemy),ButtonIndex=MouseButton.Right,Pressed=false});
                if(!commandFeedbackAttack||commandFeedbackPosition!=enemy.Position||tank.Target!=enemy.Id)throw new Exception("Attack input did not confirm target");
                sim.Time+=.25f;await Capture("command-attack");
                float expiry=commandFeedbackUntil;selected.Clear();
                _UnhandledInput(new InputEventMouseButton{Position=Project(goal),ButtonIndex=MouseButton.Right,Pressed=true});
                _UnhandledInput(new InputEventMouseButton{Position=Project(goal),ButtonIndex=MouseButton.Right,Pressed=false});
                if(commandFeedbackUntil!=expiry)throw new Exception("Empty selection generated command confirmation");
                sim.Time=expiry+.1f;await Capture("command-expired");
                var emptyOre=sim.Ores[0];emptyOre.Amount=0;
                var miner=sim.Spawn(0,Kind.Harvester,emptyOre.Position+Vector2.Right);sim.RefreshVision();selected.Add(miner.Id);
                battleOffset+=battleCenter-Project(emptyOre.Position);
                _UnhandledInput(new InputEventMouseButton{Position=Project(emptyOre.Position),ButtonIndex=MouseButton.Right,Pressed=true});
                _UnhandledInput(new InputEventMouseButton{Position=Project(emptyOre.Position),ButtonIndex=MouseButton.Right,Pressed=false});
                if(commandFeedbackUntil!=expiry||miner.Action!="hold")throw new Exception("Rejected mining order generated a success confirmation");
                GD.Print("COMMAND_FEEDBACK_OK actual move/attack input, empty-selection and depleted-mine rejection, expiry");QuitWithAudio();return;
            }
            if(OS.GetCmdlineUserArgs().Contains("--air-formation-render")||OS.GetCmdlineUserArgs().Contains("--large-selection-render"))
            {
                sim=new Simulation(expandedMap:false){ComputerEnabled=false};sim.Units.RemoveAll(u=>!u.Building);sim.Rocks.Clear();selected.Clear();
                var drones=Enumerable.Range(0,64).Select(i=>sim.Spawn(0,i%3==0?Kind.Kestrel:i%3==1?Kind.Hornet:Kind.Wisp,new Vector2(3+i%8*.8f,3+i/8*.8f))).ToArray();
                var slots=sim.FormationSlots(drones,new Vector2(11,10));
                foreach(var drone in drones){selected.Add(drone.Id);sim.Order(drone,"move",-1,slots[drone.Id],"Player formation",true);}
                battleZoom=1.5f;battleOffset+=battleCenter-Project(new Vector2(9,9));
                for(int frame=0;frame<75;frame++)sim.Tick(1f/30);
                await Capture("air-formation-flight");
                for(int frame=0;frame<1125;frame++)sim.Tick(1f/30);
                if(drones.Any(u=>u.Path.Count>0||u.Position.DistanceTo(slots[u.Id])>.35f))throw new Exception("Native mixed swarm did not reach formation");
                await Capture("air-formation-arrival");
                if(OS.GetCmdlineUserArgs().Contains("--large-selection-render"))
                {
                    if(healthOverlays.Count!=0)throw new Exception("Healthy large selection retained health clutter");
                    var wounded=drones.Where((_,i)=>i%11==0).ToArray();foreach(var drone in wounded)drone.Hp=drone.MaxHp*.3f;
                    await Capture("large-selection-wounded");
                    if(healthOverlays.Count!=wounded.Length||wounded.Any(u=>!healthOverlays.Any(h=>h.Unit.Id==u.Id)))throw new Exception("Large selection hides wounded health");
                    selected.Clear();selected.Add(drones[1].Id);await Capture("large-selection-single");
                    if(!healthOverlays.Any(h=>h.Unit.Id==drones[1].Id))throw new Exception("Single healthy selection lost health bar");
                    GD.Print("LARGE_SELECTION_OK healthy group clarity, wounded visibility, single-unit detail");
                }
                selected.Clear();await Capture("air-formation-unselected");
                GD.Print("AIR_FORMATION_RENDER_OK 64 mixed aircraft reached distinct slots");QuitWithAudio();return;
            }
            if(OS.GetCmdlineUserArgs().Contains("--defense-turret-render"))
            {
                sim=new Simulation(expandedMap:false){ComputerEnabled=false};sim.Units.RemoveAll(u=>!u.Building);sim.Rocks.Clear();selected.Clear();
                foreach(int heading in Enumerable.Range(0,8))
                {
                    var tower=sim.Spawn(heading%2,Kind.Turret,new(6+heading%4*3,7+heading/4*5));
                    tower.Facing=Vector2.FromAngle(heading*Mathf.Pi/4);
                    sim.Shots.Add(new(tower.Position,tower.Position+tower.Facing*3,false,sim.Time,SourceKind:Kind.Turret));
                }
                for(int x=0;x<sim.Width;x++)for(int y=0;y<sim.Height;y++)sim.Visible[0,x,y]=sim.Explored[0,x,y]=true;
                battleZoom=1;battleOffset=Vector2.Zero;battleOffset=battleCenter-Project(new(10,10));
                sim.Time+=.035f;await Capture("defense-turret-base");
                battleZoom=2;battleOffset=Vector2.Zero;battleOffset=battleCenter-Project(new(10,10));
                foreach(var tower in sim.Units.Where(u=>u.Kind==Kind.Turret))
                {
                    if(!BattleHit(tower,UnitScreen(tower)+TurretMuzzleOffset(tower.Facing)*battleZoom))throw new Exception("Turret barrel cannot be selected");
                    if(BattleHit(tower,UnitScreen(tower)+new Vector2(-40,-60)*battleZoom))throw new Exception("Turret transparent corner steals input");
                }
                await Capture("defense-turret-zoom");
                sim.Shots.Clear();foreach(var tower in sim.Units.Where(u=>u.Kind==Kind.Turret))tower.Construction=Content.Get(Kind.Turret).Seconds*.5f;
                await Capture("defense-turret-construction");
                GD.Print("DEFENSE_TURRET_RENDER_OK eight headings, barrel picking, transparent margins, construction");QuitWithAudio();return;
            }
            if(OS.GetCmdlineUserArgs().Contains("--map-extent-render"))
            {
                // Whether the battlefield reads as ground to the screen edge or as a bright diamond floating
                // on darker scenery depends on the zoom, so capture the opening view and the widest wheel step
                // the player can actually reach.
                foreach(float zoom in new[]{0f,.2f,.5f,1f})
                {
                    sim=new Simulation(expandedMap:true){ComputerEnabled=false};
                    // Reveal the map before capturing. Without this every cell is still shrouded, the warm
                    // unexplored overlay covers the whole battlefield, and the capture misrepresents what a
                    // player sees: an earlier comparison of this fixture looked like the map was warm brown
                    // and the ground beyond it teal, when both are the same surface under different fog.
                    for(int x=0;x<sim.Width;x++)for(int y=0;y<sim.Height;y++)sim.Visible[0,x,y]=sim.Explored[0,x,y]=true;
                    ResetBattleCamera();
                    if(zoom>0){battleZoom=zoom;ClampBattleCamera();}
                    sim.Time+=.035f;await Capture(zoom>0?$"map-extent-zoom-{zoom:0.0}":"map-extent-opening");
                    if(zoom!=0)continue;
                    // The defect this fixture exists for was only ever visible in pixels: the far side of the
                    // boundary rendered as empty page, so the battlefield read as a diamond floating on it.
                    // Both halves of the requirement are asserted on the rendered frame, not on the geometry
                    // that was supposed to produce them.
                    using var shot=GetViewport().GetTexture().GetImage();
                    if(shot==null||shot.IsEmpty())throw new Exception("Renderer returned no image");
                    // Average a block that is well outside the map instead of guessing one pixel: a single
                    // sample can land on the wire, a shadow or a stray decal and say nothing about the fill.
                    var beyond=Vector3.Zero;int beyondCount=0;
                    for(int y=(int)(shot.GetHeight()*.70);y<shot.GetHeight()*.93;y+=3)
                    for(int x=(int)(shot.GetWidth()*.11);x<shot.GetWidth()*.49;x+=3)
                    {var c=shot.GetPixel(x,y);beyond+=new Vector3(c.R,c.G,c.B);beyondCount++;}
                    beyond/=beyondCount;
                    // The threshold is calibrated on this fixture rather than derived, because a captured frame
                    // does not come back in the same colour space as a Color literal. Both directions were
                    // checked: ground beyond the boundary reads 0.086, and removing the fill raises it to 0.122.
                    var page=new Color("93634e").Lerp(new Color("514640"),.8f);
                    if(beyond.X>page.R*.28f)
                        throw new Exception($"Beyond the boundary the page background shows through: {beyond} against a page of {page}");
                    // And the boundary itself has to be on screen: without it the ground simply continues and
                    // the player cannot see where construction or movement stops. The wire is looked for along
                    // its own projected path rather than anywhere in the frame, because buildings, ore and the
                    // sidebar also contain bright neutral pixels and a whole-frame count passes without it.
                    // ScreenSize is the design resolution while a native capture is the window's pixel size,
                    // so the design-space projection has to be scaled onto the frame before it can be probed.
                    float shotScale=shot.GetWidth()/(float)ScreenSize.X;
                    var wire=new Color("e6eadf")*.85f;int hits=0,probes=0,onScreen=0;
                    var corner=new[]{new Vector2(-.5f,-.5f),new Vector2(sim.Width-.5f,-.5f),
                        new Vector2(sim.Width-.5f,sim.Height-.5f),new Vector2(-.5f,sim.Height-.5f)};
                    for(int edge=0;edge<4;edge++)
                    for(int step=0;step<40;step++)
                    {
                        var point=Project(corner[edge].Lerp(corner[(edge+1)%4],step/39f))*shotScale;
                        var next=Project(corner[edge].Lerp(corner[(edge+1)%4],Mathf.Min(1,step/39f+.02f)))*shotScale;
                        var across=new Vector2(-(next-point).Y,(next-point).X).Normalized();
                        bool found=false,onFrame=false;
                        for(float offset=-6;offset<=6;offset+=1)
                        {
                            var probe=point+across*offset;
                            if(probe.X<0||probe.Y<0||probe.X>=shot.GetWidth()||probe.Y>=shot.GetHeight())continue;
                            probes++;onFrame=true;
                            var c=shot.GetPixel((int)probe.X,(int)probe.Y);
                            if(Mathf.Abs(c.R-wire.R)<.16f&&Mathf.Abs(c.G-wire.G)<.16f&&Mathf.Abs(c.B-wire.B)<.18f)found=true;
                        }
                        // Only samples actually inside the frame can testify; a zoomed-in view legitimately puts
                        // parts of the boundary off screen, and counting those as misses would be wrong.
                        if(onFrame){onScreen++;if(found)hits++;}
                    }
                    if(onScreen<40)throw new Exception($"The boundary left the frame ({onScreen} samples inside); this fixture no longer tests anything");
                    if(hits<onScreen*.8f)
                        throw new Exception($"The operational boundary is not drawn along its own path: {hits} of {onScreen} on-frame samples found the wire");
                    GD.Print($"MAP_EXTENT_EDGE_OK beyond={beyond} page={page} wireFound={hits}/{onScreen} on-frame");
                }
                GD.Print("MAP_EXTENT_RENDER_OK opening view and three zoomed-out steps, edge asserted on pixels");QuitWithAudio();return;
            }
            if(OS.GetCmdlineUserArgs().Contains("--faction-turret-render"))
            {
                // The shared turret fixture alternates two teams of the same faction, so it cannot show a
                // faction variant. This one renders one row per faction at eight headings each.
                sim=new Simulation(expandedMap:false){ComputerEnabled=false};sim.Units.RemoveAll(u=>!u.Building);sim.Rocks.Clear();selected.Clear();
                var factions=new[]{Faction.Bastion,Faction.Veil,Faction.Resonance};
                for(int f=0;f<factions.Length;f++)
                for(int heading=0;heading<8;heading++)
                {
                    var tower=sim.Spawn(0,Kind.Turret,new(5+heading%4*3,f*5+6+heading/4*3));
                    tower.Faction=factions[f];
                    tower.Facing=Vector2.FromAngle(heading*Mathf.Pi/4);
                }
                for(int x=0;x<sim.Width;x++)for(int y=0;y<sim.Height;y++)sim.Visible[0,x,y]=sim.Explored[0,x,y]=true;
                battleZoom=1.35f;battleOffset=Vector2.Zero;battleOffset=battleCenter-Project(new(9,12));
                sim.Time+=.035f;await Capture("faction-turret");
                // One turret at a time, same world cell, same heading, same camera: the three frames are
                // pixel-aligned, so the only difference left in the crop is the faction silhouette itself.
                sim.RefreshVision();battleZoom=3.2f;
                for(int f=0;f<factions.Length;f++)
                {
                    sim.Units.RemoveAll(u=>u.Kind==Kind.Turret);
                    var tower=sim.Spawn(0,Kind.Turret,new(9,12));
                    tower.Faction=factions[f];tower.Facing=Vector2.FromAngle(Mathf.Pi*0.25f);
                    sim.RefreshVision();
                    battleOffset=Vector2.Zero;battleOffset=battleCenter-Project(new(9,12));
                    sim.Time+=.035f;await Capture("faction-turret-solo-"+factions[f].ToString().ToLowerInvariant());
                }
                GD.Print("FACTION_TURRET_RENDER_OK three factions, eight headings each, plus aligned solos");QuitWithAudio();return;
            }
            if(OS.GetCmdlineUserArgs().Contains("--crawler-render"))
            {
                sim=new Simulation(expandedMap:false){ComputerEnabled=false};sim.Units.RemoveAll(u=>!u.Building);selected.Clear();sim.Rocks.Clear();
                foreach(int team in new[]{0,1})foreach(int heading in new[]{0,1,2,3})
                {
                    var crawler=sim.Spawn(team,Kind.Artillery,new Vector2(6+heading*3,8+team*4));
                    crawler.Facing=Vector2.FromAngle(heading*Mathf.Pi/2);

                }
                sim.RefreshVision();
                for(int x=0;x<sim.Width;x++)for(int y=0;y<sim.Height;y++)sim.Visible[0,x,y]=sim.Explored[0,x,y]=true;
                battleZoom=2;battleOffset=Vector2.Zero;battleOffset=battleCenter-Project(new(10,10));
                await Capture("siege-crawler");
                foreach(var crawler in sim.Units.Where(u=>u.Kind==Kind.Artillery))
                    sim.Shells.Add(new(crawler.Team,crawler.Position,crawler.Position+crawler.Facing*4,sim.Time,sim.Time+1.2f));
                sim.Time+=.04f;await Capture("siege-crawler-launch");
                sim.Time+=.56f;await Capture("siege-crawler-flight");
                GD.Print("CRAWLER_RENDER_OK both teams, four headings");QuitWithAudio();return;
            }
            if(OS.GetCmdlineUserArgs().Contains("--tank-fire-render"))
            {
                sim=new Simulation(expandedMap:false){ComputerEnabled=false};sim.Units.RemoveAll(u=>!u.Building);sim.Rocks.Clear();selected.Clear();
                foreach(int heading in Enumerable.Range(0,8))
                {
                    var tank=sim.Spawn(heading%2,Kind.Tank,new(6+heading%4*3,7+heading/4*5));
                    tank.Facing=Vector2.FromAngle(heading*Mathf.Pi/4);
                    sim.Shots.Add(new(tank.Position,tank.Position+tank.Facing*2,false,sim.Time,SourceKind:Kind.Tank));
                }
                for(int x=0;x<sim.Width;x++)for(int y=0;y<sim.Height;y++)sim.Visible[0,x,y]=sim.Explored[0,x,y]=true;
                battleZoom=2;battleOffset=Vector2.Zero;battleOffset=battleCenter-Project(new(10,10));
                sim.Time+=.035f;
                if(tankPoseCacheEnabled)
                {
                    for(int frame=0;frame<80&&tankTextures.Count<8;frame++)
                    {QueueRedraw();await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);}
                    if(tankTextures.Count<8)throw new Exception("Tank pose cache failed to bake eight exact poses");
                    int hits=tankCacheHits;QueueRedraw();await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                    if(tankCacheHits-hits<8)throw new Exception("Tank pose cache was not used for all eight headings");
                    GD.Print($"TANK_POSE_CACHE_OK entries={tankTextures.Count} hits={tankCacheHits} bakes={tankCacheBakes}");
                }
                await Capture("tank-fire-headings");
                GD.Print("TANK_FIRE_RENDER_OK eight headings, snapshot tracer origins");QuitWithAudio();return;
            }
            if(OS.GetCmdlineUserArgs().Contains("--utility-render"))
            {
                sim=new Simulation(expandedMap:false){ComputerEnabled=false};sim.Units.RemoveAll(u=>!u.Building);selected.Clear();
                foreach(int team in new[]{0,1})foreach(var kind in new[]{Kind.Harvester,Kind.Medic})
                {
                    var unit=sim.Spawn(team,kind,new Vector2(8+team*3,8+(kind==Kind.Medic?3:0)));
                    unit.Facing=team==0?Vector2.Right:Vector2.Up;
                }
                sim.Spawn(0,Kind.Wisp,new(10,10));sim.RefreshVision();
                battleZoom=2.5f;battleOffset=Vector2.Zero;battleOffset=battleCenter-Project(new(9.5f,9.5f));
                await Capture("utility-empty");
                foreach(var miner in sim.Units.Where(u=>u.Kind==Kind.Harvester))miner.Cargo=160;
                await Capture("utility-loaded");
                foreach(var miner in sim.Units.Where(u=>u.Kind==Kind.Harvester))miner.Cargo=80;
                await Capture("utility-half");
                for(int heading=0;heading<8;heading++)
                {
                    foreach(var vehicle in sim.Units.Where(u=>u.Kind is Kind.Harvester or Kind.Medic))vehicle.Facing=Vector2.FromAngle(heading*Mathf.Pi/4);
                    await Capture($"utility-heading-{heading}");
                }
                for(int degree=0;degree<360;degree++)
                {
                    foreach(var vehicle in sim.Units.Where(u=>u.Kind is Kind.Harvester or Kind.Medic))vehicle.Facing=Vector2.FromAngle(Mathf.DegToRad(degree));
                    QueueRedraw();await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                }
                GD.Print("UTILITY_ROTATION_SWEEP_OK 360 rendered headings for both roles and teams");
                battleZoom=1.6f;battleOffset=Vector2.Zero;battleOffset=battleCenter-Project(new(9.5f,9.5f));
                await Capture("utility-game-zoom");
                GD.Print("UTILITY_RENDER_OK both teams, eight headings, empty/half/full cargo and game zoom");QuitWithAudio();return;
            }
            if(OS.GetCmdlineUserArgs().Contains("--ore-render"))
            {
                var ore=sim.Ores.First();sim.Spawn(0,Kind.Wisp,ore.Position);sim.RefreshVision();
                battleZoom=2.5f;battleOffset=Vector2.Zero;battleOffset=battleCenter-Project(ore.Position);
                await Capture("ore-deposit");
                ore.Amount=0;sim.RefreshVision();await Capture("ore-depleted");
                if(ViewerOreAmount(ore)!=0)throw new Exception("Visible depleted ore did not update knowledge");
                GD.Print("ORE_RENDER_OK full and depleted deposit at native maximum zoom");QuitWithAudio();return;
            }
            if(OS.GetCmdlineUserArgs().Contains("--relay-render"))
            {
                sim=new Simulation(expandedMap:false){ComputerEnabled=false};selected.Clear();
                var troop=sim.Units.First(u=>u.Team==0&&u.Kind==Kind.Infantry);selected.Add(troop.Id);
                foreach(float zoom in new[]{.75f,1f,2.5f})
                {
                    battleZoom=zoom;battleOffset=Vector2.Zero;
                    battleOffset=battleCenter-Project(sim.RelayPosition);
                    var target=Project(sim.RelayPosition)+new Vector2(0,-33)*zoom;
                    _UnhandledInput(new InputEventMouseButton{Position=target,ButtonIndex=MouseButton.Right,Pressed=true});
                    _UnhandledInput(new InputEventMouseButton{Position=target,ButtonIndex=MouseButton.Right,Pressed=false});
                    if(troop.Action!="capture"||troop.Source!="Player")throw new Exception("Relay emitter click missed capture order");
                }
                foreach(int owner in new[]{-1,0,1})
                {
                    sim.RelayOwner=owner;sim.RelayCapturing=-1;sim.RelayContested=false;
                    await Capture("relay-owner-"+owner);
                }
                sim.RelayOwner=-1;sim.RelayCapturing=0;sim.RelayProgress=4;
                await Capture("relay-capturing");sim.RelayContested=true;await Capture("relay-contested");
                GD.Print("RELAY_RENDER_OK three-zoom emitter capture, ownership, progress and contest states");QuitWithAudio();return;
            }
            if(OS.GetCmdlineUserArgs().Contains("--settings-render"))
            {
                ToggleAudioSettings();await Capture("game-settings");
                var settingsBox=audioSettings.GetChildren().OfType<Control>().First();
                if(!audioSettings.GetGlobalRect().Encloses(settingsBox.GetGlobalRect()))throw new Exception("Settings card outside overlay");
                foreach(var control in settingsBox.GetChildren().OfType<Control>().Where(c=>c.Visible))
                    if(!new Rect2(Vector2.Zero,settingsBox.Size).Encloses(control.GetRect()))throw new Exception("Settings control outside card");
                // Closing the fixture must not save over player preferences.
                audioSettings.Visible=false;paused=settingsWasPaused;
                GD.Print("SETTINGS_RENDER_OK centered card, control bounds, no preferences written");QuitWithAudio();return;
            }
            if(OS.GetCmdlineUserArgs().Contains("--infantry-detail-render"))
            {
                sim=new Simulation(expandedMap:false){ComputerEnabled=false};sim.Units.RemoveAll(u=>u.Kind!=Kind.Base);sim.Rocks.Clear();selected.Clear();
                foreach(int team in new[]{0,1})foreach(var kind in new[]{Kind.Infantry,Kind.Rocket})
                {
                    var troop=sim.Spawn(team,kind,new Vector2(8+team*3,8+(kind==Kind.Rocket?3:0)));
                    troop.Facing=team==0?Vector2.Right:Vector2.Up;
                }
                sim.RefreshVision();battleZoom=2.5f;battleOffset=Vector2.Zero;battleOffset+=battleCenter-Project(new Vector2(9.5f,9.5f));
                foreach(var troop in sim.Units.Where(u=>u.Team==0&&!u.Building))
                {
                    var point=UnitScreen(troop)+new Vector2(0,-16)*battleZoom;
                    _UnhandledInput(new InputEventMouseButton{Position=point,ButtonIndex=MouseButton.Left,Pressed=true});
                    _UnhandledInput(new InputEventMouseButton{Position=point,ButtonIndex=MouseButton.Left,Pressed=false});
                    if(selected.Count!=1||!selected.Contains(troop.Id))throw new Exception("Armored infantry helmet cannot be selected");
                }
                selected.Clear();await Capture("infantry-detail");GD.Print("INFANTRY_DETAIL_OK armor, launcher, both teams and helmet picking");
                await ToSignal(GetTree().CreateTimer(.8),SceneTreeTimer.SignalName.Timeout);QuitWithAudio();return;
            }
            if(OS.GetCmdlineUserArgs().Contains("--drone-detail-render"))
            {
                if(droneBodyBakeTask!=null)await droneBodyBakeTask;
                sim=new Simulation(expandedMap:false){ComputerEnabled=false};sim.Units.RemoveAll(u=>u.Kind!=Kind.Base);sim.Rocks.Clear();selected.Clear();
                foreach(int team in new[]{0,1})foreach(var kind in new[]{Kind.Wisp,Kind.Hornet})
                {
                    var drone=sim.Spawn(team,kind,new Vector2(8+team*4,8+(kind==Kind.Hornet?4:0)));
                    drone.Facing=team==0?Vector2.Right:Vector2.Up;
                }
                sim.RefreshVision();battleZoom=2.5f;battleOffset=Vector2.Zero;
                battleOffset+=battleCenter-Project(new Vector2(10,10));
                if(!OS.GetCmdlineUserArgs().Contains("--direct-drone-bodies")&&droneBodies.Any(t=>t==null))
                    throw new Exception("Drone detail fixture did not receive both cached bodies");
                var cameraBefore=battleOffset;
                foreach(float zoom in new[]{.75f,1f,2.5f})
                {
                    battleZoom=zoom;battleOffset=Vector2.Zero;
                    battleOffset+=battleCenter-Project(new Vector2(10,10));
                    foreach(var drone in sim.Units.Where(u=>u.Team==0&&u.Airborne))
                    {
                        var click=UnitScreen(drone)+new Vector2(12,-5)*zoom;
                        _UnhandledInput(new InputEventMouseButton{Position=click,ButtonIndex=MouseButton.Left,Pressed=true});
                        _UnhandledInput(new InputEventMouseButton{Position=click,ButtonIndex=MouseButton.Left,Pressed=false});
                        if(selected.Count!=1||!selected.Contains(drone.Id))throw new Exception("Drone rotor click did not select its visible unit");
                        var destination=new Vector2(10,10);
                        _UnhandledInput(new InputEventMouseButton{Position=Project(destination),ButtonIndex=MouseButton.Right,Pressed=true});
                        _UnhandledInput(new InputEventMouseButton{Position=Project(destination),ButtonIndex=MouseButton.Right,Pressed=false});
                        if(drone.Source!="Player"||drone.Action!="move"||drone.Goal.DistanceTo(destination)>.01f)
                            throw new Exception("Selected drone did not receive manual move at camera zoom");
                        Hold();
                    }
                }
                selected.Clear();battleZoom=2.5f;battleOffset=cameraBefore;
                GD.Print("DRONE_INPUT_OK: both friendly drone types, visible rotor selection and manual move at three zoom levels");
                int priorCacheDraws=droneCacheDraws;
                await Capture("drone-detail");
                if(!OS.GetCmdlineUserArgs().Contains("--direct-drone-bodies")&&droneCacheDraws==priorCacheDraws)throw new Exception("Detail fixture fell back instead of exercising cached bodies");
                GD.Print($"DRONE_DETAIL_OK maxZoom=2.5 bothTeams=true cachedDraws={droneCacheDraws-priorCacheDraws} pixelsPerUnit={GetWindow().Size.X/ScreenSize.X*battleZoom}");
                await ToSignal(GetTree().CreateTimer(.8),SceneTreeTimer.SignalName.Timeout);QuitWithAudio();return;
            }
            if(OS.GetCmdlineUserArgs().Contains("--production-progress-render"))
            {
                await Capture("production-progress");
                GD.Print("PRODUCTION_PROGRESS_RENDER_OK");
                await ToSignal(GetTree().CreateTimer(.8),SceneTreeTimer.SignalName.Timeout);QuitWithAudio();return;
            }
            if(OS.GetCmdlineUserArgs().Contains("--pause-render"))
            {
                paused=true;await Capture("pause-native");
                if(PauseBounds.End!=new Vector2(BattleRight,BattleBottom))throw new Exception("Native pause bounds mismatch");
                GD.Print($"PAUSE_RENDER_OK bounds={PauseBounds} screen={ScreenSize}");
                await ToSignal(GetTree().CreateTimer(.8),SceneTreeTimer.SignalName.Timeout);QuitWithAudio();return;
            }
            if(OS.GetCmdlineUserArgs().Contains("--core-alert-render"))
            {
                UpdateCoreAlert();sim.Base(0).Hp-=30;UpdateCoreAlert();await Capture("core-alert");
                if(!coreAlertButton.Visible)throw new Exception("Core warning missing in native render");
                if(coreAlertButton.GetGlobalRect().End.Y>100)throw new Exception("Core warning overlaps minimap title");
                sim=new Simulation(3){ComputerEnabled=false};ResetBattleCamera();
                sim.Spawn(1,Kind.Hornet,sim.Base(0).Position+new Vector2(5,0));sim.RefreshVision();
                foreach(var language in new[]{GameLanguage.English,GameLanguage.SimplifiedChinese})
                {
                    Loc.SetLanguage(language,ui);UpdateCoreAlert();
                    await Capture("early-air-warning-"+language);
                    if(!coreAlertButton.Visible||sim.Base(0).Hp!=sim.Base(0).MaxHp)throw new Exception("Early warning required core damage");
                }
                GD.Print("CORE_ALERT_RENDER_OK");await ToSignal(GetTree().CreateTimer(.8),SceneTreeTimer.SignalName.Timeout);QuitWithAudio();return;
            }
            if(OS.GetCmdlineUserArgs().Contains("--debrief-render"))
            {
                tutorial=new TutorialProgress();sim.Time=82;sim.Teams[0].Earned=800;sim.Teams[0].Produced=2;
                sim.Finished=true;sim.Winner=0;sim.EndReason="Training complete: economy, combat production and AI control.";
                _Process(0);await Capture("debrief-training");
                foreach(var child in result.GetChildren().OfType<Control>().Where(c=>c.Visible))
                    if(!new Rect2(Vector2.Zero,result.Size).Encloses(new Rect2(child.Position,child.Size)))throw new Exception("Debrief child outside panel");
                if(!debriefSkirmish.Visible||debriefComparison.Visible)throw new Exception("Training debrief action missing or comparison leaked");
                tutorial=null;sim.Winner=1;sim.EndReason="Command core destroyed";
                sim.Teams[0].Earned=12400;sim.Teams[1].Earned=16800;sim.Teams[1].Produced=36;sim.Teams[1].Credits=730;
                UpdateDebrief();await Capture("debrief-defeat");
                if(debriefSkirmish.Visible||outcome.Text!="DEFEAT")throw new Exception("Regular debrief retained training controls");
                GetWindow().Mode=Window.ModeEnum.Windowed;GetWindow().Size=new(1280,800);
                for(int settle=0;settle<8;settle++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                sim.Spawn(1,Kind.Hornet,sim.Base(0).Position+new Vector2(5,0));sim.RefreshVision();
                foreach(var language in new[]{GameLanguage.English,GameLanguage.SimplifiedChinese})
                {
                    Loc.SetLanguage(language,ui);UpdateDebrief();await Capture("debrief-counter-"+language);
                    if(debriefAdvice.Text!=DefenseGuidance.Counter(HomeThreat.Aircraft))throw new Exception("Debrief omitted visible air counterplay");
                    if(!new Rect2(Vector2.Zero,ScreenSize).Encloses(result.GetGlobalRect()))throw new Exception("Debrief exceeds minimum viewport");
                    if(debriefAdvice.GetGlobalRect().End.Y>debriefReplay.GetGlobalRect().Position.Y)
                        throw new Exception("Counterplay advice overlaps replay controls");
                }
                GD.Print("DEBRIEF_RENDER_OK: training and regular result layouts, dynamic panel bounds and graduation visibility");
                await ToSignal(GetTree().CreateTimer(.8),SceneTreeTimer.SignalName.Timeout);QuitWithAudio();return;
            }
            if(OS.GetCmdlineUserArgs().Contains("--manual-render"))
            {
                ToggleFieldManual();
                var languageBefore=Loc.Language;
                foreach(var language in new[]{GameLanguage.English,GameLanguage.SimplifiedChinese})
                {
                    Loc.SetLanguage(language,ui);
                    for(int page=0;page<ManualPages.Length;page++)
                    {
                        manualText.GetVScrollBar().Value=manualText.GetVScrollBar().MaxValue;
                        manualTabs[page].EmitSignal(Button.SignalName.Pressed);
                        await Capture("field-manual-"+page+(language==GameLanguage.English?"":"-zh"));
                        if(manualTabs.Count(tab=>tab.ButtonPressed)!=1||!manualTabs[page].ButtonPressed||manualText.Text!=Loc.T(ManualPages[page]))
                            throw new Exception("Manual tab does not match displayed chapter");
                        if(manualText.GetVScrollBar().Value>.1)throw new Exception("Chapter switch retained old scroll position");
                        if(page is 1 or 2)
                        {
                            manualText.GetVScrollBar().Value=manualText.GetVScrollBar().MaxValue;
                            await Capture((page==1?"field-manual-armor-":"field-manual-air-")+language);
                        }
                    }
                }
                int encyclopediaChecks=0;var priorEncyclopediaWorld=sim;
                foreach(var encyclopediaWorld in new[]{priorEncyclopediaWorld,new Simulation(participants:MatchParticipants.FreeForAll(2,true),adaptiveParticipantLayout:true){ComputerEnabled=false}})
                {
                sim=encyclopediaWorld;ulong encyclopediaHash=sim.WorldHash();
                foreach(var language in new[]{GameLanguage.English,GameLanguage.SimplifiedChinese})
                {
                    Loc.SetLanguage(language,ui);OpenEncyclopedia();
                    foreach(var faction in Factions.Playable)
                    {
                        encyclopediaFaction.Select(Factions.ChoiceOf(faction));RefreshEncyclopedia();
                        if(encyclopediaKinds.Length!=Content.Definitions.Keys.Count(kind=>FactionRoster.Get(faction,kind).Available))throw new Exception("Encyclopedia omitted available entries");
                        for(int i=0;i<encyclopediaKinds.Length;i++)
                        {
                            encyclopediaList.Select(i);ShowEncyclopediaUnit(i);var kind=encyclopediaKinds[i];
                            if(!encyclopediaDetails.Text.Contains(Factions.UnitName(kind,faction))||!encyclopediaDetails.Text.Contains(EncyclopediaRole(faction,kind))||EncyclopediaRole(faction,kind).Length==0)throw new Exception("Encyclopedia entry describes wrong unit");
                            if(encyclopediaGlyph.Visible&&(kind is Kind.Tank or Kind.Artillery or Kind.Hornet or Kind.Medic or Kind.Harvester)&&encyclopediaGlyph.AtlasBody==null)throw new Exception("Encyclopedia omitted faction atlas");
                            if(encyclopediaRules.UnitAbilities(faction,kind).Any(ability=>!encyclopediaDetails.Text.Contains(Loc.T(ability))))throw new Exception("Encyclopedia omitted saved-rule ability");
                            encyclopediaChecks++;
                        }
                        int tank=Array.IndexOf(encyclopediaKinds,Kind.Tank);encyclopediaList.Select(tank);ShowEncyclopediaUnit(tank);
                        await Capture($"encyclopedia-{faction}-{language}-rules{sim.ParticipantRulesRevision}");
                        if(manualText.Visible||!encyclopedia.Visible||manualTabs.Any(tab=>tab.ButtonPressed))throw new Exception("Encyclopedia overlaps manual chapter");
                    }
                }
                if(sim.WorldHash()!=encyclopediaHash)throw new Exception("Encyclopedia mutated battle state");
                }
                sim=priorEncyclopediaWorld;
                GD.Print($"ENCYCLOPEDIA_RENDER_OK {encyclopediaChecks} localized entries, three factions, current abilities and atlas images");
                DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);DisplayServer.WindowSetSize(new(1280,800));
                await ToSignal(GetTree().CreateTimer(.5),SceneTreeTimer.SignalName.Timeout);
                ShowManualPage(0);await Capture("field-manual-1280-zh");
                var manualBox=fieldManual.GetChildren().OfType<Control>().First();
                if(!new Rect2(Vector2.Zero,ScreenSize).Encloses(manualBox.GetGlobalRect()))throw new Exception("Manual leaves minimum viewport");
                Loc.SetLanguage(GameLanguage.English,ui);await Capture("field-manual-1280-en");
                Loc.SetLanguage(languageBefore,ui);
                GD.Print("FIELD_MANUAL_RENDER_OK: six chapters in both languages, scroll reset and minimum viewport");QuitWithAudio();return;
            }
            if(OS.GetCmdlineUserArgs().Contains("--sidebar-render"))
            {
                // The catalog is faction-specific, so it is captured once per faction: a locked building is not
                // listed at all, and the rows above it close up rather than leaving the gap it used to occupy.
                var catalogFactionBefore=sim.Teams[0].Faction;
                foreach(var faction in Factions.Playable)
                {
                    sim.Teams[0].Faction=faction;UpdateEconomyUI();
                    await Capture($"sidebar-catalog-{faction.ToString().ToLowerInvariant()}");
                }
                sim.Teams[0].Faction=catalogFactionBefore;UpdateEconomyUI();
                buildButtons[Kind.PowerPlant].EmitSignal(Button.SignalName.Pressed);
                await Capture("sidebar-placement");
                if(placing!=Kind.PowerPlant||!buildButtons[Kind.PowerPlant].ButtonPressed||buildButtons.Values.Count(b=>b.ButtonPressed)!=1||!economyHint.Text.Contains("Esc to cancel"))
                    throw new Exception("Placement card and guidance do not match active building");
                _UnhandledInput(new InputEventKey{Keycode=Key.Escape,Pressed=true});UpdateEconomyUI();
                if(placing!=null||buildButtons.Values.Any(b=>b.ButtonPressed))throw new Exception("Cancel retained placement selection");
                await Capture("sidebar-build");
                if(!aiControlButton.Visible||repairControlButton.Visible||!unitAiLevelButton.Visible)
                    throw new Exception("Troop context contains building actions");
                if(Mathf.Abs(sidebar.GetRect().End.X-ScreenSize.X)>.1f||bottomHud.Visible||Mathf.Abs(BattleBottom-ScreenSize.Y)>.1f)
                    throw new Exception("Responsive HUD is not aligned to viewport");
                var oldSelection=selected.ToArray();selected.Clear();
                var mixedA=sim.Spawn(0,Kind.Hornet,new(8,8));
                var mixedB=sim.Spawn(0,Kind.Kestrel,new(9,8));
                selected.Add(mixedA.Id);selected.Add(mixedB.Id);UpdateEconomyUI();
                if(selectionCaption.TooltipText!=$"1 × {mixedA.Name}\n1 × {mixedB.Name}")
                    throw new Exception("Mixed selection summary does not name both unit groups");
                mixedB.Hp=0;UpdateEconomyUI();
                if(selectionCaption.TooltipText.Contains(mixedB.Name)||!selectionCaption.TooltipText.Contains(mixedA.Name))
                    throw new Exception("Selection summary retains a dead unit");
                sim.Units.Remove(mixedA);sim.Units.Remove(mixedB);selected.Clear();
                foreach(var id in oldSelection)selected.Add(id);UpdateEconomyUI();
                var cameraPoint=new Vector2(BattleRight-24,360);var anchor=Unproject(cameraPoint);
                if(!CameraInput(new InputEventMouseButton{Position=cameraPoint,ButtonIndex=MouseButton.WheelUp,Pressed=true})||Project(anchor).DistanceTo(cameraPoint)>.1f)
                    throw new Exception("Expanded battlefield camera/picking is misaligned");
                CameraInput(new InputEventKey{Keycode=Key.Home,Pressed=true});
                var factory=sim.Units.First(u=>u.Team==0&&u.Kind==Kind.Factory);selected.Clear();selected.Add(factory.Id);
                trainModeButton.EmitSignal(Button.SignalName.Pressed);
                if(!sim.Enqueue(0,Kind.Tank,factory.Id,out var queueError))throw new Exception(queueError);
                await Capture("sidebar-production");
                if(aiControlButton.Visible||!repairControlButton.Visible||!cancelControlButton.Visible)
                    throw new Exception("Production context does not expose queue cancellation");
                var item=catalogLabels[trainButtons[Kind.Tank]];
                if(item.Name.Text!=Factions.UnitName(Kind.Tank,sim.Teams[0].Faction)||item.Price.Text!="$"+Content.Get(Kind.Tank).Cost||!item.Status.Text.Contains("Queue 1/5"))
                    throw new Exception("Catalog name, price or queue state differs from game data");
                selected.Clear();UpdateEconomyUI();
                if(aiControlButton.Visible||repairControlButton.Visible||!selectionHelp.Visible)throw new Exception("Idle sidebar exposes irrelevant commands");
                if(OS.GetCmdlineUserArgs().Contains("--aspect-audit"))
                {
                    GetWindow().Mode=Window.ModeEnum.Windowed;
                    await ToSignal(GetTree().CreateTimer(1),SceneTreeTimer.SignalName.Timeout);
                    foreach(var resolution in new[]{new Vector2I(1600,1000),new Vector2I(1600,900),new Vector2I(1920,810)})
                    {
                        GetWindow().Size=resolution;
                        await ToSignal(GetTree().CreateTimer(.5),SceneTreeTimer.SignalName.Timeout);
                        ApplyResponsiveLayout();
                        var scroll=(ScrollContainer)trainButtons[Content.Troops.Last()].GetParent().GetParent();
                        scroll.ScrollVertical=10000;
                        await Capture($"display-fit-{resolution.X}x{resolution.Y}");
                        var pixels=GetWindow().Size;
                        if(Mathf.Abs(ScreenSize.X/ScreenSize.Y-(float)pixels.X/pixels.Y)>.003f||
                            Mathf.Abs(sidebar.GetRect().End.X-ScreenSize.X)>.1f||Mathf.Abs(sidebar.Size.Y-ScreenSize.Y)>.1f)
                            throw new Exception("Expanded canvas does not fill display aspect");
                        if(!scroll.GetGlobalRect().Encloses(trainButtons[Content.Troops.Last()].GetGlobalRect()))
                            throw new Exception("Final card clipped at display aspect");
                        GD.Print($"DISPLAY_FIT_OK window={pixels} canvas={ScreenSize} sidebar reaches right/bottom edges; last recruit accessible");
                    }
                }
                GD.Print($"RESPONSIVE_SIDEBAR_OK logical={ScreenSize} battleRight={BattleRight} troop/building/idle contexts, catalog data, wide camera anchor");QuitWithAudio();return;
            }
            if(OS.GetCmdlineUserArgs().Contains("--context-label-render"))
            {
                var tower=sim.Units.Single(u=>u.Kind==Kind.Sentinel);
                selected.Clear();hoveredBuildingLabel=-1;
                if(ShowBuildingLabel(tower))throw new Exception("Idle tower caption should be contextual");
                var top=UnitScreen(tower)+new Vector2(0,-48)*battleZoom;
                if(HoveredBuildingLabel(top)!=tower.Id)throw new Exception("Tower-top hover misses caption owner");
                hoveredBuildingLabel=HoveredBuildingLabel(top);
                if(!ShowBuildingLabel(tower))throw new Exception("Hovered tower caption unavailable");
                foreach(var point in new[]{aiStatusButton.GetGlobalRect().GetCenter(),fieldManualButton.GetGlobalRect().GetCenter(),sidebar.Position+new Vector2(50,300),new Vector2(40,140)})
                    if(HoveredBuildingLabel(point)!=-1)throw new Exception("HUD activates underlying building caption");
                hoveredBuildingLabel=-1;selected.Add(tower.Id);
                await Capture("context-label-selected");
                if(!worldLabels.Any(l=>l.Text=="ANTI-AIR"))throw new Exception("Selected tower caption not submitted");
                selected.Clear();tower.Construction=Content.Get(tower.Kind).Seconds*.5f;
                await Capture("context-label-construction");
                if(!worldLabels.Any(l=>l.Text.StartsWith("ANTI-AIR / BUILDING")))throw new Exception("Construction progress caption missing");
                tower.Construction=0;tower.DisabledUntil=sim.Time+20;selected.Add(tower.Id);
                if(sim.BuildingEfficiency(tower)>0)throw new Exception("Disabled tower fixture remains powered");
                await Capture("context-label-disabled");
                if(!details.Text.Contains("Blackout: 20s")||details.Text.Contains("Operational"))throw new Exception("Disabled building details contradict blackout state");
                if(!worldLabels.Any(l=>l.Text=="ANTI-AIR"))throw new Exception("Disabled selected tower loses identity");
                var factory=sim.Spawn(0,Kind.Factory,new(6,12));factory.RepairEnabled=true;factory.Hp-=50;
                sim.Teams[0].Credits=0;selected.Clear();selected.Add(factory.Id);sim.RefreshVision();
                await Capture("building-status-low-power");
                if(!details.Text.Contains("Low power: 35% speed")||!details.Text.Contains("Repairs waiting for credits"))
                    throw new Exception("Factory details omit power or repair constraint");
                sim.Spawn(0,Kind.PowerPlant,new(3,14));sim.Teams[0].Credits=100;factory.Hp=factory.MaxHp;
                UpdateEconomyUI();
                if(!details.Text.Contains("Operational / Repair standby"))throw new Exception("Recovered factory status did not clear constraints");
                GD.Print("BUILDING_STATUS_OK: low power, repair funds, full-health standby, recovery");
                foreach(var kind in new[]{Kind.DroneBay,Kind.Shipyard})
                {
                    var service=sim.Spawn(0,kind,new(7,14));service.Hp-=50;service.RepairEnabled=true;
                    sim.Teams[0].Credits=0;
                    foreach(var power in sim.Units.Where(u=>u.Team==0&&u.Kind==Kind.PowerPlant))power.Hp=0;
                    selected.Clear();selected.Add(service.Id);sim.RefreshVision();
                    await Capture("service-status-"+kind);
                    if(!details.Text.Contains("Repairs waiting for credits")||!details.Text.Contains("Service: 35%"))
                        throw new Exception("Service building loses repair or power status");
                    if(details.GetMinimumSize().Y>46)throw new Exception("Service details exceed allocated height");
                    service.DisabledUntil=sim.Time+20;UpdateEconomyUI();
                    if(!details.Text.Contains("Blackout: 20s")||!details.Text.Contains("Service: 0%"))
                        throw new Exception("Service override hides blackout status");
                    service.Hp=0;
                }
                GD.Print("SERVICE_DETAILS_OK: air/naval power, repair funds, blackout, text height");
                GD.Print("CONTEXT_LABELS_OK: idle, tower-top hover, HUD exclusion, selection, construction");QuitWithAudio();return;
            }
            if(OS.GetCmdlineUserArgs().Contains("--production-feedback-render"))
            {
                var yard=SelectedBuilding()??throw new Exception("Select a producer for production feedback render");
                if(!sim.Enqueue(0,Kind.Tidebreaker,yard.Id,out var error))throw new Exception(error);
                sim.Spawn(0,Kind.DroneBay,new(7,12));sim.Spawn(0,Kind.Barracks,new(8,14));
                if(sim.BuildingEfficiency(yard)>=1)throw new Exception("Production render requires low power");
                await Capture("production-low-power");
                yard.DisabledUntil=sim.Time+12;
                await Capture("production-blackout");
                GD.Print("PRODUCTION_RENDER_OK");QuitWithAudio();return;
            }
            await Capture("camera-render-base");
            if(pointDefense)
            {
                var defense=sim.Units.Single(u=>u.Kind==Kind.Aegis);
                var hits=sim.Interceptions.ToArray();sim.Interceptions.Clear();
                defense.DisabledUntil=sim.Time+10;await Capture("aegis-blackout");defense.DisabledUntil=0;
                var generators=sim.Units.Where(u=>u.Kind==Kind.PowerPlant&&u.Team==0).ToArray();
                foreach(var generator in generators)generator.DisabledUntil=sim.Time+10;
                if(sim.Supply(0)>=sim.Demand(0))throw new Exception("Aegis low-power fixture is not low power");
                await Capture("aegis-low-power");foreach(var generator in generators)generator.DisabledUntil=0;
                defense.Construction=8;await Capture("aegis-construction");defense.Construction=0;
                sim.Interceptions.AddRange(hits);GD.Print("AEGIS_STATES_RENDER_OK blackout, low power and construction");
            }
            if(OS.GetCmdlineUserArgs().Contains("--scout-route-render"))
            {
                var scout=sim.Units.Single(u=>selected.Contains(u.Id));
                _UnhandledInput(new InputEventKey{Keycode=Key.H,Pressed=true});
                if(scout.Action!="hold"||scout.Source!="Player"||scout.Path.Count!=0)
                    throw new Exception("Hold shortcut did not clear selected scout route");
                await Capture("scout-route-held");
                GD.Print("SCOUT_HOLD_RENDER_OK");QuitWithAudio();return;
            }
            if(OS.GetCmdlineUserArgs().Contains("--construction-render"))
            {
                for(int i=0;i<5;i++)_Input(new InputEventKey{Keycode=Key.Equal,Pressed=true});
                await Capture("construction-half");
                for(int i=0;i<600;i++)sim.Tick(1f/30);
                if(sim.Units.Any(u=>u.Construction>0))throw new Exception("Construction fixture did not finish");
                await Capture("construction-complete");
                GD.Print("CONSTRUCTION_RENDER_OK");QuitWithAudio();return;
            }
            if(performance)
            {
                bool runtimeCadence=OS.GetCmdlineUserArgs().Contains("--runtime-cadence");
                mutedAudio=!runtimeCadence;
                if(runtimeCadence){effectsVolume=.001f;musicVolume=.001f;model=RulesOnlyModel;airControlsFixture=false;accumulator=0;paused=false;}
                int audioActiveFrames=0;double runtimeSimSeconds=0;
                long previousRuntimeFrame=System.Diagnostics.Stopwatch.GetTimestamp();
                var measuredWindow=GetWindow().Size;
                var measuredMode=GetWindow().Mode;
                // A long native sample can outlive a display or window-state change; record
                // the pacing environment so a median shift is never read as a game change.
                string EnvironmentReport()=>$"focus={GetWindow().HasFocus()} vsync={DisplayServer.WindowGetVsyncMode()} refreshHz={DisplayServer.ScreenGetRefreshRate():F2} maxFps={Engine.MaxFps} mode={GetWindow().Mode} size={GetWindow().Size}";
                if(!nativeResolution&&(measuredMode!=Window.ModeEnum.Windowed||measuredWindow!=new Vector2I(1280,800)))
                    throw new Exception("Requested windowed benchmark mode did not settle");
                bool endurance=OS.GetCmdlineUserArgs().Contains("--endurance-performance");
                bool intervalProbe=OS.GetCmdlineUserArgs().Contains("--frame-interval-probe");
                int samples=endurance?18000:intervalProbe||OS.GetCmdlineUserArgs().Contains("--long-performance")?1800:180;
                int median=(samples-1)/2,p95=(int)Math.Ceiling(samples*.95)-1;
                var durations=new double[samples];
                var completeIntervals=new double[samples];
                // Per-frame collection and allocation accounting: a frame tail can come from
                // garbage collection or from the work itself, and these separate them.
                var frameCollected=new bool[samples];var frameAllocated=new long[samples];
                long previousPostDraw=0;
                // Snapshot contains mutable Unit references; serialize before simulation advances.
                var initialNaval=naval||fullArmies||tempestPerformance?SaveGame.Encode(sim.Snapshot()):null;
                int initialAir=sim.Units.Count(u=>u.Alive&&u.Airborne);
                int initialSea=sim.Units.Count(u=>u.Alive&&u.Seaborne);
                int initialGround=sim.Units.Count(u=>u.Alive&&!u.Building&&!u.Airborne&&!u.Seaborne);
                int minMobile=initialAir+initialSea+initialGround;
                int scoutRouteFrames=0,maxScoutWaypoints=0;
                var phaseTotals=Vector4.Zero;var waterTotals=Vector4.Zero;
                GD.Print($"RENDER_WORKLOAD scenario={(tempestPerformance?"tempest":fullArmies?"full-armies":naval?"naval":"swarm")} waterTiles={sim.Water.Count} initialAir={initialAir} initialSea={initialSea} initialGround={initialGround} initialBuildings={sim.Units.Count(u=>u.Alive&&u.Building)}");
                GD.Print($"DEFENSE_WORKLOAD sentinels={sim.Units.Count(u=>u.Ready&&u.Kind==Kind.Sentinel)} visibleSentinels={sim.Units.Count(u=>u.Ready&&u.Kind==Kind.Sentinel&&CanView(u))}");
                GD.Print($"RENDER_ENVIRONMENT frame=begin {EnvironmentReport()}");
                var simulationCosts=new double[samples];var uiCosts=new double[samples];var drawCosts=new double[samples];
                measureDrawSubmission=true;
                profileAllocations=OS.GetCmdlineUserArgs().Contains("--profile-allocations");
                // Sample the live managed heap and resident process memory without forcing GC.
                // Segment reports expose drift hidden by one aggregate percentile.
                using var benchmarkProcess=System.Diagnostics.Process.GetCurrentProcess();
                long baselineResident=0,peakResident=0,peakManaged=0;
                void MemorySample(int frame)
                {
                    benchmarkProcess.Refresh();
                    long resident=benchmarkProcess.WorkingSet64,managed=GC.GetTotalMemory(false);
                    if(frame==0)baselineResident=resident;
                    peakResident=Math.Max(peakResident,resident);peakManaged=Math.Max(peakManaged,managed);
                    GD.Print($"RENDER_MEMORY frame={frame} residentMB={resident/1048576.0:F2} managedMB={managed/1048576.0:F2} gen2Collections={GC.CollectionCount(2)}; sampled RSS and live managed allocation, no forced collection");
                }
                int focusedSamples=0;
                GetWindow().GrabFocus();
                for(int i=-30;i<durations.Length;i++)
                {
                    if(i>=0&&i%300==0)GetWindow().GrabFocus();
                    if(i>=0&&GetWindow().HasFocus())focusedSamples++;
                    if(endurance&&i==0)MemorySample(0);
                    if(i==0){unitDrawTotals.Clear();unitAllocTotals.Clear();profileUnitDrawing=OS.GetCmdlineUserArgs().Contains("--profile-unit-draw");allocProcessSim=allocProcessUi=allocProcessOther=allocDraw=allocDrawUnits=allocDrawFog=0;allocUiAudio=allocUiAlert=allocUiEconomy=allocUiSupport=allocUiAi=0;allocEconomyHeader=allocEconomyTrain=allocEconomyBuild=allocEconomyDetails=0;allocFrames=0;}
                    if(i>=0)
                    {
                        var scouts=sim.Units.Where(u=>u.Ready&&u.Kind==Kind.Wisp&&u.Source=="Rules"&&u.Action=="scout");
                        int waypoints=scouts.Select(u=>u.Path.Count).DefaultIfEmpty(0).Max();
                        if(waypoints>0)scoutRouteFrames++;
                        maxScoutWaypoints=Math.Max(maxScoutWaypoints,waypoints);
                    }
                    // Diagnostic-only known stall validates that pre-update work is counted.
                    if(intervalProbe&&i==900)System.Threading.Thread.Sleep(75);
                    if(samples>180&&i>0&&i%180==0)
                    {
                        // Repeat the same workload; do not let casualties or victory
                        // make the latter part of a long sample artificially cheap.
                        if(initialNaval!=null)sim=Simulation.Restore(SaveGame.Decode(initialNaval));
                        else
                        {
                            sim=SwarmBenchmark.Fixture(64).Sim;
                            foreach(var drone in sim.Units.Where(u=>u.Team==0&&u.Airborne))
                                sim.Order(drone,"move",-1,new Vector2(13,8),"Render benchmark",true);
                        }
                    }
                    drawSubmissionMilliseconds=0;drawSubmissionCount=0;
                    long began=System.Diagnostics.Stopwatch.GetTimestamp();
                    int frameGen0Before=GC.CollectionCount(0);
                    long frameAllocatedBefore=GC.GetAllocatedBytesForCurrentThread();
                    long simulated,prepared;
                    if(runtimeCadence)
                    {
                        double delta=System.Diagnostics.Stopwatch.GetElapsedTime(previousRuntimeFrame,began).TotalSeconds;
                        previousRuntimeFrame=began;float before=sim.Time;
                        _Process(delta);
                        if(i>=0){runtimeSimSeconds+=sim.Time-before;if(voices.Any(v=>v.Playing))audioActiveFrames++;}
                        if(pending!=null||requests!=0)throw new Exception("Rules runtime benchmark requested a model");
                        simulated=prepared=System.Diagnostics.Stopwatch.GetTimestamp();
                    }
                    else
                    {
                        sim.TickHybridAi();sim.Tick(1f/60);
                        simulated=System.Diagnostics.Stopwatch.GetTimestamp();
                        UpdateEconomyUI();UpdateCoreAlert();UpdateSupportUI();UpdateAiDiagnostics();QueueRedraw();
                        prepared=System.Diagnostics.Stopwatch.GetTimestamp();
                    }
                    await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                    long postDraw=System.Diagnostics.Stopwatch.GetTimestamp();
                    if(i>=0)completeIntervals[i]=System.Diagnostics.Stopwatch.GetElapsedTime(previousPostDraw,postDraw).TotalMilliseconds;
                    if(i>=0){frameCollected[i]=GC.CollectionCount(0)>frameGen0Before;frameAllocated[i]=GC.GetAllocatedBytesForCurrentThread()-frameAllocatedBefore;}
                    previousPostDraw=postDraw;
                    if(GetWindow().Size!=measuredWindow||GetWindow().Mode!=measuredMode)
                        throw new Exception("Window mode or resolution changed during measurement; discard sample");
                    if(drawSubmissionCount!=1)throw new Exception($"Expected one drawing callback per sample, got {drawSubmissionCount}");
                    if(i>=0)
                    {
                        minMobile=Math.Min(minMobile,sim.MobileCount(0)+sim.MobileCount(1));
                        phaseTotals+=drawPhaseMilliseconds;waterTotals+=waterPhaseCosts;
                        drawCosts[i]=drawSubmissionMilliseconds;
                        durations[i]=System.Diagnostics.Stopwatch.GetElapsedTime(began,postDraw).TotalMilliseconds;
                        simulationCosts[i]=System.Diagnostics.Stopwatch.GetElapsedTime(began,simulated).TotalMilliseconds;
                        uiCosts[i]=System.Diagnostics.Stopwatch.GetElapsedTime(simulated,prepared).TotalMilliseconds;
                        if(endurance&&(i+1)%1800==0)
                        {
                            var segment=durations[(i+1-1800)..(i+1)];Array.Sort(segment);
                            GD.Print($"RENDER_SEGMENT frames={i+1-1800}-{i} medianMs={segment[899]:F2} p95Ms={segment[1709]:F2} maxMs={segment[^1]:F2}");
                            var completeSegment=completeIntervals[(i+1-1800)..(i+1)];Array.Sort(completeSegment);
                            GD.Print($"RENDER_INTERVAL_SEGMENT frames={i+1-1800}-{i} medianMs={completeSegment[899]:F2} p95Ms={completeSegment[1709]:F2} maxMs={completeSegment[^1]:F2}");
                            MemorySample(i+1);
                            GD.Print($"RENDER_ENVIRONMENT frame={i+1} {EnvironmentReport()}");
                        }
                    }
                }
                if(endurance)GD.Print($"RENDER_ENDURANCE_MEMORY baselineResidentMB={baselineResident/1048576.0:F2} peakSampledResidentMB={peakResident/1048576.0:F2} peakSampledManagedMB={peakManaged/1048576.0:F2}; sparse samples, not a leak proof or peak GPU memory measurement");
                measureDrawSubmission=false;
                profileUnitDrawing=false;
                foreach(var pair in unitDrawTotals.OrderByDescending(p=>p.Value.Milliseconds))
                    GD.Print($"UNIT_DRAW_PROFILE kind={pair.Key} meanFrameMs={pair.Value.Milliseconds/samples:F4} meanInstanceUs={pair.Value.Milliseconds*1000/pair.Value.Draws:F2} meanVisible={pair.Value.Draws/(double)samples:F2}; CPU submission, excludes visibility/sorting and GPU time");
                foreach(var pair in unitAllocTotals.OrderByDescending(p=>p.Value))
                {
                    unitDrawTotals.TryGetValue(pair.Key,out var draws);
                    GD.Print($"UNIT_ALLOC_PROFILE kind={pair.Key} meanFrameKB={pair.Value/1024.0/samples:F2} meanInstanceBytes={(draws.Draws==0?0:pair.Value/(double)draws.Draws):F1}; main-thread allocation inside this kind's per-frame drawing");
                }
                GD.Print($"SCOUT_ROUTING_WORKLOAD activeFrames={scoutRouteFrames} maxWaypoints={maxScoutWaypoints}");
                GD.Print($"RENDER_MIN_MOBILE {minMobile}");
                var waterMeans=waterTotals/samples;
                GD.Print($"WATER_PHASE_MEANS colorMs={waterMeans.X:F3} meshSubmitMs={waterMeans.Y:F3} shoreMs={waterMeans.Z:F3} rippleMs={waterMeans.W:F3}");
                var phaseMeans=phaseTotals/samples;
                GD.Print($"DRAW_PHASE_MEANS waterMs={phaseMeans.X:F3} unitsMs={phaseMeans.Y:F3} effectsFogMs={phaseMeans.Z:F3} labelsMs={phaseMeans.W:F3}; background, economy and fixed HUD are outside these phases");
                Array.Sort(drawCosts);
                GD.Print($"DRAW_SUBMISSION samples={samples} medianMs={drawCosts[median]:F3} p95Ms={drawCosts[p95]:F3} maxMs={drawCosts[samples-1]:F3}; Main._Draw CPU callback only, excludes child Control drawing and GPU execution");
                if(intervalProbe)
                {
                    double countedGap=completeIntervals[900]-durations[900];
                    if(countedGap<70)throw new Exception("Complete interval omitted the injected pre-update stall");
                    GD.Print($"FRAME_INTERVAL_PROBE_OK sample=900 injectedMs=75 fullMs={completeIntervals[900]:F2} timedUpdateMs={durations[900]:F2} countedGapMs={countedGap:F2}; diagnostic stall, exclude from normal performance acceptance");
                }
                int over33=completeIntervals.Count(ms=>ms>1000.0/30),over50=completeIntervals.Count(ms=>ms>50),over100=completeIntervals.Count(ms=>ms>100);
                // Fixture restore frames (snapshot rebuild) and report frames (percentile
                // print plus memory sampling) are harness overhead, not gameplay. Separate
                // them so a fixture cost is never reported as a player-facing hitch.
                var ordinaryIntervals=new List<(double Ms,int Frame)>();var restoreIntervals=new List<double>();var restoreReportIntervals=new List<double>();
                var collectedIntervals=new List<double>();var uncollectedIntervals=new List<double>();
                for(int i=0;i<samples;i++)
                {
                    bool restore=samples>180&&i>0&&i%180==0;
                    bool report=endurance&&i>0&&i%1800==0;
                    if(restore&&report)restoreReportIntervals.Add(completeIntervals[i]);
                    else if(restore)restoreIntervals.Add(completeIntervals[i]);
                    else
                    {
                        ordinaryIntervals.Add((completeIntervals[i],i));
                        if(frameCollected[i])collectedIntervals.Add(completeIntervals[i]);else uncollectedIntervals.Add(completeIntervals[i]);
                    }
                }
                string IntervalSummary(IEnumerable<double> values)
                {
                    var sorted=values.ToArray();
                    if(sorted.Length==0)return "n=0";
                    Array.Sort(sorted);
                    int groupMedian=(sorted.Length-1)/2,groupP95=(int)Math.Ceiling(sorted.Length*.95)-1;
                    return $"n={sorted.Length} medianMs={sorted[groupMedian]:F2} p95Ms={sorted[groupP95]:F2} maxMs={sorted[^1]:F2} over33={sorted.Count(v=>v>1000.0/30)} over50={sorted.Count(v=>v>50)} over100={sorted.Count(v=>v>100)}";
                }
                GD.Print($"RENDER_INTERVAL_ATTRIBUTION ordinary[{IntervalSummary(ordinaryIntervals.Select(s=>s.Ms))}] restoreOnly[{IntervalSummary(restoreIntervals)}] restoreReport[{IntervalSummary(restoreReportIntervals)}]; fixture restore/report frames separated from gameplay intervals");
                double meanOrdinaryAllocatedKB=ordinaryIntervals.Count==0?0:ordinaryIntervals.Average(s=>frameAllocated[s.Frame])/1024.0;
                double maxOrdinaryAllocatedKB=ordinaryIntervals.Count==0?0:ordinaryIntervals.Max(s=>frameAllocated[s.Frame])/1024.0;
                GD.Print($"RENDER_GC_ATTRIBUTION ordinaryWithGen0[{IntervalSummary(collectedIntervals)}] ordinaryWithoutGen0[{IntervalSummary(uncollectedIntervals)}] meanOrdinaryAllocatedKB={meanOrdinaryAllocatedKB:F1} maxOrdinaryAllocatedKB={maxOrdinaryAllocatedKB:F1}; a collection is the generation-0 count changing inside the interval, allocations are this thread only");
                if(profileAllocations)
                {
                    double perFrame=Math.Max(1,allocFrames);
                    double uiAudio=allocUiAudio/1024.0/perFrame,uiAlert=allocUiAlert/1024.0/perFrame,uiEconomy=allocUiEconomy/1024.0/perFrame,uiSupport=allocUiSupport/1024.0/perFrame,uiAi=allocUiAi/1024.0/perFrame;
                    double uiOther=allocProcessUi/1024.0/perFrame,uiTotal=uiAudio+uiAlert+uiEconomy+uiSupport+uiAi+uiOther;
                    GD.Print($"RENDER_ALLOC_PHASE processSimKB={allocProcessSim/1024.0/perFrame:F1} processUiKB={uiTotal:F1} processOtherKB={allocProcessOther/1024.0/perFrame:F1} drawKB={allocDraw/1024.0/perFrame:F1} drawUnitsKB={allocDrawUnits/1024.0/perFrame:F1} drawFogKB={allocDrawFog/1024.0/perFrame:F1} processFrames={allocFrames}; main-thread allocation per frame by phase, engine-internal work excluded");
                    GD.Print($"RENDER_ALLOC_UI audioKB={uiAudio:F1} alertKB={uiAlert:F1} economyKB={uiEconomy:F1} supportKB={uiSupport:F1} aiDiagnosticsKB={uiAi:F1} otherKB={uiOther:F1}; split of the UI update phase, other is tutorial, naval training and selection bookkeeping");
                    GD.Print($"RENDER_ALLOC_ECONOMY layoutAndHeaderKB={allocEconomyHeader/1024.0/perFrame:F1} trainButtonsKB={allocEconomyTrain/1024.0/perFrame:F1} buildButtonsKB={allocEconomyBuild/1024.0/perFrame:F1} detailsAndFeedKB={allocEconomyDetails/1024.0/perFrame:F1}; split of UpdateEconomyUI");
                }
                foreach(var hitch in ordinaryIntervals.Where(s=>s.Ms>1000.0/30).OrderByDescending(s=>s.Ms).Take(5))
                    GD.Print($"RENDER_HITCH frame={hitch.Frame} ms={hitch.Ms:F2}; ordinary frame with no fixture restore or report in this interval");
                // Composition of the slowest ordinary frames: how much of the interval the two
                // measured callbacks explain and how much is scheduling, present/GPU wait or
                // engine work outside them. Printed before either cost array is sorted.
                foreach(var slow in ordinaryIntervals.OrderByDescending(s=>s.Ms).Take(5))
                {
                    double slowProcess=simulationCosts[slow.Frame],slowDraw=drawCosts[slow.Frame];
                    GD.Print($"RENDER_SLOW_FRAME frame={slow.Frame} intervalMs={slow.Ms:F2} processMs={slowProcess:F2} drawMs={slowDraw:F2} accountedMs={slowProcess+slowDraw:F2} restMs={slow.Ms-slowProcess-slowDraw:F2}; rest is scheduling, present/GPU wait and engine work outside the measured callbacks");
                }
                double ordinaryMeanProcess=ordinaryIntervals.Average(s=>simulationCosts[s.Frame]);
                double ordinaryMeanDraw=ordinaryIntervals.Average(s=>drawCosts[s.Frame]);
                GD.Print($"RENDER_FRAME_COMPOSITION ordinaryMeanProcessMs={ordinaryMeanProcess:F2} ordinaryMeanDrawMs={ordinaryMeanDraw:F2} ordinaryMeanIntervalMs={ordinaryIntervals.Average(s=>s.Ms):F2}; means over ordinary frames only");
                var doubleTick=ordinaryIntervals.Where(s=>simulationCosts[s.Frame]>5).ToArray();
                GD.Print($"RENDER_DOUBLE_TICK frames={doubleTick.Length} of {ordinaryIntervals.Count} meanIntervalMs={(doubleTick.Length==0?0:doubleTick.Average(s=>s.Ms)):F2} meanProcessMs={(doubleTick.Length==0?0:doubleTick.Average(s=>simulationCosts[s.Frame])):F2} meanDrawMs={(doubleTick.Length==0?0:doubleTick.Average(s=>drawCosts[s.Frame])):F2}; frames whose _Process exceeded 5 ms, which is the 30 Hz accumulator running two simulation steps in one frame");
                Array.Sort(completeIntervals);
                GD.Print($"RENDER_FOCUS focusedSamples={focusedSamples} samples={samples}");
                GD.Print($"RENDER_COMPLETE_INTERVAL samples={samples} medianMs={completeIntervals[median]:F2} p95Ms={completeIntervals[p95]:F2} maxMs={completeIntervals[^1]:F2} over33ms={over33} over50ms={over50} over100ms={over100}; successive FramePostDraw callbacks, includes restore/report/GC/scheduling, not display presentation timestamps");
                Array.Sort(durations);
                Array.Sort(simulationCosts);Array.Sort(uiCosts);
                if(runtimeCadence)
                {
                    if(runtimeSimSeconds<=0||audioActiveFrames==0)throw new Exception("Runtime fixture did not exercise simulation and audio");
                    GD.Print($"RUNTIME_CPU_PHASE processMedianMs={simulationCosts[median]:F3} processP95Ms={simulationCosts[p95]:F3} simulationSeconds={runtimeSimSeconds:F2} audioActiveFrames={audioActiveFrames} samples={samples}; normal _Process, wall delta, 30 Hz accumulator, full UI and quiet native audio, no model");
                }
                else
                GD.Print($"FRAME_CPU_PHASES simulationMedianMs={simulationCosts[median]:F3} simulationP95Ms={simulationCosts[p95]:F3} uiMedianMs={uiCosts[median]:F3} uiP95Ms={uiCosts[p95]:F3}; rendering callback and frame scheduling excluded from CPU phases");
                GD.Print($"RENDER_ENVIRONMENT frame=end {EnvironmentReport()}");
                GD.Print($"RENDER_FRAME_PACING samples={samples} medianMs={durations[median]:F2} p95Ms={durations[p95]:F2} maxMs={durations[samples-1]:F2} window={GetWindow().Size} alive={sim.Units.Count(u=>u.Alive)} initialAir={initialAir} initialGround={initialGround} initialSea={initialSea} modelCalls=0 repeatedWorkload={samples>180}; wall-frame latency, not isolated GPU time");
            }
            for(int i=0;i<5;i++)_Input(new InputEventKey{Keycode=Key.Equal,Pressed=true});
            if(photon)for(int i=0;i<16;i++)sim.Tick(1f/30);
            await Capture("camera-render-zoom");
            _Input(new InputEventKey{Keycode=Key.Home,Pressed=true});
            await Capture("camera-render-reset");
            GD.Print("CAMERA_RENDER_OK");QuitWithAudio();
        }
        catch(Exception error){GD.PrintErr(error);QuitWithAudio(1);}
    }
}
