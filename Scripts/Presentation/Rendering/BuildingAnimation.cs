// BuildingAnimation.cs — 让建筑“活”起来：电厂反应环脉动与烟囱蒸汽、矿厂传送带与卸矿、兵营天线与门灯、无人机坞起降灯、受损火焰与施工焊花。
// 学习顺序：Scripts/Presentation/Rendering/ConstructionDrawing.cs → tools/render_ambient_effects.py → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；DrawBuildingAmbience 与 DrawBuildingFlames 由 DrawBuildingActivity 调用，DrawConstructionSparks 由 DrawBuildingBody 调用。只读取模拟状态，动画时钟用 sim.Time，暂停时随之停止。
// 阅读入口：AmbientAnchors、DrawBuildingAmbience、DrawRefineryDelivery、DrawBuildingFlames、DrawConstructionSparks。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
namespace SignalFront;

public partial class Main
{
    private ExplosionFlipbook? flameLoop,steamLoop;
    private bool ambientLoopsLoaded;

    // Feature positions on the shared painted structures, as fractions of the sprite rectangle (x right, y down).
    // They were placed by marking candidates on the art and checking them by eye; a repaint has to move them too.
    private static class AmbientAnchors
    {
        public static readonly Vector2 ReactorRing=new(.47f,.46f);
        public static readonly Vector2[] ReactorStacks={new(.20f,.12f),new(.27f,.11f)};
        public static readonly Vector2 ConveyorTop=new(.16f,.55f),ConveyorFoot=new(.35f,.73f),OreIntake=new(.39f,.27f);
        public static readonly Vector2[] BarracksAntennas={new(.81f,.04f),new(.85f,.10f)};
        public static readonly Vector2 BarracksDoor=new(.35f,.62f);
        public static readonly Vector2 PadCenter=new(.54f,.51f),PadRadius=new(.25f,.14f),BayAntenna=new(.24f,.05f);
    }

    private void LoadAmbientLoops()
    {
        ambientLoopsLoaded=true;
        flameLoop=ExplosionFlipbook.Load("res://Assets/Effects/","flame-v1");
        steamLoop=ExplosionFlipbook.Load("res://Assets/Effects/","steam-v1");
    }

    // One frame of a looping flipbook, its ground pivot on the anchor, at a phase so neighbours do not move in step.
    private void DrawLoopFrame(ExplosionFlipbook loop,Vector2 anchor,float size,float phase,Color modulate)
    {
        float t=(sim.Time/loop.Duration+phase)%1;if(t<0)t+=1;
        int frame=Math.Min(loop.Frames-1,(int)(t*loop.Frames));
        var region=new Rect2(frame%loop.Columns*loop.FramePixels,frame/loop.Columns*loop.FramePixels,loop.FramePixels,loop.FramePixels);
        var rect=new Rect2(anchor-loop.GroundPivot*size,new Vector2(size,size));
        DrawTextureRectRegion(loop.Texture,rect,region,modulate);
    }

    private static Vector2 AnchorPoint(Vector2 point,Rect2 bounds,Vector2 fraction)=>point+bounds.Position+bounds.Size*fraction;

    // Idle life for a standing, powered structure. Offline structures are still; low power runs at a third of the pace.
    private void DrawBuildingAmbience(Unit unit,Vector2 point,BuildingVisualState state,Rect2 bounds)
    {
        if(!ambientLoopsLoaded)LoadAmbientLoops();
        if(state.Offline||!bounds.HasArea())return;
        float pace=state.LowPower?.35f:1,clock=sim.Time*pace,seed=unit.Id*.37f;
        switch(unit.Kind)
        {
            case Kind.PowerPlant:
            {
                var ring=AnchorPoint(point,bounds,AmbientAnchors.ReactorRing);
                float pulse=.5f+.5f*MathF.Sin(clock*2.6f+seed);
                if(environmentMask!=null)
                    DrawTextureRect(environmentMask,new Rect2(ring-new Vector2(17,10),new Vector2(34,20)),false,new Color(.35f,.95f,1,.18f+.22f*pulse));
                if(steamLoop!=null)
                    for(int i=0;i<AmbientAnchors.ReactorStacks.Length;i++)
                        DrawLoopFrame(steamLoop,AnchorPoint(point,bounds,AmbientAnchors.ReactorStacks[i]),30,seed+i*.43f,new Color(1.7f,1.7f,1.75f,.45f*pace+.15f));
                break;
            }
            case Kind.Refinery:
            {
                var top=AnchorPoint(point,bounds,AmbientAnchors.ConveyorTop);var foot=AnchorPoint(point,bounds,AmbientAnchors.ConveyorFoot);
                bool delivering=DrawRefineryDelivery(unit,AnchorPoint(point,bounds,AmbientAnchors.OreIntake));
                // Ore rides the belt down to the crusher; it runs faster while a load is going in.
                float speed=(delivering?.9f:.35f)*pace;
                for(int i=0;i<5;i++)
                {
                    float t=(clock*speed+i/5f+seed)%1;
                    var at=top.Lerp(foot,t)+new Vector2(0,-2);
                    DrawColoredPolygon(new[]{at+new Vector2(-2.5f,0),at+new Vector2(0,-2),at+new Vector2(2.5f,0),at+new Vector2(0,2)},new Color(.95f,.6f,.18f)*NightUnitLight);
                }
                break;
            }
            case Kind.Barracks:
            {
                for(int i=0;i<AmbientAnchors.BarracksAntennas.Length;i++)
                {
                    bool lit=((int)(clock*1.5f+seed)+i)%2==0;
                    DrawCircle(AnchorPoint(point,bounds,AmbientAnchors.BarracksAntennas[i]),1.6f,lit?new Color(1,.3f,.25f):new Color(.35f,.15f,.15f));
                }
                if(unit.Queue.Count>0&&environmentMask!=null)
                {
                    float glow=.25f+.2f*MathF.Sin(clock*5+seed);
                    var door=AnchorPoint(point,bounds,AmbientAnchors.BarracksDoor);
                    DrawTextureRect(environmentMask,new Rect2(door-new Vector2(10,8),new Vector2(20,16)),false,new Color(.4f,.95f,1,glow));
                }
                break;
            }
            case Kind.DroneBay:
            {
                // Approach lights chase round the pad; a beacon blinks on the mast.
                var center=AnchorPoint(point,bounds,AmbientAnchors.PadCenter);var radius=AmbientAnchors.PadRadius*bounds.Size;
                int lead=(int)(clock*8+seed*8)%10;
                for(int i=0;i<10;i++)
                {
                    float angle=i*Mathf.Tau/10;
                    var at=center+new Vector2(MathF.Cos(angle)*radius.X,MathF.Sin(angle)*radius.Y);
                    DrawCircle(at,1.3f,i==lead?new Color(.6f,1,1):new Color(.2f,.45f,.5f,.8f));
                }
                if(((int)(clock*1.2f+seed))%2==0)DrawCircle(AnchorPoint(point,bounds,AmbientAnchors.BayAntenna),1.8f,new Color(1,.3f,.25f));
                break;
            }
        }
    }

