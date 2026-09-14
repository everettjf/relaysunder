using Godot;
using System.Linq;
namespace SignalFront;
public partial class Main
{
    private static readonly Vector2[] InfantryArmorVertices=new Vector2[48];
    private static readonly Color[] InfantryArmorColors=new Color[48];
    private static readonly int[] InfantryArmorIndices=Enumerable.Range(0,12)
        .SelectMany(i=>new[]{i*4,i*4+1,i*4+2,i*4,i*4+2,i*4+3}).ToArray();
    private static Vector2 InfantryAim(Vector2 facing)
    {
        var direction=new Vector2(facing.X-facing.Y,(facing.X+facing.Y)*.57f);
        return direction.LengthSquared()<.01f?Vector2.Right:direction.Normalized();
    }
    private static Vector2 InfantryMuzzleOffset(Kind kind,Vector2 facing)
    {
        var direction=InfantryAim(facing);
        return new Vector2(1,kind==Kind.Rocket?-13:-10)+direction*(kind==Kind.Rocket?16:13);
    }
    private void DrawInfantry(Unit unit,Vector2 p,Color teamColor)
        =>DrawInfantryArt(this,unit,p,teamColor,unit.Path.Count>0?Mathf.Sin(sim.Time*10+unit.Id)*1.5f:0);
    internal static void DrawInfantryArt(CanvasItem canvas,Unit unit,Vector2 p,Color teamColor,float stride=0)
    {
        bool launcher=unit.Kind==Kind.Rocket;
        var direction=InfantryAim(unit.Facing);
        var side=new Vector2(-direction.Y,direction.X);
        var metal=UnitArtPalette.Cc9b99a;var edge=UnitArtPalette.Cf0e3c9;
        var dark=UnitArtPalette.C26333c;var mid=UnitArtPalette.C827c70;
        void Line(Vector2 a,Vector2 b,Color color,float width)=>canvas.DrawLine(p+a,p+b,color,width,true);
        void Weapon()
        {
            var mount=new Vector2(1,launcher?-13:-10);
            var muzzle=InfantryMuzzleOffset(unit.Kind,unit.Facing);
            // Dark receiver and muzzle separate the weapon from bright armor.
            Line(mount-direction*5,muzzle,dark,launcher?5.5f:3.2f);
            Line(mount-direction*(launcher?4:2)-side*.7f,muzzle-direction*2-side*.7f,metal,launcher?3.2f:1.1f);
            if(launcher)
            {
                Line(mount-direction*5-side*2.3f,mount-direction*5+side*2.3f,edge,1.5f);
                Line(muzzle-direction*2-side*2.6f,muzzle-direction*2+side*2.6f,teamColor,1.8f);
                Line(mount+direction*4-side*3,mount+direction*7-side*3,dark,1.6f);
            }
            else
            {
                Line(mount+direction*3-side*2,mount+direction*6-side*2,dark,1.6f);
                Line(mount+direction*3,mount+direction*3+side*3,dark,2);
            }
        }
        // An up-facing weapon is behind the soldier; the hands finish over it.
        if(direction.Y<-.15f)Weapon();
        int face=0;
        void Plate(Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color color)
        {
            int index=face++*4;
            InfantryArmorVertices[index]=p+a;InfantryArmorVertices[index+1]=p+b;
            InfantryArmorVertices[index+2]=p+c;InfantryArmorVertices[index+3]=p+d;
            for(int i=0;i<4;i++)InfantryArmorColors[index+i]=color;
        }
        // Boots, articulated lower armor and dark hip belt.
        Plate(new(-5,-1+stride),new(-1,-1+stride),new(0,2+stride),new(-6,2+stride),dark);
        Plate(new(1,-1-stride),new(5,-1-stride),new(6,2-stride),new(0,2-stride),dark);
        Plate(new(-5,-7),new(-1,-6),new(-1,0+stride),new(-5,0+stride),mid);
        Plate(new(1,-6),new(5,-7),new(5,0-stride),new(1,0-stride),metal);
        Plate(new(-5,-9),new(5,-9),new(4,-5),new(-4,-5),dark);
        var pack=new Vector2(-direction.X*4,-11);
        Plate(pack+new Vector2(-3,-4),pack+new Vector2(3,-5),pack+new Vector2(3,4),pack+new Vector2(-3,4),launcher?mid:dark);
        Plate(new(-5,-14),new(5,-14),new(4,-8),new(-4,-8),mid);
        Plate(new(-5,-14),new(-2,-16),new(5,-15),new(5,-12),metal);
        Plate(new(-7,-14),new(-4,-15),new(-3,-11),new(-6,-10),teamColor.Darkened(.15f));
        Plate(new(4,-15),new(7,-13),new(6,-10),new(3,-11),teamColor);
        var head=new Vector2(direction.X*.8f,-17);
        Plate(head+new Vector2(-4,-2),head+new Vector2(3,-3),head+new Vector2(4,0),head+new Vector2(-4,1),edge);
        Plate(head+new Vector2(-4,1),head+new Vector2(4,0),head+new Vector2(3,3),head+new Vector2(-3,3),mid);
        RenderingServer.CanvasItemAddTriangleArray(canvas.GetCanvasItem(),InfantryArmorIndices,InfantryArmorVertices,InfantryArmorColors);
        // Recessed faceplate, chest seam and knee lights remain visible at normal zoom.
        if(direction.Y>-.4f)Line(head+new Vector2(-2,1),head+new Vector2(3,1),dark,1.6f);
        else Line(head+new Vector2(-2,1),head+new Vector2(2,1),teamColor,1.2f);
        Line(new(-2,-11),new(2,-11),dark,1.3f);
        Line(new(-4,-4),new(-2,-4),edge,1.2f);
        Line(new(2,-4),new(4,-4),edge,1.2f);
        if(direction.Y>=-.15f)Weapon();
        var grip=new Vector2(1,launcher?-13:-10)+direction*5;
        Line(new(-5,-11),new(-5,-8),mid,2.5f);
        Line(new(-5,-8),grip,dark,2.4f);
        canvas.DrawCircle(p+grip,1.6f,metal);
        canvas.DrawCircle(p+new Vector2(1,launcher?-13:-10),1.5f,metal);
        if(launcher)Line(pack+new Vector2(-1,-4),pack+new Vector2(-1,2),teamColor,1.2f);
    }
}
