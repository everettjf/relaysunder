// DefenseTurretDrawing.cs — 绘制防御炮塔、炮口与点击轮廓：渲染底座加 32 方向炮头，旧世界与缺素材时用程序绘制。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：TurretMuzzle、TurretHit、DrawDefenseTurret、DrawDefenseTurretArt（程序绘制回退）。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;
// 本分文件负责：绘制防御炮塔、炮口与点击轮廓；与同名 partial 类型共享状态。
public partial class Main
{
    private static Vector2 TurretMuzzleOffset(Vector2 facing)
    {
        facing=facing.Normalized();if(facing.LengthSquared()<.1f)facing=Vector2.Right;
        return new((facing.X-facing.Y)*30,(facing.X+facing.Y)*30*.57f-39);
    }
    private static bool TurretGunHit(Vector2 facing,Vector2 point)
    {
        var pivot=new Vector2(0,-37);
        return point.DistanceSquaredTo(pivot)<225||point.DistanceSquaredTo(Geometry2D.GetClosestPointToSegment(point,pivot,TurretMuzzleOffset(facing)))<=25;
    }
    /// <summary>The rendered head for this turret's faction and the pad point it turns about, when the world draws it.</summary>
    private bool TryTurretHead(Faction faction,out DirectionalAtlas head,out Vector2 pivot)
    {
        pivot=default;
        if(!turretHeads.TryGetValue(faction,out head!)||ShapedAnchor(Kind.Turret,faction,"head") is not {} point)return false;
        pivot=point;return true;
    }
    /// <summary>Where a turret's shot leaves, relative to its drawn ground point: the projected muzzle of the
    /// rendered head frame for this heading, or the procedural barrel's tip.</summary>
    private Vector2 TurretMuzzle(Faction faction,Vector2 facing)
    {
        if(!TryTurretHead(faction,out var head,out var pivot))return TurretMuzzleOffset(facing);
        return pivot+head.MuzzleOffsets![TankDirectionIndex(facing,head.Directions)];
    }
    /// <summary>Picking on the turning gun, in local drawing coordinates; the pad is picked through its sprite.</summary>
    private bool TurretHit(Unit unit,Vector2 local)
    {
        if(!TryTurretHead(unit.Faction,out var head,out var pivot))return TurretGunHit(VisualFacing(unit),local);
        return head.Hit(local-pivot,TankDirectionIndex(VisualFacing(unit),head.Directions),buildingHitImages);
    }
    private void DrawDefenseTurret(Unit unit,Vector2 origin,Color team,Color tint)
    {
        if(!TryTurretHead(unit.Faction,out var head,out var pivot))
        {DrawDefenseTurretArt(this,turretPlatformTexture,unit,origin,team,tint*NightUnitLight,VisualFacing(unit));return;}
        DrawBuildingBody(unit,origin,tint);
        DrawLine(origin+new Vector2(-10,12),origin+new Vector2(10,12),team,2);
        // The gun goes on once the pad is assembled; damage and power shading match the pad.
        float shade=1;
        if(buildingVisualStates.TryGetValue(unit.Id,out var state))
        {
            if(state.Completion<1)return;
            shade=1-state.Damage*.24f;if(state.Offline)shade*=.62f;
        }
        int frame=TankDirectionIndex(VisualFacing(unit),head.Directions);
        DrawTextureRectRegion(Lit(head.Body),new Rect2(origin+pivot-Vector2.One*head.LogicalSize*.5f,Vector2.One*head.LogicalSize),
            head.Region(frame),tint*new Color(shade,shade,shade)*NightUnitLight);
    }
    internal static void DrawDefenseTurretArt(CanvasItem canvas,Texture2D platform,Unit unit,Vector2 origin,Color team,Color tint,Vector2? drawnFacing=null)
    {
        canvas.DrawTextureRect(platform,new Rect2(origin+new Vector2(-42,-62),new Vector2(84,84)),false,tint);
        var facing=drawnFacing??unit.Facing;
        var forward=facing.Normalized();if(forward.LengthSquared()<.1f)forward=Vector2.Right;
        var side=new Vector2(-forward.Y,forward.X);
        Vector2 P(float x,float y,float height=0)
        {var v=forward*x+side*y;return origin+new Vector2(v.X-v.Y,(v.X+v.Y)*.57f-30-height);}
        Color Shade(string hex)=>new Color(hex)*tint;
        var muzzle=origin+TurretMuzzleOffset(facing);
        // One turret design, three parameter sets. The painted pad underneath is the shared sprite and stays
        // untouched; the rotating head is drawn from the same housing routine, the same wall/cap palette and
        // the same detail vocabulary (vent slots, team stripe, pale status dot) for every faction. Only the
        // three things the eye can actually pull apart at gameplay size change: housing width, weapon shape,
        // and a slight palette shift. Bastion is the shipped turret unchanged, so this cannot regress it, and
        // the muzzle stays at TurretMuzzleOffset for all three so aiming, TurretGunHit and the render audit
        // keep agreeing with the picture.
        Vector2[] rim;float top;string wall,cap;
        switch(unit.Faction)
        {
            case Faction.Veil:
                // Narrowest housing of the three, with twin thin rails instead of a barrel.
                rim=new Vector2[]{new(-7,-6),new(5,-6),new(9,0),new(5,6),new(-7,6),new(-9,0)};top=7;
                wall="c4b393";cap="e6d7bb";break;
            case Faction.Resonance:
                // Widest and lowest housing, carrying a lens ring instead of a barrel.
                rim=new Vector2[]{new(-8,-7),new(6,-7),new(11,0),new(6,7),new(-8,7),new(-11,0)};top=6;
                wall="b7a9c0";cap="e0d5e8";break;
            default:
                // Bastion and the archived Legacy faction: the shipped wide squat casemate with the heaviest
                // barrel. These numbers are the shipped ones, deliberately.
                rim=new Vector2[]{new(-9,-6),new(7,-6),new(12,0),new(7,6),new(-9,6),new(-12,0)};top=7;
                wall="c4b393";cap="e6d7bb";break;
        }
        canvas.DrawColoredPolygon(rim.Select(v=>P(v.X,v.Y)).ToArray(),Shade("303c46"));
        foreach(int edge in Enumerable.Range(0,rim.Length).OrderBy(i=>P((rim[i].X+rim[(i+1)%rim.Length].X)*.5f,(rim[i].Y+rim[(i+1)%rim.Length].Y)*.5f).Y))
        {
            var a=rim[edge];var b=rim[(edge+1)%rim.Length];
            var worldEdge=forward*(b.X-a.X)+side*(b.Y-a.Y);
            var normal=new Vector2(worldEdge.Y,-worldEdge.X).Normalized();
            var surface=Shade(wall).Darkened(Mathf.Clamp(.22f+normal.Dot(new Vector2(.6f,.8f))*.18f,0,.4f));
            DrawProjectedQuad(canvas,surface,P(a.X,a.Y),P(b.X,b.Y),P(b.X,b.Y,top),P(a.X,a.Y,top));
        }
        canvas.DrawColoredPolygon(rim.Select(v=>P(v.X,v.Y,top)).ToArray(),Shade(cap));
        canvas.DrawLine(P(rim[4].X,rim[4].Y),P(rim[4].X,rim[4].Y,top),Shade("978974"),2,true);
        canvas.DrawMultiline(new[]{P(rim[0].X+2,-4,top+1),P(rim[0].X+7,-4,top+1),P(rim[0].X+2,0,top+1),
            P(rim[0].X+7,0,top+1),P(rim[0].X+2,4,top+1),P(rim[0].X+7,4,top+1)},Shade("485762"),1.5f,true);
        canvas.DrawLine(P(rim[0].X+2,-5,top+1),P(rim[0].X+12,-5,top+1),team,2,true);
        canvas.DrawCircle(P(rim[1].X-2,4,top+2),1.5f,new Color("c9f0ef")*tint);
        if(unit.Faction==Faction.Veil)
        {
            foreach(int rail in new[]{-3,3})
            {
                canvas.DrawLine(P(3,rail,top+1),P(24,rail,top+2),Shade("273740"),3,true);
                canvas.DrawLine(P(5,rail,top+3),P(23,rail,top+3.5f),Shade("eadfc9"),1.6f,true);
            }
            canvas.DrawLine(P(18,0,top+2),muzzle,Shade("273740"),4,true);
            canvas.DrawMultiline(new[]{P(11,-2,top+3),P(24,-2,top+3),P(11,2,top+3),P(24,2,top+3)},team,1,true);
            return;
        }
        if(unit.Faction==Faction.Resonance)
        {
            canvas.DrawLine(P(3,0,top+1),P(15,0,top+2),Shade("4a3f57"),5,true);
            canvas.DrawLine(P(20,0,top+3),muzzle,Shade("4a3f57"),3,true);
            canvas.DrawCircle(P(16,0,top+3),5,Shade("3c3348"));
            canvas.DrawCircle(P(16,0,top+3.5f),3,new Color("b8a6d8")*tint);
            canvas.DrawCircle(P(16,0,top+4),1.4f,new Color("ecdcff")*tint);
            return;
        }
        canvas.DrawLine(P(3,0,top+1),muzzle,Shade("273740"),6,true);
        canvas.DrawLine(P(5,0,top+3),P(28,0,top+4),Shade("eadfc9"),2.3f,true);
        canvas.DrawMultiline(new[]{P(11,-2,top+3),P(26,-2,top+4),P(11,2,top+3),P(26,2,top+4)},team,1,true);
    }
}
