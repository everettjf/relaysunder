// InfantryDrawing.cs — 绘制步兵关节、瞄准和炮口表现。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：InfantryJointTexture、InfantryAim、InfantryMuzzleOffset、DrawInfantryArt。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System.Linq;
namespace SignalFront;
// 本分文件负责：绘制步兵关节、瞄准和炮口表现；与同名 partial 类型共享状态。
public partial class Main
{
    private static Texture2D? infantryJointTexture;
    private static Texture2D InfantryJointTexture()
    {
        if(infantryJointTexture!=null)return infantryJointTexture;
        using var image=Image.CreateEmpty(32,32,false,Image.Format.Rgba8);
        for(int y=0;y<32;y++)for(int x=0;x<32;x++)
        {
            float radius=new Vector2(x-15.5f,y-15.5f).Length()/15;
            image.SetPixel(x,y,new Color(1,1,1,1-Mathf.SmoothStep(.86f,1,radius)));
        }
        image.GenerateMipmaps();return infantryJointTexture=ImageTexture.CreateFromImage(image);
    }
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
    // Fine strokes - the faceplate seam, the chest seam, the knee lights and the faction weapon furniture -
    // are worth roughly a third of a soldier's renderer commands and are invisible once the view is zoomed out
    // to fight a large battle, which is exactly where the frame budget is tightest. Terrain speckle is gated
    // at 1.2x on the same principle; the soldier's gate is lower because these strokes carry silhouette
    // information rather than noise. At or above the gate the drawing is unchanged command for command.
    private const float InfantryDetailZoom=1f;
    private void DrawInfantry(Unit unit,Vector2 p,Color teamColor)
        =>DrawInfantryArt(this,unit,p,teamColor,unit.Path.Count>0?Mathf.Sin(sim.Time*10+unit.Id)*1.5f:0,camera.Zoom);
    internal static void DrawInfantryArt(CanvasItem canvas,Unit unit,Vector2 p,Color teamColor,float stride=0,float zoom=1)
    {
        bool detail=zoom>=InfantryDetailZoom;
        bool launcher=unit.Kind==Kind.Rocket;
        var direction=InfantryAim(unit.Facing);
        var side=new Vector2(-direction.Y,direction.X);
        var style=FactionVisualStyle.For(unit.Faction);
        var metal=style.Paint;var edge=style.Secondary;
        var dark=style.Dark;var mid=style.Paint.Darkened(.32f);
        bool bastion=unit.Faction==Faction.Bastion,veil=unit.Faction==Faction.Veil,resonance=unit.Faction==Faction.Resonance;
        float shoulder=bastion?9:veil?6:resonance?8:7;
        float helmetWidth=bastion?4.8f:veil?3.2f:4;
        float crown=resonance?-5:veil?-4:-3;
        void Line(Vector2 a,Vector2 b,Color color,float width)=>canvas.DrawLine(p+a,p+b,color,width,true);
        void Weapon()
        {
            var mount=new Vector2(1,launcher?-13:-10);
            var muzzle=InfantryMuzzleOffset(unit.Kind,unit.Facing);
            // Dark receiver and muzzle separate the weapon from bright armor.
            Line(mount-direction*5,muzzle,dark,launcher?5.5f:bastion?4.5f:veil?2.7f:3.8f);
            Line(mount-direction*(launcher?4:2)-side*.7f,muzzle-direction*2-side*.7f,metal,launcher?3.2f:1.1f);
            if(resonance)
            {
                if(detail)for(int coil=0;coil<3;coil++)
                {
                    var at=mount+direction*(3+coil*3);
                    Line(at-side*2.8f,at+side*2.8f,metal,1.5f);
                }
            }
            else if(bastion)
            {
                if(detail)
                {
                    Line(mount-direction*3+side*2,mount+direction*4+side*2,mid,3);
                    Line(mount+direction*2,mount+direction*2+side*5,dark,3);
                }
            }
            else if(veil)
            {
                if(detail)
                {
                    Line(mount+direction*2-side*3,mount+direction*8-side*3,edge,1.2f);
                    Line(mount-direction*2-side*3,mount+direction*1-side*3,dark,2);
                }
            }
            if(launcher)
            {
                // Draw order is the original one: the ownership ring at the muzzle is how a player reads whose
                // rocket team it is, and it stays at every zoom.
                if(detail)Line(mount-direction*5-side*2.3f,mount-direction*5+side*2.3f,edge,1.5f);
                Line(muzzle-direction*2-side*2.6f,muzzle-direction*2+side*2.6f,teamColor,1.8f);
                if(detail)Line(mount+direction*4-side*3,mount+direction*7-side*3,dark,1.6f);
            }
            else
            {
                if(detail)Line(mount+direction*3-side*2,mount+direction*6-side*2,dark,1.6f);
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
        float packWidth=bastion?4:veil?2:3;
        Plate(pack+new Vector2(-packWidth,resonance?-8:-4),pack+new Vector2(packWidth,resonance?-8:-5),pack+new Vector2(packWidth,4),pack+new Vector2(-packWidth,4),launcher?mid:dark);
        Plate(new(-5,-14),new(5,-14),new(4,-8),new(-4,-8),mid);
        Plate(new(-5,-14),new(-2,-16),new(5,-15),new(5,-12),metal);
        Plate(new(-shoulder,-14),new(-4,bastion?-17:-15),new(-3,-11),new(-shoulder+1,-10),teamColor.Darkened(.15f));
        Plate(new(4,bastion?-17:-15),new(shoulder,-13),new(shoulder-1,-10),new(3,-11),teamColor);
        var head=new Vector2(direction.X*.8f,-17);
        Plate(head+new Vector2(-helmetWidth,-2),head+new Vector2(helmetWidth-1,crown),head+new Vector2(helmetWidth,0),head+new Vector2(-helmetWidth,1),edge);
        Plate(head+new Vector2(-4,1),head+new Vector2(4,0),head+new Vector2(3,3),head+new Vector2(-3,3),mid);
        RenderingServer.CanvasItemAddTriangleArray(canvas.GetCanvasItem(),InfantryArmorIndices,InfantryArmorVertices,InfantryArmorColors);
        // Recessed faceplate, chest seam and knee lights remain visible at normal zoom; below the gate they are
        // the first thing to go, because at that size they are a smudge on the silhouette rather than detail.
        if(direction.Y>-.4f)Line(head+new Vector2(-2,1),head+new Vector2(3,1),dark,1.6f);
        else Line(head+new Vector2(-2,1),head+new Vector2(2,1),teamColor,1.2f);
        if(detail)
        {
            Line(new(-2,-11),new(2,-11),dark,1.3f);
            Line(new(-4,-4),new(-2,-4),edge,1.2f);
            Line(new(2,-4),new(4,-4),edge,1.2f);
        }
        if(direction.Y>=-.15f)Weapon();
        var grip=new Vector2(1,launcher?-13:-10)+direction*5;
        Line(new(-5,-11),new(-5,-8),mid,2.5f);
        Line(new(-5,-8),grip,dark,2.4f);
        canvas.DrawTextureRect(InfantryJointTexture(),new Rect2(p+grip-Vector2.One*1.6f,Vector2.One*3.2f),false,metal);
        canvas.DrawTextureRect(InfantryJointTexture(),new Rect2(p+new Vector2(1,launcher?-13:-10)-Vector2.One*1.5f,Vector2.One*3),false,metal);
        if(launcher)Line(pack+new Vector2(-1,-4),pack+new Vector2(-1,2),teamColor,1.2f);
    }
}
