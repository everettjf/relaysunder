// BattleTerrain.cs — 把缓存地形几何提交到战场画布。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：RefreshTerrainStyle、DrawTerrainRamps、DrawContactShadow、DrawTerrainSurface。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
namespace SignalFront;
// Per-map terrain presentation. Each battlefield carries its own base and variation colours, so an
// ice field, a desert pass, an oil plain and a volcanic atoll no longer render with the same ground.
// The same simulation rules apply everywhere: this file only changes what the surface looks like.
//
// The layer is presentation only and never touches simulation state. It is built once per map and
// cached: the merged shoreline and plateau runs, the dirt roads and the surface decals are all
// derived from the map and the rock set, so an ordinary frame only projects and submits them.
public partial class Main
{
    private readonly TerrainGeometryCache terrainGeometry=new();
    private void RefreshTerrainStyle()
    {
        if(terrainGeometry.Ensure(sim,legacyPlanetaryBiomes))BuildEnvironmentArt();
    }
    private byte HeightAt(int x,int y)=>terrainGeometry.HeightAt(x,y);
    private static int TileHash(int x,int y,int salt)=>TerrainGeometryCache.TileHash(x,y,salt);

    private static readonly Vector2[] TerrainQuad=new Vector2[4];
    private static readonly Vector2[] SurfacePatch=new Vector2[8];
    private static readonly Vector2[] SurfacePatchShape={new(-1,-.22f),new(-.6f,-.8f),new(.08f,-1),new(.76f,-.54f),
        new(1,.16f),new(.44f,.86f),new(-.2f,.72f),new(-.88f,.42f)};
    private static readonly Vector2[] MesaTop=new Vector2[4];
    private static readonly Color[] CoastalBandColors={new("d4bea1",.60f),new("b7aa81",.39f),new("829a78",.20f)};
    private static readonly (int A,int B)[] MesaFrontEdges={(1,2),(2,3)};
    // Map-authored high ground shares its height with unit projection and picking.
    // Obstacles have a separate visual height; they remain impassable rock cells.
    private const float MesaStep=18f;
    private const int MaxRamps=64;
    private static readonly Vector2 MesaShadowStep=new(7,6),MesaShadowSoftStep=new(4,3.5f);
    private static readonly float[] RampCorners=new float[4];
    private const int MaxDecals=280,MaxSpeckle=900;
    // Fine speckle only appears once the view is close enough that a sub-tile mark cannot shimmer.
    private const float SpeckleZoom=1.2f;
    private Rect2 terrainView;
    private int mesaFlush;
    private readonly OrderedQuadBatch terrainSolidBatch=new();
    private bool legacyTerrainBands=OS.GetCmdlineUserArgs().Contains("--legacy-terrain-bands");
    private bool hideWetlandLayer=OS.GetCmdlineUserArgs().Contains("--hide-wetland-layer");






    // Per-cell ground height. Rock that is surrounded on all four sides by more rock stands one level
    // higher than the rim of the same mass, so a wide obstacle reads as a stepped plateau instead of a
    // slab; walkable land at the foot of a long cliff gets a sloped scree face drawn over it.


