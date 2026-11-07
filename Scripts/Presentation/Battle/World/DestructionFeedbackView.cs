// DestructionFeedbackView.cs — 绘制战斗残痕和单位摧毁效果。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：PrepareSecondaryParticles、TrySpendSecondaryParticle、DrawBattleScars、DrawDestructions。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
namespace SignalFront;
// 本分文件负责：绘制战斗残痕和单位摧毁效果；与同名 partial 类型共享状态。
public partial class Main
{
    private float destructionAfterEnd;
    private bool pauseOnDestruction;
    private readonly Dictionary<Vector2I,int> smokeDensity=new();
    private readonly Vector2[] scarOutline=new Vector2[12];
    private readonly record struct GroundDecoration(float Depth,Destruction? Scar,MovementFeedbackCache.Track? Track);
    private readonly List<GroundDecoration> groundDecorations=new(256);
    private int groundDecorationFlush;
    private void PrepareGroundDecorations(){groundDecorations.Clear();groundDecorationFlush=0;}
    private void SortGroundDecorations()=>groundDecorations.Sort(static (a,b)=>a.Depth.CompareTo(b.Depth));
    // Merge raised-ground marks with terrain before units/landscape consume this depth.
    // Terrain keys are cell depth - .01, marks - .005, and units integer cell depth.
    private void DrawTerrainBodiesUntil(float depth)
    {
        while(true)
        {
            float terrainDepth=mesaFlush<terrainGeometry.mesaOrder.Length?terrainGeometry.mesaKeys[terrainGeometry.mesaOrder[mesaFlush]]:float.PositiveInfinity;
            float markDepth=groundDecorationFlush<groundDecorations.Count?groundDecorations[groundDecorationFlush].Depth:float.PositiveInfinity;
            if(Math.Min(terrainDepth,markDepth)>=depth)break;
            if(terrainDepth<=markDepth){DrawMesaBody(terrainGeometry.mesaOrder[mesaFlush]);mesaFlush++;}
            else
            {
                terrainSolidBatch.Flush(this);
                var mark=groundDecorations[groundDecorationFlush++];
                if(mark.Scar is {} scar)DrawBattleScar(scar);
                if(mark.Track is {} track)DrawMovementTrack(track);
            }
        }
        terrainSolidBatch.Flush(this);
    }
    private const int SecondaryParticleLimit=64;
    private int secondaryParticlesRemaining,reservedDestructionParticles,destructionGroupsRemaining;
    // Game-thread, frame-local budget. Primary flashes, weapon hits and danger markers never use it.
    private void PrepareSecondaryParticles()
    {
        secondaryParticlesRemaining=reduceEnvironmentMotion?32:SecondaryParticleBudget;
        destructionGroupsRemaining=0;
        foreach(var effect in sim.Destructions)if(VisibleDestruction(effect))destructionGroupsRemaining++;
        reservedDestructionParticles=Math.Min(secondaryParticlesRemaining*3/4,destructionGroupsRemaining*3);
    }
    private bool TrySpendSecondaryParticle()
    {
        if(secondaryParticlesRemaining<=reservedDestructionParticles)return false;
        secondaryParticlesRemaining--;return true;
    }
    private int TakeDestructionParticles()
    {
        if(destructionGroupsRemaining<=0)return 0;
        int count=Math.Min(5,(reservedDestructionParticles+destructionGroupsRemaining-1)/destructionGroupsRemaining);
        destructionGroupsRemaining--;reservedDestructionParticles-=count;secondaryParticlesRemaining-=count;
        return count;
    }
    private Vector2 DestructionPoint(Destruction effect)=>Content.Get(effect.Kind).Layer==CombatLayer.Air
        ?Project(effect.Position)+new Vector2(0,-25):SurfacePoint(effect.Position);
    private bool VisibleDestruction(Destruction effect)
    {
        float age=sim.Time+destructionAfterEnd-effect.At;
        return age>=0&&age<DestructionDrawing.Duration&&ViewerWitnessed(effect)&&EnvironmentOnScreen(DestructionPoint(effect),110);
    }
    private void DrawBattleScars()
    {
        foreach(var scar in sim.BattleScars)
        {
            float age=sim.Time-scar.At;
            if(age<.25f||age>=90||!ViewerWitnessed(scar))continue;
            if(SurfaceHeight(scar.Position)>0)
            {
                var cell=Simulation.Cell(scar.Position);
                groundDecorations.Add(new(cell.X+cell.Y-.005f,scar,null));
            }
            else DrawBattleScar(scar);
        }
    }
    private void DrawBattleScar(Destruction scar)
    {
        float age=sim.Time-scar.At;
        var point=SurfacePoint(scar.Position);
        if(!EnvironmentOnScreen(point,45))return;
        float radius=scar.Kind==Kind.Wall?10:scar.Building?27:Content.IsInfantry(scar.Kind)?7:15;
        float fade=Mathf.Min(1,(90-age)/20)*Mathf.Min(1,age);
        for(int i=0;i<scarOutline.Length;i++)
        {
            float angle=i*Mathf.Tau/scarOutline.Length;
            float rough=1+((scar.Id+i*7)%5-2)*.07f;
            scarOutline[i]=point+new Vector2(Mathf.Cos(angle)*radius,Mathf.Sin(angle)*radius*.48f)*rough;
        }
        DrawColoredPolygon(scarOutline,new Color(.18f,.13f,.10f,.42f*fade));
        for(int i=0;i<4;i++)
        {
            float angle=(scar.Id%11)*.4f+i*1.7f;
            var offset=new Vector2(Mathf.Cos(angle)*radius*.55f,Mathf.Sin(angle)*radius*.24f);
            DrawLine(point+offset,point+offset+new Vector2(3,-1),new Color(.54f,.40f,.27f,.55f*fade),1.2f,true);
        }
    }

    // Loaded once; null keeps the procedural blast (--procedural-explosions compares the two).
    private ExplosionFlipbook? explosionFlipbook;
    private bool explosionFlipbookLoaded;
    private void DrawDestructions()
    {
        if(!explosionFlipbookLoaded){explosionFlipbookLoaded=true;if(Array.IndexOf(OS.GetCmdlineUserArgs(),"--procedural-explosions")<0)explosionFlipbook=ExplosionFlipbook.Load("res://Assets/Effects/");}
        smokeDensity.Clear();
        Vector2I Sector(Destruction effect)=>new(Mathf.FloorToInt(effect.Position.X/2),Mathf.FloorToInt(effect.Position.Y/2));
        foreach(var effect in sim.Destructions)
            if(VisibleDestruction(effect)&&sim.Time+destructionAfterEnd-effect.At<DestructionDrawing.SmokeDuration(effect.Kind))
            {var cell=Sector(effect);smokeDensity[cell]=smokeDensity.GetValueOrDefault(cell)+1;}
        // Newest losses receive scarce secondary detail first; all still retain their primary flash/ring.
        for(int index=sim.Destructions.Count-1;index>=0;index--)
        {
            var effect=sim.Destructions[index];
            if(VisibleDestruction(effect))
            {
                // Reduce only smoke opacity in a dense loss cluster; every impact remains visible.
                float strength=1/(1+.45f*Math.Max(0,smokeDensity.GetValueOrDefault(Sector(effect))-1));
                DestructionDrawing.Draw(this,effect,DestructionPoint(effect),sim.Time+destructionAfterEnd-effect.At,smokeStrength:strength,particles:TakeDestructionParticles(),smokeTexture:environmentMask,flipbook:explosionFlipbook);
            }
        }
    }
}
