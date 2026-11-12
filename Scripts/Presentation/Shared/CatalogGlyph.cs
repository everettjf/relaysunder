// CatalogGlyph.cs — 在目录卡片中绘制矢量符号与图集缩略图。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：SetBuildingTexture、VisibleRegion、SetAtlas、GroundPlate。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
namespace SignalFront;
// Small vector silhouettes remain sharp at native Retina resolution.
public partial class CatalogGlyph : Control
{
    public Kind Kind { get; set; }
    public Faction Faction { get; set; }
    public Texture2D? TurretPlatform { get; set; }
    public Texture2D? AtlasBody { get; private set; }
    public Texture2D? AtlasTurret { get; private set; }
    public Texture2D? BuildingTexture { get; private set; }
    public void SetBuildingTexture(Texture2D? texture)
    {
        if(BuildingTexture==texture)return;
        BuildingTexture=texture;QueueRedraw();
    }
    private int atlasFrame;
    public Rect2 AtlasRegion { get; private set; }
    private static readonly System.Collections.Generic.Dictionary<(Texture2D,Texture2D?,int),Rect2> atlasRegions=new();
    private static readonly Color GlyphSteel=new("9aa6ae");
    private static readonly Color GlyphSteelDark=new("5d6a73");
    private static readonly Color GlyphShadow=new("39424a");
    private static readonly Color GlyphAccent=new("4fb8d6");
    private static readonly Color GlyphWarm=new("d99a54");
    private static Rect2 VisibleRegion(Texture2D body,Texture2D? turret,int frame)
    {
        var key=(body,turret,frame);
        if(atlasRegions.TryGetValue(key,out var cached))return cached;
        using var hull=ArtImages.AlphaMask(body);using var gun=turret!=null?ArtImages.AlphaMask(turret):null;
        int left=frame,top=frame,right=-1,bottom=-1;
        for(int y=0;y<frame;y++)for(int x=0;x<frame;x++)
            if(hull.GetPixel(x,y).A>=.15f||(gun!=null&&gun.GetPixel(x,y).A>=.15f))
            {left=System.Math.Min(left,x);top=System.Math.Min(top,y);right=System.Math.Max(right,x);bottom=System.Math.Max(bottom,y);}
        var region=right<0?new Rect2(0,0,frame,frame):new Rect2(left,top,right-left+1,bottom-top+1).Grow(2).Intersection(new Rect2(0,0,frame,frame));
        atlasRegions[key]=region;return region;
    }
    public void SetAtlas(Texture2D? body,Texture2D? turret,int frame)
    {
        if(AtlasBody==body&&AtlasTurret==turret&&atlasFrame==frame)return;
        AtlasBody=body;AtlasTurret=turret;atlasFrame=frame;
        AtlasRegion=body==null?default:VisibleRegion(body,turret,frame);QueueRedraw();
    }
    // A soft elliptical plate under a catalog glyph. Rendered art lifted straight onto a paper card reads as a
    // floating model: the plate grounds it the way the battlefield's contact shadow grounds a unit, and it
    // gives the pale hulls something to separate from.
    private void GroundPlate(Vector2 center,float rx,float ry)
    {
        const int segments=24;
        var points=new Vector2[segments];
        for(int i=0;i<segments;i++)
        {
            float angle=i*Mathf.Tau/segments;
            points[i]=center+new Vector2(MathF.Cos(angle)*rx,MathF.Sin(angle)*ry);
        }
        DrawColoredPolygon(points,new Color(0,0,0,.15f));
    }
    public override void _Draw()
    {
        if(BuildingTexture!=null)
        {
            var sourceSize=BuildingTexture.GetSize();
            float fit=Mathf.Min((Size.X-6)/sourceSize.X,(Size.Y-6)/sourceSize.Y);
            var size=sourceSize*fit;
            var bounds=new Rect2(Size*.5f-size*.5f,size);
            GroundPlate(Size*.5f+new Vector2(0,size.Y*.34f),size.X*.44f,size.Y*.16f);
            DrawTextureRect(BuildingTexture,bounds,false);return;
        }
        if(AtlasBody!=null)
        {
            var source=AtlasRegion;
            // Fit inside the control with a margin: the previous 38x28 box in a 34x25 control clipped the hull
            // by about two pixels on each side, which is most of why the tank icon read as a smudge.
            float scale=Mathf.Min((Size.X-6)/source.Size.X,(Size.Y-6)/source.Size.Y);
            var size=source.Size*scale;
            // Two pixels of margin on every side, so "ink touching the border" is a real clipping signal rather
            // than the icon legitimately filling its box.
            var bounds=new Rect2(Size*.5f-size*.5f,size);
            GroundPlate(Size*.5f+new Vector2(0,size.Y*.34f),size.X*.44f,size.Y*.16f);
            // A dark offset copy of the silhouette separates a light hull from the card without recolouring it.
            var drop=new Color(0,0,0,.38f);
            var dropBounds=new Rect2(bounds.Position+new Vector2(1.4f,1.6f),bounds.Size);
            DrawTextureRectRegion(AtlasBody,dropBounds,source,drop);
            if(AtlasTurret!=null)DrawTextureRectRegion(AtlasTurret,dropBounds,source,drop);
            DrawTextureRectRegion(AtlasBody,bounds,source);
            if(AtlasTurret!=null)DrawTextureRectRegion(AtlasTurret,bounds,source);
            return;
        }
        // The vector silhouettes float for the same reason; one plate under all of them is enough.
        GroundPlate(new Vector2(18,25),12,3.2f);
        // Fallback silhouettes follow the owning panel so they remain legible on both palettes.
        var color=GetThemeColor("font_color","Label");
        if(Content.IsInfantry(Kind))
        {
            DrawSetTransform(new Vector2(12,22),0,new Vector2(.9f,.9f));
            Main.DrawInfantryArt(this,new Unit{Kind=Kind,Faction=Faction,Facing=Vector2.Right},Vector2.Zero,color);
            DrawSetTransform(Vector2.Zero);return;
        }
        if(Kind==Kind.Sentinel)
        {
            DrawSetTransform(new Vector2(17,18),0,new Vector2(.32f,.32f));
            Main.DrawSentinelArt(this,new Unit{Kind=Kind.Sentinel},Vector2.Zero,color,true);
            DrawSetTransform(Vector2.Zero);
            return;
        }
        if(Kind==Kind.Turret&&TurretPlatform!=null)
        {
            DrawSetTransform(new Vector2(17,18),0,new Vector2(.36f,.36f));
            Main.DrawDefenseTurretArt(this,TurretPlatform,new Unit{Facing=Vector2.Right},Vector2.Zero,color,Colors.White);
            DrawSetTransform(Vector2.Zero);
            return;
        }
        void Line(float x,float y,float xx,float yy,float width=1.5f)=>DrawLine(new(x,y),new(xx,yy),color,width,true);
        void Shape(params Vector2[] points)=>DrawPolyline(points,color,1.5f,true);
        // The procedural buildings are drawn as filled silhouettes in the same steel palette as the rendered
        // sprites, because a 1.5 px outline next to a rendered Power plant read as a different, rougher icon set.
        void Fill(Color fill,params Vector2[] points)=>DrawColoredPolygon(points,fill);
        void Block(float x0,float y0,float x1,float y1,Color body,Color top)
        {
            Fill(GlyphShadow,new(x0,y1),new(x1,y1),new(x1-1.5f,y0+2),new(x0+1.5f,y0+2));
            Fill(body,new(x0+1.5f,y0+2),new(x1-1.5f,y0+2),new(x1-1.5f,y1-2),new(x0+1.5f,y1-2));
            Fill(top,new(x0+1.5f,y0),new(x1-1.5f,y0),new(x1-1.5f,y0+2.4f),new(x0+1.5f,y0+2.4f));
        }
        void Plinth(float halfWidth,float y,float height,Color body)
        {
            Fill(GlyphShadow,new(19-halfWidth-1,y+height),new(19+halfWidth+1,y+height),new(19+halfWidth-1,y),new(19-halfWidth+1,y));
            Fill(body,new(19-halfWidth+1,y),new(19+halfWidth-1,y),new(19+halfWidth-3,y+height-1.6f),new(19-halfWidth+3,y+height-1.6f));
        }
        switch(Kind)
        {
            case Kind.Wall:
                // Three posts joined by two lower spans, the shape a laid wall line takes on the field.
                Block(4,14,14,24,GlyphSteelDark,GlyphSteel);Block(24,14,34,24,GlyphSteelDark,GlyphSteel);
                foreach(float x in new[]{1f,14f,27f})Block(x,8,x+10,24,GlyphSteel,GlyphAccent);
                break;
            case Kind.Skyhammer:
                // A swept delta with a bomb under it.
                Line(3,17,31,17,2);Line(3,17,17,4);Line(31,17,17,4);
                Line(17,4,17,12);DrawRect(new Rect2(15,20,4,6),color);
                break;
            case Kind.Marauder:
                // A rotor disc over a stubby hull with a chin gun.
                Line(4,14,30,14,2);Line(17,6,17,22,2);
                DrawArc(new(17,9),4,0,Mathf.Tau,16,color,1.4f,true);
                DrawRect(new Rect2(12,16,10,7),color);Line(26,19,31,21,1.5f);
                break;
            case Kind.Wisp: case Kind.Hornet: case Kind.Kestrel:
                Line(7,5,27,21);Line(7,21,27,5);
                foreach(var p in new[]{new Vector2(7,5),new Vector2(27,5),new Vector2(7,21),new Vector2(27,21)})
                    DrawArc(p,4,0,Mathf.Tau,16,color,1,true);
                DrawRect(new Rect2(14,8,6,10),color);
                if(Kind!=Kind.Wisp){Line(14,8,14,1);Line(20,8,20,1);}
                break;
            case Kind.Aegis:
            {
                // A point-defense turret with two elevated launcher pods: the world art drawn at 0.38 scale read
                // as a thin outline beside the rendered building sprites, so this is a filled silhouette.
                Plinth(12,25,4,GlyphSteelDark);
                Fill(GlyphSteel,new(12,23),new(13.5f,15),new(24.5f,15),new(26,23));
                Fill(GlyphSteelDark,new(12,23),new(26,23),new(24.5f,20.6f),new(13.5f,20.6f));
                Fill(GlyphSteel,new(15,15),new(23,15),new(22,11),new(16,11));
                Fill(GlyphShadow,new(14,12.4f),new(17,7.4f),new(19.6f,8.8f),new(16.6f,13.8f));
                Fill(GlyphWarm,new(14.6f,7.2f),new(18.4f,8.6f),new(17.6f,10.4f),new(13.8f,9));
                Fill(GlyphShadow,new(24,12.4f),new(21,7.4f),new(18.4f,8.8f),new(21.4f,13.8f));
                Fill(GlyphWarm,new(23.4f,7.2f),new(19.6f,8.6f),new(20.4f,10.4f),new(24.2f,9));
                Fill(GlyphAccent,new(17.6f,15.6f),new(20.4f,15.6f),new(20.4f,18.4f),new(17.6f,18.4f));
                break;
            }
            case Kind.ChronoChamber:
            {
                // A ring platform with an aperture, and a column of marks rising from it.
                Plinth(13,26,3,GlyphSteelDark);
                Fill(GlyphSteel,new(8,19),new(13,13),new(25,13),new(30,19),new(25,25),new(13,25));
                Fill(GlyphShadow,new(13,16),new(20,13.6f),new(25,19),new(20,24.4f),new(13,22));
                Fill(GlyphAccent,new(15,18),new(20,16.4f),new(23,19),new(20,21.6f),new(15,20));
                Fill(GlyphSteel,new(18,13),new(20,13),new(20,6),new(18,6));
                Fill(GlyphAccent,new(14,8),new(20,3.4f),new(20,6),new(16,10));
                Fill(GlyphAccent,new(24,8),new(20,3.4f),new(20,6),new(22,10));
                break;
            }
            case Kind.SignalSpire:
            {
                // A tapered lattice mast with a beacon.
                Plinth(9,26,3,GlyphSteelDark);
                Fill(GlyphSteelDark,new(15,4),new(23,4),new(26,26),new(12,26));
                Fill(GlyphSteel,new(17,4),new(21,4),new(23,26),new(15,26));
                for(int rung=8;rung<=22;rung+=5)
                {
                    float spread=1.6f+(rung-4)*.16f;
                    Fill(GlyphSteel,new(19-spread,rung),new(19+spread,rung),new(19+spread,rung+1.6f),new(19-spread,rung+1.6f));
                }
                Fill(GlyphAccent,new(17,3),new(21,3),new(21,7),new(17,7));
                DrawArc(new(19,6),3.6f,0,Mathf.Tau,18,new Color(GlyphAccent,.7f),1.3f,true);
                break;
            }
            case Kind.FieldEmitter:
            {
                // A charged dome on a plinth: filled, with a lit rim, so it carries the same weight as a sprite.
                Plinth(13,24,4,GlyphSteelDark);
                Fill(GlyphSteel,new(6,24),new(9,15),new(14,11),new(24,11),new(29,15),new(32,24));
                Fill(GlyphSteelDark,new(6,24),new(32,24),new(30,21.5f),new(8,21.5f));
                Fill(GlyphAccent,new(11,16.5f),new(15,12.6f),new(23,12.6f),new(27,16.5f),new(19,15.4f));
                DrawArc(new(19,24),10,Mathf.Pi,Mathf.Tau,20,new Color(GlyphAccent,.75f),1.4f,true);
                break;
            }
            case Kind.Lifter:
                // A twin-rotor airlift with an open bay.
                Line(4,16,30,16);Line(13,10,13,22,2);Line(21,10,21,22,2);
                DrawArc(new(9,16),4,0,Mathf.Tau,16,color,1.4f,true);
                DrawArc(new(25,16),4,0,Mathf.Tau,16,color,1.4f,true);
                DrawRect(new Rect2(14,18,4,5),color);
                break;
            case Kind.MissileSilo:
            {
                Plinth(14,25,3,GlyphSteelDark);
                Block(5,12,16,25,GlyphSteelDark,GlyphSteel);
                Block(22,12,33,25,GlyphSteelDark,GlyphSteel);
                Fill(GlyphShadow,new(16,12),new(22,12),new(22,25),new(16,25));
                Fill(GlyphSteel,new(17,25),new(21,25),new(21,9),new(17,9));
                Fill(GlyphWarm,new(17,9),new(21,9),new(19,3));
                Fill(GlyphAccent,new(15,22),new(23,22),new(23,24),new(15,24));
                break;
            }
            case Kind.StormConduit:
            {
                // A mast with two coil rings and a beacon: filled, like the buildings that have sprites. The old
                // line version also reached above the control, which the glyph audit reported as clipped ink.
                Plinth(8,26,3,GlyphSteelDark);
                Fill(GlyphSteelDark,new(16,4),new(22,4),new(22,26),new(16,26));
                Fill(GlyphSteel,new(17.5f,4),new(20.5f,4),new(20.5f,26),new(17.5f,26));
                Fill(GlyphSteel,new(11,9),new(27,9),new(27,12),new(11,12));
                Fill(GlyphSteel,new(12,16),new(26,16),new(26,18.6f),new(12,18.6f));
                Fill(GlyphAccent,new(12.6f,9.6f),new(25.4f,9.6f),new(25.4f,11.4f),new(12.6f,11.4f));
                Fill(GlyphAccent,new(13.6f,16.6f),new(24.4f,16.6f),new(24.4f,18),new(13.6f,18));
                Fill(GlyphWarm,new(16.6f,3),new(21.4f,3),new(21.4f,7),new(16.6f,7));
                DrawArc(new(19,5),4.4f,0,Mathf.Tau,18,new Color(GlyphWarm,.65f),1.3f,true);
                break;
            }
            case Kind.Corsair:
                Shape(new(5,15),new(10,22),new(25,22),new(31,15),new(5,15));
                Line(12,15,12,10);Line(12,10,20,10);Line(20,10,20,15);Line(22,13,30,11);
                break;
            case Kind.Tidebreaker:
                Shape(new(2,14),new(9,23),new(26,23),new(33,14),new(2,14));
                Line(10,14,10,8);Line(10,8,24,8);Line(24,8,24,14);Line(17,8,17,1);
                break;
            case Kind.Shipyard:
            {
                // A slipway: plinth, hull in the dock, and a gantry over it.
                Plinth(15,25,3,GlyphSteelDark);
                Fill(GlyphSteel,new(8,17),new(11,23),new(27,23),new(30,17),new(19,19.5f));
                Fill(GlyphSteelDark,new(12,19),new(16,17.5f),new(24,17.5f),new(28,19),new(20,20.8f));
                Block(4,5,8,25,GlyphSteelDark,GlyphSteel);
                Block(30,5,34,25,GlyphSteelDark,GlyphSteel);
                Fill(GlyphSteel,new(4,4),new(34,4),new(34,7),new(4,7));
                Fill(GlyphAccent,new(17,7),new(21,7),new(21,10),new(17,10));
                break;
            }
            case Kind.Turret:
                Line(4,23,30,23);Line(17,22,17,12,3);
                Shape(new(8,12),new(8,6),new(26,6),new(26,12),new(8,12));
                if(Kind==Kind.Turret)Line(17,6,29,0,3);
                else{Line(12,6,9,0,2);Line(22,6,25,0,2);}
                break;
            default:
                Shape(new(3,14),new(8,10),new(27,10),new(32,14),new(29,22),new(5,22),new(3,14));
                Line(6,18,29,18);
                if(Kind==Kind.Medic){Line(17,3,17,13,3);Line(12,8,22,8,3);}
                else if(Kind==Kind.Harvester){DrawRect(new Rect2(8,3,15,7),color,false,1.5f);Line(28,10,32,3);}
                else{Line(14,10,14,5);Line(14,5,23,5);Line(23,5,32,Kind==Kind.Artillery?0:4,2);}
                break;
        }
    }
}
