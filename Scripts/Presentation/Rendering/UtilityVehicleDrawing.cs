// UtilityVehicleDrawing.cs — 绘制辅助车辆的程序化外观。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：DrawUtilityVehicle。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
namespace SignalFront;
// 本分文件负责：绘制辅助车辆的程序化外观；与同名 partial 类型共享状态。
public partial class Main
{
    private readonly ProjectedQuadBatch utilityFaces=new(64);
    private void DrawUtilityVehicle(Unit unit,Vector2 position,Color team)
    {
        if(unit.Kind==Kind.Harvester&&DrawFactionHarvester(unit,position,team))return;
        if(unit.Kind==Kind.Medic&&DrawFactionRepair(unit,position,team))return;
        var forward=VisualFacing(unit).Normalized();if(forward.LengthSquared()<.1f)forward=Vector2.Right;
        var side=new Vector2(-forward.Y,forward.X);
        Vector2 P(float x,float y,float height=0)
        {
            var v=forward*x+side*y;return position+new Vector2(v.X-v.Y,(v.X+v.Y)*.57f-height);
        }
        void Face(Color color,Vector2 a,Vector2 b,Vector2 c,Vector2? d=null)=>utilityFaces.Add(color,a,b,c,d??c);
        void Line(Vector2 a,Vector2 b,Color color,float width,bool aa)
        {utilityFaces.Flush(this);DrawLine(a,b,color,width,aa);}
        void Lines(Vector2[] points,Color color,float width,bool aa)
        {utilityFaces.Flush(this);DrawMultiline(points,color,width,aa);}
        void Box(float x,float y,float width,float depth,float bottom,float top,Color color)
        {
            float nearY=side.X+side.Y>=0?y+depth:y;
            float nearX=forward.X+forward.Y>=0?x+width:x;
            Face(color.Darkened(.3f),P(x,nearY,bottom),P(x+width,nearY,bottom),P(x+width,nearY,top),P(x,nearY,top));
            Face(color.Darkened(.48f),P(nearX,y,bottom),P(nearX,y+depth,bottom),P(nearX,y+depth,top),P(nearX,y,top));
            Face(color,P(x,y,top),P(x+width,y,top),P(x+width,y+depth,top),P(x,y+depth,top));
        }
        bool mining=unit.Kind==Kind.Harvester;
        // Protected crawler pods and articulated tread shoes remain readable at game zoom.
        foreach(int sign in new[]{-1,1})
        {
            Box(-13,sign<0?-10:7,26,3,0,4,UnitArtPalette.C303330);
            Line(P(-12,sign*8.5f,4.5f),P(12,sign*8.5f,4.5f),UnitArtPalette.C829298,1.2f,true);
            for(int x=-11;x<=11;x+=4)
                Line(P(x,sign*7.2f,4.6f),P(x,sign*9.6f,4.6f),UnitArtPalette.C4f646d,1.2f,true);
        }
        Box(-12,-7,25,14,2,6,UnitArtPalette.Cb1a38b);
        Lines(new[]{P(-10,-6,6.2f),P(11,-6,6.2f),P(-10,6,6.2f),P(11,6,6.2f)},UnitArtPalette.Ce5d7ba,1,true);
        Box(3,-6,9,12,6,10,UnitArtPalette.C465962);
        var armor=new Color(mining?"d7bc86":"e3dccb");
        Face(armor.Darkened(.22f),P(3,-6,9),P(13,-6,9),P(10,-5,13),P(5,-5,13));
        Face(armor.Darkened(.3f),P(13,-6,9),P(13,6,9),P(10,5,13),P(10,-5,13));
        Face(armor.Darkened(.12f),P(13,6,9),P(3,6,9),P(5,5,13),P(10,5,13));
        Face(armor.Darkened(.35f),P(3,6,9),P(3,-6,9),P(5,-5,13),P(5,5,13));
        Face(armor,P(5,-5,13),P(10,-5,13),P(10,5,13),P(5,5,13));
        // Broad sloped glazing, divider and reflected sky replace the flat cabin block.
        Face(UnitArtPalette.C193b4b,P(10.6f,-4.5f,12),P(12.5f,-3.8f,9.7f),P(12.5f,3.8f,9.7f),P(10.6f,4.5f,12));
        Line(P(10.6f,-4.3f,12.2f),P(10.6f,4.3f,12.2f),UnitArtPalette.C8baeb7,.8f,true);
        Line(P(10.6f,0,12.3f),P(12.5f,0,9.8f),UnitArtPalette.C849797,.8f,true);
        Box(5,-3,3,6,13,13.7f,UnitArtPalette.C63787f);
        Line(P(5,-5,13.5f),P(9,-5,13.5f),team,2,true);
        foreach(int sign in new[]{-1,1})
        {
            Line(P(13,sign*4,6),P(13,sign*5.5f,6),UnitArtPalette.Cd4edf0,1.7f,true);
            Line(P(-12,sign*5,5),P(-12,sign*6,5),UnitArtPalette.Ccf7551,1.2f,true);
        }
        if(mining)
        {
            Box(-11,-6,13,12,6,8,UnitArtPalette.C34464e);
            // Recessed mineral hopper with structural rails and discrete ore pieces.
            Face(UnitArtPalette.C202e35,P(-10,-5,8.2f),P(1,-5,8.2f),P(1,5,8.2f),P(-10,5,8.2f));
            int pieces=Mathf.CeilToInt(8*Mathf.Clamp(unit.Cargo/160f,0,1));
            for(int i=0;i<pieces;i++)
            {
                float x=-8+(i%4)*2.5f,y=-2.5f+(i/4)*5,h=9+(i%3)*.6f;
                var a=P(x-1.7f,y-1.8f,8.5f);var b=P(x+1.7f,y-1.8f,8.5f);
                var c=P(x+1.7f,y+1.8f,8.5f);var d=P(x-1.7f,y+1.8f,8.5f);var tip=P(x,y,h+2);
                Face(UnitArtPalette.Ce1c184,a,b,tip);
                Face(UnitArtPalette.C9d743e,b,c,tip);
                Face(UnitArtPalette.Cc79b55,c,d,tip);
                Face(UnitArtPalette.Cf0d299,d,a,tip);
            }
            Box(-12,-7,15,1.5f,6,10,UnitArtPalette.Cab9879);
            Box(-12,5.5f,15,1.5f,6,10,UnitArtPalette.Cab9879);
            for(int x=-10;x<=0;x+=5)
                Lines(new[]{P(x,-7,7),P(x,-7,10.4f),P(x,7,7),P(x,7,10.4f)},team.Darkened(.15f),1.4f,true);
            Lines(new[]{P(13,-5,4),P(18,-5,2),P(13,5,4),P(18,5,2),P(18,-5,2),P(18,5,2)},UnitArtPalette.Cd6b77d,2,true);
            utilityFaces.Flush(this);DrawRect(new Rect2(position+new Vector2(-10,12),new(20,2)),UnitArtPalette.C2d3945);
            utilityFaces.Flush(this);DrawRect(new Rect2(position+new Vector2(-10,12),new(20*Mathf.Clamp(unit.Cargo/160f,0,1),2)),UnitArtPalette.Ce7b967);
        }
        else
        {
            Box(-10,-5,11,10,6,10,UnitArtPalette.C536e83);
            Box(-10,-6,3,2,8,12,UnitArtPalette.C8d9f9f);
            Lines(new[]{P(-9,4,10.4f),P(-2,4,10.4f),P(-9,-4,10.4f),P(-2,-4,10.4f)},team,1.1f,true);
            Lines(new[]{P(-8,0,11),P(-2,0,11),P(-5,-3,11),P(-5,3,11)},UnitArtPalette.Ce7f0f4,2,true);
            Lines(new[]{P(0,5,6),P(-2,5,18),P(-2,5,18),P(8,5,16)},UnitArtPalette.Ca1b8c8,2.5f,true);
            Line(P(-1,5,8),P(0,5,15),UnitArtPalette.C384c58,1.2f,true);
            utilityFaces.Flush(this);DrawCircle(P(-2,5,18),1.8f,UnitArtPalette.C3c5561);
            utilityFaces.Flush(this);DrawCircle(P(-2,5,18),.8f,UnitArtPalette.Cc2ceca);
            utilityFaces.Flush(this);DrawCircle(P(8,5,16),2,UnitArtPalette.C2b414c);
            utilityFaces.Flush(this);DrawCircle(P(8,5,16),1.2f,team.Lightened(.3f));
        }
        utilityFaces.Flush(this);
    }
}
