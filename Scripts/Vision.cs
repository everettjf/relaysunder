using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
namespace SignalFront;
public sealed partial class Simulation
{
    public readonly bool[,,] Visible;
    public readonly bool[,,] Explored;
    private float visionAt;
    private readonly Dictionary<(int Team,int Ore),int> knownOre = new();
    public int KnownOreAmount(int team,Ore ore)=>knownOre.GetValueOrDefault((team,ore.Id),-1);
    public bool IsVisible(int team,Vector2 p)
    {var c=Cell(p);return c.X>=0&&c.Y>=0&&c.X<Width&&c.Y<Height&&Visible[team,c.X,c.Y];}
    public bool IsExplored(int team,Vector2 p)
    {var c=Cell(p);return c.X>=0&&c.Y>=0&&c.X<Width&&c.Y<Height&&Explored[team,c.X,c.Y];}
    public bool CanSee(int team,Unit u)=>u.Team==team||IsVisible(team,u.Position);
    // Ground obstacles do not intersect the fire of anything flying over them. An aircraft shoots over
    // rock at surface targets exactly as it already did at other aircraft; only a unit on the ground
    // keeps terrain cover, in both directions. Cruise missiles arc over rocks.
    public bool ClearWeaponLine(Unit attacker,Unit target)=>(attacker.Kind==Kind.Atlas||attacker.Airborne)||ClearShot(attacker.Position,target.Position);
    public bool ClearShot(Vector2 from,Vector2 to)
    {
        int steps=Math.Max(1,(int)(from.DistanceTo(to)*5));
        for(int i=1;i<steps;i++)if(Rocks.Contains(Cell(from.Lerp(to,(float)i/steps))))return false;
        return true;
    }
    public void RefreshVision()
    {
        Array.Clear(Visible);
        foreach(var u in Units.Where(u=>u.Ready))
        {
            // High ground sees one tile further; on the shipped maps every walkable cell is level zero, so
            // this only takes effect on terrain that actually has height.
            float radius=(u.Airborne?6:u.Building?4.5f:u.Kind==Kind.Harvester?3.5f:5.5f)
                +(u.Building?0:Math.Max(0,ElevationAt(Cell(u.Position))-1));
            var center=Cell(u.Position);
            for(int x=Math.Max(0,center.X-6);x<=Math.Min(Width-1,center.X+6);x++)
            for(int y=Math.Max(0,center.Y-6);y<=Math.Min(Height-1,center.Y+6);y++)
            {if(Visible[u.Team,x,y])continue;var p=new Vector2(x,y);if(p.DistanceTo(u.Position)<=radius&&(u.Airborne||ClearShot(u.Position,p))){Visible[u.Team,x,y]=true;Explored[u.Team,x,y]=true;}}
        }
        RevealRelay();
        if(Participants is {SharedAllianceVision:true})
            for(int viewer=0;viewer<Teams.Length;viewer++)
            for(int owner=0;owner<Teams.Length;owner++)
            {
                if(viewer==owner||!AreAllied(viewer,owner))continue;
                for(int x=0;x<Width;x++)for(int y=0;y<Height;y++)
                {Visible[viewer,x,y]|=Visible[owner,x,y];Explored[viewer,x,y]|=Explored[owner,x,y];}
            }
        for(int team=0;team<Teams.Length;team++)foreach(var ore in Ores)
            if(IsVisible(team,ore.Position))knownOre[(team,ore.Id)]=ore.Amount;
        visionAt=Time+.25f;
    }
}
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
    private int MinimapVisibility(int x,int y,int viewer)=>!(viewer<0||sim.Explored[viewer,x,y])?(sim.ExpandedMap?(sim.Water.Contains(new(x,y))?5:6):0):(viewer<0||sim.Visible[viewer,x,y]?2:1)+(sim.Water.Contains(new(x,y))?2:0);
    private static readonly Color[] MinimapPalette={new("0a151d"),new("2c3544"),new("46546a"),new("193c52"),new("28799a"),new("173343"),new("303b40")};
    private ImageTexture? minimapTerrain;
    private Image? minimapPixels;
    private byte[] minimapStates=Array.Empty<byte>();
    private void DrawMinimapTerrain(Rect2 bounds,int viewer)
    {
        bool resize=minimapTerrain==null||minimapTerrain.GetWidth()!=sim.Width||minimapTerrain.GetHeight()!=sim.Height;
        if(resize)
        {
            minimapStates=new byte[sim.Width*sim.Height];
            minimapPixels?.Dispose();minimapPixels=Image.CreateEmpty(sim.Width,sim.Height,false,Image.Format.Rgba8);
        }
        bool changed=resize;
        // Compare current logical states even after a same-size match or observer switch.
        // Moving markers remain separate; unchanged terrain never uploads a texture.
        for(int y=0;y<sim.Height;y++)for(int x=0;x<sim.Width;x++)
        {
            int index=y*sim.Width+x;byte state=(byte)MinimapVisibility(x,y,viewer);
            if(!resize&&minimapStates[index]==state)continue;
            minimapStates[index]=state;minimapPixels!.SetPixel(x,y,MinimapPalette[state]);changed=true;
        }
        if(resize){minimapTerrain?.Dispose();minimapTerrain=ImageTexture.CreateFromImage(minimapPixels!);}
        else if(changed)minimapTerrain!.Update(minimapPixels!);
        DrawTextureRect(minimapTerrain!,bounds,false);
    }
    private ImageTexture? cachedCircleTexture;
    private void DrawCachedDot(Vector2 center,float radius,Color color)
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
        DrawTextureRect(cachedCircleTexture,new Rect2(center-Vector2.One*radius,Vector2.One*radius*2),false,color);
    }
    private void DrawMinimap()
    {
        if(!running)return;
        long sectionStarted=measureDrawSubmission?System.Diagnostics.Stopwatch.GetTimestamp():0;
        var corner=minimapOrigin;var cell=minimapCell;int viewer=ViewOwner;
        DrawRect(new Rect2(corner-new Vector2(6,20),new(156,140)),new Color("202732"));
        DrawString(font,corner-new Vector2(0,5),Loc.T("MAP / CLICK TO VIEW"),HorizontalAlignment.Left,-1,12,cyan);
        DrawMinimapTerrain(new Rect2(corner,new Vector2(sim.Width,sim.Height)*cell),viewer);
        if(measureDrawSubmission){minimapPhaseMilliseconds.X=(float)System.Diagnostics.Stopwatch.GetElapsedTime(sectionStarted).TotalMilliseconds;sectionStarted=System.Diagnostics.Stopwatch.GetTimestamp();}
        // The minimap dot carries the grade too: a rich seam is a bigger, brighter mark than a poor one, so the
        // map can be read for where the ore actually is before scouting every field.
        foreach(var ore in sim.Ores.Where(o=>ViewerOreAmount(o)!=0&&ViewerExplored(o.Position)))
            DrawCachedDot(corner+ore.Position*cell,ore.Grade==OreGrade.Rich?3:ore.Grade==OreGrade.Poor?1.6f:2,
                new Color(ore.Grade==OreGrade.Rich?"f7dd93":ore.Grade==OreGrade.Poor?"a98b52":"e7b967"));
        foreach(var u in sim.Units.Where(u=>u.Alive&&CanView(u)))
        {
            var position=corner+u.Position*cell;var color=ParticipantColor(u.Team);
            DrawSeatMarker(position,u.Team,color,u.Building?9:7);
            if(u.Airborne)DrawArc(position,5.5f,0,Mathf.Tau,12,color,1,true);
        }
        DrawSeatLegend();
        if(measureDrawSubmission){minimapPhaseMilliseconds.Y=(float)System.Diagnostics.Stopwatch.GetElapsedTime(sectionStarted).TotalMilliseconds;sectionStarted=System.Diagnostics.Stopwatch.GetTimestamp();}
        var relayMarker=corner+sim.RelayPosition*cell;
        var relayColor=sim.RelayContested?new Color("e7b967"):sim.RelayOwner==0?cyan:sim.RelayOwner==1?red:muted;
        DrawRect(new Rect2(relayMarker-new Vector2(3,3),new(6,6)),relayColor);
        var center=Unproject(battleCenter);
        if(center.X>=0&&center.Y>=0&&center.X<sim.Width&&center.Y<sim.Height)
            DrawArc(corner+center*cell,4,0,Mathf.Tau,16,Colors.White,1,true);
        if(measureDrawSubmission)minimapPhaseMilliseconds.Z=(float)System.Diagnostics.Stopwatch.GetElapsedTime(sectionStarted).TotalMilliseconds;
    }
}
