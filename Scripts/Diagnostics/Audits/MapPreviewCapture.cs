// MapPreviewCapture.cs — 定位实景锚点并生成地图预览图片。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：ScenicAnchor、GenerateMapPreviews。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
namespace SignalFront;

// Authoring command: capture the same battle renderer used by a match, with the same map data and
// environment resources. The map picker loads these deterministic images rather than maintaining a
// second, prettier illustration of terrain that the player will never see in a match.
public partial class Main
{
    private static Vector2 ScenicAnchor(MapDefinition map,int view)
    {
        if(view==0)return map.PlayerStart??new Vector2(map.Width*.25f,map.Height*.5f);
        if(view==1)return map.Relay??new Vector2(map.Width*.5f,map.Height*.5f);
        if(map.Landscape is {Length:>0})
        {
            var buildings=map.Landscape.Where(o=>o.Kind>=LandscapeObjectKind.Apartment).ToArray();
            // A nearest-to-center building can be an isolated roadside outpost.
            // Show a real neighbourhood; ties remain stable and favor central sites.
            if(buildings.Length>0)return buildings
                .OrderByDescending(o=>buildings.Count(other=>other.Position.DistanceSquaredTo(o.Position)<=324))
                .ThenBy(o=>o.Position.DistanceSquaredTo(new Vector2(map.Width/2f,map.Height/2f)))
                .First().Position;
        }
        if(map.Plateaus is {Length:>0})
        {
            var plateau=map.Plateaus[0];
            return new Vector2(plateau.X+plateau.Width*.5f,plateau.Y+plateau.Height*.5f);
        }
        if(map.Water is {Length:>0})
        {
            var water=map.Water[map.Water.Length/2];
            return new Vector2(water.X,water.Y)+new Vector2(3,3);
        }
        if(map.Rocks.Length>0)return (Vector2)map.Rocks[map.Rocks.Length/2]+new Vector2(3,3);
        return new Vector2(map.Width*.7f,map.Height*.65f);
    }

    private async Task GenerateMapPreviews()
    {
        try
        {
            // Authoring images must not inherit the desktop's aspect ratio or the
            // player's larger window preference. Keep the canonical 16:10 camera canvas.
            SetProcess(false);pauseWhenUnfocused=false;
            await WaitForWindowMode(Window.ModeEnum.Windowed);
            var captureSize=new Vector2I(1600,1000);GetWindow().Size=captureSize;
            for(int settle=0;settle<6;settle++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            if(GetWindow().Size!=captureSize)throw new InvalidOperationException("Preview capture window did not reach 1600x1000");
            var output=ProjectSettings.GlobalizePath("res://Assets/Previews");
            Directory.CreateDirectory(output);
            ui.Visible=false;menu.Visible=false;sidebar.Visible=false;mapPicker.Visible=false;
            running=true;paused=true;terrainComparisonCapture=true;selected.Clear();
            int captures=0;
            for(int index=OS.GetCmdlineUserArgs().Contains("--atlas-previews")?WorldAtlas.FirstIndex:0;index<Maps.All.Length;index++)
            {
                var definition=Maps.All[index];
                var participants=WorldAtlas.Contains(index)?new MatchParticipants(MatchParticipants.FreeForAll(definition.Players).Players,battlefield:(ParticipantMap)(index-WorldAtlas.FirstIndex+5)):null;
                sim=new Simulation(index,participants:participants,officeGarrisons:true){ComputerEnabled=false};
                for(int team=0;team<sim.Teams.Length;team++)
                for(int x=0;x<sim.Width;x++)for(int y=0;y<sim.Height;y++)
                    sim.Visible[team,x,y]=sim.Explored[team,x,y]=true;
                terrainGeometry.Invalidate();RefreshTerrainStyle();
                var map=Maps.All[index];
                for(int view=0;view<ScenicViews.Length;view++)
                {
                    var anchor=(view,map.Name) switch
                    {
                        (2,"Sunken Megalopolis")=>new Vector2(193,160),
                        (2,"Verdant Coast")=>new Vector2(18,72),
                        _=>ScenicAnchor(map,view)
                    };
                    camera.Zoom=view==0?1.08f:.86f;
                    var projected=ViewportOrigin()+new Vector2((anchor.X-anchor.Y)*scale.X,(anchor.X+anchor.Y)*scale.Y);
                    camera.Offset=ScreenSize*.5f-projected*camera.Zoom;
                    for(int settle=0;settle<3;settle++)
                    {
                        QueueRedraw();
                        await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                    }
                    using var full=GetViewport().GetTexture().GetImage();
                    int width=full.GetWidth(),height=full.GetHeight();
                    var crop=new Rect2I(0,Math.Max(0,(height-width*9/16)/2),width,Math.Min(height,width*9/16));
                    using var frame=full.GetRegion(crop);
                    frame.Resize(800,450,Image.Interpolation.Lanczos);
                    var path=ProjectSettings.GlobalizePath(ScenicPath(index,view));
                    if(frame.SavePng(path)!=Error.Ok)throw new IOException($"Could not save {path}");
                    captures++;
                    GD.Print($"MAP_SCENIC_CAPTURE map={index} view={ScenicViews[view]} anchor={anchor} path={path}");
                }
            }
            GD.Print($"MAP_SCENIC_OK {captures} actual-battle captures");
            QuitWithAudio();
        }
        catch(Exception error){GD.PrintErr("MAP_SCENIC_FAILED "+error);QuitWithAudio(1);}
    }
}
