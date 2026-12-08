// EffectsAudit.cs — 构造特效、移动和生产场景，截图或连续录制原生画面。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：SaveEffectShot、EffectShot、AuditEffects、AuditDestructionView、AuditMovementFeedback、AuditSustainedCombat、AuditProductionRoutes。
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
    // The coastline is a land/water boundary, independent of whether infantry can
    // stand on its bank. Collision removal must not reveal a different water mesh.
    private async Task AuditShoreTopology(Func<string,Task> capture)
    {
        nightEnvironment=false;rainEnvironment=false;int tested=0,blockedTotal=0;
        for(int map=WorldAtlas.FirstIndex;map<Maps.All.Length;map++)
        {
            sim=new Simulation(map,officeGarrisons:true){ComputerEnabled=false};selected.Clear();
            RefreshTerrainStyle();PrepareWaterGeometry();
            bool Land(Vector2I p)=>p.X>=0&&p.Y>=0&&p.X<sim.Width&&p.Y<sim.Height&&!sim.Water.Contains(p);
            var expected=sim.Water.SelectMany(p=>ShoreDirections.Where(d=>Land(p+d)).Select(d=>(Tile:p,Direction:d))).ToArray();
            var blocked=expected.Where(e=>sim.Rocks.Contains(e.Tile+e.Direction)).ToArray();blockedTotal+=blocked.Length;
            if(waterShore.Count!=expected.Length||!expected.ToHashSet().SetEquals(waterShore))
                throw new Exception($"Incomplete land/water boundary map={map} expected={expected.Length} actual={waterShore.Count} blockedBankEdges={blocked.Length}");
            if(blocked.Length>0)
            {
                var bank=blocked[0].Tile+blocked[0].Direction;ulong hash=sim.WorldHash();
                var vertices=waterWorld.ToArray();var colors=waterBaseColors.ToArray();var coast=coastWorld.ToArray();
                var quays=quayEdges.ToArray();
                sim.Rocks.Remove(bank);PrepareWaterGeometry();
                // Force rebuilding as well: matching cache identity alone is insufficient.
                waterWorldOwner=null;PrepareWaterGeometry();
                bool stable=vertices.SequenceEqual(waterWorld)&&colors.SequenceEqual(waterBaseColors)&&
                    coast.SequenceEqual(coastWorld)&&quays.SequenceEqual(quayEdges);
                sim.Rocks.Add(bank);waterWorldOwner=null;PrepareWaterGeometry();
                if(!stable||sim.WorldHash()!=hash)throw new Exception("Collision removal changed shoreline or failed to restore fixture");
                tested++;
            }
            GD.Print($"SHORE_TOPOLOGY_MAP_OK map={map} edges={expected.Length} blockedBankEdges={blocked.Length} collisionIndependent=true");
            if(map is 13 or 20 or 21)
            {
                for(int owner=0;owner<sim.Teams.Length;owner++)for(int x=0;x<sim.Width;x++)for(int y=0;y<sim.Height;y++)sim.Visible[owner,x,y]=sim.Explored[owner,x,y]=true;
                var target=blocked.OrderBy(e=>((Vector2)e.Tile).DistanceSquaredTo(ScenicAnchor(sim.Map,2))).First();
                foreach(float zoom in new[]{.8f,1.5f})
                {
                    camera.Zoom=zoom;camera.Offset=Vector2.Zero;camera.Offset=battleCenter-SurfacePoint(target.Tile);
                    ulong hash=sim.WorldHash();lastEvent="Shore boundary review";UpdateEconomyUI();
                    for(int frame=0;frame<3;frame++){QueueRedraw();await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);}
                    await capture($"shore-topology-{map}-{zoom:F1}");
                    if(hash!=sim.WorldHash())throw new Exception("Shore drawing changed simulation");
                }
            }
        }
        if(tested==0||blockedTotal==0)throw new Exception("Shore audit missed blocked banks");
        GD.Print($"SHORE_TOPOLOGY_OK maps={Maps.All.Length-WorldAtlas.FirstIndex} blockedMaps={tested} blockedEdges={blockedTotal} captures=6");
    }

    // Diagnostic screen-space probe for the specified real building. Dense
    // districts can hide a fixed midpoint; never swap plots or click through a
    // foreground neighbour. Weather tests retain this exact point across modes.
    private Vector2 RequireVisibleOfficePoint(LandscapeObject plot,int officeId,float height)
    {
        var point=LandscapeBodyPoint(plot,Vector2.Zero,height);
        var centerHit=PickOffice(point);
        if(centerHit?.Plot.Id==officeId)return point;
        var front=landscape.LastOrDefault(item=>item.Kind>=LandscapeObjectKind.Apartment&&
            LandscapeCoversPoint(LandscapeDisplayFrame(item),LandscapeBuildingBounds(item),point));
        GD.Print($"OFFICE_CENTER_OCCLUDED target={officeId} targetPosition={plot.Position} frontPosition={front?.Position} picked={centerHit?.Plot.Id} zoom={camera.Zoom}");
        var bounds=LandscapeBuildingBounds(plot);
        for(int y=1;y<24;y++)for(int x=1;x<24;x++)
        {
            var sample=bounds.Position+bounds.Size*new Vector2(x/24f,y/24f);
            if(LandscapeCoversPoint(LandscapeDisplayFrame(plot),bounds,sample)&&PickOffice(sample)?.Plot.Id==officeId)return sample;
        }
        throw new Exception($"Office has no selectable sampled opaque surface: map={sim.Map.Name} office={officeId}");
    }

    // Real authored office lots, not a synthetic asset sheet. Count both silhouettes
    // per capacity, then inspect alpha picking and window alignment at two zooms.
    private async Task AuditOfficeVariety(Func<string,Task> capture)
    {
        nightEnvironment=false;rainEnvironment=false;reduceEnvironmentMotion=true;
        foreach(int map in new[]{13,20,21})
        {
            sim=new Simulation(map,officeGarrisons:true){ComputerEnabled=false};selected.Clear();
            for(int owner=0;owner<sim.Teams.Length;owner++)for(int x=0;x<sim.Width;x++)for(int y=0;y<sim.Height;y++)
                sim.Visible[owner,x,y]=sim.Explored[owner,x,y]=true;
            RefreshTerrainStyle();UpdateEconomyUI();lastEvent="Office silhouette review";
            foreach(int capacity in new[]{2,4,6})
            {
                var plots=sim.Map.Landscape!.Where(p=>OfficePlot.CapacityFor(p)==capacity).ToArray();
                for(int variant=0;variant<2;variant++)
                {
                    var matching=plots.Where(p=>LandscapeBuildingVariant(p)==variant).ToArray();
                    if(matching.Length==0)throw new Exception($"Office variety missing map={map} capacity={capacity} variant={variant}");
                    var plot=matching.OrderBy(p=>p.Position.DistanceSquaredTo(ScenicAnchor(sim.Map,2))).First();
                    var office=sim.Offices.Single(o=>o.Plot.Position==plot.Position);
                    GD.Print($"OFFICE_VARIETY map={map} capacity={capacity} variant={variant} count={matching.Length} height={LandscapeBodyHeight(plot):F2}");
                    foreach(float zoom in new[]{.8f,1.5f})
                    {
                        camera.Zoom=zoom;camera.Offset=Vector2.Zero;
                        camera.Offset=battleCenter-SurfacePoint(plot.Position)+new Vector2(0,70);
                        var point=RequireVisibleOfficePoint(plot,office.Plot.Id,LandscapeBodyHeight(plot)*.5f);
                        GD.Print($"OFFICE_VISIBLE_PICK_OK map={map} office={office.Plot.Id} zoom={zoom} point={point}");
                        ulong hash=sim.WorldHash();
                        for(int frame=0;frame<3;frame++){QueueRedraw();await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);}
                        await capture($"office-variety-{map}-{capacity}-{variant}-{zoom:F1}");
                        if(hash!=sim.WorldHash())throw new Exception("Office variation changed world state");
                    }
                }
            }
        }
        GD.Print("OFFICE_VARIETY_OK three maps, capacities 2/4/6, two authored variants, two zooms and read-only picking");
    }

    // --waterfront-render captures three frozen map cameras at three zooms.
    // A development-only low-resolution bake may be supplied for the same camera;
    // the comparison swaps only the colour resource and restores it before exit.
    private async Task AuditWaterfront(Func<string,Task> capture)
    {
        nightEnvironment=false;rainEnvironment=false;reduceEnvironmentMotion=true;
        foreach(int map in new[]{21,28})
        {
            sim=new Simulation(map,officeGarrisons:true){ComputerEnabled=false};
            selected.Clear();
            for(int team=0;team<sim.Teams.Length;team++)
                for(int y=0;y<sim.Height;y++)for(int x=0;x<sim.Width;x++)
                    sim.Visible[team,x,y]=sim.Explored[team,x,y]=true;
            RefreshTerrainStyle();
            for(int n=0;n<4;n++){QueueRedraw();await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);}
            var junction=map==21?new Vector2(193,160):new Vector2(22,76);
            var entrance=map==21?new Vector2(191,160):new Vector2(22,70);
            var bank=map==21?new Vector2(186.5f,161):new Vector2(41,108.5f);
            if(!cityDistrict.Crossings.Any(c=>c.Junction==junction))
                throw new InvalidOperationException("Authored waterfront camera lost its road junction");
            string directory=OS.GetCmdlineUserArgs().FirstOrDefault(arg=>arg.StartsWith("--capture-dir=",StringComparison.Ordinal))?["--capture-dir=".Length..]
                ??ProjectSettings.GlobalizePath("res://.build-cache");
            System.IO.Directory.CreateDirectory(directory);
            System.IO.File.WriteAllText(System.IO.Path.Combine(directory,$"waterfront-{map}.json"),SaveGame.Encode(sim.Snapshot()));
            var hash=sim.WorldHash();
            foreach(var (name,cameraTarget) in new[]{("junction",junction),("entrance",entrance),("bank",bank)})
            foreach(float zoom in new[]{.8f,1.2f,2.5f})
            {
                camera.Zoom=zoom;camera.Offset=Vector2.Zero;
                camera.Offset=battleCenter-SurfacePoint(cameraTarget)+new Vector2(0,35);
                for(int frame=0;frame<3;frame++){QueueRedraw();await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);}
                if(map==21&&name=="entrance")
                {
                    // Check the glazed door, outer canopy and bottom step against
                    // the same front-to-back silhouettes used by normal picking.
                    var market=landscape.Single(lot=>WaterfrontFrame(lot)==0);
                    foreach(var (offset,height) in new[]{(new Vector2(-.94f,2.44f),.77f),
                        (new Vector2(-.94f,2.90f),1.68f),(new Vector2(-.94f,3.28f),.08f)})
                    {
                        var point=LandscapeLotPoint(market,offset,height);
                        var top=landscape.LastOrDefault(lot=>lot.Kind>=LandscapeObjectKind.Apartment&&
                            LandscapeCoversPoint(LandscapeDisplayFrame(lot),LandscapeBuildingBounds(lot),point));
                        if(top!=market)throw new InvalidOperationException($"Market entrance obscured at {offset}, zoom={zoom}, front lot={top}");
                    }
                    GD.Print($"MARKET_ENTRANCE_VISIBLE zoom={zoom} door,canopy,step");
                }
                await capture($"waterfront-{map}-{name}-{zoom:F1}");
                if(sim.WorldHash()!=hash)throw new InvalidOperationException("Waterfront rendering changed the frozen world");
            }
            var landmarks=landscape.Where(lot=>WaterfrontFrame(lot)>=0).ToArray();
            if(landmarks.Length!=3||landmarks.Select(WaterfrontFrame).Distinct().Count()!=3||waterfrontAprons.Count==0)
                throw new InvalidOperationException("Waterfront street is missing a landmark or its walkway");
            var compare=OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith("--waterfront-compare=",StringComparison.Ordinal));
            if(map==21&&compare!=null)
            {
                using var image=Image.LoadFromFile(compare["--waterfront-compare=".Length..]);
                if(image==null||image.GetSize()!=new Vector2I(512,512))throw new Exception("Expected a 2x2 atlas of 256px frames");
                image.GenerateMipmaps();
                using var low=ImageTexture.CreateFromImage(image);
                var high=waterfrontAtlas;
                try
                {
                    foreach(float zoom in new[]{.8f,2.5f})
                    {
                        camera.Zoom=zoom;camera.Offset=Vector2.Zero;camera.Offset=battleCenter-SurfacePoint(entrance)+new Vector2(0,35);
                        foreach(var (size,atlas) in new[]{(256,(Texture2D)low),(512,high)})
                        {
                            waterfrontAtlas=atlas;
                            await capture($"waterfront-atlas-{size}-{zoom:F1}");
                        }
                    }
                }
                finally{waterfrontAtlas=high;}
            }
            var tank=sim.Spawn(0,Kind.Tank,junction+Vector2.Up*3);
            var target=junction+Vector2.Down*3;
            Vector2 WaterNear(Vector2 aim)=>sim.Water.OrderBy(c=>((Vector2)c).DistanceSquaredTo(aim)).ThenBy(c=>c.Y).ThenBy(c=>c.X).First();
            var ship=sim.Spawn(0,Kind.Corsair,WaterNear(bank+new Vector2(-3,-4)));
            var berth=WaterNear(bank+new Vector2(-4,5));
            if(ship.Position.DistanceTo(berth)<3)throw new Exception("Shore navigation requires distinct water endpoints");
            foreach(var (unit,end) in new[]{(tank,target),(ship,berth)})
                if(!battle.Commands.Execute(new PlayerUnitOrder(0,unit.Id,UnitAction.Move,-1,end,"Waterfront navigation"),out var reason))
                    throw new Exception(reason);
            bool crossed=false;
            for(int tick=0;tick<900;tick++)
            {
                sim.Tick(1f/30);
                crossed|=tank.Position.DistanceTo(junction)<1.4f;
                if(!sim.Water.Contains(Simulation.Cell(ship.Position))||!sim.Terrain(Simulation.Cell(tank.Position)))
                    throw new Exception("Waterfront trip left traversable terrain");
                if(crossed&&tank.Position.DistanceTo(target)<1&&ship.Position.DistanceTo(berth)<1)break;
            }
            if(!crossed||tank.Position.DistanceTo(target)>=1||ship.Position.DistanceTo(berth)>=1)
                throw new Exception($"Waterfront trips failed tank={tank.Position} target={target} crossed={crossed} ship={ship.Position} berth={berth}");
            GD.Print($"WATERFRONT_NAVIGATION_OK tank={tank.Position} ship={ship.Position} aprons={waterfrontAprons.Count}");
            GD.Print($"WATERFRONT_VIEWS_OK map={map} hash={hash:X16} cameras=3 zooms=3");
        }
    }

    // Review actual authored retail plots, including their non-garrison identity.
    // Atlas checks prove frame bounds; these cameras show what is visible in play.
    private async Task AuditStorefronts(Func<string,Task> capture)
    {
        int reviewed=0;
        rainEnvironment=false;nightEnvironment=false;reduceEnvironmentMotion=true;
        foreach(int map in new[]{13,20,21,14,38})
        {
            sim=new Simulation(map,officeGarrisons:true){ComputerEnabled=false};selected.Clear();
            for(int owner=0;owner<sim.Teams.Length;owner++)for(int y=0;y<sim.Height;y++)for(int x=0;x<sim.Width;x++)
                sim.Visible[owner,x,y]=sim.Explored[owner,x,y]=true;
            RefreshTerrainStyle();
            var store=sim.Map.Landscape!.FirstOrDefault(item=>LandscapeBuildingFrame(item)/16==2&&item.Variant/2%2==1);
            if(store==null){GD.Print($"STOREFRONT_ABSENT map={map}");continue;}
            if(OfficePlot.CapacityFor(store)!=0||sim.Offices.Any(o=>o.Plot.Position==store.Position))
                throw new Exception("Retail plot became a garrison office");
            ulong hash=sim.WorldHash();reviewed++;
            foreach(float zoom in new[]{.8f,1.2f,2.5f})
            {
                camera.Zoom=zoom;camera.Offset=Vector2.Zero;
                camera.Offset=battleCenter-SurfacePoint(store.Position)+new Vector2(0,55);
                foreach(bool night in new[]{false,true})
                {
                    nightEnvironment=night;
                    if(night&&!NightEnvironmentActive)continue;
                    for(int frame=0;frame<3;frame++){QueueRedraw();await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);}
                    await capture($"storefront-{map}-{zoom:F2}-{(night?"night":"day")}");
                    if(hash!=sim.WorldHash())throw new Exception("Storefront drawing changed world state");
                }
            }
            GD.Print($"STOREFRONT_MAP_OK map={map} position={store.Position} footprint={store.Footprint} frame={LandscapeBuildingFrame(store)}");
        }
        if(reviewed==0)throw new Exception("No authored storefront available for visual review");
        GD.Print($"STOREFRONT_RENDER_OK maps={reviewed} three zooms, day/night where supported, hash and non-garrison identity");
    }
    // Fixed cameras keep day/night comparable; office memory tests then exercise
    // light loss after destruction without leaking unseen changes to the viewer.
    private async Task AuditNightWeather(Func<string,Task> capture)
    {
        rainEnvironment=false;nightEnvironment=false;reduceEnvironmentMotion=false;
        foreach(int map in new[]{14,21,38})
        {
            sim=new Simulation(map,officeGarrisons:true){ComputerEnabled=false};selected.Clear();
            sim.MutableUnits.RemoveAll(u=>!u.Building);
            for(int owner=0;owner<sim.Teams.Length;owner++)for(int y=0;y<sim.Height;y++)for(int x=0;x<sim.Width;x++)
                sim.Visible[owner,x,y]=sim.Explored[owner,x,y]=true;
            RefreshTerrainStyle();camera.Zoom=1.2f;camera.Offset=Vector2.Zero;
            var office=sim.Offices.First(o=>o.Plot.Capacity==4);
            camera.Offset=battleCenter-SurfacePoint(office.Plot.Position)+new Vector2(0,35);
            var item=sim.Map.Landscape![office.Plot.Id-1];
            var point=RequireVisibleOfficePoint(item,office.Plot.Id,.5f);
            int? picked=PickOffice(point)?.Plot.Id;
            async Task<byte[]> Frame(string name)
            {
                ulong hash=sim.WorldHash();
                for(int i=0;i<3;i++){QueueRedraw();await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);}
                await capture($"night-{map}-{name}");
                if(hash!=sim.WorldHash()||PickOffice(point)?.Plot.Id!=picked)throw new Exception("Night drawing changed world or office picking");
                using var image=GetViewport().GetTexture().GetImage();return image.GetData();
            }
            nightEnvironment=false;var day=await Frame("day");
            nightEnvironment=true;var night=await Frame("enabled");
            if(day.SequenceEqual(night)||nightLightsDrawn==0||picked!=office.Plot.Id)throw new Exception("Night fixture lacks lights or valid picking");
            reduceEnvironmentMotion=true;await Frame("reduced-motion");
            if(nightLightsDrawn==0)throw new Exception("Motion reduction disabled static night lighting");
            reduceEnvironmentMotion=false;
            // Terrain joins must remain continuous at the normal playing zoom,
            // not just the closer art-review camera. Recompute picking in that camera.
            camera.Zoom=.8f;camera.Offset=Vector2.Zero;
            camera.Offset=battleCenter-SurfacePoint(office.Plot.Position)+new Vector2(0,35);
            point=RequireVisibleOfficePoint(item,office.Plot.Id,.5f);
            picked=PickOffice(point)?.Plot.Id;
            if(picked!=office.Plot.Id)throw new Exception("Default-zoom office picking failed");
            nightEnvironment=false;await Frame("default-day");
            nightEnvironment=true;await Frame("default-night");
            for(int owner=0;owner<sim.Teams.Length;owner++)for(int y=0;y<sim.Height;y++)for(int x=0;x<sim.Width;x++)
                sim.Visible[owner,x,y]=sim.Explored[owner,x,y]=false;
            picked=null; // Unknown offices must cease to be interactive, in both lighting modes.
            await Frame("unknown");
            if(nightLightsDrawn!=0)throw new Exception("Unknown buildings emitted night lights");
        }
        nightEnvironment=true;await AuditOfficeMemory(name=>capture("night-"+name));
        await AuditOfficeWindows(name=>capture("night-"+name));
        await AuditNightUnits(capture);
        foreach(var language in new[]{GameLanguage.English,GameLanguage.SimplifiedChinese})
        {
            Loc.SetLanguage(language,ui);SetSettingTooltips();
            nightEnvironmentToggle.ButtonPressed=true;audioSettings.Visible=true;
            for(int i=0;i<3;i++){QueueRedraw();await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);}
            await capture(language==GameLanguage.English?"night-settings-en":"night-settings-zh");
            audioSettings.Visible=false;
        }
        GD.Print("NIGHT_RENDER_OK three fixed coastal maps, same-camera day/night at 0.8 and 1.2, office picking/hash, reduced motion, unknown lights, remembered destruction and windows");
    }

    // Current playable factions use separate layered/utility atlases as well as the
    // generic body atlas. Keep their owner marks and warning callouts in the same scene.
    private async Task AuditNightUnits(Func<string,Task> capture)
    {
        var kinds=new[]{Kind.Tank,Kind.Harvester,Kind.Medic,Kind.Artillery,Kind.Hornet,Kind.Turret};
        foreach(var faction in Factions.Playable)
        {
            sim=new Simulation(21,officeGarrisons:true){ComputerEnabled=false};selected.Clear();
            sim.MutableUnits.RemoveAll(u=>!u.Building);sim.Time=4;
            var origin=sim.Base(0).Position+new Vector2(4,2);
            var subjects=new Unit[kinds.Length];
            for(int i=0;i<kinds.Length;i++)
            {
                var preferred=origin+new Vector2(i%3*5,i/3*6);
                var position=(from x in Enumerable.Range(-8,17) from y in Enumerable.Range(-8,17)
                    let p=Simulation.Cell(preferred)+new Vector2I(x,y)
                    where Enumerable.Range(-1,3).All(dx=>Enumerable.Range(-1,3).All(dy=>sim.Terrain(p+new Vector2I(dx,dy))&&sim.ElevationAt(p+new Vector2I(dx,dy))==0))
                        &&sim.Units.All(u=>u.Position.DistanceSquaredTo(p)>9)
                    orderby ((Vector2)p).DistanceSquaredTo(preferred) select (Vector2)p).First();
                var unit=sim.Spawn(i%2,kinds[i],position);unit.Faction=faction;unit.Facing=new Vector2(1,.3f).Normalized();unit.Construction=0;
                if(unit.Kind==Kind.Harvester)unit.Cargo=160;
                if(unit.Kind==Kind.Medic)unit.LastVisualRepairAt=sim.Time;
                subjects[i]=unit;if(unit.Team==0)selected.Add(unit.Id);
            }
            for(int owner=0;owner<sim.Teams.Length;owner++)for(int y=0;y<sim.Height;y++)for(int x=0;x<sim.Width;x++)
                sim.Visible[owner,x,y]=sim.Explored[owner,x,y]=true;
            RefreshTerrainStyle();
            var center=subjects.Aggregate(Vector2.Zero,(p,u)=>p+u.Position)/subjects.Length;
            sim.Shells.Add(new(1,center+new Vector2(5,-4),center,sim.Time,sim.Time+1.2f));
            foreach(float zoom in new[]{.85f,1.5f})
            {
                camera.Zoom=zoom;camera.Offset=Vector2.Zero;
                camera.Offset=battleCenter-SurfacePoint(center);
                foreach(bool night in new[]{false,true})
                {
                    nightEnvironment=night;ulong hash=sim.WorldHash();
                    for(int frame=0;frame<3;frame++){QueueRedraw();await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);}
                    await capture($"night-units-{faction}-{zoom:F2}-{(night?"night":"day")}");
                    if(hash!=sim.WorldHash())throw new Exception("Unit night lighting changed simulation state");
                    foreach(var unit in subjects)
                        if(PickBattleUnit(sim.Units,UnitScreen(unit))?.Id!=unit.Id)
                            throw new Exception($"Unit lighting fixture lost picking: {faction}/{unit.Kind}/{zoom}/{night}");
                    if(!worldLabels.Any(label=>label.Critical&&label.Text==Loc.T("INCOMING")))
                        throw new Exception("Night unit scene lost incoming artillery warning");
                }
            }
        }
        GD.Print("NIGHT_UNITS_OK three factions, six body paths, two zooms, day/night, picking/hash and incoming warning");
    }

    // Same world/camera across weather modes; validates read-only rendering, fog,
    // motion reduction and the office picking mask in addition to saving pixels.
    private async Task AuditRainWeather(Func<string,Task> capture)
    {
        sim=new Simulation(21,officeGarrisons:true){ComputerEnabled=false};
        sim.MutableUnits.RemoveAll(u=>!u.Building);selected.Clear();
        var office=sim.Offices.First(o=>o.Plot.Capacity==4);
        var soldier=sim.Spawn(0,Kind.Infantry,office.Plot.Entrance);
        if(!office.TryEnter(soldier,sim.MutableUnits))throw new Exception("Rain fixture failed to enter office");
        var near=Enumerable.Range(-6,13).SelectMany(x=>Enumerable.Range(-6,13).Select(y=>office.Plot.Entrance+new Vector2(x,y)))
            .Where(p=>sim.Terrain(Simulation.Cell(p))&&p.DistanceTo(office.Plot.Entrance)>2).Take(3).ToArray();
        for(int i=0;i<near.Length;i++)sim.Spawn(i%2,i==1?Kind.Tank:Kind.Infantry,near[i]);
        sim.RefreshVision();
        void Visibility(bool shown)
        {
            for(int owner=0;owner<sim.Teams.Length;owner++)for(int y=0;y<sim.Height;y++)for(int x=0;x<sim.Width;x++)
                sim.Visible[owner,x,y]=sim.Explored[owner,x,y]=shown;
        }
        Visibility(true);sim.Time=4;RefreshTerrainStyle();
        camera.Zoom=1.2f;camera.Offset=Vector2.Zero;
        camera.Offset=battleCenter-SurfacePoint(office.Plot.Position)+new Vector2(0,35);
        var item=sim.Map.Landscape![office.Plot.Id-1];
        var pickPoint=RequireVisibleOfficePoint(item,office.Plot.Id,.5f);
        var picked=PickOffice(pickPoint)?.Plot.Id;
        if(picked!=office.Plot.Id)throw new Exception("Rain fixture office picking failed");
        async Task<byte[]> Frame(string name)
        {
            ulong hash=sim.WorldHash();
            for(int i=0;i<3;i++){QueueRedraw();await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);}
            await capture("rain-"+name);
            if(hash!=sim.WorldHash())throw new Exception("Weather drawing changed simulation state");
            using var image=GetViewport().GetTexture().GetImage();
            using var region=image.GetRegion(new Rect2I(0,0,(int)BattleRight,(int)BattleBottom));
            return region.GetData();
        }
        rainEnvironment=false;reduceEnvironmentMotion=false;var dry=await Frame("dry");
        rainEnvironment=true;var rainy=await Frame("enabled");
        if(dry.SequenceEqual(rainy)||rainDropsDrawn==0||rainDropsDrawn>240||wetRoadsDrawn==0||PickOffice(pickPoint)?.Plot.Id!=picked)
            throw new Exception("Rain failed visible/picking/particle-budget checks");
        reduceEnvironmentMotion=true;await Frame("reduced-motion");
        if(rainDropsDrawn!=0||wetRoadsDrawn==0)throw new Exception("Reduced motion did not preserve static wet material only");
        reduceEnvironmentMotion=false;Visibility(false);
        rainEnvironment=false;var hiddenDry=await Frame("hidden-dry");
        rainEnvironment=true;var hiddenRain=await Frame("hidden-enabled");
        if(rainDropsDrawn!=0||!hiddenDry.SequenceEqual(hiddenRain))throw new Exception("Rain revealed unexplored battlefield pixels");
        Visibility(true);rainEnvironment=false;
        await AuditOfficeMemory(name=>capture("dry-"+name));
        rainEnvironment=true;await AuditOfficeMemory(name=>capture("rain-"+name));
        // Settings screenshots use the real control and live bilingual binding.
        foreach(var language in new[]{GameLanguage.English,GameLanguage.SimplifiedChinese})
        {
            Loc.SetLanguage(language,ui);SetSettingTooltips();
            rainEnvironmentToggle.ButtonPressed=true;audioSettings.Visible=true;
            await Frame(language==GameLanguage.English?"settings-en":"settings-zh");
            audioSettings.Visible=false;
        }
        GD.Print("RAIN_RENDER_OK wet roads, bounded visible drops, reduced motion, unchanged picking/hash, hidden pixels, office memory and bilingual settings");
    }

    private void SaveEffectShot(Image image,string name,string? defaultDirectory=null)
    {
        var outputArg=OS.GetCmdlineUserArgs().FirstOrDefault(arg=>arg.StartsWith("--capture-dir=",StringComparison.Ordinal));
        var directory=outputArg==null?defaultDirectory??ProjectSettings.GlobalizePath("res://.build-cache"):System.IO.Path.GetFullPath(outputArg["--capture-dir=".Length..]);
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
    // Exercises the live spectator identity and visibility arrays, not just a bit-mask helper.
    // Authored destruction/scar records are presentation fixtures; no simulation ticks run.
    private async Task AuditDestructionView(Func<string,Task> capture)
    {
        StartParticipantMatch(MatchParticipants.FreeForAll(6,false));
        SetProcess(false);sim.ComputerEnabled=false;terrainComparisonCapture=true;
        sim.MutableUnits.RemoveAll(u=>!u.Building);
        sim.Time=8;camera.Zoom=1.2f;
        var at=sim.Base(0).Position+new Vector2(4,0);
        camera.Offset=Vector2.Zero;camera.Offset=battleCenter-Project(at);ClampBattleCamera();
        var cell=Simulation.Cell(at);
        for(int owner=0;owner<6;owner++)
        for(int x=0;x<sim.Width;x++)for(int y=0;y<sim.Height;y++)
            sim.Visible[owner,x,y]=sim.Explored[owner,x,y]=true;
        var effect=new Destruction(900001,at,Kind.Tank,false,sim.Time-.4f,1<<4);
        sim.Destructions.Clear();sim.BattleScars.Clear();
        sim.Destructions.Add(effect);sim.BattleScars.Add(effect);
        ulong hash=sim.WorldHash();
        async Task Frame(string name)
        {
            participantViewChoice.Select(spectatorOwner+1);UpdateParticipantView();
            for(int i=0;i<3;i++)
            {
                QueueRedraw();await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            }
            await capture("destruction-view-"+name);
            if(sim.WorldHash()!=hash)throw new Exception("Destruction drawing mutated the world");
        }
        for(int owner=0;owner<6;owner++)
        {
            spectatorOwner=owner;
            if(ViewOwner!=owner||ViewerWitnessed(effect)!=(owner==4))
                throw new Exception($"Destruction witness leaked or disappeared for seat {owner}");
            pauseOnDestruction=true;
            if(PauseAfterDestruction()!=(owner==4))throw new Exception("Destruction pause disagrees with viewer");
            pauseOnDestruction=false;
            await Frame($"seat-{owner+1}");
        }
        spectatorOwner=4;sim.Visible[4,cell.X,cell.Y]=false;hash=sim.WorldHash();
        if(ViewerWitnessed(effect))throw new Exception("Destruction visible through current fog");
        await Frame("witness-now-hidden");
        spectatorOwner=-1;
        if(!ViewerWitnessed(effect)||!ViewerWitnessed(effect with{SeenBy=0}))
            throw new Exception("Full-map observer lost destruction events");
        await Frame("full-map");
        spectatorOwner=0;sim.Visible[0,cell.X,cell.Y]=true;hash=sim.WorldHash();
        if(ViewerWitnessed(effect))throw new Exception("New vision revealed an unwitnessed old event");
        sim.Destructions.Clear();sim.Time+=3;hash=sim.WorldHash();spectatorOwner=4;
        sim.Visible[4,cell.X,cell.Y]=true;hash=sim.WorldHash();
        await Frame("scar-only");
        GD.Print("DESTRUCTION_VIEW_OK six seats, full observer, current fog, historical witness, pause and world hash");
    }
    // Native movie fixture: prepared infrastructure, but paid queues, normal exit/rally
    // movement and complete ore deliveries. One fixed simulation tick per recorded frame.
    // Does not certify arbitrary city alleys, manual input, audio or foreground performance.
    private async Task AuditProductionRoutes()
    {
        rainEnvironment=false;nightEnvironment=false;reduceEnvironmentMotion=false;
        terrainComparisonCapture=true;
        for(int scene=0;scene<3;scene++)
        {
            int map=new[]{13,20,21}[scene];var faction=Factions.Playable[scene];
            sim=new Simulation(map,officeGarrisons:true){ComputerEnabled=false};
            sim.MutableUnits.RemoveAll(u=>!u.Building);selected.Clear();movementFeedback.Clear();
            terrainGeometry.Invalidate();RefreshTerrainStyle();
            var preferred=ScenicAnchor(sim.Map,2);
            bool Clear(Vector2 p)
            {
                for(int y=-4;y<=9;y++)for(int x=-4;x<=10;x++)
                    if(!sim.Terrain(Simulation.Cell(p+new Vector2(x,y)))||sim.ElevationAt(Simulation.Cell(p+new Vector2(x,y)))!=0)return false;
                return sim.Units.All(u=>u.Position.DistanceSquaredTo(p)>225);
            }
            var origin=(from x in Enumerable.Range(5,sim.Width-20) from y in Enumerable.Range(5,sim.Height-20)
                let p=new Vector2(x,y) where Clear(p) orderby p.DistanceSquaredTo(preferred) select p).First();
            sim.Teams[0].Faction=faction;sim.Teams[0].Credits=5000;
            Unit Structure(Kind kind,Vector2 offset)
            {var unit=sim.Spawn(0,kind,origin+offset);unit.Faction=faction;return unit;}
            Structure(Kind.PowerPlant,new(-3,-3));Structure(Kind.PowerPlant,new(-3,0));
            Structure(Kind.PowerPlant,new(-3,3));Structure(Kind.Barracks,new(0,-3));
            var factory=Structure(Kind.Factory,new(0,0));
            var refinery=Structure(Kind.Refinery,new(0,5));
            var ore=new Ore(100001,origin+new Vector2(5,5));sim.Ores.Add(ore);
            var miner=sim.Spawn(0,Kind.Harvester,origin+new Vector2(2,5));miner.Faction=faction;
            void Reveal(){for(int owner=0;owner<sim.Teams.Length;owner++)for(int x=0;x<sim.Width;x++)for(int y=0;y<sim.Height;y++)sim.Visible[owner,x,y]=sim.Explored[owner,x,y]=true;}
            Reveal();var commands=new BattleCommands(sim);
            void Submit(BattleCommand command){if(!commands.Execute(command,out var reason))throw new Exception("Production route command rejected: "+reason);}
            var rally=origin+new Vector2(7,0);
            Submit(new RallyCommand(0,factory.Id,rally));
            Submit(new RecruitCommand(0,factory.Id,Kind.Tank));
            Submit(new RecruitCommand(0,factory.Id,Kind.Tank));
            Submit(new MiningCommand(0,miner.Id,ore.Id));
            selected.Add(factory.Id);camera.Zoom=1.2f;camera.Offset=Vector2.Zero;
            camera.Offset=battleCenter-SurfacePoint(origin+new Vector2(2,2));
            int earnedBefore=sim.Teams[0].Earned,oreBefore=ore.Amount,deliveries=0;
            float lastDelivery=miner.LastVisualDeliveryAt;
            var produced=new System.Collections.Generic.Dictionary<int,Vector2>();
            float maximumCargo=0;
            for(int frame=0;frame<=900;frame++)
            {
                if(frame>0)sim.Tick(1f/30);
                Reveal();maximumCargo=Math.Max(maximumCargo,miner.Cargo);
                if(miner.LastVisualDeliveryAt>lastDelivery){deliveries++;lastDelivery=miner.LastVisualDeliveryAt;}
                foreach(var unit in sim.Units.Where(u=>u.Team==0&&u.Kind==Kind.Tank))
                    produced.TryAdd(unit.Id,unit.Position);
                ulong hash=sim.WorldHash();
                lastEvent=$"PRODUCTION / {faction} / {sim.Time:F1}s / deliveries {deliveries}";
                UpdateEconomyUI();QueueRedraw();
                await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                if(hash!=sim.WorldHash())throw new Exception("Production route drawing mutated world state");
            }
            var tanks=sim.Units.Where(u=>produced.ContainsKey(u.Id)).ToArray();
            if(tanks.Length!=2||factory.Queue.Count!=0||tanks.Any(u=>u.Position.DistanceTo(produced[u.Id])<2))
                throw new Exception($"Production/exit movement failed: {faction} tanks={tanks.Length} queue={factory.Queue.Count}");
            if(deliveries==0||maximumCargo<160||ore.Amount>=oreBefore||sim.Teams[0].Earned<=earnedBefore)
                throw new Exception($"Mining delivery failed: {faction} deliveries={deliveries} cargo={maximumCargo}");
            GD.Print($"PRODUCTION_ROUTE_OK map={map} faction={faction} seconds={sim.Time:F2} tanks={tanks.Length} deliveries={deliveries} mined={oreBefore-ore.Amount} earned={sim.Teams[0].Earned-earnedBefore} travel={string.Join(",",tanks.Select(u=>u.Position.DistanceTo(produced[u.Id]).ToString("F2")))}");
        }
        GD.Print("PRODUCTION_ROUTE_VIDEO_OK three maps/factions, paid queues, real exits/rallies and ore deliveries; not full city clearance or performance acceptance");
    }

    private async Task AuditMovementFeedback(Func<string,Task> capture)
    {
        bool savedMotion=reduceEnvironmentMotion;reduceEnvironmentMotion=false;
        // Adversarial cache inputs cover cases difficult to arrange reliably in a short live route.
        var probe=new Simulation(expandedMap:false){ComputerEnabled=false};
        probe.MutableUnits.RemoveAll(u=>!u.Building);
        var tank=probe.Spawn(0,Kind.Tank,new Vector2(10,10));
        var cache=new MovementFeedbackCache();
        var noStreets=Array.Empty<CityDistrictLayout.Road>();
        void Observe()=>cache.Observe(probe,-1,noStreets);
        Observe();tank.Path.Add(new Vector2(16,10));
        for(int i=0;i<12;i++){probe.Time+=1f/30;Observe();}
        if(cache.Tracks.Count!=0||cache.Puffs.Count!=0)throw new Exception("Blocked path emitted movement effects");
        for(int i=0;i<500;i++)
        {
            probe.Time+=1f/30;tank.Position=new Vector2(10+i%24*.3f,10);Observe();
            if(cache.Tracks.Count>MovementFeedbackCache.TrackCapacity||cache.Puffs.Count>MovementFeedbackCache.PuffCapacity)
                throw new Exception("Movement effect capacity exceeded");
        }
        if(cache.Tracks.Count==0)throw new Exception("Actual displacement emitted no tracks");
        int count=cache.Tracks.Count;probe.Time+=1f/30;tank.Position+=new Vector2(5,0);Observe();
        if(cache.Tracks.Count!=count)throw new Exception("Teleport bridged a ground trail");
        probe.Time-=2;Observe();
        if(cache.Tracks.Count!=0||cache.Puffs.Count!=0)throw new Exception("Replay seek retained old trails");
        for(int i=0;i<6;i++){probe.Time+=1f/30;tank.Position+=new Vector2(.3f,0);Observe();}
        cache.Observe(probe,1,noStreets);
        if(cache.Tracks.Count!=0||cache.Puffs.Count!=0)throw new Exception("Changing viewer retained movement history");
        Array.Clear(probe.Visible);
        for(int i=0;i<6;i++){probe.Time+=1f/30;tank.Position+=new Vector2(.3f,0);cache.Observe(probe,1,noStreets);}
        if(cache.Tracks.Count!=0)throw new Exception("Hidden vehicle emitted tracks");
        cache.Clear();tank.Faction=Faction.Resonance;Observe();
        for(int i=0;i<6;i++){probe.Time+=1f/30;tank.Position+=new Vector2(.3f,0);Observe();}
        if(cache.Tracks.Count!=0)throw new Exception("Hover tank emitted tread marks");
        cache.Clear();
        var repairVehicle=probe.Spawn(0,Kind.Medic,new Vector2(10,10));
        Observe();probe.Time+=1f/30;repairVehicle.Position+=new Vector2(.32f,0);Observe();
        if(cache.Tracks.Count!=1)throw new Exception("Ground repair vehicle did not leave wheel marks");
        cache.Clear();
        var marsh=new Simulation(16){ComputerEnabled=false};
        var wetCell=marsh.Map.Wetlands!.First(c=>marsh.Terrain(c));
        var wetTank=marsh.Spawn(0,Kind.Tank,(Vector2)wetCell-new Vector2(.16f,0));
        cache.Observe(marsh,-1,noStreets);marsh.Time+=1f/30;wetTank.Position+=new Vector2(.32f,0);
        cache.Observe(marsh,-1,noStreets);
        if(!cache.Puffs.Any(p=>p.Ground==MovementFeedbackCache.Surface.Wet))throw new Exception("Wetland movement did not emit wet feedback");
        cache.Clear();
        var painted=new[]{new CityDistrictLayout.Road(wetTank.Position-Vector2.Right,wetTank.Position+Vector2.Right,Array.Empty<Vector2>(),Array.Empty<Vector2>())};
        wetTank.Position=(Vector2)wetCell-new Vector2(.16f,0);
        cache.Observe(marsh,-1,painted);marsh.Time+=1f/30;wetTank.Position+=new Vector2(.32f,0);cache.Observe(marsh,-1,painted);
        if(cache.Tracks.Count!=1||cache.Tracks.Peek().Ground!=MovementFeedbackCache.Surface.Paved||cache.Puffs.Count!=0)
            throw new Exception("Paved road emitted soil dust");
        for(int i=0;i<730;i++){marsh.Time+=1f/30;cache.Observe(marsh,-1,painted);}
        if(cache.Tracks.Count!=0||cache.Puffs.Count!=0)throw new Exception("Stationary effects never expired");
        cache.Clear();
        GD.Print("MOVEMENT_CACHE_OK blocked path, bounds, teleport, rewind, viewer change, hidden units, hover, wet/paved surfaces, expiry");

        foreach(int map in new[]{13,20,21})
        {
            sim=new Simulation(map){ComputerEnabled=false};sim.MutableUnits.RemoveAll(u=>!u.Building);
            selected.Clear();movementFeedback.Clear();terrainComparisonCapture=true;
            terrainGeometry.Invalidate();RefreshTerrainStyle();
            var preferred=ScenicAnchor(sim.Map,2);
            bool ClearRoute(Vector2 origin)
            {
                for(int y=-4;y<=8;y++)for(int x=-2;x<=13;x++)
                {
                    var cell=Simulation.Cell(origin+new Vector2(x,y));
                    if(!sim.Terrain(cell)||sim.ElevationAt(cell)!=0)return false;
                }
                return sim.Units.All(u=>u.Position.DistanceSquaredTo(origin)>225);
            }
            var origin=(from x in Enumerable.Range(5,sim.Width-25) from y in Enumerable.Range(5,sim.Height-20)
                        let p=new Vector2(x,y) where ClearRoute(p)
                        orderby p.DistanceSquaredTo(preferred) select p).First();
            var movers=new System.Collections.Generic.List<Unit>();
            for(int faction=0;faction<3;faction++)
            {
                var at=origin+new Vector2(0,faction*3);
                foreach(var kind in new[]{Kind.Tank,Kind.Harvester})
                {
                    var unit=sim.Spawn(0,kind,at+(kind==Kind.Harvester?new Vector2(2,0):Vector2.Zero));
                    unit.Faction=Factions.Playable[faction];unit.Hp=unit.MaxHp;movers.Add(unit);
                }
                var factory=sim.Spawn(0,Kind.Factory,at+new Vector2(-2,-3));factory.Faction=Factions.Playable[faction];factory.Hp=factory.MaxHp;
            }
            var starts=movers.ToDictionary(u=>u.Id,u=>u.Position);
            foreach(var unit in movers)
                if(!battle.Commands.Execute(new PlayerUnitOrder(0,unit.Id,UnitAction.Move,-1,unit.Position+new Vector2(9,0),"Movement render route"),out var reason))
                    throw new Exception("Movement command rejected: "+reason);
            camera.Zoom=.8f;camera.Offset=Vector2.Zero;camera.Offset=battleCenter-SurfacePoint(origin+new Vector2(5,3));
            for(int frame=0;frame<=300;frame++)
            {
                if(frame is 100 or 160 or 260)
                {
                    var offset=frame==100?new Vector2(9,2):frame==160?new Vector2(0,2):Vector2.Zero;
                    foreach(var unit in movers)
                        if(!battle.Commands.Execute(new PlayerUnitOrder(0,unit.Id,UnitAction.Move,-1,starts[unit.Id]+offset,"Movement turn route"),out var reason))
                            throw new Exception("Turn command rejected: "+reason);
                }
                if(frame>0)for(int tick=0;tick<3;tick++)sim.Tick(1f/30);
                for(int owner=0;owner<sim.Teams.Length;owner++)for(int x=0;x<sim.Width;x++)for(int y=0;y<sim.Height;y++)
                    sim.Visible[owner,x,y]=sim.Explored[owner,x,y]=true;
                ulong hash=sim.WorldHash();
                QueueRedraw();await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                if(sim.WorldHash()!=hash)throw new Exception("Movement presentation mutated simulation");
                if(frame==90&&movers.Any(u=>u.Position.DistanceTo(starts[u.Id])<2))
                    throw new Exception("A commanded vehicle did not travel");
                if(frame is 0 or 20 or 50 or 90 or 140 or 210 or 300)await capture($"movement-{map}-{frame/10:D2}s");
            }
            if(movementFeedback.Tracks.Count==0)
                throw new Exception($"Live movement fixture failed: tracks={movementFeedback.Tracks.Count} reduced={reduceEnvironmentMotion} legacy={legacyEnvironment} moved={string.Join(",",movers.Select(u=>u.Position.DistanceTo(starts[u.Id]).ToString("F2")))}");
            camera.Zoom=1.2f;camera.Offset=Vector2.Zero;camera.Offset=battleCenter-SurfacePoint(origin+new Vector2(5,3));
            QueueRedraw();await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            await capture($"movement-{map}-near");
            GD.Print($"MOVEMENT_MAP_OK {map} tracks={movementFeedback.Tracks.Count} puffs={movementFeedback.Puffs.Count} moved={movers.Count}");
        }
        reduceEnvironmentMotion=true;QueueRedraw();
        await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
        if(movementFeedback.Tracks.Count!=0||movementFeedback.Puffs.Count!=0)throw new Exception("Movement cleanup retained effects");
        reduceEnvironmentMotion=savedMotion;
        GD.Print("MOVEMENT_RENDER_OK three factions on three maps, real commands and ticks, hash checks");
    }
    // Thirty simulated seconds per authored battle, using normal stats, commands and damage.
    // Reinforcement waves sustain the fixture; this is not a naturally produced economy or a balance test.
    private async Task AuditSustainedCombat(Func<string,Task> capture)
    {
        bool weatherComparison=OS.GetCmdlineUserArgs().Contains("--weather-combat-render");
        bool video=OS.GetCmdlineUserArgs().Contains("--sustained-combat-video");
        bool savedNight=nightEnvironment,savedRain=rainEnvironment;
        nightEnvironment=false;rainEnvironment=false;
        bool savedMotion=reduceEnvironmentMotion;reduceEnvironmentMotion=false;
        terrainComparisonCapture=true;SetProcess(false);
        foreach(int map in weatherComparison?new[]{14,21,38}:new[]{13,20,21})
        {
            sim=new Simulation(map){ComputerEnabled=false};
            sim.MutableUnits.RemoveAll(u=>!u.Building);selected.Clear();movementFeedback.Clear();
            terrainGeometry.Invalidate();RefreshTerrainStyle();
            var preferred=ScenicAnchor(sim.Map,2);
            bool ClearArena(Vector2 p)
            {
                for(int y=-8;y<=8;y++)for(int x=-12;x<=12;x++)
                {
                    var cell=Simulation.Cell(p+new Vector2(x,y));
                    if(!sim.Terrain(cell)||sim.ElevationAt(cell)!=0)return false;
                }
                return sim.Units.All(u=>u.Position.DistanceSquaredTo(p)>900);
            }
            var origin=(from x in Enumerable.Range(15,sim.Width-30) from y in Enumerable.Range(10,sim.Height-20)
                        let p=new Vector2(x,y) where ClearArena(p)
                        orderby p.DistanceSquaredTo(preferred) select p).First();
            void Reveal()
            {
                for(int owner=0;owner<sim.Teams.Length;owner++)for(int x=0;x<sim.Width;x++)for(int y=0;y<sim.Height;y++)
                    sim.Visible[owner,x,y]=sim.Explored[owner,x,y]=true;
            }
            void Wave()
            {
                for(int owner=0;owner<2;owner++)for(int faction=0;faction<3;faction++)
                foreach(var kind in new[]{Kind.Tank,Kind.Infantry,Kind.Rocket})
                {
                    if(sim.MobileCount(owner)>=64)continue;
                    float side=owner==0?-1:1;
                    float rank=kind==Kind.Tank?0:kind==Kind.Infantry?1:2;
                    var unit=sim.Spawn(owner,kind,origin+new Vector2(side*(3.5f+rank*.8f),(faction-1)*3+rank*.5f));
                    unit.Faction=Factions.Playable[faction];unit.Hp=unit.MaxHp;
                    if(!battle.Commands.Execute(new PlayerUnitOrder(owner,unit.Id,UnitAction.Advance,-1,origin+new Vector2(-side*4,(faction-1)*3),"Sustained combat fixture"),out var reason))
                        throw new Exception("Combat command rejected: "+reason);
                }
            }
            camera.Zoom=.8f;camera.Offset=Vector2.Zero;camera.Offset=battleCenter-SurfacePoint(origin);
            var shots=new System.Collections.Generic.HashSet<Shot>();
            var losses=new System.Collections.Generic.HashSet<int>();
            var windows=new int[3];int peakParticles=0,peakDestructions=0;
            async Task Frame()
            {
                ulong hash=sim.WorldHash();
                if(video)
                {
                    lastEvent=$"CONTINUOUS COMBAT / {sim.Map.Name} / {sim.Time:F1}s";
                    UpdateEconomyUI();
                }
                QueueRedraw();await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                if(sim.WorldHash()!=hash)throw new Exception("Combat drawing mutated simulation state");
                if(secondaryParticlesRemaining<0||secondaryParticlesRemaining>SecondaryParticleLimit||reservedDestructionParticles!=0||destructionGroupsRemaining!=0)
                    throw new Exception("Secondary particle allocation was exceeded or left pending");
                peakParticles=Math.Max(peakParticles,SecondaryParticleLimit-secondaryParticlesRemaining);
            }
            async Task WeatherFrames(int frame)
            {
                // A diagnostic warning is added only while time is frozen and removed
                // before combat resumes. Casualties still come from actual unit fire.
                var warning=new Shell(1,origin+new Vector2(5,-4),origin,sim.Time,sim.Time+1.2f);
                sim.Shells.Add(warning);
                ulong hash=sim.WorldHash();
                var points=sim.Units.Where(u=>u.Alive&&!u.Building&&CanView(u)).Take(12).Select(UnitScreen).ToArray();
                int?[]? baseline=null;
                try
                {
                    foreach(string mode in new[]{"day","night","rain"})
                    {
                        nightEnvironment=mode=="night";rainEnvironment=mode=="rain";
                        await Frame();
                        if(mode=="night"&&!NightEnvironmentActive||mode=="rain"&&!RainWeatherActive)
                            throw new Exception("Weather combat fixture used an unsupported map");
                        var picked=points.Select(p=>PickBattleUnit(sim.Units,p)?.Id).ToArray();
                        if(baseline!=null&&!baseline.SequenceEqual(picked))throw new Exception("Weather changed combat picking");
                        baseline??=picked;
                        if(!worldLabels.Any(label=>label.Critical&&label.Text==Loc.T("INCOMING")))
                            throw new Exception("Weather hid the combat danger warning");
                        if(mode=="rain"&&(rainDropsDrawn==0||rainDropsDrawn>240))
                            throw new Exception("Combat rain was missing or exceeded its budget");
                        await capture($"weather-combat-{map}-{frame/10:D2}s-{mode}");
                        if(hash!=sim.WorldHash())throw new Exception("Weather comparison changed combat state");
                    }
                    GD.Print($"WEATHER_COMBAT_FRAME_OK map={map} seconds={frame/10} hash={hash:x16} pickingPoints={points.Length} modes=day,night,rain warning=visible");
                }
                finally
                {
                    sim.Shells.Remove(warning);nightEnvironment=false;rainEnvironment=false;
                }
            }
            // Movie mode advances one simulation tick per rendered frame at --fixed-fps 30.
            // It omits still captures and synthetic stress so each segment is continuous combat.
            int frameScale=video?3:1;
            for(int frame=0;frame<=300*frameScale;frame++)
            {
                if(frame%(100*frameScale)==0&&frame<300*frameScale)Wave();
                if(frame>0)for(int tick=0;tick<(video?1:3);tick++)sim.Tick(1f/30);
                Reveal();
                foreach(var shot in sim.Shots)if(!shot.Heal&&shots.Add(shot))windows[Math.Min(2,frame/(100*frameScale))]++;
                foreach(var effect in sim.Destructions)losses.Add(effect.Id);
                peakDestructions=Math.Max(peakDestructions,sim.Destructions.Count);
                await Frame();
                if(!video&&(frame is 0 or 10 or 30 or 70 or 110 or 150 or 210 or 250 or 300))
                {
                    if(weatherComparison)await WeatherFrames(frame);
                    else await capture($"firefight-{map}-{frame/10:D2}s");
                }
            }
            if(windows.Any(value=>value==0)||losses.Count==0||Factions.Playable.Any(faction=>!shots.Any(shot=>shot.SourceFaction==faction)))
                throw new Exception("Combat fixture did not sustain all three factions and cause real casualties");
            GD.Print($"FIREFIGHT_MAP_OK {map} shots={shots.Count} losses={losses.Count} windows={string.Join(",",windows)} peakDestructions={peakDestructions} peakSecondaryParticles={peakParticles}");

            if(video)
            {
                GD.Print($"COMBAT_VIDEO_SEGMENT_OK map={map} simulationSeconds=30 renderFrames=901");
                continue;
            }

            // Explicit worst-case presentation stress, separate from the actual combat above.
            sim.Destructions.Clear();
            for(int i=0;i<64;i++)sim.Destructions.Add(new(900000+i,origin+new Vector2(i%8-3.5f,i/8-3.5f),Kind.Tank,false,sim.Time-.2f,1));
            for(int i=0;i<8;i++)
            {
                var building=sim.Spawn(0,Kind.Factory,origin+new Vector2(i%4*3-4.5f,i/4*9-4.5f));
                building.Hp=building.MaxHp*.2f;
            }
            movementFeedback.Puffs.Clear();
            for(int i=0;i<40;i++)movementFeedback.Puffs.Enqueue(new(origin+new Vector2(i%8-4,i/8-2),Vector2.Right,sim.Time,MovementFeedbackCache.Surface.Soil));
            await Frame();await capture($"firefight-{map}-dense-effects");
            if(secondaryParticlesRemaining!=0)throw new Exception("Dense fixture did not exercise the full shared particle limit");
            reduceEnvironmentMotion=true;
            await Frame();await capture($"firefight-{map}-reduced-effects");
            if(secondaryParticlesRemaining!=0)throw new Exception("Reduced fixture did not exercise its 32-particle limit");
            reduceEnvironmentMotion=false;
            sim.Time+=.5f;await Frame();await capture($"firefight-{map}-dense-smoke");
            GD.Print($"SECONDARY_BUDGET_OK {map} 64 losses plus damaged buildings and movement puffs; full=64 reduced=32");
        }
        if(video)
        {
            reduceEnvironmentMotion=savedMotion;nightEnvironment=savedNight;rainEnvironment=savedRain;movementFeedback.Clear();
            GD.Print("SUSTAINED_COMBAT_VIDEO_OK maps=13,20,21 simulationSeconds=90; continuous combat, not performance or audio acceptance");
            return;
        }
        if(weatherComparison)
        {
            reduceEnvironmentMotion=savedMotion;nightEnvironment=savedNight;rainEnvironment=savedRain;movementFeedback.Clear();
            GD.Print("WEATHER_COMBAT_OK three supported maps, 30 simulation seconds, three factions, same-state weather comparisons, picking, warning and particle budgets; not a frame-rate or human readability verdict");
            return;
        }
        // Glacier Sound has traversable raised ground; the coastal arena need not have level 2 cells.
        sim=new Simulation(20){ComputerEnabled=false};sim.MutableUnits.RemoveAll(u=>!u.Building);
        terrainGeometry.Invalidate();RefreshTerrainStyle();
        for(int owner=0;owner<sim.Teams.Length;owner++)for(int x=0;x<sim.Width;x++)for(int y=0;y<sim.Height;y++)
            sim.Visible[owner,x,y]=sim.Explored[owner,x,y]=true;
        var high=(from x in Enumerable.Range(1,sim.Width-2) from y in Enumerable.Range(1,sim.Height-2)
                  let cell=new Vector2I(x,y) where sim.Terrain(cell)&&sim.ElevationAt(cell)>0
                  select (Vector2)cell).First();
        sim.Destructions.Clear();sim.BattleScars.Clear();
        var groundVictim=sim.Spawn(0,Kind.Tank,high);
        var airVictim=sim.Spawn(0,Kind.Wisp,high+new Vector2(2,0));
        sim.ApplyDamage(groundVictim,groundVictim.MaxHp*2);sim.ApplyDamage(airVictim,airVictim.MaxHp*2);
        sim.Time+=.4f;camera.Zoom=1.2f;camera.Offset=Vector2.Zero;camera.Offset=battleCenter-SurfacePoint(high);
        using(var shot=await EffectShot())SaveEffectShot(shot,"firefight-highland-ground-air");
        sim.Time+=3;sim.MutableUnits.RemoveAll(u=>!u.Alive);
        using(var shot=await EffectShot())SaveEffectShot(shot,"firefight-highland-scar");
        if(groundDecorations.Count==0||groundDecorationFlush!=groundDecorations.Count)
            throw new Exception("Raised scar did not flush with the terrain");
        reduceEnvironmentMotion=savedMotion;nightEnvironment=savedNight;rainEnvironment=savedRain;movementFeedback.Clear();
        GD.Print("SUSTAINED_COMBAT_OK three maps, three factions, 30 simulation seconds each, actual casualties and bounded secondary effects");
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
