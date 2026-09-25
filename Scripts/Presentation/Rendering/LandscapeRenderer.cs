// LandscapeRenderer.cs — 构建并按遮挡顺序绘制世界图集中的树木与建筑。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：BuildLandscape、DrawLandscapeGround、DrawLandscapeBehind、DrawLandscapeTree。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
namespace SignalFront;

// Neutral scenery uses the same footprints as pathfinding and the same depth pass as units.
public partial class Main
{
    private LandscapeObject[] landscape=Array.Empty<LandscapeObject>();
    private readonly HashSet<Vector2I> landscapeFootprints=new();
    private int landscapeFlush;
    private void BuildLandscape()
    {
        landscape=(sim.Map.Landscape??Array.Empty<LandscapeObject>()).OrderBy(o=>o.Position.X+o.Position.Y+o.Footprint.X+o.Footprint.Y).ToArray();
        landscapeFootprints.Clear();
        foreach(var item in landscape)
            for(int y=0;y<item.Footprint.Y;y++)for(int x=0;x<item.Footprint.X;x++)
                landscapeFootprints.Add(Simulation.Cell(item.Position)+new Vector2I(x,y));
    }
    private void DrawLandscapeGround()
    {
        foreach(var item in landscape)
        {
            if(item.Kind<LandscapeObjectKind.Apartment)continue;
            var p=Project(item.Position);if(!EnvironmentOnScreen(p,180))continue;
            var a=item.Position-Vector2.One;
            var b=a+new Vector2(item.Footprint.X+1,0);
            var c=a+(Vector2)item.Footprint+Vector2.One;
            var d=a+new Vector2(0,item.Footprint.Y+1);
            DrawColoredPolygon(new[]{Project(a),Project(b),Project(c),Project(d)},new Color("667476",.72f));
            DrawLine(Project(a),Project(b),new Color("aab2a5",.6f),2);
            DrawLine(Project(a),Project(d),new Color("aab2a5",.6f),2);
        }
    }
    private void DrawLandscapeBehind(float depth)
    {
        while(landscapeFlush<landscape.Length)
        {
            var item=landscape[landscapeFlush];
            if(item.Position.X+item.Position.Y+item.Footprint.X+item.Footprint.Y>=depth)break;
            landscapeFlush++;
            var p=Project(item.Position);
            if(!EnvironmentOnScreen(p,300))continue;
            if(!ViewerExplored(item.Position))continue;
            if(item.Kind is LandscapeObjectKind.Pine or LandscapeObjectKind.Broadleaf)DrawLandscapeTree(item,p);
            else DrawLandscapeBuilding(item);
        }
    }
    private void DrawLandscapeTree(LandscapeObject item,Vector2 p)
    {
        float size=11+item.Height*2;bool snow=sim.Map.Style==TerrainStyle.Snow;
        var shadow=Enumerable.Range(0,12).Select(i=>p+new Vector2(size*.3f,5)+new Vector2(MathF.Cos(i*Mathf.Tau/12)*size*.8f,MathF.Sin(i*Mathf.Tau/12)*size*.32f)).ToArray();
        DrawColoredPolygon(shadow,new Color(0,0,0,.2f));
        DrawLine(p,p-new Vector2(0,size*1.8f),new Color("605a42"),3);
        if(item.Kind==LandscapeObjectKind.Pine)
        {
            for(int layer=0;layer<3;layer++)
            {
                float width=size*(1-layer*.2f),y=-size*.5f-layer*size*.5f;
                var shape=new[]{p+new Vector2(-width,y),p+new Vector2(0,y-size*1.4f),p+new Vector2(width,y)};
                DrawColoredPolygon(shape,new Color(layer==0?"26483d":layer==1?"38634e":"4f7960"));
                if(snow)DrawColoredPolygon(new[]{shape[1],shape[1].Lerp(shape[0],.72f),shape[1].Lerp(shape[2],.72f)},new Color("d4e2df"));
            }
        }
        else
        {
            var shade=new Color(item.Variant%3==0?"56734a":"3e6849");
            DrawCircle(p-new Vector2(0,size*1.5f),size,shade.Darkened(.2f));
            DrawCircle(p+new Vector2(-size*.4f,-size*1.85f),size*.72f,shade);
            DrawCircle(p+new Vector2(size*.35f,-size*1.8f),size*.65f,shade.Lightened(.12f));
            DrawCircle(p+new Vector2(-size*.3f,-size*2.15f),size*.4f,shade.Lightened(.22f));
        }
    }
    private void DrawLandscapeBuilding(LandscapeObject item)
    {
        var world=item.Position-Vector2.One*.5f;
        var a=Project(world);var b=Project(world+new Vector2(item.Footprint.X,0));
        var c=Project(world+(Vector2)item.Footprint);var d=Project(world+new Vector2(0,item.Footprint.Y));
        if(item.Kind==LandscapeObjectKind.TankFarm)
        {
            var point=(a+c)*.5f;float radius=item.Footprint.X*10;float tankHeight=item.Height*4;
            var bottom=Enumerable.Range(0,20).Select(i=>point+new Vector2(MathF.Cos(i*Mathf.Tau/20)*radius,MathF.Sin(i*Mathf.Tau/20)*radius*.48f)).ToArray();
            var top=bottom.Select(v=>v-new Vector2(0,tankHeight)).ToArray();
            DrawColoredPolygon(bottom,new Color(0,0,0,.25f));
            DrawColoredPolygon(new[]{point+new Vector2(-radius,0),point+new Vector2(radius,0),point+new Vector2(radius,-tankHeight),point+new Vector2(-radius,-tankHeight)},new Color("73868b"));
            DrawColoredPolygon(top,new Color(sim.Map.Style==TerrainStyle.Snow?"d6e1df":"c0c8bd"));
            DrawPolyline(top.Concat(new[]{top[0]}).ToArray(),new Color("d5d2b7"),2,true);
            DrawLine(point+new Vector2(radius*.65f,-tankHeight),point+new Vector2(radius*.65f,0),new Color("d3b876"),2);
            return;
        }
        float height=item.Height*6;
        var lift=new Vector2(0,height);var roof=new[]{a-lift,b-lift,c-lift,d-lift};
        var colors=new[]{"829493","9d9685","718798","b0a28a","788577","887f85","9aabaf","847668"};
        var wall=new Color(colors[item.Variant%colors.Length]);
        if(sim.Map.Style==TerrainStyle.Snow)wall=wall.Lerp(new Color("b5c8cf"),.3f);
        DrawColoredPolygon(new[]{a+new Vector2(12,6),b+new Vector2(28,10),c+new Vector2(28,10),d+new Vector2(12,6)},new Color(0,0,0,.22f));
        DrawColoredPolygon(new[]{b,c,c-lift,b-lift},wall.Darkened(.3f));
        DrawColoredPolygon(new[]{d,c,c-lift,d-lift},wall.Darkened(.13f));
        DrawColoredPolygon(roof,wall.Lightened(.12f));
        DrawPolyline(new[]{roof[0],roof[1],roof[2],roof[3],roof[0]},wall.Lightened(.28f),1.4f,true);
        if(item.Kind==LandscapeObjectKind.Warehouse)
        {
            for(int i=1;i<6;i++)DrawLine(roof[0].Lerp(roof[3],i/6f),roof[1].Lerp(roof[2],i/6f),wall.Darkened(.16f),1);
            var door=c.Lerp(d,.5f);DrawLine(door-new Vector2(0,4),door-new Vector2(0,MathF.Min(24,height*.65f)),new Color("36434a"),13);
        }
        else
        {
            int floors=Math.Max(1,item.Height/2);
            foreach(var edge in new[]{(b,c),(d,c)})
                for(int level=0;level<floors;level++)for(int window=1;window<5;window++)
                {
                    var at=edge.Item1.Lerp(edge.Item2,window/5f)-new Vector2(0,10+level*10);
                    if(10+level*10>height-5)continue;
                    DrawLine(at-new Vector2(2,0),at+new Vector2(2,0),new Color((window+level+item.Variant)%5==0?"c9bb78":"354e5b"),4);
                }
            var middle=(roof[0]+roof[2])*.5f;
            DrawColoredPolygon(new[]{middle+new Vector2(-10,-4),middle+new Vector2(2,-10),middle+new Vector2(12,-5),middle+new Vector2(0,1)},wall.Darkened(.2f));
            if(item.Kind==LandscapeObjectKind.Tower)
            {DrawLine(middle,middle-new Vector2(0,23),new Color("b8c1bd"),2);DrawCircle(middle-new Vector2(0,23),2,new Color("dfa977"));}
        }
        if(item.Kind==LandscapeObjectKind.Observatory)
        {
            var dish=(roof[0]+roof[2])*.5f-new Vector2(0,8);
            DrawLine(dish+new Vector2(0,8),dish-new Vector2(0,14),new Color("b6c2be"),3);
            DrawArc(dish-new Vector2(0,14),14,.1f,Mathf.Pi-.1f,16,new Color("d5d9cb"),5,true);
            DrawLine(dish-new Vector2(0,14),dish+new Vector2(-6,-28),new Color("8c9da1"),2);
        }
        // Snow accumulates on roofs while the cliff/building silhouette stays readable.
        if(sim.Map.Style==TerrainStyle.Snow)
            DrawColoredPolygon(new[]{roof[0].Lerp(roof[2],.07f),roof[1].Lerp(roof[3],.07f),roof[2].Lerp(roof[0],.2f),roof[3].Lerp(roof[1],.2f)},new Color("d9e6e7"));
    }
}
