// SuperweaponPowersUI.cs — 提供超时空与防护场技能输入和建筑表现。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：SetupChronoFieldButtons、BeginChrono、BeginField、ChronoFieldInput。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
namespace SignalFront;
// 本分文件负责：提供超时空与防护场技能输入和建筑表现；与同名 partial 类型共享状态。
public partial class Main
{
    private Button chronoButton=null!,fieldButton=null!;
    private bool targetingChrono,targetingField;
    private void SetupChronoFieldButtons()
    {
        chronoButton=ButtonAt(ui,"Chrono chamber [T]",new(205,207),new(300,32),BeginChrono);
        chronoButton.Visible=false;
        chronoButton.TooltipText=Loc.T("A charged chrono chamber shifts the six nearest ground units to visible terrain after a two-second build-up. The arrival point and every unit that will move are marked first; arrivals are briefly stunned. Costs no credits to fire.");
        fieldButton=ButtonAt(ui,"Field emitter [B]",new(205,241),new(300,32),BeginField);
        fieldButton.Visible=false;
        fieldButton.TooltipText=Loc.T("A charged field emitter raises a dome over four tiles for twelve seconds: friendly units and buildings inside take no damage at all. Costs no credits to fire. The emitter can be destroyed to collapse it early.");
    }
    private void BeginChrono()
    {
        if(!running||paused||sim.Finished||tutorial!=null||navalTraining||drillMode)return;
        attackMove=false;targetingChrono=true;targetingField=targetingStorm=targetingWarhead=targetingSupport=false;placing=null;
        lastEvent=Loc.T("Click visible terrain to shift your nearest units there. Esc cancels.");
    }
    private void BeginField()
    {
        if(!running||paused||sim.Finished||tutorial!=null||navalTraining||drillMode)return;
        attackMove=false;targetingField=true;targetingChrono=targetingStorm=targetingWarhead=targetingSupport=false;placing=null;
        lastEvent=Loc.T("Click visible terrain to raise the dome there. Esc cancels.");
    }
    private bool ChronoFieldInput(InputEvent e)
    {
        if(!running||paused||sim.Finished)return false;
        if(e is InputEventKey key&&key.Pressed&&!key.Echo)
        {
            if(key.Keycode==Key.T){BeginChrono();return true;}
            if(key.Keycode==Key.B){BeginField();return true;}
        }
        if(!targetingChrono&&!targetingField)return false;
        if(e is InputEventMouseMotion motion){mouse=motion.Position;return true;}
        if(e is InputEventKey cancel&&cancel.Pressed&&cancel.Keycode==Key.Escape){targetingChrono=targetingField=false;return true;}
        if(e is InputEventMouseButton b&&b.Pressed)
        {
            if(b.ButtonIndex==MouseButton.Right){targetingChrono=targetingField=false;return true;}
            if(b.ButtonIndex==MouseButton.Left&&b.Position.X<BattleRight&&b.Position.Y>95&&b.Position.Y<BattleBottom)
            {
                var target=Unproject(b.Position);
                if(targetingChrono){if(battle.Commands.Execute(new PowerCommand(LocalOwner,BattlePower.Chrono,target),out lastEvent))targetingChrono=false;}
                else if(battle.Commands.Execute(new PowerCommand(LocalOwner,BattlePower.Field,target),out lastEvent))targetingField=false;
                return true;
            }
        }
        return false;
    }
    private void UpdateChronoFieldButtons()
    {
        if(chronoButton==null||fieldButton==null)return;
        bool chamber=running&&sim.ChronoChamber(LocalOwner)!=null,emitter=running&&sim.FieldEmitter(LocalOwner)!=null;
        chronoButton.Visible=chamber;fieldButton.Visible=emitter;
        if(!chamber)targetingChrono=false;
        if(!emitter)targetingField=false;
        if(chamber)
        {
            bool ready=sim.ChronoReady(LocalOwner);
            chronoButton.Text=ready?Loc.T("Chrono READY [T]"):Loc.F("Chrono charging {0}% [T]",Math.Floor(sim.ChronoCharge(LocalOwner)/Simulation.ChronoChargeSeconds*100));
            chronoButton.Disabled=!ready||BattleSuspended||sim.Finished;
        }
        if(emitter)
        {
            bool ready=sim.FieldReady(LocalOwner);
            fieldButton.Text=ready?Loc.T("Field READY [B]"):Loc.F("Field charging {0}% [B]",Math.Floor(sim.FieldCharge(LocalOwner)/Simulation.FieldChargeSeconds*100));
            fieldButton.Disabled=!ready||BattleSuspended||sim.Finished;
        }
    }
    // The chrono chamber: a ring of pylons over a base plate, with the ring brightening as the charge fills.
    private void DrawChronoChamber(Unit unit,Vector2 p,Color color,Color tint)
    {
        var dark=color.Darkened(.6f);var steel=color.Darkened(.25f);
        DrawRect(new Rect2(p+new Vector2(-24,-12),new(48,20)),dark);
        for(int i=0;i<4;i++)
        {
            float angle=i*Mathf.Tau/4+Mathf.Pi/4;
            var foot=p+new Vector2(MathF.Cos(angle)*18,MathF.Sin(angle)*8+2);
            DrawLine(foot,foot+new Vector2(0,-34),steel,3,true);
        }
        float charge=Mathf.Clamp(sim.ChronoCharge(unit.Team)/Simulation.ChronoChargeSeconds,0,1);
        bool ready=sim.ChronoReady(unit.Team);
        var glow=ready?new Color("c9b6ff"):new Color("6f7fb5").Lerp(new Color("c9b6ff"),charge);
        DrawArc(p+new Vector2(0,-34),16,0,Mathf.Tau,32,glow,2,true);
        DrawArc(p+new Vector2(0,-34),9,0,Mathf.Tau,28,glow with{ A=(byte)(120+charge*120) },2,true);
        if(ready)
        {
            float pulse=.5f+.5f*MathF.Sin(sim.Time*3f);
            DrawCircle(p+new Vector2(0,-34),5+pulse*3,glow with{ A=(byte)(200*pulse) });
        }
    }
    // The field emitter: a tripod mast with a dish that glows while a dome is up.
    private void DrawFieldEmitter(Unit unit,Vector2 p,Color color,Color tint)
    {
        var dark=color.Darkened(.6f);var steel=color.Darkened(.25f);
        DrawRect(new Rect2(p+new Vector2(-16,-10),new(32,16)),dark);
        DrawLine(p+new Vector2(-10,6),p+new Vector2(0,-46),steel,3,true);
        DrawLine(p+new Vector2(10,6),p+new Vector2(0,-46),steel,3,true);
        DrawLine(p+new Vector2(0,6),p+new Vector2(0,-46),steel,2,true);
        float charge=Mathf.Clamp(sim.FieldCharge(unit.Team)/Simulation.FieldChargeSeconds,0,1);
        bool ready=sim.FieldReady(unit.Team);
        var glow=ready?new Color("9fe8ff"):new Color("6f93b5").Lerp(new Color("9fe8ff"),charge);
        DrawArc(p+new Vector2(0,-50),12,Mathf.Pi,Mathf.Tau,24,glow,2,true);
        DrawLine(p+new Vector2(-12,-50),p+new Vector2(12,-50),glow,2,true);
        bool dome=sim.Fields.Any(field=>field.Caster==unit.Id&&sim.Time<field.Until);
        if(dome)
        {
            float pulse=.5f+.5f*MathF.Sin(sim.Time*2.5f);
            DrawArc(p+new Vector2(0,-30),26+pulse*4,Mathf.Pi,Mathf.Tau,28,glow with{ A=(byte)(120*pulse) },2,true);
        }
    }
    private void DrawChronoField()
    {
        if(!running)return;
        foreach(var shift in sim.ChronoShifts)
        {
            var color=shift.Team==LocalOwner?new Color("bda6ff"):new Color("ff9a7a");
            EffectBasis(shift.Target,out var center,out var ex,out var ey);
            DrawPolyline(EffectArt.Loop(center,ex,ey,3f,40),color,2,true);
            // Light pillars on the roof of every unit that will move: the marker is what makes the shift
            // readable to both sides, and it belongs above the troops rather than painted on the ground.
            foreach(var unit in sim.ChronoMovers(shift.Team,shift.Target))
            {
                var at=Project(unit.Position);
                DrawArc(at,7,0,Mathf.Tau,20,color,2,true);
                DrawLine(at,at-new Vector2(0,26+6*MathF.Sin(sim.Time*4+unit.Id)),new Color(color,.55f),2,true);
                DrawLine(at,Project(shift.Target)+new Vector2(0,-6),color with{ A=(byte)70 },1,true);
            }
            if(ViewerVisible(shift.Target))
            {
                // A column of light at the arrival point: the destination, not just an outline.
                for(int band=0;band<3;band++)
                    DrawLine(center+new Vector2(0,-70+band*16),center+new Vector2(0,4),new Color(color,.10f+.06f*band),16-band*4,true);
                WorldLabel(center+new Vector2(0,-42),Loc.T("CHRONO ARRIVAL"),13,color);
            }
        }
        foreach(var field in sim.Fields)
        {
            var color=field.Team==LocalOwner?new Color("8fd0ff"):new Color("ff9a7a");
            EffectBasis(field.Center,out var center,out var ex,out var ey);
            // The shell sits above the troops: a dome that is drawn under them cannot enclose anything.
            EffectArt.Dome(this,center,ex,ey,Simulation.FieldRadius,color,1f,sim.Time);
            WorldLabel(center+new Vector2(0,-58),Loc.T("AEGIS FIELD"),13,color);
        }
        if(targetingChrono&&mouse.X<BattleRight)
        {
            var at=Unproject(mouse);
            EffectBasis(at,out var center,out var ex,out var ey);
            DrawPolyline(EffectArt.Loop(center,ex,ey,3f,40),new Color("bda6ff"),2,true);
            WorldLabel(center+new Vector2(0,-30),Loc.T("CLICK TO SHIFT / CHRONO"),13,new Color("bda6ff"));
        }
        if(targetingField&&mouse.X<BattleRight)
        {
            var at=Unproject(mouse);
            EffectBasis(at,out var center,out var ex,out var ey);
            DrawPolyline(EffectArt.Loop(center,ex,ey,Simulation.FieldRadius,48),new Color("8fd0ff"),2,true);
            WorldLabel(center+new Vector2(0,-30),Loc.T("CLICK TO RAISE / FIELD"),13,new Color("8fd0ff"));
        }
    }
}
