// HealthOverlays.cs — 在单位绘制后提交生命值等覆盖层。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：DrawHealthOverlays。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
namespace SignalFront;
// 本分文件负责：在单位绘制后提交生命值等覆盖层；与同名 partial 类型共享状态。
public partial class Main
{
    private readonly List<(Unit Unit,Vector2 Position,Color Color)> healthOverlays=new();

    private readonly Dictionary<Texture2D,Rect2> buildingVisibleAlphaBounds=new();

    // Cache the actual nontransparent body, not the padded texture rectangle. The
    // result is in local drawing coordinates; the final six-pixel gap is screen-space.
    private bool TryStaticBuildingHealthAnchor(Unit unit,out Vector2 anchor)
    {
        anchor=default;
        if(!factionBuildingGroundPivots.ContainsKey(FactionRoster.Get(unit.Faction,unit.Kind).ArtId)&&!TryShapedBuildingArt(unit.Kind,unit.Faction,out _))return false;
        var (texture,bounds)=BuildingSprite(unit.Kind,unit.Faction);
        if(texture==null)return false;
        // Footprint-true sprites carry a cast shadow; anchor on the opaque body recorded with the render.
        if(shapedBodies.TryGetValue(texture,out var body)){anchor=bounds.Position+body.Position+new Vector2(body.Size.X*.5f,0);return true;}
        if(!buildingVisibleAlphaBounds.TryGetValue(texture,out var visible))
        {
            if(!buildingHitImages.TryGetValue(texture,out var pixels))
                buildingHitImages[texture]=pixels=ArtImages.AlphaMask(texture);
            var used=pixels.GetUsedRect();
            if(!used.HasArea())return false;
            visible=new Rect2((Vector2)used.Position/pixels.GetSize(),(Vector2)used.Size/pixels.GetSize());
            buildingVisibleAlphaBounds[texture]=visible;
        }
        anchor=bounds.Position+(visible.Position+new Vector2(visible.Size.X*.5f,0))*bounds.Size;
        return true;
    }

    // Collect only visible, living units during world drawing. Flush after world
    // geometry so a nearby tall building cannot obscure another unit's health.
    private void DrawHealthOverlays()
    {
        // Keep tactical overlays readable without scaling their area with the battlefield.
        DrawSetTransform(Vector2.Zero);
        foreach(var (unit,position,color) in healthOverlays)
        {
            bool isSelected=selected.Contains(unit.Id);
            float width=unit.Kind==Kind.Wall?24:unit.Building?44:isSelected?28:20;
            float height=unit.Kind==Kind.Wall?-34:unit.Kind==Kind.Base?-90:unit.Kind==Kind.PhotonArray?-111:unit.Kind==Kind.Turret?-68:unit.Kind==Kind.Aegis?-56:unit.Kind==Kind.Radar?-84:
                unit.Kind is Kind.PowerPlant or Kind.Refinery or Kind.Factory or Kind.Barracks or Kind.DroneBay?-80:unit.Building?-46:unit.Kind==Kind.Rocket?-36:-29;
            var bar=TryStaticBuildingHealthAnchor(unit,out var anchor)
                ?CameraPoint(position+anchor)-new Vector2(width/2,6)
                :CameraPoint(position+new Vector2(0,height))-new Vector2(width/2,0);
            DrawSeatBadge(bar+new Vector2(-9,1),unit.Team);
            bool hovered=unit.Id==hoveredUnitId;
            if(isSelected||hovered)DrawRect(new Rect2(bar-new Vector2(1,1),new Vector2(width+2,5)),new Color(isSelected?"d8e7e4":"9fb1b5"),false,1);
            DrawRect(new Rect2(bar,new Vector2(width,3)),new Color("17252e"));
            // Classic reading: the fill says how hurt the unit is (green, yellow, red); the seat badge says whose it is.
            float health=Math.Clamp(unit.Hp/unit.MaxHp,0,1);
            var fill=healthColors?(health>.5f?new Color("5fd35f"):health>.25f?new Color("f2cf3a"):new Color("ef4b3c")):color;
            DrawRect(new Rect2(bar,new Vector2(width*health,3)),fill);
            if(healthColors&&!unit.Building)for(float x=4;x<width-.5f;x+=4)DrawLine(bar+new Vector2(x,0),bar+new Vector2(x,3),new Color("17252e",.8f),1);
            DrawRankChevrons(unit,bar+new Vector2(width+3,-1));
            if(unit.Decisions>0)DrawCircle(bar+new Vector2(width+4,1),2,cyan);
        }
        DrawSetTransform(camera.Offset+BattleShake,0,Vector2.One*camera.Zoom);
    }
    // Hover target for the health bar and outline, set by the cursor resolver each frame.
    private int hoveredUnitId=-1;
    private bool healthColors=true;
    // One silver chevron for a veteran, two gold ones for elite, beside the bar in screen space.
    private void DrawRankChevrons(Unit unit,Vector2 at)
    {
        int rank=sim.Rank(unit);if(rank==0)return;
        var ink=rank==2?new Color("ffd24a"):new Color("dfe6ea");
        for(int i=0;i<rank;i++)
        {
            var o=at+new Vector2(i*6,0);
            DrawPolyline(new[]{o,o+new Vector2(2.5f,2.5f),o+new Vector2(5,0)},new Color(0,0,0,.7f),3,true);
            DrawPolyline(new[]{o,o+new Vector2(2.5f,2.5f),o+new Vector2(5,0)},ink,1.5f,true);
        }
    }
}
