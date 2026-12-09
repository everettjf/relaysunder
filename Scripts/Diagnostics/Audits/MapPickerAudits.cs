// MapPickerAudits.cs — 检查地图选择器的内存使用、预览和绘制。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：AuditMapPickerMemory、AuditMapPickerRendering。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SignalFront;

// 本分文件负责：检查地图选择器的内存使用、预览和绘制；与同名 partial 类型共享状态。
public partial class Main
{
    private async Task AuditMapPickerMemory()
    {
        running=false;ShowMenu();SetProcess(false);GetWindow().GrabFocus();
        for(int settle=0;settle<3;settle++)await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
        double baselineVideo=RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.VideoMemUsed);
        double baselineTexture=RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TextureMemUsed);
        double baselineTextureMonitor=Performance.GetMonitor(Performance.Monitor.RenderTextureMemUsed);
        long baselineRss=System.Diagnostics.Process.GetCurrentProcess().WorkingSet64;
        int original=mapChoice.Selected,samples=0;
        double peakVideo=baselineVideo;
        double peakTexture=baselineTexture;
        double peakTextureMonitor=baselineTextureMonitor;
        int invalidTextureSamples=0,invalidMonitorSamples=0;
        var invalidTextureValues=new List<string>();
        static bool ValidMemory(double bytes)=>double.IsFinite(bytes)&&bytes>=0&&bytes<1024.0*1024*1024*1024;
        long peakRss=baselineRss;
        ShowMapPicker();
        for(int index=0;index<Maps.All.Length;index++)
        {
            MapPickerSelect(index);
            for(int view=0;view<3;view++)
            {
                SetPickerView(view);
                await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                if(pickerScenic.Texture==null)throw new Exception($"Map {index} view {view} failed to load");
                peakVideo=Math.Max(peakVideo,RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.VideoMemUsed));
                double textureSample=RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TextureMemUsed);
                double monitorSample=Performance.GetMonitor(Performance.Monitor.RenderTextureMemUsed);
                if(ValidMemory(textureSample))peakTexture=Math.Max(peakTexture,textureSample);
                else
                {
                    invalidTextureSamples++;
                    if(invalidTextureValues.Count<5)invalidTextureValues.Add($"{index}/{view}:{textureSample}");
                }
                if(ValidMemory(monitorSample))peakTextureMonitor=Math.Max(peakTextureMonitor,monitorSample);else invalidMonitorSamples++;
                peakRss=Math.Max(peakRss,System.Diagnostics.Process.GetCurrentProcess().WorkingSet64);
                samples++;
            }
        }
        double finalVideo=RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.VideoMemUsed);
        double finalTexture=RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TextureMemUsed);
        double finalTextureMonitor=Performance.GetMonitor(Performance.Monitor.RenderTextureMemUsed);
        long finalRss=System.Diagnostics.Process.GetCurrentProcess().WorkingSet64;
        MapPickerCancel();
        await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
        await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
        double closedVideo=RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.VideoMemUsed);
        if(mapChoice.Selected!=original)throw new Exception("Memory audit changed the selected map");
        string MemoryValue(double bytes)=>ValidMemory(bytes)?$"{bytes/1048576.0:F2}":"unavailable";
        GD.Print($"MAP_PICKER_MEMORY_AUDIT views={samples} resolution={GetWindow().Size} textureBeforeMB={MemoryValue(baselineTexture)} texturePeakValidMB={MemoryValue(peakTexture)} textureAfterMB={MemoryValue(finalTexture)} textureInvalid={invalidTextureSamples} textureInvalidExamples={string.Join(',',invalidTextureValues)} monitorBeforeMB={MemoryValue(baselineTextureMonitor)} monitorPeakValidMB={MemoryValue(peakTextureMonitor)} monitorAfterMB={MemoryValue(finalTextureMonitor)} monitorInvalid={invalidMonitorSamples} videoBeforeMB={MemoryValue(baselineVideo)} videoPeakMB={MemoryValue(peakVideo)} videoAfterMB={MemoryValue(finalVideo)} videoClosedMB={MemoryValue(closedVideo)} rssBeforeMB={baselineRss/1048576.0:F2} rssPeakMB={peakRss/1048576.0:F2} rssAfterMB={finalRss/1048576.0:F2}; renderer memory and process RSS, no screenshot capture");
        QuitWithAudio();return;
    }

    private async Task AuditMapPickerRendering(Func<string,Task> capture)
    {
        running=false;ShowMenu();SetProcess(false);
        var pickerSwitchMs=new List<double>();
        var pickerViewMs=new List<double>();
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
            var pickerStarted=System.Diagnostics.Stopwatch.GetTimestamp();
            mapPickerRows[index].EmitSignal(Button.SignalName.Pressed);
            pickerSwitchMs.Add(System.Diagnostics.Stopwatch.GetElapsedTime(pickerStarted).TotalMilliseconds);
            if(pickerPending!=index||pickerPreview.Map!=Maps.All[index])throw new Exception("Map picker did not preview the clicked map");
            if(pickerMode!=0||!pickerScenic.Visible||pickerScenic.Texture==null)throw new Exception($"Map {index} has no scenic battle capture");
            if(!pickerPreview.Compact||!pickerPreview.Visible||!pickerScenic.GetRect().Encloses(pickerPreview.GetRect()))throw new Exception("Scenic overview is missing or outside the image");
            if(pickerView!=FeaturedScenicView(Maps.All[index]))throw new Exception($"Map {index} did not open at its featured terrain view");
            for(int view=0;view<3;view++)
            {
                var viewStarted=System.Diagnostics.Stopwatch.GetTimestamp();
                SetPickerView(view);
                pickerViewMs.Add(System.Diagnostics.Stopwatch.GetElapsedTime(viewStarted).TotalMilliseconds);
                if(pickerScenic.Texture==null||pickerScenic.Texture.GetWidth()!=800||pickerScenic.Texture.GetHeight()!=450)
                    throw new Exception($"Map {index} scenic view {view} is absent or the wrong size");
            }
            SetPickerView(FeaturedScenicView(Maps.All[index]));
            if(mapChoice.Selected!=original)throw new Exception("Browsing the map list changed the match before confirmation");
            if(!pickerStats.Text.Contains($"{Maps.All[index].Width} x {Maps.All[index].Height}"))throw new Exception("Map picker stats do not describe the previewed map");
            GetWindow().GrabFocus();
            await capture($"map-picker-{index}");
            SetPickerMode(1);
            if(pickerScenic.Visible||!pickerPreview.Visible||pickerPreview.ShowHeight)throw new Exception("Tactical preview mode failed");
            if(index>=10)
            {
                SetPickerMode(2);
                if(!pickerPreview.ShowHeight||!pickerPreview.Visible)throw new Exception("Height preview mode failed");
                OnPickerPreviewInput(new InputEventMouseMotion{Position=pickerPreview.Size*.5f});
                if(!pickerFacts.Text.Contains("H0")&&!pickerFacts.Text.Contains("H1")&&!pickerFacts.Text.Contains("H2"))
                    throw new Exception("Height preview hover does not report the cell elevation");
                if(index==11)
                {
                    var map=Maps.All[index];
                    var wet=map.Wetlands!.First(tile=>!map.Rocks.Contains(tile)&&!(map.Water??System.Array.Empty<Vector2I>()).Contains(tile));
                    const float legend=26f,pad=10f;
                    float step=Mathf.Min((pickerPreview.Size.X-pad*2)/map.Width,(pickerPreview.Size.Y-legend-pad*2)/map.Height);
                    var extent=new Vector2(map.Width,map.Height)*step;
                    var origin=new Vector2((pickerPreview.Size.X-extent.X)*.5f,pad+(pickerPreview.Size.Y-legend-pad*2-extent.Y)*.5f);
                    OnPickerPreviewInput(new InputEventMouseMotion{Position=origin+((Vector2)wet+Vector2.One*.5f)*step});
                    if(!pickerFacts.Text.Contains(Loc.T("shallow wetland · walkable")))
                        throw new Exception("Walkable shallow wetland is not identified by height hover");
                }
                OnPickerPreviewInput(new InputEventMouseMotion{Position=new Vector2(-2,-2)});
                if(pickerFacts.Text!=pickerFactsBase)throw new Exception("Height preview hover did not reset outside the map");
                await capture($"map-picker-height-{index}");
                SetPickerMode(1);
            }
            await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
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
        // The preview and the growing 13-row map list must still fit at a full-HD window size
        // in both supported languages, including the longer Chinese map descriptions.
        var pickerLanguage=Loc.Language;
        GetWindow().Size=new Vector2I(1920,1080);
        for(int settle=0;settle<8;settle++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
        foreach(var language in new[]{GameLanguage.English,GameLanguage.SimplifiedChinese})
        {
            Loc.SetLanguage(language,ui);RefreshMenuLanguage();
            ShowMapPicker();MapPickerSelect(12);
            await capture($"map-picker-1920-{language}");
            if(!new Rect2(Vector2.Zero,ScreenSize).Encloses(pickerBox.GetGlobalRect()))
                throw new Exception($"Map picker leaves 1920x1080 viewport in {language}");
            SetPickerMode(2);await capture($"map-picker-height-1920-{language}");
            MapPickerCancel();
        }
        Loc.SetLanguage(pickerLanguage,ui);RefreshMenuLanguage();
        GetWindow().Size=new Vector2I(1280,800);
        for(int settle=0;settle<8;settle++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
        // Confirming applies the browsed map and closes the page.
        ShowMapPicker();
        mapPickerRows[3].EmitSignal(Button.SignalName.Pressed);
        MapPickerConfirm();
        if(mapPicker.Visible||mapChoice.Selected!=3||!mapEntryButton.Text.Contains(Maps.All[3].Name))
            throw new Exception("Confirming a map did not apply it to the home screen");
        mapChoice.Select(original);SyncMapEntry();
        pickerSwitchMs.Sort();pickerViewMs.Sort();
        GD.Print($"MAP_PICKER_SWITCH_MS n={pickerSwitchMs.Count} median={pickerSwitchMs[pickerSwitchMs.Count/2]:F2} max={pickerSwitchMs[^1]:F2} viewN={pickerViewMs.Count} viewMedian={pickerViewMs[pickerViewMs.Count/2]:F2} viewMax={pickerViewMs[^1]:F2}; synchronous UI and texture selection, not full presentation latency");
        GD.Print($"MAP_PICKER_OK {Maps.All.Length} actual maps, list-driven preview, confirm applies and cancel closes");
        QuitWithAudio();return;
    }

    private static bool Near(Color a,Color b,float tolerance)
        =>Mathf.Abs(a.R-b.R)<tolerance&&Mathf.Abs(a.G-b.G)<tolerance&&Mathf.Abs(a.B-b.B)<tolerance;
}
