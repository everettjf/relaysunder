// EffectGround.cs — 绘制位于单位下方的区域效果地面层。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：EffectBasis、DrawEffectGround。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;
// The ground half of every effect. This pass runs before the units are drawn, so an area effect tints and
// shades the battlefield underneath the troops instead of covering them; the air half (bolts, flashes, shells,
// labels) stays in the per-effect draw calls that run after the units. Before this pass existed, the storm's
// radius was one semi-transparent polygon painted over the units, which is exactly what made it read as a
// white range indicator rather than weather.
public partial class Main
{
    // Anchor effects to their local terrain surface; retain the flat projection basis
    // so an adjacent cliff cannot skew a blast ellipse. Large rings remain a local
    // plane approximation, not a mesh draped over every terrain step.
    private void EffectBasis(Vector2 world,out Vector2 center,out Vector2 ex,out Vector2 ey)
    {
        var ground=Project(world);
        center=SurfacePoint(world);
        ex=Project(world+Vector2.Right)-ground;
        ey=Project(world+Vector2.Down)-ground;
    }
    private void DrawEffectGround()
    {
        if(!running)return;
        DrawScorches();
        float time=sim.Time;
        foreach(var storm in sim.Storms)
        {
            EffectBasis(storm.Target,out var center,out var ex,out var ey);
            bool ours=storm.Team==LocalOwner;
            var shade=ours?new Color("0e1730"):new Color("2a1210");
            var charge=ours?new Color("6f9fd8"):new Color("d89a6f");
            // The field charges with the telegraph and stays charged while the storm lasts.
            float strength=sim.Time<storm.Activates
                ?Mathf.Clamp((sim.Time-(storm.Activates-Simulation.StormBuildUp))/Simulation.StormBuildUp,0,1)*.7f:1f;
            EffectArt.Ground(this,center,ex,ey,Simulation.StormRadius,shade,charge,strength,time,5,40);
            EffectArt.FieldSparks(this,center,ex,ey,Simulation.StormRadius,charge,strength,time,26);
            // Scorched ground pulses where each strike lands, and fades over the following seconds.
            if(storm.Pulses>0)
            {
                float pulseAge=sim.Time-(storm.NextPulse-Simulation.StormPulseInterval);
                if(pulseAge>=0&&pulseAge<2.5f)
                {
                    int index=storm.Pulses;
                    var impact=EffectArt.At(center,ex,ey,Simulation.StormRadius*.45f,index*2.399f);
                    var plate=EffectArt.Loop(impact,ex,ey,Simulation.StormRadius*.34f,20);
                    DrawColoredPolygon(plate,new Color("05060c",(1-pulseAge/2.5f)*.34f));
                }
            }
        }
        foreach(var radiation in sim.Radiation)
        {
            EffectBasis(radiation.Center,out var center,out var ex,out var ey);
            float fade=Mathf.Clamp((radiation.Until-sim.Time)/Simulation.RadiationSeconds,0,1);
            if(fade<=0)continue;
            EffectArt.Ground(this,center,ex,ey,Simulation.RadiationRadius,new Color("10260f"),new Color("7fd45f"),fade*.9f,time,4,32);
            EffectArt.Motes(this,center,ex,ey,Simulation.RadiationRadius,new Color("b6f08a"),fade,time,22);
            // The hazard boundary is stroked above the units instead, where it stays legible over troops.
        }
        foreach(var blast in sim.Blasts)
        {
            float age=sim.Time-blast.At;
            if(age<0||age>1.2f)continue;
            EffectBasis(blast.Center,out var center,out var ex,out var ey);
            float fade=Mathf.Clamp(1-age/1.2f,0,1);
            // A blast is a flash and a shock front, not a mustard disc: a faint hot plate under two rings that
            // run out from the centre, with the rising dust column drawn above the units.
            DrawColoredPolygon(EffectArt.Loop(center,ex,ey,blast.Radius*(.5f+.25f*age),30),new Color(1,.8f,.45f,.14f*fade));
            DrawPolyline(EffectArt.Loop(center,ex,ey,blast.Radius*(.6f+.95f*age),40),new Color(1,.9f,.62f,.6f*fade),2.2f,true);
            DrawPolyline(EffectArt.Loop(center,ex,ey,blast.Radius*(.32f+.5f*age),34),new Color(1,.97f,.86f,.4f*fade),1.4f,true);
        }
        foreach(var field in sim.Fields)
        {
            EffectBasis(field.Center,out var center,out var ex,out var ey);
            var color=field.Team==LocalOwner?new Color("8fd0ff"):new Color("ff9a7a");
            float fade=Mathf.Clamp((field.Until-sim.Time)/1.4f,0,1);
            // The footprint shades the ground here; the shell itself is drawn above the units so the dome
            // really encloses the troops it protects.
            EffectArt.Ground(this,center,ex,ey,Simulation.FieldRadius,new Color("0d2436"),color,fade*.8f,time,2,28,false);
        }
        foreach(var strike in sim.Supports)
        {
            bool signal=strike.Faction==Faction.Resonance;
            float radius=strike.Superweapon?Simulation.SignalStormRadius:Simulation.SignalSuppressionRadius;
            float life=strike.Activates+(signal?(strike.Superweapon?Simulation.SignalStormDuration:Simulation.SignalSuppressionSeconds):4f)-sim.Time;
            if(life<=0)continue;
            EffectBasis(strike.Target,out var center,out var ex,out var ey);
            var shade=signal?new Color("1d1630"):new Color("2a2210");
            var charge=signal?new Color("b98fff"):new Color("ecd186");
            float strength=sim.Time<strike.Activates
                ?Mathf.Clamp(1-(strike.Activates-sim.Time)/3f,0,1)*.8f:1f;
            EffectArt.Ground(this,center,ex,ey,radius,shade,charge,strength,time,4,34);
        }
        foreach(var shift in sim.ChronoShifts)
        {
            EffectBasis(shift.Target,out var center,out var ex,out var ey);
            bool ours=shift.Team==LocalOwner;
            var charge=ours?new Color("bda6ff"):new Color("ff9a7a");
            float progress=Mathf.Clamp(1-(shift.Activates-sim.Time)/Simulation.ChronoBuildUp,0,1);
            EffectArt.Ground(this,center,ex,ey,3f,new Color("161228"),charge,.35f+progress*.5f,time,3,26);
        }
    }
}
