// ArmoredVehicleDrawing.cs — 绘制坦克装甲、炮口与信号效果。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：DrawSignalFocus、DrawStationaryArmor、TankMuzzleOffset、DrawBattleTankArt。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System.Linq;
namespace SignalFront;
// 本分文件负责：绘制坦克装甲、炮口与信号效果；与同名 partial 类型共享状态。
public partial class Main
{
    private void DrawSignalFocus(Unit unit,Vector2 p,Color owner)
    {
        if(!sim.Rules.ResonanceFocus||unit.Faction!=Faction.Resonance||!selected.Contains(unit.Id))return;
        bool available=sim.Units.Any(target=>target.Alive&&sim.CanSee(unit.Team,target)&&Combat.CanTarget(unit,target)&&
            sim.ResonanceFocusActive(unit,target)&&unit.Position.DistanceSquaredTo(target.Position)<=unit.Range*unit.Range&&sim.ClearWeaponLine(unit,target));
        if(!available)return;
        DrawArc(p+new Vector2(0,-5),22,Mathf.Pi*.1f,Mathf.Pi*.9f,12,owner,2,true);
        if(selected.Count==1)WorldLabel(p+new Vector2(0,29),Loc.T(unit.Kind==Kind.Hornet?"Focus target in range / damage +50%":"Focus target in range / damage +25%"),11,owner);
    }
    private void DrawStationaryArmor(Unit unit,Vector2 p,Color owner)
    {
        if(!sim.StationaryArmorEnabled||unit.Faction!=Faction.Bastion)return;
        bool ready=sim.StationaryArmored(unit);
        if(ready)
        {
            DrawLine(p+new Vector2(-21,2),p+new Vector2(-21,9),owner,2,true);
            DrawLine(p+new Vector2(21,2),p+new Vector2(21,9),owner,2,true);
        }
        if(selected.Contains(unit.Id))
        {
            float progress=sim.ActualStationaryArmor||unit.Path.Count==0&&!sim.PathPending(unit)?Mathf.Clamp(unit.BraceTimer/1.5f,0,1):0;
            DrawLine(p+new Vector2(-10,15),p+new Vector2(10,15),new Color("26333c"),3);
            if(progress>0)DrawLine(p+new Vector2(-10,15),p+new Vector2(-10+20*progress,15),owner,2);
            if(selected.Count==1)WorldLabel(p+new Vector2(0,29),Loc.T(ready?"Armor braced / direct damage -20%":"Armor setting / stop for 1.5s"),11,owner);
        }
    }
    private static Vector2 TankMuzzleOffset(Vector2 facing)
    {
        facing=facing.Normalized();if(facing.LengthSquared()<.1f)facing=Vector2.Right;
        return new((facing.X-facing.Y)*24,(facing.X+facing.Y)*24*.57f-11);
    }
    private static readonly Vector2[] tankHullVertices=new Vector2[30];
    private static readonly Color[] tankHullColors=new Color[30];
    private static readonly int[] tankHullIndices=new int[60];
    private static readonly Vector2[] tankHullFace=new Vector2[6];
    // Reused vertex scratch for the rail, deck and turret polygons; every draw call copies the
    // points immediately, so one array per shape is enough.
    private static readonly Vector2[] tankTrackRail=new Vector2[4];
    private static readonly Vector2[] tankDeckRail=new Vector2[6];
    private static readonly Vector2[] tankBarrelRail=new Vector2[4];
    private static readonly Vector2[] tankTurretPlates=new Vector2[12];
    private static readonly Color[] tankTurretPlateColors=Enumerable.Repeat(UnitArtPalette.C4c4a42,6)
        .Concat(Enumerable.Repeat(UnitArtPalette.Ce3d7bd,6)).ToArray();
    private static readonly Color tankArmorFrontColor=new("ddd0b4"),tankArmorPanelColor=new("bdaf94");
    private static readonly int[] TankTurretPlateIndices={0,1,2,0,2,3,0,3,4,0,4,5,6,7,8,6,8,9,6,9,10,6,10,11};
    private static readonly Vector2[][] tankPodLineBatches=System.Linq.Enumerable.Range(0,11).Select(n=>new Vector2[n*2]).ToArray();
    private static readonly ProjectedQuadBatch tankFaceBatch=new(10);
    private static readonly Vector2[] tankPodEdges=new Vector2[20];
    private static readonly Vector2[] tankArmorHighlights=new Vector2[12],tankArmorSeams=new Vector2[12],tankCoolingLines=new Vector2[8];
    private void DrawBattleTank(Unit unit,Vector2 position,Color teamColor)
    {tankArtDrawCount++;DrawBattleTankArt(this,unit,position,teamColor,camera.Zoom);}
    internal static void DrawBattleTankArt(CanvasItem canvas,Unit unit,Vector2 position,Color teamColor,float zoom)
    {
        var forward=unit.Facing.Normalized();
        if(forward.LengthSquared()<.1f)forward=Vector2.Right;
        var side=new Vector2(-forward.Y,forward.X);
        var screenForward=new Vector2(forward.X-forward.Y,(forward.X+forward.Y)*.57f);
        var screenSide=new Vector2(side.X-side.Y,(side.X+side.Y)*.57f);
        Vector2 P(float x,float y,float height=0)
        {
            return position+screenForward*x+screenSide*y-new Vector2(0,height);
        }
        int hullFace=0,indexCount=0;
        void HullFace(Color color,Vector2 a,Vector2 b,Vector2 c,Vector2 d,Vector2 e,Vector2 f,bool planar=false)
        {
            tankHullFace[0]=a;tankHullFace[1]=b;tankHullFace[2]=c;
            tankHullFace[3]=d;tankHullFace[4]=e;tankHullFace[5]=f;
            int slot=hullFace++;int offset=slot*6;
            for(int i=0;i<6;i++){tankHullVertices[offset+i]=tankHullFace[i];tankHullColors[offset+i]=color;}
            // Constant-height convex faces remain convex under the nonsingular isometric
            // projection. Only the two oblique side faces need dynamic triangulation.
            if(planar)
                for(int i=1;i<5;i++)
                {tankHullIndices[indexCount++]=offset;tankHullIndices[indexCount++]=offset+i;tankHullIndices[indexCount++]=offset+i+1;}
            else
                foreach(int index in Geometry2D.TriangulatePolygon(tankHullFace))tankHullIndices[indexCount++]=offset+index;
        }
        // Two protected drive pods give the hull a readable silhouette in every heading.
        for(int sign=-1;sign<=1;sign+=2)
        {
            float inner=sign*7,outer=sign*12;
            HullFace(UnitArtPalette.C292b2b,P(-14,inner,2),P(13,inner,2),P(17,outer,2),P(12,outer),P(-15,outer),P(-18,inner));
            HullFace(UnitArtPalette.C968b76,P(-15,inner,5),P(12,inner,5),P(16,sign*10,5),P(12,outer,5),P(-14,outer,5),P(-17,sign*10,5),planar:true);
        }
        HullFace(UnitArtPalette.Cc1b49a,P(-14,-7,5),P(13,-7,5),P(18,0,5),P(13,7,5),P(-14,7,5),P(-17,0,5),planar:true);
        // Preserve face order while submitting the hull as one colored triangle array.
        if(indexCount==tankHullIndices.Length)
            RenderingServer.CanvasItemAddTriangleArray(canvas.GetCanvasItem(),tankHullIndices,tankHullVertices,tankHullColors);
        else if(indexCount>0)
            RenderingServer.CanvasItemAddTriangleArray(canvas.GetCanvasItem(),tankHullIndices[..indexCount],tankHullVertices,tankHullColors);
        // Raised outer armor walls give the drive pods real depth. Draw only
        // camera-facing walls so rear faces never paint across the deck.
        int podEdgeCount=0;
        void PodWall(float ax,float ay,float bx,float by)
        {
            var normal=forward*(by-ay)-side*(bx-ax);
            if(normal.X+normal.Y<=0)return;
            tankFaceBatch.Add(normal.X>normal.Y?UnitArtPalette.C887c65:UnitArtPalette.C5b5549,
                P(ax,ay,1),P(bx,by,1),P(bx,by,5),P(ax,ay,5));
            tankPodEdges[podEdgeCount++]=P(ax,ay,5);tankPodEdges[podEdgeCount++]=P(bx,by,5);
        }
        PodWall(-14,-12,12,-12);PodWall(12,-12,16,-10);PodWall(16,-10,12,-7);
        PodWall(12,7,16,10);PodWall(16,10,12,12);PodWall(12,12,-14,12);
        PodWall(-14,12,-17,10);PodWall(-17,10,-15,7);
        PodWall(-15,-7,-17,-10);PodWall(-17,-10,-14,-12);
        tankFaceBatch.Flush(canvas);
        if(podEdgeCount>0)
        {
            var lines=tankPodLineBatches[podEdgeCount/2];System.Array.Copy(tankPodEdges,lines,podEdgeCount);
            canvas.DrawMultiline(lines,UnitArtPalette.Cd7c7a7,.65f,true);
        }
        tankTrackRail[0]=P(-12,-9,6);tankTrackRail[1]=P(3,-9,6);tankTrackRail[2]=P(-12,9,6);tankTrackRail[3]=P(3,9,6);
        canvas.DrawMultiline(tankTrackRail,teamColor,2.5f,true);
        // Recessed rear cooling deck, raised faceted turret and a split rail barrel.
        tankDeckRail[0]=P(-12,-4,6);tankDeckRail[1]=P(-7,-4,6);tankDeckRail[2]=P(-12,0,6);tankDeckRail[3]=P(-7,0,6);tankDeckRail[4]=P(-12,4,6);tankDeckRail[5]=P(-7,4,6);
        canvas.DrawMultiline(tankDeckRail,UnitArtPalette.C273f49,2,true);
        if(zoom>=.7f)
        {
            int armorEdge=0;
            // Armor islands and dark seams break up the toy-like flat roof.
            for(int sign=-1;sign<=1;sign+=2)
            {
                for(int panel=0;panel<3;panel++)
                {
                    float x=-12+panel*8;
                    tankFaceBatch.Add(panel==2?tankArmorFrontColor:tankArmorPanelColor,
                        P(x,sign*7.5f,5.6f),P(x+6,sign*7.5f,5.6f),P(x+5,sign*11,5.6f),P(x-1,sign*11,5.6f));
                    tankArmorHighlights[armorEdge]=P(x,sign*8,5.8f);tankArmorHighlights[armorEdge+1]=P(x+5,sign*8,5.8f);
                    tankArmorSeams[armorEdge]=P(x+6,sign*7.5f,5.7f);tankArmorSeams[armorEdge+1]=P(x+5,sign*11,5.7f);armorEdge+=2;
                }
            }
            tankFaceBatch.Flush(canvas);
            canvas.DrawMultiline(tankArmorHighlights,UnitArtPalette.Ceee1c5,.65f,true);
            canvas.DrawMultiline(tankArmorSeams,UnitArtPalette.C544d43,.65f,true);
            for(int sign=-1;sign<=1;sign+=2)
            {
                canvas.DrawLine(P(-13,sign*9,6),P(-10,sign*9,6),UnitArtPalette.Ce5ad66,1.2f,true);
                canvas.DrawLine(P(10,sign*8,6),P(13,sign*8,6),teamColor.Lightened(.3f),1.5f,true);
            }
            for(int vent=0;vent<4;vent++)
            {tankCoolingLines[vent*2]=P(-13+vent*1.3f,-4,6.2f);tankCoolingLines[vent*2+1]=P(-13+vent*1.3f,4,6.2f);}
            canvas.DrawMultiline(tankCoolingLines,UnitArtPalette.C182d37,.8f,true);
        }
        tankTurretPlates[0]=P(-7,-5,8);tankTurretPlates[1]=P(6,-5,8);tankTurretPlates[2]=P(10,0,8);tankTurretPlates[3]=P(6,5,8);tankTurretPlates[4]=P(-7,5,8);tankTurretPlates[5]=P(-10,0,8);

        tankTurretPlates[6]=P(-7,-5,11);tankTurretPlates[7]=P(5,-5,11);tankTurretPlates[8]=P(9,0,11);tankTurretPlates[9]=P(5,5,11);tankTurretPlates[10]=P(-7,5,11);tankTurretPlates[11]=P(-10,0,11);
        RenderingServer.CanvasItemAddTriangleArray(canvas.GetCanvasItem(),TankTurretPlateIndices,tankTurretPlates,tankTurretPlateColors);
        // Faceted turret walls retain volume when the view turns side-on.
        void TurretWall(float ax,float ay,float bx,float by)
        {
            var normal=forward*(by-ay)-side*(bx-ax);
            if(normal.X+normal.Y<=0)return;
            var shade=normal.X>normal.Y?UnitArtPalette.C9b907b:UnitArtPalette.C6d6455;
            tankFaceBatch.Add(shade,P(ax,ay,8),P(bx,by,8),P(bx,by,11),P(ax,ay,11));
        }
        TurretWall(-7,-5,5,-5);TurretWall(5,-5,9,0);TurretWall(9,0,5,5);
        TurretWall(5,5,-7,5);TurretWall(-7,5,-10,0);TurretWall(-10,0,-7,-5);
        tankFaceBatch.Flush(canvas);
        if(zoom>=.7f)
        {
            DrawProjectedQuad(canvas,UnitArtPalette.Ca5987e,P(-3,-3,11.2f),P(3,-3,11.2f),P(5,0,11.2f),P(-2,0,11.2f));
            canvas.DrawLine(P(-2,-2.5f,11.5f),P(2,-2.5f,11.5f),UnitArtPalette.Cd1d3c5,.7f,true);
            DrawProjectedQuad(canvas,UnitArtPalette.C31444e,P(-6,1,11.5f),P(-2,1,11.5f),P(-2,3.5f,11.5f),P(-6,3.5f,11.5f));
            canvas.DrawLine(P(-5,2,12),P(-3,2,12),teamColor.Lightened(.35f),1,true);
        }
        canvas.DrawLine(P(-5,-3,12),P(-5,3,12),teamColor,3,true);
        canvas.DrawLine(P(4,0,11),position+TankMuzzleOffset(unit.Facing),UnitArtPalette.C243a46,5,true);
        tankBarrelRail[0]=P(9,-1.2f,12);tankBarrelRail[1]=P(24,-1.2f,12);tankBarrelRail[2]=P(9,1.2f,12);tankBarrelRail[3]=P(24,1.2f,12);
        canvas.DrawMultiline(tankBarrelRail,UnitArtPalette.C9cbbbe,1.2f,true);
        canvas.DrawLine(P(22,-1.1f,12),P(22,1.1f,12),teamColor,2,true);
    }
}