    // A slope at the foot of a cliff: the cell's footprint with the corners that touch the cliff raised
    // to its rim height. Purely ground paint, drawn before the plateau bodies that overlap it.
    private void DrawTerrainRamps()
    {
        if(terrainGeometry.terrainRamps.Count==0)return;
        var scree=new Color(terrainGeometry.terrainRockSide.Lightened(.04f),.95f);
        foreach(var cell in terrainGeometry.terrainRamps)
        {
            if(sim.IsRamp(cell)||!legacyEnvironment)continue;
            var centre=Project((Vector2)cell);
            if(centre.X<terrainView.Position.X-64||centre.X>terrainView.End.X+64
                ||centre.Y<terrainView.Position.Y-64||centre.Y>terrainView.End.Y+64)continue;
            float raise=0;
            for(int corner=0;corner<4;corner++)RampCorners[corner]=0;
            void Raise(int a,int b,float height)
            {
                RampCorners[a]=Math.Max(RampCorners[a],height);RampCorners[b]=Math.Max(RampCorners[b],height);
                raise=Math.Max(raise,height);
            }
            byte own=HeightAt(cell.X,cell.Y);
            foreach(var direction in ShoreDirections)
            {
                byte level=HeightAt(cell.X+direction.X,cell.Y+direction.Y);
                if(level<=own)continue;
                if(direction==Vector2I.Up)Raise(0,1,(level-own)*MesaStep);
                else if(direction==Vector2I.Right)Raise(1,2,(level-own)*MesaStep);
                else if(direction==Vector2I.Down)Raise(2,3,(level-own)*MesaStep);
                else Raise(0,3,(level-own)*MesaStep);
            }
            if(raise<=0)continue;
            TerrainQuad[0]=Project(new Vector2(cell.X-.5f,cell.Y-.5f))-new Vector2(0,RampCorners[0]);
            TerrainQuad[1]=Project(new Vector2(cell.X+.5f,cell.Y-.5f))-new Vector2(0,RampCorners[1]);
            TerrainQuad[2]=Project(new Vector2(cell.X+.5f,cell.Y+.5f))-new Vector2(0,RampCorners[2]);
            TerrainQuad[3]=Project(new Vector2(cell.X-.5f,cell.Y+.5f))-new Vector2(0,RampCorners[3]);
            DrawColoredPolygon(TerrainQuad,scree);
            DrawLine(TerrainQuad[0],TerrainQuad[1],terrainGeometry.terrainRockRim,1.5f,true);
            DrawLine(TerrainQuad[0],TerrainQuad[3],terrainGeometry.terrainRockRim,1,true);
        }
    }



    // Both authored ocean-front maps have a northern shoreline. The actual first dry cell in
    // each column anchors three soft ribbons; their inland edges bend smoothly, not by tile.
    // Water draws above these ribbons, and collision/navigation still read the real map cells.

