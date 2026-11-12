// FactionRepairAtlas.cs — 绘制阵营维修车方向图集并处理命中。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：LoadFactionRepairAtlases、DrawFactionRepair、FactionRepairHit。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Text.Json;
namespace SignalFront;
// 本分文件负责：绘制阵营维修车方向图集并处理命中；与同名 partial 类型共享状态。
public partial class Main
{
    private readonly Dictionary<Faction,DirectionalAtlas> factionRepairAtlases=new();
    private void LoadFactionRepairAtlases()
    {
        foreach(var faction in Factions.Playable)
        {
            string path=$"res://Assets/Factions/{faction}/Medic/";
            factionRepairAtlases[faction]=DirectionalAtlas.Load(path,$"repair: {faction}");
        }
    }
    private bool DrawFactionRepair(Unit unit,Vector2 position,Color owner)
    {
        if(!factionRepairAtlases.TryGetValue(unit.Faction,out var atlas))return false;
        int frame=TankDirectionIndex(VisualFacing(unit),atlas.Directions);
        DrawTextureRectRegion(Lit(atlas.Body),new Rect2(position-Vector2.One*atlas.LogicalSize*.5f,Vector2.One*atlas.LogicalSize),
            atlas.Region(frame),NightUnitLight);
        var heading=Vector2.FromAngle(frame*Mathf.Tau/atlas.Directions);
        float scale=atlas.LogicalSize/6.8f;
        // The camera compresses model height by cos(asin(.57)); match the atlas projection.
        Vector2 P(float x,float y,float z)=>position+TankArtPoint(heading,x*scale/Mathf.Sqrt(2),y*scale/Mathf.Sqrt(2),z*scale*Mathf.Sqrt(1-.57f*.57f));
        for(int side=-1;side<=1;side+=2)
            DrawLine(P(-.9f,side*.64f,.72f),P(-.25f,side*.64f,.72f),owner,1.7f,true);
        float age=sim.Time-unit.LastVisualRepairAt;
        if(age>=0&&age<.5f)
        {
            float fade=1-age/.5f;
            if(unit.Faction==Faction.Bastion)
            {
                var tool=P(.62f,.42f,1.32f);
                for(int ray=0;ray<3;ray++)
                {
                    var direction=Vector2.FromAngle(ray*Mathf.Tau/3+age*8);
                    DrawLine(tool+direction*1.2f,tool+direction*(2+age*7),new Color(1,.72f,.25f,fade),1,true);
                }
            }
            else if(unit.Faction==Faction.Veil)
            {
                float sweep=Mathf.Sin(age*Mathf.Tau*2)*.19f;
                DrawLine(P(.61f,-.2f,1.27f+sweep),P(.61f,.2f,1.27f+sweep),new Color(.3f,.87f,1,fade),2,true);
            }
            else
            {
                float phase=age*Mathf.Tau*2;
                for(int node=0;node<2;node++)
                {
                    float angle=phase+node*Mathf.Pi;
                    var point=P(-.55f+Mathf.Cos(angle)*.52f,Mathf.Sin(angle)*.52f,1.35f);
                    DrawCircle(point,1.5f,new Color(.8f,.6f,1,fade));
                }
            }
        }
        return true;
    }
    private bool FactionRepairHit(Unit unit,Vector2 point)
    {
        if(unit.Kind!=Kind.Medic||!factionRepairAtlases.TryGetValue(unit.Faction,out var atlas))return false;
        return atlas.Hit((point-UnitScreen(unit))/camera.Zoom,
            TankDirectionIndex(VisualFacing(unit),atlas.Directions),buildingHitImages);
    }
}
