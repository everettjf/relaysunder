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
    private int atlasFrame;
    public Rect2 AtlasRegion { get; private set; }
    private static readonly System.Collections.Generic.Dictionary<(Texture2D,Texture2D?,int),Rect2> atlasRegions=new();
    private static Rect2 VisibleRegion(Texture2D body,Texture2D? turret,int frame)
    {
        var key=(body,turret,frame);
        if(atlasRegions.TryGetValue(key,out var cached))return cached;
        using var hull=body.GetImage();using var gun=turret?.GetImage();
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
        if(AtlasBody!=null)
        {
            var source=AtlasRegion;
            // Fit inside the control with a margin: the previous 38x28 box in a 34x25 control clipped the hull
            // by about two pixels on each side, which is most of why the tank icon read as a smudge.
            float scale=Mathf.Min(34/source.Size.X,26/source.Size.Y);
            var size=source.Size*scale;
            // Two pixels of margin on every side, so "ink touching the border" is a real clipping signal rather
            // than the icon legitimately filling its box.
            var bounds=new Rect2(new Vector2(19,15)-size*.5f,size);
            GroundPlate(new Vector2(19,15+size.Y*.34f),size.X*.44f,size.Y*.16f);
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
        var color=new Color("47666c");
        if(Kind is Kind.Infantry or Kind.Rocket)
        {
            DrawSetTransform(new Vector2(12,22),0,new Vector2(.9f,.9f));
            Main.DrawInfantryArt(this,new Unit{Kind=Kind,Faction=Faction,Facing=Vector2.Right},Vector2.Zero,color);
            DrawSetTransform(Vector2.Zero);return;
        }
        if(Kind==Kind.Aegis)
        {
            DrawSetTransform(new Vector2(17,20),0,new Vector2(.38f,.38f));
            Main.DrawAegisArt(this,new Unit{Kind=Kind.Aegis},Vector2.Zero,color,true);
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
        switch(Kind)
        {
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
            case Kind.ChronoChamber:
                // A ring over a base plate with a rising column of marks: teleport, at catalog size. The ring used
                // to sit at y=20 with radius 11, which put its lower edge at y=31 - one pixel past the control -
                // and the audit caught it as clipped ink on the border.
                DrawArc(new(17,18),8,0,Mathf.Tau,24,color,1.8f,true);
                DrawArc(new(17,18),4,0,Mathf.Tau,20,color,1.4f,true);
                Line(17,9,17,3);Line(14,6,17,3);Line(20,6,17,3);
                break;
            case Kind.FieldEmitter:
                // A dome with spokes over a small base.
                DrawArc(new(17,22),12,Mathf.Pi,Mathf.Tau,24,color,2,true);
                Line(5,22,29,22);Line(17,10,17,24);Line(9,13,17,24);Line(25,13,17,24);
                break;
            case Kind.Lifter:
                // A twin-rotor airlift with an open bay.
                Line(4,16,30,16);Line(13,10,13,22,2);Line(21,10,21,22,2);
                DrawArc(new(9,16),4,0,Mathf.Tau,16,color,1.4f,true);
                DrawArc(new(25,16),4,0,Mathf.Tau,16,color,1.4f,true);
                DrawRect(new Rect2(14,18,4,5),color);
                break;
            case Kind.MissileSilo:
                // Blast doors, a rail and a nose cone: a silo at catalog size.
                Line(4,24,30,24,2);Line(4,24,4,14);Line(30,24,30,14);
                DrawRect(new Rect2(8,14,7,10),color);DrawRect(new Rect2(19,14,7,10),color);
                Line(17,16,17,6,2);Line(13,8,17,3);Line(21,8,17,3);
                break;
            case Kind.StormConduit:
                // Mast, coil rings and a spark head: legible at catalog size.
                Line(17,5,17,26,2);Line(11,26,23,26,2);
                DrawArc(new(17,10),5.5f,0,Mathf.Tau,20,color,1.5f,true);
                DrawArc(new(17,17),5,0,Mathf.Tau,20,color,1.5f,true);
                // The spark head used to reach y=-2, above the control; it now stays inside it.
                Line(17,5,17,2.5f);Line(14,5,17,2.5f);Line(20,5,17,2.5f);
                break;
            case Kind.Tidebreaker: case Kind.Shipyard:
                Shape(new(2,14),new(9,23),new(26,23),new(33,14),new(2,14));
                Line(10,14,10,8);Line(10,8,24,8);Line(24,8,24,14);Line(17,8,17,1);
                if(Kind==Kind.Shipyard){Line(3,11,3,2);Line(3,2,30,2);Line(30,2,30,11);}
                break;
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