    // One soft contact shadow per unit keeps it grounded. The shadow always sits under the unit's own
    // cell, not under the sprite, so it cannot slide away from the body it belongs to.
    private void DrawContactShadow(Unit unit)
    {
        var ground=SurfacePoint(unit.Position);
        float width=unit.Kind==Kind.Base?38:unit.Building?24:unit.Airborne?10:unit.Kind is Kind.Infantry or Kind.Rocket?6:14;
        float depth=unit.Kind==Kind.Base?21:unit.Building?13:unit.Airborne?5:unit.Kind is Kind.Infantry or Kind.Rocket?3:7;
        if(unit.Building)Diamond(ground+new Vector2(1,4),width*1.2f,depth*1.5f,new Color(0,0,0,.12f));
        Diamond(ground+(unit.Kind is Kind.Infantry or Kind.Rocket?new Vector2(0,1):new Vector2(2,5)),width,depth,new Color(0,0,0,unit.Airborne?.12f:.3f));
    }
    // Preserve the authored environment color. Multiplying the brown earth photograph by the
    // palette crushed snow, sand and grass into the same dark muddy range. A restrained detail
    // layer retains surface grain without making the photograph determine every biome's hue.
    private void DrawTerrainSurface(Vector2[] world,Color surface)
    {
        var screen=world.Select(Project).ToArray();
        DrawColoredPolygon(screen,surface);
        float detail=sim.Map.Style switch
        {
            TerrainStyle.Snow=>.14f,
            TerrainStyle.Desert=>.23f,
            TerrainStyle.Oil=>.34f,
            TerrainStyle.Volcanic=>.28f,
            _=>.24f
        };
        if(!legacyEnvironment&&environmentSurfaces.TryGetValue(EnvironmentSurface,out var material))
        {
            DrawPolygon(screen,new[]{EnvironmentMaterialTint},world.Select(p=>(p+Vector2.One*.5f)/12).ToArray(),material);
            return;
        }
        DrawPolygon(screen,new[]{new Color(1,1,1,detail)},
            world.Select(p=>(p+Vector2.One*.5f)/8).ToArray(),groundTexture);
    }
    private void DrawBattleTerrain()
    {
        RefreshTerrainStyle();
        // Projected geometry is drawn under the camera transform; cull in that same coordinate space.
        terrainView=new Rect2(camera.Inverse(new Vector2(-72,-112)),(ScreenSize+new Vector2(144,164))/camera.Zoom);
        // Every map fills the viewport. The simulation boundary belongs to map/input logic,
        // not a second outlined diamond inside the game window.
        var corners=new[]{new Vector2(-2,-2),new Vector2(ScreenSize.X+2,-2),ScreenSize+new Vector2(2,2),new Vector2(-2,ScreenSize.Y+2)};
        DrawTerrainSurface(corners.Select(Unproject).ToArray(),terrainGeometry.terrainBase);
        // Interpolated macro variation crosses logical cells without adding hard strip edges.
        // Retain the old bands only for same-camera visual comparisons.
        var band=new Color(terrainGeometry.terrainBand,.13f);
        const int bands=6;
        if(!legacyTerrainBands)
        {
            for(int i=0;i<terrainGeometry.terrainVariationWorld.Length;i++)terrainGeometry.terrainVariationScreen[i]=Project(terrainGeometry.terrainVariationWorld[i]);
            RenderingServer.CanvasItemAddTriangleArray(GetCanvasItem(),terrainGeometry.terrainVariationIndices,terrainGeometry.terrainVariationScreen,terrainGeometry.terrainVariationColors);
        }
        else for(int i=0;i<bands;i++)
        {
            float y0=sim.Height*(i*2)/(bands*2f),y1=y0+sim.Height/(bands*2f);
            TerrainQuad[0]=Project(new Vector2(-.5f,y0));TerrainQuad[1]=Project(new Vector2(sim.Width-.5f,y0));
            TerrainQuad[2]=Project(new Vector2(sim.Width-.5f,y1));TerrainQuad[3]=Project(new Vector2(-.5f,y1));
            DrawColoredPolygon(TerrainQuad,band);
        }
        for(int bandIndex=terrainGeometry.coastalBands.Length-1;bandIndex>=0;bandIndex--)
        {
            var world=terrainGeometry.coastalBands[bandIndex];var screen=terrainGeometry.coastalBandScreens[bandIndex];
            for(int vertex=0;vertex<world.Length;vertex++)screen[vertex]=Project(world[vertex]);
            DrawColoredPolygon(screen,CoastalBandColors[bandIndex]);
        }
        DrawWetlands();
        DrawEnvironmentGround();
        DrawTerrainDecals();
        DrawTerrainRoads();
        DrawLandscapeGround();
        if(legacyTerrainBands&&terrainGeometry.shorelineRuns.Length>0)
        {
            var shore=new Color(terrainGeometry.terrainShore,.55f);
            foreach(var run in terrainGeometry.shorelineRuns)
            {
                TerrainQuad[0]=Project(run[0]);TerrainQuad[1]=Project(run[1]);
                TerrainQuad[2]=Project(run[2]);TerrainQuad[3]=Project(run[3]);
                DrawColoredPolygon(TerrainQuad,shore);
            }
        }
        DrawTerrainRamps();
        // Shadows belong to the ground layer. Bodies are submitted inside the unit pass, in depth
        // order with the units themselves, so a structure behind a plateau is partly hidden by it and
        // a unit in front of the same plateau keeps drawing on top.
        for(int i=0;i<terrainGeometry.mesaOrder.Length;i++)DrawMesaShadow(terrainGeometry.mesaOrder[i]);
        terrainSolidBatch.Flush(this);
        mesaFlush=0;environmentRockFlush=0;landscapeFlush=0;
    }
    private void DrawWetlands()
    {
        if(terrainGeometry.wetlandWorld.Length==0||hideWetlandLayer)return;
        for(int i=0;i<terrainGeometry.wetlandWorld.Length;i++)terrainGeometry.wetlandScreen[i]=Project(terrainGeometry.wetlandWorld[i]);
        RenderingServer.CanvasItemAddTriangleArray(GetCanvasItem(),terrainGeometry.wetlandTriangles,terrainGeometry.wetlandScreen,terrainGeometry.wetlandColors);
    }
    // A run is drawn when its raised silhouette plus its cast shadow can reach the viewport.
    private bool ProjectRun(Vector2[] run,float height)
    {
        for(int i=0;i<4;i++)MesaTop[i]=Project(run[i])-new Vector2(0,height);
        float minX=MathF.Min(MathF.Min(MesaTop[0].X,MesaTop[1].X),MathF.Min(MesaTop[2].X,MesaTop[3].X));
        float maxX=MathF.Max(MathF.Max(MesaTop[0].X,MesaTop[1].X),MathF.Max(MesaTop[2].X,MesaTop[3].X));
        float minY=MathF.Min(MathF.Min(MesaTop[0].Y,MesaTop[1].Y),MathF.Min(MesaTop[2].Y,MesaTop[3].Y));
        float maxY=MathF.Max(MathF.Max(MesaTop[0].Y,MesaTop[1].Y),MathF.Max(MesaTop[2].Y,MesaTop[3].Y));
        return maxX+MesaShadowStep.X>=terrainView.Position.X&&minX-MesaShadowStep.X<=terrainView.End.X
            &&maxY+MesaShadowStep.Y>=terrainView.Position.Y&&minY-MesaShadowStep.Y-height<=terrainView.End.Y;
    }
    private void DrawMesaShadow(int index)
    {
        if(sim.Map.LayoutRevision>0)return;
        if(!legacyEnvironment&&environmentRockRuns[index])return;
        if(!ProjectRun(terrainGeometry.mesaRuns[index],terrainGeometry.mesaRunHeight[index]))return;
        // Two offset copies give a penumbra without a blurred texture.
        for(int pass=0;pass<2;pass++)
        {
            var step=pass==0?MesaShadowSoftStep:MesaShadowStep;
            for(int i=0;i<4;i++)TerrainQuad[i]=MesaTop[i]+step;
            if(sim.Map.LayoutRevision>0)terrainSolidBatch.Add(this,TerrainQuad,pass==0?new Color(0,0,0,.10f):new Color(0,0,0,.16f));
            else DrawColoredPolygon(TerrainQuad,pass==0?new Color(0,0,0,.10f):new Color(0,0,0,.16f));
        }
    }
    private void DrawMesaBody(int index)
    {
        if(!legacyEnvironment&&environmentRockRuns[index])return;
        float height=terrainGeometry.mesaRunHeight[index];
        if(!ProjectRun(terrainGeometry.mesaRuns[index],height))return;
        var first=Simulation.Cell(terrainGeometry.mesaRuns[index][0]+Vector2.One*.5f);
        if(sim.Map.LayoutRevision>0)
        {
            // Adjacent cells share corner heights: no internal cliff walls or cracks between ramps.
            for(int i=0;i<4;i++)MesaTop[i]=Project(terrainGeometry.mesaRuns[index][i])-new Vector2(0,AtlasSurfaceHeight(terrainGeometry.mesaRuns[index][i]));
            float west=AtlasSurfaceHeight(terrainGeometry.mesaRuns[index][0]),east=AtlasSurfaceHeight(terrainGeometry.mesaRuns[index][2]);
            float shade=Math.Clamp((west-east)/MesaStep*.12f,-.12f,.15f);
            var color=terrainGeometry.terrainBase.Lightened(.04f+sim.ElevationAt(first)*.025f);
            color=shade<0?color.Darkened(-shade):color.Lightened(shade);
            terrainSolidBatch.Add(this,MesaTop,color);return;
        }
        if(sim.IsRamp(first))
            for(int i=0;i<4;i++)MesaTop[i]=Project(terrainGeometry.mesaRuns[index][i])-new Vector2(0,SurfaceHeightAtCell(first,terrainGeometry.mesaRuns[index][i]));
        // Continuous front faces connect the raised surface to the ground.
        foreach(var edge in MesaFrontEdges)
        {
            TerrainQuad[0]=MesaTop[edge.A];TerrainQuad[1]=MesaTop[edge.B];
            TerrainQuad[2]=Project(terrainGeometry.mesaRuns[index][edge.B]);TerrainQuad[3]=Project(terrainGeometry.mesaRuns[index][edge.A]);
            if(sim.Map.LayoutRevision>0)terrainSolidBatch.Add(this,TerrainQuad,edge.A==1?terrainGeometry.terrainRockSide:terrainGeometry.terrainRockSide.Darkened(.22f));
            else DrawColoredPolygon(TerrainQuad,edge.A==1?terrainGeometry.terrainRockSide:terrainGeometry.terrainRockSide.Darkened(.22f));
        }
        bool walkableHighland=sim.ElevationAt(first)>0;
        DrawColoredPolygon(MesaTop,walkableHighland?terrainGeometry.terrainBase.Lightened(.07f):terrainGeometry.terrainRockTop);
        if(walkableHighland&&environmentSurfaces.TryGetValue(EnvironmentSurface,out var material))
            DrawPolygon(MesaTop,new[]{EnvironmentMaterialTint},terrainGeometry.mesaRuns[index].Select(p=>(p+Vector2.One*.5f)/12).ToArray(),material);
        if(walkableHighland)return;
        // The two edges facing the light keep a bright rim.
        DrawLine(MesaTop[0],MesaTop[1],terrainGeometry.terrainRockRim,2,true);
        DrawLine(MesaTop[0],MesaTop[3],terrainGeometry.terrainRockRim,2,true);
        DrawLine(MesaTop[1],MesaTop[2],terrainGeometry.terrainRockSide.Darkened(.35f),2,true);
        DrawLine(MesaTop[3],MesaTop[2],terrainGeometry.terrainRockSide.Darkened(.35f),2,true);
    }
    // A plateau in front of a unit has to paint over it, because the unit pass has already run. Only
    // runs whose raised silhouette overlaps a unit that stands strictly behind them are redrawn, so a
    // unit in front of the same rock keeps drawing on top of it.
    // Plateau bodies are submitted in the same depth order as the units. Everything shallower than
    // the unit being drawn is already on the canvas; a plateau beside or in front of the unit draws
    // after it and may therefore hide the part of the unit that stands behind its raised top edge.
    private void DrawMesaBodiesBehind(int depth)
    {
        DrawEnvironmentRocksBehind(depth);
        if(sim.Map.LayoutRevision>0)
        {
            while(landscapeFlush<landscape.Length)
            {
                var item=landscape[landscapeFlush];
                float itemDepth=item.Position.X+item.Position.Y+item.Footprint.X+item.Footprint.Y;
                if(itemDepth>=depth)break;
                while(mesaFlush<terrainGeometry.mesaOrder.Length&&terrainGeometry.mesaKeys[terrainGeometry.mesaOrder[mesaFlush]]<itemDepth)
                {DrawMesaBody(terrainGeometry.mesaOrder[mesaFlush]);mesaFlush++;}
                terrainSolidBatch.Flush(this);
                DrawLandscapeBehind(itemDepth+.01f);
            }
        }
        else DrawLandscapeBehind(depth);
        while(mesaFlush<terrainGeometry.mesaOrder.Length&&terrainGeometry.mesaKeys[terrainGeometry.mesaOrder[mesaFlush]]<depth)
        {
            DrawMesaBody(terrainGeometry.mesaOrder[mesaFlush]);mesaFlush++;
        }
        terrainSolidBatch.Flush(this);
    }
    private void DrawTerrainRoads()
    {
        if(terrainGeometry.roads.Length==0)return;
        Color bed=new(terrainGeometry.terrainBase.Darkened(.36f),.34f),rut=new(terrainGeometry.terrainBase.Lightened(.12f),.26f);
        foreach(var road in terrainGeometry.roads)
        {
            for(int i=0;i<road.Length-1;i++)
            {
                var a=Project(road[i]);var b=Project(road[i+1]);
                if(!SegmentVisible(a,b))continue;
                if(sim.Map.LayoutRevision>0)
                {
                    DrawLine(a,b,new Color("a6a796",.75f),48,true);
                    DrawLine(a,b,new Color("52616a",.93f),40,true);
                    var highway=(b-a).Normalized();float length=a.DistanceTo(b);
                    for(float at=0;at<length;at+=32)
                    {
                        var stripe=a+highway*at;
                        if(EnvironmentOnScreen(stripe,40))DrawLine(stripe,stripe+highway*MathF.Min(14,length-at),new Color("c5bb8e",.8f),2,true);
                    }
                    continue;
                }
                if(!legacyEnvironment)
                {
                    var dirt=sim.Map.Style==TerrainStyle.Snow?new Color("93a6ad"):new Color("ad9468");
                    DrawLine(a,b,new Color(dirt,.08f),20,true);
                    DrawLine(a,b,new Color(dirt,.12f),16,true);
                    DrawLine(a,b,new Color(dirt,.19f),12,true);
                }
                DrawLine(a,b,bed,8,true);
                var direction=(b-a).Normalized();var lateral=new Vector2(-direction.Y,direction.X)*2.6f;
                DrawLine(a+lateral,b+lateral,rut,2,true);
                DrawLine(a-lateral,b-lateral,rut,2,true);
            }
        }
    }
    private bool SegmentVisible(Vector2 a,Vector2 b)
    {
        var min=new Vector2(MathF.Min(a.X,b.X)-10,MathF.Min(a.Y,b.Y)-10);
        var max=new Vector2(MathF.Max(a.X,b.X)+10,MathF.Max(a.Y,b.Y)+10);
        return terrainView.Intersects(new Rect2(min,max-min));
    }
    private void DrawTerrainDecals()
    {
        if(terrainGeometry.decals.Length==0)return;
        bool speckle=camera.Zoom>=SpeckleZoom;
        Color dark=new(terrainGeometry.terrainBase.Darkened(.24f),.17f),light=new(terrainGeometry.terrainBase.Lightened(.18f),.15f);
        Color snow=new(.86f,.93f,1f,.20f),stain=new(.10f,.14f,.18f,.24f);
        for(int i=0;i<terrainGeometry.decals.Length;i++)
        {
            var decal=terrainGeometry.decals[i];
            bool fine=decal.Kind==2;
            if(fine&&!speckle)continue;
            var p=Project(decal.Position);
            if(!terrainView.HasPoint(p))continue;
            float size=decal.Size*(fine?.45f:1f);
            // A lifted quad reads as a surface mark instead of a screen-space sticker.
            var along=new Vector2(MathF.Cos(decal.Lift),MathF.Sin(decal.Lift))*(size*scale.X*.5f);
            var across=new Vector2(-along.Y,along.X)*.42f;
            for(int vertex=0;vertex<SurfacePatch.Length;vertex++)
            {
                var shape=SurfacePatchShape[(vertex+i)%SurfacePatch.Length];
                SurfacePatch[vertex]=p+along*shape.X+across*shape.Y;
            }
            Color color=sim.Map.Style switch
            {
                TerrainStyle.Snow=>new Color(terrainGeometry.terrainBase.Darkened(.16f),.12f).Lerp(snow,decal.Alpha),
                TerrainStyle.Oil=>stain,
                TerrainStyle.Volcanic=>dark,
                _=>decal.Alpha>.5f?dark:light
            };
            DrawColoredPolygon(SurfacePatch,new Color(color,color.A*(fine?.6f:1f)));
            if(decal.Kind!=1)continue;
            // Surface character stays low and translucent: it never resembles a blocking prop.
            if(sim.Map.Style is TerrainStyle.Snow or TerrainStyle.Desert)
            {
                var ridge=new Color(terrainGeometry.terrainBase.Lightened(.22f),.22f);
                DrawLine(p-along*.8f-across*.4f,p+along*.65f-across*.4f,ridge,1,true);
                DrawLine(p-along*.5f+across*.4f,p+along*.8f+across*.4f,ridge,1,true);
            }
            else if(sim.Map.Style==TerrainStyle.Volcanic)
            {
                var bend=p+across*.3f;
                var crack=new Color(decal.Alpha>.8f?new Color("dc8249"):terrainGeometry.terrainBase.Darkened(.4f),.28f);
                DrawLine(p-along,bend,crack,1,true);DrawLine(bend,p+along*.6f-across*.4f,crack,1,true);
            }
        }
    }
    // Assets are identified by a hash of their tile, so the layout is stable across frames, saves and
    // rebuilds without touching the simulation's random sources.


    // Dirt trails link each core to the relay and to its nearest deposits. The search only knows land
    // and rock, so a road never depends on where a building happens to stand.


}