    // A harvester that has just emptied its hold at this refinery: the ore pours from its bed into the intake.
    // Returns whether a delivery is in progress, which speeds the belt.
    private bool DrawRefineryDelivery(Unit refinery,Vector2 intake)
    {
        bool any=false;
        foreach(var harvester in sim.Units)
        {
            if(!harvester.Alive||harvester.Kind!=Kind.Harvester||harvester.Team!=refinery.Team)continue;
            float age=sim.Time-harvester.LastVisualDeliveryAt;
            if(age<0||age>1.4f||harvester.Position.DistanceTo(refinery.Position)>2.2f)continue;
            any=true;
            var bed=UnitScreen(harvester)+new Vector2(0,-14);
            for(int i=0;i<9;i++)
            {
                float t=(age*1.8f+i/9f)%1;
                // A shallow arc from the bed up and over into the intake, then gone.
                var at=bed.Lerp(intake,t)+new Vector2(MathF.Sin(i*2.1f)*3,-MathF.Sin(t*MathF.PI)*14);
                float fade=Mathf.Clamp(1.4f-age,0,1);
                DrawColoredPolygon(new[]{at+new Vector2(-2,0),at+new Vector2(0,-1.6f),at+new Vector2(2,0),at+new Vector2(0,1.6f)},new Color(.95f,.62f,.2f,fade));
            }
            if(steamLoop!=null)DrawLoopFrame(steamLoop,intake,26,harvester.Id*.3f,new Color(.75f,.6f,.42f,.5f*Mathf.Clamp(1.4f-age,0,1)));
        }
        return any;
    }

    // Badly damaged structures burn: one fire past half damage, two past two-thirds, drawn from the Blender loop.
    private bool DrawBuildingFlames(Unit unit,Vector2 point,BuildingVisualState state,Rect2 bounds)
    {
        if(!ambientLoopsLoaded)LoadAmbientLoops();
        if(flameLoop==null||state.Damage<.5f||!bounds.HasArea())return false;
        int fires=state.Damage>.66f?2:1;
        for(int i=0;i<fires;i++)
        {
            var at=point+new Vector2((i==0?-.16f:.2f)*bounds.Size.X,bounds.Position.Y*(i==0?.42f:.3f));
            DrawLoopFrame(flameLoop,at,i==0?34:26,unit.Id*.21f+i*.5f,Colors.White);
        }
        return true;
    }

    // Welding flashes along the line where the structure is rising out of its blueprint.
    private void DrawConstructionSparks(Unit unit,Rect2 target,float hidden)
    {
        float y=target.Position.Y+target.Size.Y*hidden;
        for(int i=0;i<3;i++)
        {
            float cycle=sim.Time*5+i*1.7f+unit.Id;
            if(cycle%1>.45f)continue;
            float x=target.Position.X+target.Size.X*(.25f+.5f*((MathF.Sin(MathF.Floor(cycle)*12.9898f+i)*43758.5453f%1+1)%1));
            var at=new Vector2(x,y);
            DrawCircle(at,1.6f,new Color(1,.95f,.7f));
            for(int ray=0;ray<3;ray++)
            {
                float angle=-MathF.PI/2+(ray-1)*.7f;
                DrawLine(at,at+new Vector2(MathF.Cos(angle),MathF.Sin(angle))*5,new Color(1,.75f,.3f,.8f),1);
            }
        }
    }
}
