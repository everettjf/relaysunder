// FactionHarvesterAtlas.cs — 绘制阵营矿车方向图集并处理命中。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：LoadFactionHarvesterAtlases、DrawFactionHarvester、FactionHarvesterHit。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Text.Json;
namespace SignalFront;
// 本分文件负责：绘制阵营矿车方向图集并处理命中；与同名 partial 类型共享状态。
public partial class Main
{
    private readonly Dictionary<Faction,DirectionalAtlas> factionHarvesterAtlases=new();
    private void LoadFactionHarvesterAtlases()
    {
        foreach(var faction in Factions.Playable)
        {
            string path=$"res://Assets/Factions/{faction}/Harvester/";
            factionHarvesterAtlases[faction]=DirectionalAtlas.Load(path,$"harvester: {faction}");
        }
    }
    private bool DrawFactionHarvester(Unit unit,Vector2 position,Color owner)
    {
        if(!factionHarvesterAtlases.TryGetValue(unit.Faction,out var atlas))return false;
        int frame=TankDirectionIndex(VisualFacing(unit),atlas.Directions);
        DrawTextureRectRegion(Lit(atlas.Body),new Rect2(position-Vector2.One*atlas.LogicalSize*.5f,Vector2.One*atlas.LogicalSize),
            atlas.Region(frame),NightUnitLight);
        var heading=Vector2.FromAngle(frame*Mathf.Tau/atlas.Directions);
        float scale=atlas.LogicalSize/6.8f;
        // The camera compresses model height by cos(asin(.57)); match the atlas projection.
        Vector2 P(float x,float y,float z)=>position+TankArtPoint(heading,x*scale/Mathf.Sqrt(2),y*scale/Mathf.Sqrt(2),z*scale*Mathf.Sqrt(1-.57f*.57f));
        for(int side=-1;side<=1;side+=2)
            DrawLine(P(-1.3f,side*.75f,1.23f),P(-.95f,side*.75f,1.23f),owner,1.7f,true);
        int pieces=Mathf.CeilToInt(8*Mathf.Clamp(unit.Cargo/160f,0,1));
        for(int i=0;i<pieces;i++)
        {
            float x=-1.22f+(i%4)*.34f,y=-.25f+(i/4)*.5f;
            var center=P(x,y,1.48f);
            var a=center+new Vector2(-1.5f,0);var b=center+new Vector2(0,-2);
            var c=center+new Vector2(1.5f,0);var d=center+new Vector2(0,1);
            DrawColoredPolygon(new[]{a,b,c,d},new Color("d8b766")*NightUnitLight);
            DrawLine(b,d,new Color("8a682d")*NightUnitLight,.7f,true);
        }
        float age=sim.Time-unit.LastVisualHarvestAt;
        if(age>=0&&age<.8f&&unit.Action=="harvest"&&unit.Path.Count==0)
        {
            float fade=1-age/.8f,phase=age*Mathf.Tau*3;
            if(unit.Faction==Faction.Bastion)
            {
                for(int side=-1;side<=1;side+=2)for(int tooth=0;tooth<3;tooth++)
                {
                    float angle=phase+tooth*Mathf.Tau/3;
                    DrawLine(P(1.88f,side*.57f,.52f),P(1.88f,side*.57f+Mathf.Cos(angle)*.27f,.52f+Mathf.Sin(angle)*.27f),new Color(1,.7f,.23f,fade),1,true);
                }
            }
            else if(unit.Faction==Faction.Veil)
            {
                for(int side=-1;side<=1;side+=2)
                {
                    float travel=(age*3)%1;
                    var point=P(2.04f-travel*.38f,side*.44f,.65f);
                    DrawLine(point,point+new Vector2(0,-2),new Color(.6f,.9f,1,fade),1.5f,true);
                }
            }
            else
            {
                for(int node=0;node<3;node++)
                {
                    float angle=phase+node*Mathf.Tau/3;
                    DrawCachedDot(P(1.61f,Mathf.Cos(angle)*.36f,.72f+Mathf.Sin(angle)*.36f),1.3f,new Color(.75f,.6f,1,fade));
                }
            }
        }
        float deliveryAge=sim.Time-unit.LastVisualDeliveryAt;
        if(deliveryAge>=0&&deliveryAge<.7f)
        {
            float fade=1-deliveryAge/.7f;
            var start=P(-1.62f,0,1.15f);var end=start+new Vector2(0,-5-deliveryAge*8);
            DrawLine(start,end,new Color(.95f,.8f,.36f,fade),1.5f,true);
            DrawLine(end,end+new Vector2(-2,3),new Color(.95f,.8f,.36f,fade),1,true);
            DrawLine(end,end+new Vector2(2,3),new Color(.95f,.8f,.36f,fade),1,true);
        }
        return true;
    }
    private bool FactionHarvesterHit(Unit unit,Vector2 point)
    {
        if(unit.Kind!=Kind.Harvester||!factionHarvesterAtlases.TryGetValue(unit.Faction,out var atlas))return false;
        return atlas.Hit((point-UnitScreen(unit))/camera.Zoom,
            TankDirectionIndex(VisualFacing(unit),atlas.Directions),buildingHitImages);
    }
}
