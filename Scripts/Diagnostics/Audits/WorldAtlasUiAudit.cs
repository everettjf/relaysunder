// WorldAtlasUiAudit.cs — 检查世界图集在大厅与实景中的展示。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：AuditWorldAtlasUi。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
namespace SignalFront;
// 本分文件负责：检查世界图集在大厅与实景中的展示；与同名 partial 类型共享状态。
public partial class Main
{
    private async Task AuditWorldAtlasUi()
    {
        try
        {
            // Actual map-17 failure: this centerline endpoint is well inside an
            // eight-sided ribbon, despite the engine ray test returning false.
            Vector2[] ribbon={new(131.76f,14.544f),new(131.76f,26.456f),new(131.456f,26.76f),new(130.544f,26.76f),
                new(130.24f,26.456f),new(130.24f,14.544f),new(130.544f,14.24f),new(131.456f,14.24f)};
            foreach(var polygon in new[]{ribbon,ribbon.Reverse().ToArray()})
            {
                if(!CityDistrictLayout.ContainsConvexPoint(new(131,18.58f),polygon)||
                    !CityDistrictLayout.ContainsConvexPoint(new(131.76f,20),polygon)||
                    CityDistrictLayout.ContainsConvexPoint(new(132,20),polygon)||
                    CityDistrictLayout.ContainsConvexPoint(new(131.7f,14.3f),polygon))
                    throw new Exception("Convex city boundary regression");
            }
            GD.Print("CITY_CONVEX_BOUNDARY_OK interior/edge/exterior/bevel/both-windings");
            SetProcess(false);GetWindow().GrabFocus();nightEnvironment=false;rainEnvironment=false;reduceEnvironmentMotion=true;
            await WaitForWindowMode(Window.ModeEnum.Windowed);
            GetWindow().Size=new Vector2I(1280,800);
            var output=ProjectSettings.GlobalizePath("res://.build-cache/world-atlas");Directory.CreateDirectory(output);
            // Exercise the real single-player entry before the multiplayer picker loop.
            // Constructor-only fixtures cannot prove that the player-facing entry enables offices.
            mapChoice.Select(WorldAtlas.FirstIndex);StartMatch();sim.ComputerEnabled=false;
            VerifyDefaultOfficeMatch();
            GD.Print("OFFICE_DEFAULT_SINGLE_OK current-save/normal-entry");
            for(int index=WorldAtlas.FirstIndex;index<Maps.All.Length;index++)
            {
                var map=Maps.All[index];running=false;ui.Visible=true;ShowMenu();ShowMapPicker();
                mapPickerRows[index].EmitSignal(Button.SignalName.Pressed);
                if(pickerPreview.Map!=map||!mapPickerRows[index].Visible)throw new Exception("Atlas map absent from picker: "+map.Name);
                SetPickerMode(1);MapPickerConfirm();
                if(map.Players>2)
                {
                    if(!participantLobby.Visible||participantCount.Selected+2!=map.Players||participantBattlefield.Selected!=index-WorldAtlas.FirstIndex+5)
                        throw new Exception("Map confirmation did not select its multiplayer layout: "+map.Name);
                }
                else
                {participantCount.Select(0);RefreshParticipantRows();participantBattlefield.Select(index-WorldAtlas.FirstIndex+5);}
                var players=ReadParticipantLobby();
                participantLobby.Hide();ui.Visible=false;menu.Visible=false;sidebar.Visible=false;mapPicker.Visible=false;
                SetStartingFunds(5000);StartParticipantMatch(players);sim.ComputerEnabled=false;
                VerifyDefaultOfficeMatch();
                ui.Visible=false;menu.Visible=false;sidebar.Visible=false;mapPicker.Visible=false;
                foreach(var seat in players.Players)
                {
                    var shown=ParticipantBattlefield.StartForMap(players.Players.Count,seat.SpawnSlot,players.Battlefield,true);
                    if(sim.Base(seat.Id).Position!=shown)throw new Exception("Lobby start disagrees with match");
                }
                running=true;paused=true;terrainComparisonCapture=true;selected.Clear();
                if(index==21)
                {
                    var office=sim.Offices.First(o=>o.Plot.Capacity==2);
                    var soldier=sim.Spawn(0,Kind.Infantry,office.Plot.Entrance);sim.RefreshVision();
                    if(!battle.Commands.Execute(new EnterOfficeCommand(0,soldier.Id,office.Plot.Id),out var error))throw new Exception(error);
                    sim.Tick(1f/30);
                    if(!office.Occupants.Contains(soldier))throw new Exception("Normal match command gateway failed to enter office");
                    VerifyDefaultOfficeMatch();
                    GD.Print("OFFICE_DEFAULT_COMMAND_OK multiplayer/actual-entry/current-save");
                }
                for(int owner=0;owner<sim.Teams.Length;owner++)for(int y=0;y<sim.Height;y++)for(int x=0;x<sim.Width;x++)
                    sim.Visible[owner,x,y]=sim.Explored[owner,x,y]=true;
                ulong beforeLandscape=sim.WorldHash();
                terrainGeometry.Invalidate();RefreshTerrainStyle();
                if(sim.WorldHash()!=beforeLandscape)throw new Exception("Landscape rebuild changed simulation state");
                var officeHeights=sim.Offices.Select(o=>(Capacity:o.Plot.Capacity,
                    Height:LandscapeBodyHeight(map.Landscape![o.Plot.Id-1]))).ToArray();
                foreach(var smaller in officeHeights)
                foreach(var larger in officeHeights)
                    if(smaller.Capacity<larger.Capacity&&smaller.Height>=larger.Height)
                        throw new Exception($"Office silhouette reverses capacity scale on map {index}");
                foreach(var cell in cityDistrict.RoadClearance)
                    if(!sim.Terrain(cell)||sim.ElevationAt(cell)!=0)
                        throw new Exception($"City street paints blocked/raised terrain on map {index}: {cell}");
                // Verify the actual expanded geometry, not just the centerline
                // field: pavements and joints must fit the reserved clear corridor.
                foreach(var point in cityDistrict.Roads.SelectMany(r=>r.Shoulder)
                    .Concat(cityDistrict.SidewalkJoints.SelectMany(j=>new[]{j.A,j.B})))
                    if(!cityDistrict.RoadClearance.Contains(Simulation.Cell(point)))
                        throw new Exception($"City sidewalk leaves its verified corridor on map {index}: {point}");
                foreach(var road in cityDistrict.Roads)
                {
                    if(road.Surface.Length!=8||road.Shoulder.Length!=8||
                        !CityDistrictLayout.ContainsConvexPoint(road.A,road.Surface)||!CityDistrictLayout.ContainsConvexPoint(road.B,road.Surface))
                        throw new Exception($"City beveled road lost its connected endpoint on map {index}");
                    foreach(var polygon in new[]{road.Surface,road.Shoulder})
                    for(int edge=0;edge<polygon.Length;edge++)for(int sample=0;sample<=8;sample++)
                    {
                        var point=polygon[edge].Lerp(polygon[(edge+1)%polygon.Length],sample/8f);
                        if(!cityDistrict.RoadClearance.Contains(Simulation.Cell(point)))
                            throw new Exception($"City bevel paints outside walkable corridor on map {index}");
                    }
                }
                foreach(var marking in cityDistrict.Markings)
                    if(!sim.Terrain(Simulation.Cell(marking.A))||!sim.Terrain(Simulation.Cell(marking.B)))
                        throw new Exception($"City marking paints an obstacle on map {index}");
                foreach(var segment in cityDistrict.CenterDashes.Concat(cityDistrict.DrainBars))
                foreach(var point in new[]{segment.A,segment.A.Lerp(segment.B,.5f),segment.B})
                    if(!cityDistrict.RoadClearance.Contains(Simulation.Cell(point))||!sim.Terrain(Simulation.Cell(point)))
                        throw new Exception("Street detail leaves walkable corridor");
                foreach(var dash in cityDistrict.CenterDashes)
                    if(!cityDistrict.Roads.Any(r=>CityDistrictLayout.ContainsConvexPoint(dash.A,r.Surface)&&CityDistrictLayout.ContainsConvexPoint(dash.B,r.Surface)))
                    {
                        foreach(var road in cityDistrict.Roads.Where(r=>Geometry2D.GetClosestPointToSegment(dash.A,r.A,r.B).DistanceSquaredTo(dash.A)<4))
                            GD.Print($"CITY_DASH_BOUNDARY road={road.A}/{road.B} polygon={string.Join(';',road.Surface)} contains={CityDistrictLayout.ContainsConvexPoint(dash.A,road.Surface)}/{CityDistrictLayout.ContainsConvexPoint(dash.B,road.Surface)}");
                        throw new Exception($"Center dash leaves asphalt on map {index}: {dash.A}/{dash.B}");
                    }
                foreach(var bar in cityDistrict.DrainBars)
                foreach(var road in cityDistrict.Roads)
                    if(CityDistrictLayout.ContainsConvexPoint(bar.A,road.Surface)||CityDistrictLayout.ContainsConvexPoint(bar.B,road.Surface))
                        throw new Exception($"Drain grate overlaps roadway on map {index}: {bar.A} to {bar.B}, road {road.A} to {road.B}");
                foreach(var patch in cityDistrict.LotPatches)
                {
                    if(!sim.Terrain(patch.Cell)||sim.ElevationAt(patch.Cell)!=0||cityDistrict.RoadClearance.Contains(patch.Cell)||
                        patch.Corners.Any(p=>Simulation.Cell(p)!=patch.Cell))
                        throw new Exception($"Lot finish leaves its walkable plot margin on map {index}");
                    if(patch.Finish==CityDistrictLayout.LotFinish.Lawn&&sim.Offices.Any(o=>o.Plot.Entrance.DistanceSquaredTo(patch.Cell)<2.1f))
                        throw new Exception("Office entrance is covered by a lawn patch");
                }
                foreach(var crossing in cityDistrict.Crossings)
                foreach(var stripe in crossing.Stripes)
                foreach(var point in stripe)
                    if(!sim.Terrain(Simulation.Cell(point))||sim.ElevationAt(Simulation.Cell(point))!=0||
                        !cityDistrict.Roads.Any(r=>CityDistrictLayout.ContainsConvexPoint(point,r.Surface)))
                        throw new Exception($"Crosswalk leaves flat asphalt on map {index}: {point}");
                foreach(var court in cityDistrict.Courtyards)
                {
                    bool connected=false;
                    for(int y=-3;y<=3;y++)for(int x=-3;x<=3;x++)
                    {
                        var cell=Simulation.Cell(court.Center)+new Vector2I(x,y);
                        if(!sim.Terrain(cell)||sim.ElevationAt(cell)!=0||cityDistrict.RoadClearance.Contains(cell))
                            throw new Exception($"Courtyard covers an obstacle or road on map {index}");
                        foreach(var step in new[]{Vector2I.Up,Vector2I.Down,Vector2I.Left,Vector2I.Right})
                            connected|=cityDistrict.RoadClearance.Contains(cell+step);
                    }
                    if(!connected||court.Lawns.Length!=4||sim.Map.Ore.Any(p=>p.DistanceSquaredTo(court.Center)<144))
                        throw new Exception($"Courtyard lacks street access or covers a resource site on map {index}");
                    foreach(var lawn in court.Lawns)
                        if(lawn.Any(p=>!CityDistrictLayout.ContainsConvexPoint(p,court.Paving)))
                            throw new Exception("Courtyard lawn leaves its paving");
                }
                GD.Print($"CITY_COURTYARDS map={index} count={cityDistrict.Courtyards.Count} walkable=true");
                GD.Print($"CITY_DISTRICT_OK map={index} connectedPlots={cityDistrict.ConnectedPlots} roadRuns={cityDistrict.Roads.Count} sidewalkJoints={cityDistrict.SidewalkJoints.Count} dashes={cityDistrict.CenterDashes.Count} drainBars={cityDistrict.DrainBars.Count} lotPatches={cityDistrict.LotPatches.Count} markings={cityDistrict.Markings.Count} crossings={cityDistrict.Crossings.Count} hashUnchanged=true");
                var anchors=new List<(string Name,Vector2 Position)>{("city",ScenicAnchor(map,2)),("center",map.Relay!.Value)};
                var hill=map.Plateaus!.OrderByDescending(p=>p.Level).First();anchors.Add(("highland",new(hill.X+hill.Width/2f,hill.Y)));
                if(cityDistrict.Crossings.Count>0)anchors.Add(("crossing",cityDistrict.Crossings[0].Junction));
                if(index is 13 or 20 or 21&&cityDistrict.Courtyards.Count>0)
                    anchors.Add(("courtyard",cityDistrict.Courtyards[0].Center));
                var samples=new List<double>();metrics.measureDrawSubmission=true;
                foreach(var (name,anchor) in anchors)
                {
                    // Exercise cache invalidation across actual viewport sizes,
                    // in addition to the camera pan/zoom and replacement worlds.
                    if(index is 13 or 20 or 21)
                    {
                        GetWindow().Size=name=="center"?new Vector2I(1360,900):new Vector2I(1280,800);
                        await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                    }
                    camera.Zoom=name=="crossing"?1.2f:.9f;
                    camera.Offset=ScreenSize*.5f-BattleCameraTransform.Project(anchor,ViewportOrigin())*camera.Zoom;
                    for(int frame=0;frame<12;frame++)
                    {
                        double before=metrics.drawSubmissionMilliseconds;
                        QueueRedraw();await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                        if(frame>=3)samples.Add(metrics.drawSubmissionMilliseconds-before);
                    }
                    if(cityLines.PendingSegments!=0||cityLines.Submissions>cityLines.SegmentsSubmitted)
                        throw new Exception("City line submission left pending geometry or expanded calls");
                    GD.Print($"CITY_LINE_BATCH map={index} view={name} segments={cityLines.SegmentsSubmitted} calls={cityLines.Submissions}");
                    if(index is 13 or 20 or 21&&name=="city")
                    {
                        // Compare the former individual calls with batching in the
                        // same viewport and frozen world, not captures from another
                        // resolution or run. The reference switch is diagnostic-only.
                        cityLines.DrawIndividually=true;
                        for(int frame=0;frame<3;frame++){QueueRedraw();await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);}
                        using var reference=GetViewport().GetTexture().GetImage();
                        int individualCalls=cityLines.Submissions;
                        cityLines.DrawIndividually=false;
                        for(int frame=0;frame<3;frame++){QueueRedraw();await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);}
                        using var batched=GetViewport().GetTexture().GetImage();
                        bool identical=reference.GetData().AsSpan().SequenceEqual(batched.GetData());
                        if(!identical)
                        {
                            reference.SavePng(Path.Combine(output,$"{index:D2}-line-reference.png"));
                            batched.SavePng(Path.Combine(output,$"{index:D2}-line-batched.png"));
                            throw new Exception($"City batching changed pixels on map {index}");
                        }
                        if(cityLines.Submissions>=individualCalls&&individualCalls>0)
                            throw new Exception("City batching did not reduce native submissions");
                        GD.Print($"CITY_LINE_PIXEL_OK map={index} individualCalls={individualCalls} batchedCalls={cityLines.Submissions} exactPixels=true");
                    }
                    GD.Print($"WATER_CHUNK_VIEW map={index} view={name} vertices={waterVerticesShaded}/{waterWorld.Length} tiles={waterTilesVisited}/{sim.Water.Count} chunks={waterChunksDrawn}");
                    if(index is 13 or 20 or 21)
                    {
                        // Freeze several nonzero animation phases as well as still
                        // water; each pair shares the same camera, world and clock.
                        float savedTime=sim.Time;
                        try
                        {
                            reduceEnvironmentMotion=false;
                            foreach(float phase in new[]{0f,17.25f,83.5f})
                            {
                                sim.Time=phase;
                                // Capture the cache first: rebuilding the reference
                                // first would conceal a missed origin/topology invalidation.
                                drawFullWaterReference=false;
                                for(int frame=0;frame<3;frame++){QueueRedraw();await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);}
                                using var culled=GetViewport().GetTexture().GetImage();
                                drawFullWaterReference=true;
                                for(int frame=0;frame<3;frame++){QueueRedraw();await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);}
                                using var reference=GetViewport().GetTexture().GetImage();
                                drawFullWaterReference=false;
                                if(!reference.GetData().AsSpan().SequenceEqual(culled.GetData()))
                                {
                                    reference.SavePng(Path.Combine(output,$"{index:D2}-{name}-{phase}-water-reference.png"));
                                    culled.SavePng(Path.Combine(output,$"{index:D2}-{name}-{phase}-water-culled.png"));
                                    throw new Exception($"Water chunking changed pixels on map {index}, view {name}, phase {phase}");
                                }
                                GD.Print($"WATER_CHUNK_PIXEL_OK map={index} view={name} phase={phase} window={GetWindow().Size} coastCache=true exactPixels=true");
                            }
                        }
                        finally
                        {
                            sim.Time=savedTime;reduceEnvironmentMotion=true;drawFullWaterReference=false;
                        }
                        for(int frame=0;frame<3;frame++){QueueRedraw();await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);}
                    }
                    // This regression protects terrain culling when far from the original screen origin.
                    if(!terrainView.HasPoint(BattleCameraTransform.Project(anchor,ViewportOrigin())))throw new Exception("Camera culled the visible world anchor");
                    using var image=GetViewport().GetTexture().GetImage();
                    if(image.SavePng(Path.Combine(output,$"{index:D2}-{name}.png"))!=Error.Ok)throw new IOException("Atlas audit capture failed");
                }
                samples.Sort();
                GD.Print($"ATLAS_DRAW_PHASES {index} terrain={drawAdditionalPhaseMilliseconds.Y:F2} economy={drawAdditionalPhaseMilliseconds.Z:F2} water={metrics.drawPhaseMilliseconds.X:F2} units={metrics.drawPhaseMilliseconds.Y:F2} fogEffects={metrics.drawPhaseMilliseconds.Z:F2} labels={metrics.drawPhaseMilliseconds.W:F2} waterDetail={waterPhaseCosts}");
                GD.Print($"ATLAS_UI_MAP_OK {index} {map.Name} owners={players.Players.Count} drawMedianMs={samples[samples.Count/2]:F2} drawP95Ms={samples[(int)(samples.Count*.95)]:F2}");
            }
            GD.Print($"WORLD_ATLAS_UI_OK {WorldAtlas.Briefs.Length} map selections, multiplayer configurations, cameras and three baseline views per map plus available crossings");QuitWithAudio();
        }
        catch(Exception e){GD.PrintErr("WORLD_ATLAS_UI_FAILED "+e);QuitWithAudio(1);}
    }
    // Runs on the game thread after each real start path has rebound the command/query session.
    private void VerifyDefaultOfficeMatch()
    {
        if(!sim.OfficeGarrisonsEnabled||sim.Offices.Count!=OfficePlot.FromMap(sim.Map).Length)
            throw new Exception("Normal atlas match did not enable its configured office plots");
        var restored=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(sim.Snapshot())));
        if(!restored.OfficeGarrisonsEnabled||restored.WorldHash()!=sim.WorldHash())
            throw new Exception("Normal office match cannot resume its current save");
    }
}
