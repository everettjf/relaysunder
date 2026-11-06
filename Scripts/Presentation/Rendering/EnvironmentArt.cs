// EnvironmentArt.cs — 加载环境美术并构建地面、水域和气氛装饰。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：LoadEnvironmentArt、BuildWaterSurround、DrawWaterSurround、BuildEnvironmentArt。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
namespace SignalFront;
// Presentation-only environment library. All distribution uses tile hashes, never simulation RNG.
public partial class Main
{
    private bool legacyEnvironment=OS.GetCmdlineUserArgs().Contains("--legacy-environment-art");
    private Texture2D? environmentAtlas,environmentMask;
    private readonly Dictionary<string,Texture2D> environmentSurfaces=new();
    private Vector2I[] environmentRocks=Array.Empty<Vector2I>();
    private bool[] environmentRockRuns=Array.Empty<bool>();
    private int environmentRockFlush;
    private readonly List<(Vector2 Point,int Frame,float Size)> environmentTufts=new();
    private readonly List<(Vector2 Point,Vector2 Size,Color Color)> environmentPatches=new();
    private readonly List<(Vector2 From,Vector2 To)> volcanicSeams=new();
    private bool legacyPlanetaryBiomes=OS.GetCmdlineUserArgs().Contains("--legacy-planetary-biomes");
    private bool reduceEnvironmentMotion;
    private bool rainEnvironment;
    private bool nightEnvironment;
    private int nightLightsDrawn;
    private bool CoastalCityAtmosphere=>sim.Map.Name is "Stormbreak Harbor" or "Sunken Megalopolis" or "Tempest Coast Reforged";
    private bool NightEnvironmentActive=>nightEnvironment&&!rainEnvironment&&!legacyEnvironment&&CoastalCityAtmosphere;
    private Color NightSceneryLight=>NightEnvironmentActive?new Color(.46f,.56f,.73f):Colors.White;
    private Color NightUnitLight=>NightEnvironmentActive?new Color(.74f,.81f,.94f):Colors.White;
    private int rainDropsDrawn,wetRoadsDrawn;
    // Fixed coastal-city profiles, with a player preference. Weather is presentation
    // only; it never changes the simulation's visibility, random state or terrain.
    private bool RainWeatherActive=>rainEnvironment&&!legacyEnvironment&&CoastalCityAtmosphere;
    private void LoadEnvironmentArt()
    {
#if DIAGNOSTICS
        refinedSurfaceDetails=!OS.GetCmdlineUserArgs().Contains("--legacy-surface-detail");
#endif
        LoadLandscapeArt();
        environmentAtlas=GD.Load<Texture2D>("res://Assets/Terrain/Environment/modules.png");
        environmentMask=GD.Load<Texture2D>("res://Assets/Terrain/Environment/blend-mask.png");
        foreach(var name in new[]{"grass","snow","soil","gravel","sand","ash"})
            environmentSurfaces[name]=GD.Load<Texture2D>($"res://Assets/Terrain/Environment/{name}.png");
    }
    private string EnvironmentSurface=>sim.Map.Style switch
    {
        TerrainStyle.Basin or TerrainStyle.Coast or TerrainStyle.Highland or TerrainStyle.Marsh=>"grass",
        // Desert and volcanic maps borrowed soil and tinted gravel until the 2026-11 preview gave them their own tiles.
        TerrainStyle.Snow=>"snow",TerrainStyle.Desert=>"sand",TerrainStyle.Volcanic=>"ash",_=>"gravel"
    };
    private Color EnvironmentMaterialTint=>sim.Map.Style switch
    {
        TerrainStyle.Oil=>new Color(.68f,.78f,.85f,.82f),
        TerrainStyle.Volcanic=>new Color(.92f,.9f,.94f,.82f),
        TerrainStyle.Highland=>new Color(.92f,.94f,.86f,.82f),
        TerrainStyle.Marsh=>new Color(.69f,.87f,.78f,.8f),
        _=>new Color(1,1,1,.82f)
    };
    private readonly List<Vector2[]> waterSurround=new();
    private void BuildWaterSurround()
    {
        waterSurround.Clear();const float far=2048;
        // Continue only water touching an actual map edge; inland lakes stay enclosed.
        void Add(float x0,float x1,float y0,float y1)=>waterSurround.Add(new[]{new Vector2(x0,y0),new Vector2(x1,y0),new Vector2(x1,y1),new Vector2(x0,y1)});
        for(int edge=0;edge<4;edge++)
        {
            int count=edge<2?sim.Height:sim.Width;
            bool Wet(int i)=>sim.Water.Contains(edge switch{0=>new Vector2I(0,i),1=>new Vector2I(sim.Width-1,i),2=>new Vector2I(i,0),_=>new Vector2I(i,sim.Height-1)});
            for(int i=0;i<count;i++)
            {
                if(!Wet(i))continue;int first=i;while(i+1<count&&Wet(i+1))i++;
                if(edge==0)Add(-far,-.5f,first-.5f,i+.5f);
                if(edge==1)Add(sim.Width-.5f,far,first-.5f,i+.5f);
                if(edge==2)Add(first-.5f,i+.5f,-far,-.5f);
                if(edge==3)Add(first-.5f,i+.5f,sim.Height-.5f,far);
            }
        }
        if(sim.Water.Contains(new(0,0)))Add(-far,-.5f,-far,-.5f);
        if(sim.Water.Contains(new(sim.Width-1,0)))Add(sim.Width-.5f,far,-far,-.5f);
        if(sim.Water.Contains(new(0,sim.Height-1)))Add(-far,-.5f,sim.Height-.5f,far);
        if(sim.Water.Contains(new(sim.Width-1,sim.Height-1)))Add(sim.Width-.5f,far,sim.Height-.5f,far);
    }
    private void DrawWaterSurround()
    {
        var color=TerrainPalette.Water(sim.Map.Style).Deep;
        foreach(var quad in waterSurround)
        {
            for(int i=0;i<4;i++)TerrainQuad[i]=Project(quad[i]);
            DrawColoredPolygon(TerrainQuad,color);
        }
    }
    private void BuildEnvironmentArt()
    {
        BuildWaterSurround();
        BuildLandscape();
        PrepareTerrainMaterials();
        environmentRocks=terrainGeometry.VisualRocks.Where(p=>!landscapeFootprints.Contains(p)).OrderBy(p=>p.X+p.Y).ThenBy(p=>p.X).ToArray();
        environmentRockRuns=new bool[terrainGeometry.mesaRuns.Length];
        for(int i=0;i<terrainGeometry.mesaRuns.Length;i++)
        {
            var p=terrainGeometry.mesaRuns[i][0]+new Vector2(.5f,.5f);
            bool onlyRocks=true;
            for(int y=(int)p.Y;y<terrainGeometry.mesaRuns[i][2].Y+.5f;y++)
            for(int x=(int)p.X;x<terrainGeometry.mesaRuns[i][2].X+.5f;x++)
                if(!terrainGeometry.VisualRocks.Contains(new(x,y)))onlyRocks=false;
            environmentRockRuns[i]=onlyRocks;
        }
        environmentTufts.Clear();environmentPatches.Clear();volcanicSeams.Clear();
        using var noise=new FastNoiseLite{Seed=412,Frequency=.12f,NoiseType=FastNoiseLite.NoiseTypeEnum.SimplexSmooth};
        // Organic patches are sparse and concentrated by a continuous moisture field.
        for(int y=-8;y<sim.Height+8;y+=3)for(int x=-8;x<sim.Width+8;x+=3)
        {
            int hash=TileHash(x,y,94);float field=noise.GetNoise2D(x,y);
            var point=new Vector2(x+((hash>>4)&15)/15f,y+((hash>>8)&15)/15f);
            bool inside=point.X>=0&&point.Y>=0&&point.X<sim.Width&&point.Y<sim.Height;
            if(inside&&!terrainGeometry.VisualTerrain(Simulation.Cell(point)))continue;
            if(field>.24f)
            {
                Color tint=sim.Map.Style switch
                {
                    TerrainStyle.Snow=>new Color("87aabc",.10f),TerrainStyle.Desert=>new Color("e0bd7d",.10f),
                    TerrainStyle.Volcanic=>new Color("6b4c43",.18f),TerrainStyle.Oil=>new Color("39352f",.25f),
                    _=>new Color("af9967",.10f)
                };
                environmentPatches.Add((point,new Vector2(90+(hash&31)*2,42+(hash&31)),tint));
            }
            else if(field<-.24f&&EnvironmentSurface=="grass")
                environmentPatches.Add((point,new Vector2(105,55),new Color("28452c",.12f)));
        }
        if(sim.Map.Style==TerrainStyle.Volcanic&&!legacyPlanetaryBiomes)
        {
            var centre=sim.RelayPosition;
            // The authored island is a cooled crater. Cinder staining and hairline basalt seams
            // add scale without implying damaging lava or changing any route/height rule.
            for(int y=-9;y<=9;y+=3)for(int x=-9;x<=9;x+=3)
            {
                var point=centre+new Vector2(x,y);
                if(x*x+y*y>88||!terrainGeometry.VisualTerrain(Simulation.Cell(point)))continue;
                int hash=TileHash(x,y,611);
                environmentPatches.Add((point+new Vector2((hash&3)-1.5f,((hash>>2)&3)-1.5f)*.35f,
                    new Vector2(110+(hash&31),57+((hash>>5)&15)),
                    (hash&4)==0?new Color("a2654c",.25f):new Color("1d2630",.20f)));
            }
            for(int spoke=0;spoke<14;spoke++)
            {
                float angle=(spoke+.23f)*Mathf.Tau/14f;
                Vector2? previous=null;
                for(int step=0;step<=5;step++)
                {
                    float radius=3.5f+step*1.05f;
                    float bend=Mathf.Sin(step*2.1f+spoke*1.7f)*.34f;
                    var point=centre+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*radius+
                        new Vector2(-Mathf.Sin(angle),Mathf.Cos(angle))*bend;
                    if(!terrainGeometry.VisualTerrain(Simulation.Cell(point))){previous=null;continue;}
                    if(previous.HasValue)volcanicSeams.Add((previous.Value,point));
                    previous=point;
                }
            }
        }
        var wetlandCells=(sim.Map.Wetlands??Array.Empty<Vector2I>()).ToHashSet();
        if(EnvironmentSurface=="grass")
        for(int y=0;y<sim.Height;y++)for(int x=0;x<sim.Width;x++)
        {
            var cell=new Vector2I(x,y);if(!terrainGeometry.VisualTerrain(cell))continue;
            int hash=TileHash(x,y,87);
            bool nearRock=false;foreach(var direction in ShoreDirections)if(terrainGeometry.VisualRocks.Contains(cell+direction))nearRock=true;
            bool wetland=wetlandCells.Contains(cell);
            float field=noise.GetNoise2D(x,y);
            if(wetland)
            {
                if((hash&7)>2||environmentTufts.Count>=480)continue;
            }
            else if(((hash&31)>3||field>-.15f)&&!nearRock)continue;
            if(sim.Units.Any(u=>u.Building&&u.Position.DistanceSquaredTo(cell)<5))continue;
            if(terrainGeometry.roads.Any(road=>road.Any(p=>p.DistanceSquaredTo(cell)<1.8f)))continue;
            environmentTufts.Add(((Vector2)cell+new Vector2(((hash>>8)&7)/16f-.2f,((hash>>12)&7)/16f-.2f),16+((hash>>16)&3),
                wetland?72+(hash&7)*3:55+(hash&7)*2));
        }
    }
    private void DrawEnvironmentGround()
    {
        if(legacyEnvironment||environmentMask==null)return;
        foreach(var patch in environmentPatches)
        {
            var p=Project(patch.Point);if(!EnvironmentOnScreen(p,patch.Size.X))continue;
            DrawTextureRect(environmentMask,new Rect2(p-patch.Size*.5f,patch.Size),false,patch.Color);
        }
        foreach(var seam in volcanicSeams)
        {
            var a=Project(seam.From);var b=Project(seam.To);
            if(!EnvironmentOnScreen((a+b)*.5f,48))continue;
            DrawLine(a,b,new Color("1a1d26",.64f),3,true);
            DrawLine(a,b+new Vector2(1,-1),new Color("a16b57",.30f),1,true);
        }
        // Low vegetation stays below silhouettes and outside the road/starting-base clearance.
        foreach(var tuft in environmentTufts)
        {
            var p=Project(tuft.Point);if(!EnvironmentOnScreen(p,48))continue;
            float sway=reduceEnvironmentMotion?0:Mathf.Sin(sim.Time*.7f+tuft.Point.X*.8f+tuft.Point.Y)*.7f;
            DrawEnvironmentModule(tuft.Frame,p+new Vector2(sway,0),tuft.Size,
                sim.Map.Style==TerrainStyle.Marsh?new Color("b9c99a"):Colors.White);
        }
        // Grounded foundations follow living structures, including new player construction.
        foreach(var unit in sim.Units)
        {
            if(!unit.Alive||!unit.Building||!CanView(unit))continue;
            var p=SurfacePoint(unit.Position);if(!EnvironmentOnScreen(p,90))continue;
            var size=unit.Kind==Kind.Base?new Vector2(110,58):new Vector2(76,40);
            var tint=sim.Map.Style==TerrainStyle.Snow?new Color("80929b",.28f):new Color("8f7d5b",.32f);
            DrawTextureRect(environmentMask,new Rect2(p-size*.5f,size),false,tint);
        }
        foreach(var rock in environmentRocks)
        {
            var p=Project(rock);if(!EnvironmentOnScreen(p,72))continue;
            DrawTextureRect(environmentMask,new Rect2(p+new Vector2(-24,-6),new Vector2(58,26)),false,new Color("16252e",.30f));
        }
    }
    private void DrawEnvironmentAtmosphere()
    {
        rainDropsDrawn=0;
        if(legacyEnvironment||reduceEnvironmentMotion||environmentMask==null)return;
        if(RainWeatherActive)DrawRainAtmosphere();
        if(sim.Map.Style==TerrainStyle.Snow)
        {
            // World-anchored drifting flakes only above visible ground: no weather reveals enemies.
            for(int i=0;i<64;i++)
            {
                int hash=TileHash(i,19,41);
                var position=new Vector2((hash&1023)/1023f*sim.Width,((hash>>10)&1023)/1023f*sim.Height);
                if(!ViewerVisible(position))continue;
                var p=Project(position)+new Vector2(Mathf.Sin(sim.Time*.23f+i)*8,-16+(sim.Time*5+i*3)%24);
                if(EnvironmentOnScreen(p,10))DrawCircle(p,1.1f,new Color(1,1,1,.24f));
            }
        }
        DrawMovementDust();
    }
    // Draw the wet material under all units, on cached asphalt only. Unlike a
    // full-screen filter, grass and building silhouettes retain their daylight contrast.
    private void DrawRainGround()
    {
        wetRoadsDrawn=0;
        if(!RainWeatherActive)return;
        foreach(var road in cityDistrict.Roads)
        {
            if(!SegmentVisible(Project(road.A),Project(road.B)))continue;
            // Expanded-map fog deliberately shows dim static terrain. Do not rely
            // on that translucent overlay to hide new wet material in unknown cells.
            var first=Simulation.Cell(new Vector2(MathF.Min(road.A.X,road.B.X)-.76f,MathF.Min(road.A.Y,road.B.Y)-.76f));
            var last=Simulation.Cell(new Vector2(MathF.Max(road.A.X,road.B.X)+.76f,MathF.Max(road.A.Y,road.B.Y)+.76f));
            bool known=true;
            for(int y=first.Y;y<=last.Y&&known;y++)for(int x=first.X;x<=last.X;x++)
                if(!ViewerExplored(new(x,y))){known=false;break;}
            if(!known)continue;
            for(int edge=1;edge<road.Surface.Length-1;edge+=2)
            {
                ProjectCityRoadQuad(road.Surface,edge);
                terrainSolidBatch.Add(this,TerrainQuad,new Color(.14f,.23f,.29f,.25f));
            }
            wetRoadsDrawn++;
        }
        terrainSolidBatch.Flush(this);
    }
    // Only the ground already submitted is cooled here. Bodies get their own tint,
    // while ownership stripes, health, commands and HUD remain at full contrast.
    private void DrawNightGround()
    {
        nightLightsDrawn=0;
        if(!NightEnvironmentActive)return;
        var corner=camera.Inverse(Vector2.Zero);var end=camera.Inverse(new(BattleRight,BattleBottom));
        DrawRect(new Rect2(corner,end-corner),NightGroundOverlay);
        if(environmentMask==null)return;
        foreach(var item in landscape)
        {
            if(item.Kind<LandscapeObjectKind.Apartment||!ViewerExplored(item.Position)||LandscapeOffice(item)?.Health==0)continue;
            var lamp=LandscapeLotPoint(item,new Vector2(item.Footprint.X*.34f,-item.Footprint.Y*.41f+.19f),.13f);
            if(!EnvironmentOnScreen(lamp,60))continue;
            DrawTextureRect(environmentMask,new Rect2(lamp-new Vector2(30,14),new Vector2(60,28)),false,new Color(1,.69f,.3f,.18f));
        }
    }
    // A projected-world lattice keeps drops attached to the scene while panning.
    // Grid spacing scales with viewport area, bounding work at large resolutions.
    // Both endpoints remain inside the battlefield; fog and tactical overlays draw later.
    private void DrawRainAtmosphere()
    {
        float spacing=MathF.Max(64,MathF.Sqrt(BattleRight*BattleBottom/180f))/camera.Zoom;
        var top=camera.Inverse(Vector2.Zero);var bottom=camera.Inverse(new(BattleRight,BattleBottom));
        int minX=(int)MathF.Floor(top.X/spacing),maxX=(int)MathF.Ceiling(bottom.X/spacing);
        int minY=(int)MathF.Floor(top.Y/spacing),maxY=(int)MathF.Ceiling(bottom.Y/spacing);
        for(int y=minY;y<=maxY;y++)for(int x=minX;x<=maxX;x++)
        {
            if(rainDropsDrawn>=240)return;
            int hash=TileHash(x,y,733);
            var anchor=new Vector2((x+((hash>>3)&31)/31f)*spacing,(y+((hash>>8)&31)/31f)*spacing);
            var screen=CameraPoint(anchor);
            if(screen.X<12||screen.Y<35||screen.X>BattleRight-12||screen.Y>BattleBottom-12)continue;
            var world=Unproject(screen);
            if(!ViewerVisible(world))continue;
            float phase=(sim.Time*1.7f+(hash&255)/255f)%1;
            var tip=anchor-new Vector2(6,25)*(1-phase)/camera.Zoom;
            var tail=tip-new Vector2(2.4f,10)/camera.Zoom;
            DrawLine(tail,tip,new Color(.72f,.82f,.87f,.27f),1/camera.Zoom,true);
            rainDropsDrawn++;
            // Small water ripples are independent of units, so they cannot reveal
            // a hidden impact, footprint or occupant through the weather layer.
            if(phase>.78f&&sim.Water.Contains(Simulation.Cell(world)))
            {
                float radius=(phase-.78f)*22/camera.Zoom;
                DrawLine(anchor-new Vector2(radius,0),anchor-new Vector2(0,radius*.45f),new Color(.65f,.79f,.84f,.18f),1/camera.Zoom,true);
                DrawLine(anchor-new Vector2(0,radius*.45f),anchor+new Vector2(radius,0),new Color(.65f,.79f,.84f,.18f),1/camera.Zoom,true);
            }
        }
    }
    private bool EnvironmentOnScreen(Vector2 point,float margin)
        =>new Rect2(new Vector2(-margin,-margin),ScreenSize+new Vector2(margin*2,margin*2)).HasPoint(CameraPoint(point));
    private void DrawEnvironmentModule(int frame,Vector2 p,float size,Color color)
    {
        if(environmentAtlas==null)return;
        var source=new Rect2((frame%8)*192,(frame/8)*192,192,192);
        DrawTextureRectRegion(environmentAtlas,new Rect2(p-new Vector2(.5f,.6329131f)*size,new Vector2(size,size)),source,color);
    }
    private void DrawEnvironmentRocksBehind(int depth)
    {
        if(legacyEnvironment)return;
        while(environmentRockFlush<environmentRocks.Length)
        {
            var cell=environmentRocks[environmentRockFlush];if(cell.X+cell.Y>=depth)break;
            environmentRockFlush++;
            var p=Project(cell);if(!EnvironmentOnScreen(p,90))continue;
            int variant=(TileHash(cell.X,cell.Y,3)&7)*2+(sim.Map.Style==TerrainStyle.Snow?1:0);
            Color tint=sim.Map.Style switch
            {
                TerrainStyle.Desert=>new Color("d6b487"),TerrainStyle.Volcanic=>new Color("858998"),
                TerrainStyle.Highland=>new Color("c4bb9c"),_=>Colors.White
            };
            int hash=TileHash(cell.X,cell.Y,5);
            p+=new Vector2((hash&3)-1.5f,((hash>>3)&3)-1.5f);
            float size=sim.Map.Style==TerrainStyle.Snow?(HeightAt(cell.X,cell.Y)>1?148:116):HeightAt(cell.X,cell.Y)>1?102:84;
            DrawEnvironmentModule(variant,p,size,tint*NightSceneryLight);
        }
    }
}
