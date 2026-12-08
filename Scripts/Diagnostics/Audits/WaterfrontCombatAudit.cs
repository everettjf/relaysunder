// WaterfrontCombatAudit.cs — 在沉没巨城实景中框选被遮挡车辆、采矿、交战并重放同一批命令。
// 学习顺序：InputFeelAudit、ReplayRecorder、LandscapeRenderer。仅诊断构建调用。
// 使用方式：游戏线程按 30 Hz 推进；截图与录像写 capture-dir。性能测试单独读取回放，不录屏。
using Godot;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace SignalFront;

public partial class Main
{
    private static string WaterfrontOutput()
    {
        string path=OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith("--capture-dir="))?["--capture-dir=".Length..]
            ??ProjectSettings.GlobalizePath("user://waterfront-review");
        Directory.CreateDirectory(path);
        return Path.GetFullPath(path);
    }

    private void CenterWaterfront(Vector2 at,float zoom)
    {
        camera.Zoom=zoom;
        camera.Offset=Vector2.Zero;
        camera.Offset=battleCenter-SurfacePoint(at)+new Vector2(0,35);
    }

    // Play the same camera move for the movie and both performance baselines.
    private void WaterfrontCombatCamera(int tick)
    {
        float blend=Mathf.SmoothStep(0,1,Math.Clamp((tick-120)/480f,0,1));
        CenterWaterfront(new Vector2(193,160).Lerp(new(194,164),blend),.8f+blend*.32f);
    }

    private async Task AuditWaterfrontCombat(Func<string,Task> capture)
    {
        string output=WaterfrontOutput();
        bool movie=OS.GetCmdlineUserArgs().Contains("--waterfront-video");
        paused=false;leftClickOrders=false;mutedAudio=true;terrainComparisonCapture=true;
        SetProcess(false);SetProcessInput(true);SetProcessUnhandledInput(true);
        nightEnvironment=false;rainEnvironment=false;reduceEnvironmentMotion=false;
        sim=new Simulation(21,officeGarrisons:true){ComputerEnabled=false};
        sim.MutableUnits.RemoveAll(u=>!u.Building);
        selected.Clear();dragging=false;RefreshTerrainStyle();
        WaterfrontCombatCamera(0);
        var junction=new Vector2(193,160);
        var tank=sim.Spawn(0,Kind.Tank,new(193,156));
        var escort=sim.Spawn(0,Kind.Tank,new(193,154));
        var miner=sim.Spawn(0,Kind.Harvester,new(201,167));
        var refinery=sim.Spawn(0,Kind.Refinery,new(205,169));
        var ore=new Ore(801,new(201,168));
        sim.Ores.Add(ore);
        var enemy=sim.Spawn(1,Kind.Tank,new(193,173));
        sim.RefreshVision();
        // Keep both the route and the waterfront in view; only initial scouting
        // is staged. Subsequent movement, fog and damage belong to the simulation.
        foreach(var unit in new[]{tank,escort,miner,refinery,enemy})
            if(!sim.Terrain(Simulation.Cell(unit.Position)))throw new InvalidDataException($"Waterfront spawn blocked {unit.Kind} at {unit.Position}");
        void Send(InputEvent e)
        {
            using(e)
            using(var physical=e.XformedBy(GetViewport().GetFinalTransform()))
                GetViewport().PushInput(physical,false);
        }
        async Task Frame()
        {
            UpdateEconomyUI();QueueRedraw();
            await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
        }
        await Frame();await Frame();
        // Find a truly covered starting cell on the street, using the same alpha
        // silhouette as production. Moving the fixture precedes replay recording.
        var street=Enumerable.Range(151,9).Select(y=>new Vector2(193,y))
            .Where(p=>sim.CanMoveTo(tank,p)&&p.DistanceTo(escort.Position)>1.2f);
        bool Behind(Vector2 at)=>landscape.Any(item=>item.Kind>=LandscapeObjectKind.Apartment&&
            item.Position.X+item.Position.Y+item.Footprint.X+item.Footprint.Y>at.X+at.Y&&
            LandscapeCoversPoint(LandscapeDisplayFrame(item),LandscapeBuildingBounds(item),SurfacePoint(at)));
        tank.Position=street.First(Behind);
        sim.RefreshVision();
        // The test crew has previously scouted the street. Preserve exploration
        // across replay; normal unit sight still controls new enemy observations.
        for(int y=145;y<=176;y++)for(int x=178;x<=211;x++)sim.Explored[0,x,y]=true;
        await Frame();
        var recorder=new ReplayRecorder(SaveGame.Encode);
        recorder.Start(sim,"Rules only",true,1,false);
        var bounds=UnitSelectionBounds(tank).Merge(UnitSelectionBounds(escort)).Grow(2);
        Send(new InputEventMouseButton{Position=bounds.Position,ButtonIndex=MouseButton.Left,Pressed=true,ButtonMask=MouseButtonMask.Left});
        Send(new InputEventMouseMotion{Position=bounds.End,Relative=bounds.Size,ButtonMask=MouseButtonMask.Left});
        await Frame();await Frame();
        if(!previewBoxIds.Contains(tank.Id)||!landscapeOccludedUnits.Contains(tank.Id))
            throw new InvalidDataException($"Box lost its hidden tank at {tank.Position}, focus={string.Join(',',landscapeFocusUnits.Select(f=>f.Unit.Id))} screen={UnitScreen(tank)} visible={CanView(tank)} preview={string.Join(',',previewBoxIds)} faded={string.Join(',',landscapeOccludedUnits)}");
        await capture("waterfront-box-preview");
        if(movie)
            for(int frame=0;frame<15;frame++)
            {
                await Frame();
                using var image=GetViewport().GetTexture().GetImage();
                if(image.SaveJpg(Path.Combine(output,$"frame-{frame:D4}.jpg"),.92f)!=Error.Ok)
                    throw new IOException("Failed to save selection preview frame");
            }
        Send(new InputEventMouseButton{Position=bounds.End,ButtonIndex=MouseButton.Left,Pressed=false});
        if(!selected.SetEquals(new[]{tank.Id,escort.Id}))throw new InvalidDataException("Released selection disagrees with waterfront preview");
        var destination=SurfacePoint(new(193,164));
        Send(new InputEventMouseButton{Position=destination,ButtonIndex=MouseButton.Right,Pressed=true,ButtonMask=MouseButtonMask.Right});
        Send(new InputEventMouseButton{Position=destination,ButtonIndex=MouseButton.Right,Pressed=false});
        if(sim.Replay.Count<2)throw new InvalidDataException("Native right-click did not order the convoy");
        void Order(Unit u,UnitAction action,int target,Vector2 at)
        {
            if(!battle.Commands.Execute(new PlayerUnitOrder(u.Team,u.Id,action,target,at,"Waterfront engagement"),out var reason))
                throw new InvalidDataException(reason);
        }
        Order(miner,UnitAction.Harvest,ore.Id,ore.Position);
        int initialCredits=sim.Teams[0].Earned;
        bool crossed=false,fired=false,loaded=false;
        for(int tick=0;tick<900;tick++)
        {
            if(tick==330)Order(enemy,UnitAction.Advance,-1,junction+Vector2.Down*3);
            recorder.BeforeTick(sim);sim.Tick(1f/30);recorder.AfterTick(sim);
            crossed|=tank.Position.Y>160;
            fired|=sim.Shots.Count>0||sim.Shells.Count>0||enemy.Hp<enemy.MaxHp;
            loaded|=miner.Cargo>0;
            if(tick%2!=0)continue;
            WaterfrontCombatCamera(tick);
            if(movie)
            {
                await Frame();
                using var image=GetViewport().GetTexture().GetImage();
                if(image.SaveJpg(Path.Combine(output,$"frame-{15+tick/2:D4}.jpg"),.92f)!=Error.Ok)
                    throw new IOException("Failed to save waterfront video frame");
            }
            else if(tick%60==0)await Frame();
        }
        var log=recorder.Finish(sim,"Rules only",true,1);
        ReplayIO.Save(log,Path.Combine(output,"waterfront.replay.json"));
        var replay=new ReplaySession(log);replay.Step(901);
        int earned=sim.Teams[0].Earned-initialCredits;
        if(!replay.Verified||!replay.Finished||!crossed||!fired||!loaded||earned==0)
            throw new InvalidDataException($"Waterfront replay={replay.Status} crossed={crossed} shots={fired} loaded={loaded} earned={earned} miner={miner.Position} cargo={miner.Cargo} action={miner.Action}");
        GD.Print($"WATERFRONT_COMBAT_OK ticks=900 hashes={log.Hashes.Count} orders={log.Entries.Count} earned={earned} crossed={crossed} fire={fired} box={tank.Id},{escort.Id} videoFrames={(movie?465:0)}");
    }

    // Inventory only file-backed, already-resident texture RIDs after timing.
    // Use actual GPU format and mip dimensions; keep unsupported formats explicit.
    private static object WaterfrontTextureFootprint()
    {
        var device=RenderingServer.GetRenderingDevice();
        var totals=new Dictionary<string,long>();
        var unknown=new HashSet<string>();
        var seen=new HashSet<Rid>();
        var dirs=new Stack<string>();
        dirs.Push("res://Assets/");
        while(dirs.TryPop(out string? dir))
        foreach(string entry in ResourceLoader.ListDirectory(dir))
        {
            string path=dir+entry;
            if(entry.EndsWith('/')){dirs.Push(path);continue;}
            if(!ResourceLoader.HasCached(path)||ResourceLoader.GetCachedRef(path) is not Texture2D texture)continue;
            Rid rid=RenderingServer.TextureGetRdTexture(texture.GetRid());
            if(!rid.IsValid||!seen.Add(rid))continue;
            using var f=device.TextureGetFormat(rid);
            string format=f.Format.ToString().ToUpperInvariant();
            bool compressed=format.StartsWith("BC")||format.StartsWith("ASTC4X4");
            int bytes=compressed?(format.StartsWith("BC1")||format.StartsWith("BC4")?8:16):
                format.StartsWith("R8G8B8A8")||format.StartsWith("B8G8R8A8")?4:
                format.StartsWith("R8G8")?2:format.StartsWith("R8")?1:0;
            if(bytes==0){unknown.Add(format);continue;}
            long size=0;
            for(int level=0;level<f.Mipmaps;level++)
            {
                long w=Math.Max(1,f.Width>>level),h=Math.Max(1,f.Height>>level);
                size+=compressed?((w+3)/4)*((h+3)/4)*bytes:w*h*bytes;
            }
            totals[path]=size;
        }
        return new{bytes=totals.Values.Sum(),resident=totals.Count,unknown=unknown.Order().ToArray(),textures=totals};
    }

    // No viewport readback or video encoder during measurement. Warm the exact
    // camera/renderer before playing 900 ticks at two render frames per tick.
    private async Task MeasureWaterfrontReplay(string path)
    {
        string output=WaterfrontOutput();
        var replay=new ReplaySession(ReplayIO.Load(path));
        sim=replay.Sim;sim.Recording=false;
        paused=false;mutedAudio=true;terrainComparisonCapture=true;SetProcess(false);
        nightEnvironment=false;rainEnvironment=false;reduceEnvironmentMotion=false;
        // Use a borderless drawable at native screen size. macOS fullscreen Spaces
        // can otherwise report the startup window override for an entire run.
        var window=GetWindow();
        await WaitForWindowMode(Window.ModeEnum.Windowed);
        int screen=window.CurrentScreen;
        var expected=DisplayServer.ScreenGetSize(screen);
        window.Borderless=true;
        window.Position=DisplayServer.ScreenGetPosition(screen);
        window.Size=expected;
        RefreshTerrainStyle();WaterfrontCombatCamera(0);window.GrabFocus();
        async Task Present(){QueueRedraw();await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);}
        for(int frame=0;frame<300;frame++)await Present();
        var pixels=GetViewport().GetTexture().GetSize();
        if(pixels!=(Vector2)expected)
            throw new InvalidDataException($"Native drawable {pixels} differs from screen {expected}");
        var intervals=new double[1800];int unfocused=0;
        long previous=Stopwatch.GetTimestamp();
        for(int frame=0;frame<intervals.Length;frame++)
        {
            if((frame&1)==0)replay.Step(1);
            WaterfrontCombatCamera(frame/2);
            await Present();
            long now=Stopwatch.GetTimestamp();
            intervals[frame]=Stopwatch.GetElapsedTime(previous,now).TotalMilliseconds;
            previous=now;
            if(!GetWindow().HasFocus())unfocused++;
        }
        var sorted=intervals.Order().ToArray();
        if(GetViewport().GetTexture().GetSize()!=pixels)
            throw new InvalidDataException("Native drawable changed during the benchmark");
        var result=new{p95=sorted[1709],p99=sorted[1781],max=sorted[^1],unfocused,width=pixels.X,height=pixels.Y,
            textureEstimate=WaterfrontTextureFootprint(),adapter=RenderingServer.GetVideoAdapterName(),graphics=graphicsQuality.ToString(),verified=replay.Verified,
            finished=replay.Finished,world=sim.WorldHash().ToString("X16"),samples=intervals};
        File.WriteAllText(Path.Combine(output,"frames.json"),JsonSerializer.Serialize(result));
        if(!replay.Verified||!replay.Finished||unfocused!=0)
            throw new InvalidDataException($"Waterfront benchmark invalid replay={replay.Status} unfocused={unfocused}");
        GD.Print($"WATERFRONT_PERF_OK frames=1800 warmup=300 p95={result.p95:F3} p99={result.p99:F3} pixels={pixels} hash={result.world}");
    }
}
