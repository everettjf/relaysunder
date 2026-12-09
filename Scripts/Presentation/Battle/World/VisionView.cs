// VisionView.cs — 绘制战争迷雾并更新小地图可见区域。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：DrawSmoothFog、DrawFogSurround、DrawFogAndMinimap、MinimapVisibility。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
namespace SignalFront;
// 本分文件负责：绘制战争迷雾并更新小地图可见区域；与同名 partial 类型共享状态。
public partial class Main
{
    private ImageTexture? fogOverlay;
    private Image? fogPixels;
    private readonly Vector2[] fogVertices=new Vector2[4];
    private byte[] fogStates=Array.Empty<byte>();
    private bool fogExpanded;
    private bool smoothFogEnabled=!OS.GetCmdlineUserArgs().Contains("--legacy-fog-art");
    private readonly Vector2[] fogUvs={Vector2.Zero,Vector2.Right,Vector2.One,Vector2.Down};
    private readonly Color[] fogColors={Colors.White,Colors.White,Colors.White,Colors.White};
    private static readonly Color FogTint=new("263746");
    private Color FogColor(bool explored)=>sim.ExpandedMap?new Color(FogTint,explored?.38f:.58f):
        explored?new Color(FogTint,.7f):new Color("354958");
    private void DrawSmoothFog()
    {
        bool resize=fogOverlay==null||fogOverlay.GetWidth()!=sim.Width||fogOverlay.GetHeight()!=sim.Height;
        if(resize)
        {
            fogStates=new byte[sim.Width*sim.Height];fogPixels?.Dispose();
            fogPixels=Image.CreateEmpty(sim.Width,sim.Height,false,Image.Format.Rgba8);
        }
        bool changed=resize||fogExpanded!=sim.ExpandedMap;fogExpanded=sim.ExpandedMap;
        int viewer=ViewOwner;
        for(int y=0;y<sim.Height;y++)for(int x=0;x<sim.Width;x++)
        {
            byte state=viewer<0||sim.Visible[viewer,x,y]?(byte)0:sim.Explored[viewer,x,y]?(byte)1:(byte)2;
            int index=y*sim.Width+x;if(fogStates[index]!=state){fogStates[index]=state;changed=true;}
        }
        if(changed)
        {
            var pixels=fogPixels!;
            for(int y=0;y<sim.Height;y++)for(int x=0;x<sim.Width;x++)
            {
                byte state=fogStates[y*sim.Width+x];
                pixels.SetPixel(x,y,state==0?new Color(FogTint,0):FogColor(state==1));
            }
            if(resize){fogOverlay?.Dispose();fogOverlay=ImageTexture.CreateFromImage(pixels);}else fogOverlay!.Update(pixels);
        }
        // Texture pixel centres coincide with logical cells; linear filtering softens only terrain shading.
        // Entity visibility, targeting, exploration and minimap remain governed by the original discrete grid.
        fogVertices[0]=Project(new(-.5f,-.5f));fogVertices[1]=Project(new(sim.Width-.5f,-.5f));
        fogVertices[2]=Project(new(sim.Width-.5f,sim.Height-.5f));fogVertices[3]=Project(new(-.5f,sim.Height-.5f));
        DrawPolygon(fogVertices,fogColors,fogUvs,fogOverlay);
        DrawFogSurround();
    }
    // Extend the edge texels into the surrounding scenery, so shroud does not reveal a
    // rectangular map cut-out. These pixels never affect entity visibility or targeting.
    private void DrawFogSurround()
    {
        if(fogOverlay==null)return;
        var topLeft=Unproject(Vector2.Zero);var topRight=Unproject(new(ScreenSize.X,0));
        var bottomLeft=Unproject(new(0,ScreenSize.Y));var bottomRight=Unproject(ScreenSize);
        float minX=Mathf.Min(Mathf.Min(topLeft.X,topRight.X),Mathf.Min(bottomLeft.X,bottomRight.X))-2;
        float minY=Mathf.Min(Mathf.Min(topLeft.Y,topRight.Y),Mathf.Min(bottomLeft.Y,bottomRight.Y))-2;
        float maxX=Mathf.Max(Mathf.Max(topLeft.X,topRight.X),Mathf.Max(bottomLeft.X,bottomRight.X))+2;
        float maxY=Mathf.Max(Mathf.Max(topLeft.Y,topRight.Y),Mathf.Max(bottomLeft.Y,bottomRight.Y))+2;
        float[] xs={Mathf.Min(minX,-.5f),-.5f,sim.Width-.5f,Mathf.Max(maxX,sim.Width-.5f)};
        float[] ys={Mathf.Min(minY,-.5f),-.5f,sim.Height-.5f,Mathf.Max(maxY,sim.Height-.5f)};
        var points=new Vector2[4];var uv=new Vector2[4];
        for(int y=0;y<3;y++)for(int x=0;x<3;x++)
        {
            if(x==1&&y==1)continue;
            points[0]=new(xs[x],ys[y]);points[1]=new(xs[x+1],ys[y]);
            points[2]=new(xs[x+1],ys[y+1]);points[3]=new(xs[x],ys[y+1]);
            for(int i=0;i<4;i++)
            {
                uv[i]=new(Mathf.Clamp((points[i].X+.5f)/sim.Width,.5f/sim.Width,1-.5f/sim.Width),
                    Mathf.Clamp((points[i].Y+.5f)/sim.Height,.5f/sim.Height,1-.5f/sim.Height));
                points[i]=Project(points[i]);
            }
            DrawPolygon(points,fogColors,uv,fogOverlay);
        }
    }
    private void DrawFogAndMinimap()
    {
        if(!running)return;
        if(smoothFogEnabled)DrawSmoothFog();
        else for(int y=0;y<sim.Height;y++)
        {
            int x=0;
            while(x<sim.Width)
            {
                if(ViewerCellVisible(x,y)){x++;continue;}
                int start=x;bool explored=ViewerCellExplored(x,y);
                while(++x<sim.Width&&!ViewerCellVisible(x,y)&&ViewerCellExplored(x,y)==explored){}
                var first=Project(new(start,y));var last=Project(new(x-1,y));
                DrawColoredPolygon(new[]{first+new Vector2(0,sim.ExpandedMap?-12:-12.5f),last+new Vector2(sim.ExpandedMap?21:21.5f,0),last+new Vector2(0,sim.ExpandedMap?12:12.5f),first+new Vector2(sim.ExpandedMap?-21:-21.5f,0)},
                    FogColor(explored));
            }
        }
        // Bounds are communicated by the minimap and placement feedback; scenery fills the viewport.
        foreach(var ore in sim.Ores.Where(o=>ViewerExplored(o.Position)))
        {
            int amount=ViewerOreAmount(ore);
            // Remembered ore reads dimmer than visible ore, but it still has to clear the contrast floor on the
            // label's own outline: #877b62 measured 4.46:1 at 12 px and the canvas-text check failed it.
            WorldLabel(Project(ore.Position)+new Vector2(0,22),amount<0?"?":$"{amount}",12,ViewerVisible(ore.Position)?new Color("e7b967"):new Color("8d8168"));
        }
    }
    private int MinimapVisibility(int x,int y)=>MinimapVisibility(x,y,ViewOwner);
    private MapDefinition? minimapWetlandMap;
    private HashSet<Vector2I> minimapWetlands=new();
    private int MinimapVisibility(int x,int y,int viewer)
    {
        var cell=new Vector2I(x,y);
        bool visible=viewer<0||sim.Visible[viewer,x,y];
        bool explored=viewer<0||sim.Explored[viewer,x,y];
        if(!explored)return sim.ExpandedMap?(sim.Water.Contains(cell)?5:6):0;
        if(sim.Water.Contains(cell))return visible?4:3;
        if(RememberedRock(cell,viewer))return visible?8:7;
        if(minimapWetlands.Contains(cell))return visible?10:9;
        if(sim.ElevationAt(cell)>0)return visible?12:11;
        return visible?2:1;
    }
    private static readonly Color[] MinimapPalette={new("0a151d"),new("2c3544"),new("46546a"),new("193c52"),new("28799a"),new("173343"),new("303b40"),
        new("47505b"),new("77828d"),new("24473f"),new("3f806c"),new("655843"),new("ac9469")};
    private ImageTexture? minimapTerrain;
    private Image? minimapPixels;
    private byte[] minimapStates=Array.Empty<byte>();
    private byte[] minimapNextStates=Array.Empty<byte>();
    // Game-thread scratch data, rebuilt for every draw: same-tick commands, observer
    // changes and same-sized replacement worlds must never reuse stale intelligence.
    // Bulk terrain layers avoid several hash lookups per cell; office observations
    // are read once per plot, rather than once per occupied footprint cell.
    private void BuildMinimapStates(int viewer)
    {
        var world=sim;int width=world.Width,height=world.Height;
        if(minimapWetlandMap!=world.Map)
        {
            minimapWetlandMap=world.Map;
            minimapWetlands=(world.Map.Wetlands??Array.Empty<Vector2I>()).ToHashSet();
        }
        if(minimapNextStates.Length!=width*height)minimapNextStates=new byte[width*height];
        var next=minimapNextStates;var elevation=world.Elevation;
        for(int i=0;i<next.Length;i++)next[i]=(byte)(elevation[i]>0?12:2);
        void Paint(Vector2I cell,byte state)
        {
            if(cell.X>=0&&cell.Y>=0&&cell.X<width&&cell.Y<height)
                next[cell.Y*width+cell.X]=state;
        }
        foreach(var cell in minimapWetlands)Paint(cell,10);
        foreach(var cell in sim.Rocks)Paint(cell,8);
        if(sim.OfficeGarrisonsEnabled)foreach(var office in sim.Offices)
        {
            var plot=office.Plot;
            bool standing=battle.Queries.Office(viewer,plot.Id)?.Health!=0;
            for(int y=0;y<plot.Footprint.Y;y++)for(int x=0;x<plot.Footprint.X;x++)
            {
                var cell=Simulation.Cell(plot.Position)+new Vector2I(x,y);
                Paint(cell,standing?(byte)8:minimapWetlands.Contains(cell)?(byte)10:sim.ElevationAt(cell)>0?(byte)12:(byte)2);
            }
        }
        foreach(var cell in sim.Water)Paint(cell,4);
        if(viewer<0)return;
        var explored=world.Explored;var visible=world.Visible;bool expanded=world.ExpandedMap;
        for(int y=0;y<height;y++)for(int x=0;x<width;x++)
        {
            int index=y*width+x;
            if(!explored[viewer,x,y])next[index]=expanded?(next[index]==4?(byte)5:(byte)6):(byte)0;
            else if(!visible[viewer,x,y])next[index]--;
        }
    }
    private void DrawMinimapTerrain(Rect2 bounds,int viewer,CanvasItem canvas)
    {
        bool resize=minimapTerrain==null||minimapTerrain.GetWidth()!=sim.Width||minimapTerrain.GetHeight()!=sim.Height;
        if(resize)
        {
            minimapStates=new byte[sim.Width*sim.Height];
            minimapPixels?.Dispose();minimapPixels=Image.CreateEmpty(sim.Width,sim.Height,false,Image.Format.Rgba8);
        }
        bool changed=resize;
        BuildMinimapStates(viewer);
        // Compare current logical states even after a same-size match or observer switch.
        // Moving markers remain separate; unchanged terrain never uploads a texture.
        int width=sim.Width;
        for(int index=0;index<minimapNextStates.Length;index++)
        {
            byte state=minimapNextStates[index];
            if(!resize&&minimapStates[index]==state)continue;
            minimapStates[index]=state;minimapPixels!.SetPixel(index%width,index/width,MinimapPalette[state]);changed=true;
        }
        if(resize){minimapTerrain?.Dispose();minimapTerrain=ImageTexture.CreateFromImage(minimapPixels!);}
        else if(changed)minimapTerrain!.Update(minimapPixels!);
        canvas.DrawTextureRect(minimapTerrain!,bounds,false);
    }
    private ImageTexture? cachedCircleTexture;
    private void DrawCachedDot(Vector2 center,float radius,Color color,CanvasItem? canvas=null)
    {
        if(cachedCircleTexture==null)
        {
            using var pixels=Image.CreateEmpty(16,16,false,Image.Format.Rgba8);
            for(int y=0;y<16;y++)for(int x=0;x<16;x++)
            {
                float distance=new Vector2(x+.5f-8,y+.5f-8).Length();
                pixels.SetPixel(x,y,new Color(1,1,1,Mathf.Clamp(8-distance,0,1)));
            }
            cachedCircleTexture=ImageTexture.CreateFromImage(pixels);
        }
        (canvas??this).DrawTextureRect(cachedCircleTexture,new Rect2(center-Vector2.One*radius,Vector2.One*radius*2),false,color);
    }
    // Replays, observers and every rule set before revision 25 keep the map; a player needs a working radar.
    private bool MinimapAvailable=>tutorial!=null||replayUi.Session!=null||IsParticipantSpectator||ViewOwner<0||sim.RadarOnline(ViewOwner);
    private void DrawMinimap(CanvasItem canvas)
    {
        if(!running)return;
        long sectionStarted=metrics.measureDrawSubmission?System.Diagnostics.Stopwatch.GetTimestamp():0;
        var corner=minimapOrigin;var cell=minimapCell;int viewer=ViewOwner;
        canvas.DrawRect(MinimapPanel,UiPalette.Panel);
        bool available=MinimapAvailable;
        canvas.DrawString(font,corner-new Vector2(0,5),Loc.T(available?"MAP / CLICK TO VIEW":"Radar offline"),HorizontalAlignment.Left,-1,12,UiPalette.Secondary);
        DrawMinimapTerrain(MinimapBounds,viewer,canvas);
        // Revision 25: without a powered radar station the player's map is dark - the explored ground shows
        // faintly, but no unit, ore or event is drawn and the map cannot be clicked.
        if(!available)
        {
            canvas.DrawRect(MinimapBounds,new Color(0.03f,0.05f,0.06f,.86f));
            for(float y=MinimapBounds.Position.Y+2;y<MinimapBounds.End.Y;y+=4)
                canvas.DrawLine(new Vector2(MinimapBounds.Position.X,y),new Vector2(MinimapBounds.End.X,y),new Color(.3f,.45f,.5f,.08f+.04f*MathF.Sin(y*.7f+sim.Time*6)),1);
            string reason=Loc.T(sim.Units.Any(u=>u.Team==viewer&&u.Alive&&u.Kind==Kind.Radar&&u.Ready)?"RADAR OFFLINE / restore power":"NO RADAR / build a radar station");
            float width=font.GetStringSize(reason,HorizontalAlignment.Left,-1,12).X;
            canvas.DrawString(font,MinimapBounds.GetCenter()+new Vector2(-width/2,4),reason,HorizontalAlignment.Left,-1,12,new Color(UiPalette.Warning));
            return;
        }
        if(metrics.measureDrawSubmission){minimapPhaseMilliseconds.X=(float)System.Diagnostics.Stopwatch.GetElapsedTime(sectionStarted).TotalMilliseconds;sectionStarted=System.Diagnostics.Stopwatch.GetTimestamp();}
        // The minimap dot carries the grade too: a rich seam is a bigger, brighter mark than a poor one, so the
        // map can be read for where the ore actually is before scouting every field.
        foreach(var ore in sim.Ores.Where(o=>ViewerOreAmount(o)!=0&&ViewerExplored(o.Position)))
            DrawCachedDot(corner+ore.Position*cell,ore.Grade==OreGrade.Rich?3:ore.Grade==OreGrade.Poor?1.6f:2,
                new Color(ore.Grade==OreGrade.Rich?"f7dd93":ore.Grade==OreGrade.Poor?"a98b52":"e7b967"),canvas);
        DrawTechSitesOnMinimap(canvas,corner,cell);
        DrawBridgesOnMinimap(canvas,corner,cell);
        foreach(var u in sim.Units.Where(u=>u.Alive&&CanView(u)))
        {
            var position=corner+u.Position*cell;var color=ParticipantColor(u.Team);
            DrawSeatMarker(position,u.Team,color,u.Building?9:7,canvas);
            if(u.Airborne)canvas.DrawArc(position,5.5f,0,Mathf.Tau,12,color,1,true);
        }
        DrawSeatLegend(canvas);
        if(metrics.measureDrawSubmission){minimapPhaseMilliseconds.Y=(float)System.Diagnostics.Stopwatch.GetElapsedTime(sectionStarted).TotalMilliseconds;sectionStarted=System.Diagnostics.Stopwatch.GetTimestamp();}
        var relayMarker=corner+sim.RelayPosition*cell;
        var relayColor=sim.RelayContested?new Color("e7b967"):sim.RelayOwner==0?cyan:sim.RelayOwner==1?red:muted;
        canvas.DrawRect(new Rect2(relayMarker-new Vector2(3,3),new(6,6)),relayColor);
        var center=Unproject(battleCenter);
        if(center.X>=0&&center.Y>=0&&center.X<sim.Width&&center.Y<sim.Height)
            canvas.DrawArc(corner+center*cell,4,0,Mathf.Tau,16,Colors.White,1,true);
        if(metrics.measureDrawSubmission)minimapPhaseMilliseconds.Z=(float)System.Diagnostics.Stopwatch.GetElapsedTime(sectionStarted).TotalMilliseconds;
    }
}
