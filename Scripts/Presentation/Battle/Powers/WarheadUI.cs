// WarheadUI.cs — 提供弹头发射输入、发射井充能及飞行表现。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：SetupWarheadButton、BeginWarhead、WarheadInput、UpdateWarheadButton。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;
// 本分文件负责：提供弹头发射输入、发射井充能及飞行表现；与同名 partial 类型共享状态。
public partial class Main
{
    private Button warheadButton=null!;
    private bool targetingWarhead;
    private void SetupWarheadButton()
    {
        warheadButton=ButtonAt(ui,"Missile silo [N]",new(205,173),new(300,32),BeginWarhead);
        warheadButton.Visible=false;
        warheadButton.TooltipText=Loc.T("A charged missile silo launches a tactical warhead at visible terrain. The missile flies for eight seconds, is visible to both sides and can be shot down by Aegis or Sentinel fire. The blast damages everything in seven tiles, aircraft included at half, and leaves radiation for fifteen seconds. Needs no credits to fire.");
    }
    private void BeginWarhead()
    {
        if(!running||paused||sim.Finished||tutorial!=null||navalTraining||drillMode)return;
        attackMove=false;targetingWarhead=true;targetingStorm=false;targetingSupport=false;placing=null;
        lastEvent=Loc.T("Click visible terrain to target the warhead. Esc cancels.");
    }
    private bool WarheadInput(InputEvent e)
    {
        if(!running||paused||sim.Finished)return false;
        if(e is InputEventKey key&&key.Pressed&&!key.Echo&&key.Keycode==Key.N){BeginWarhead();return true;}
        if(!targetingWarhead)return false;
        if(e is InputEventMouseMotion motion){mouse=motion.Position;return true;}
        if(e is InputEventKey cancel&&cancel.Pressed&&cancel.Keycode==Key.Escape){targetingWarhead=false;return true;}
        if(e is InputEventMouseButton b&&b.Pressed)
        {
            if(b.ButtonIndex==MouseButton.Right){targetingWarhead=false;return true;}
            if(b.ButtonIndex==MouseButton.Left&&b.Position.X<BattleRight&&b.Position.Y>95&&b.Position.Y<BattleBottom)
            {if(battle.Commands.Execute(new PowerCommand(LocalOwner,BattlePower.Warhead,Unproject(b.Position)),out lastEvent))targetingWarhead=false;return true;}
        }
        return false;
    }
    private void UpdateWarheadButton()
    {
        if(warheadButton==null)return;
        bool present=running&&sim.MissileSilo(LocalOwner)!=null;
        warheadButton.Visible=present;
        if(!present){if(targetingWarhead)targetingWarhead=false;return;}
        bool ready=sim.NukeReady(LocalOwner);
        warheadButton.Text=ready?Loc.T("Warhead READY [N]"):Loc.F("Warhead charging {0}% [N]",Math.Floor(sim.NukeCharge(LocalOwner)/Simulation.NukeChargeSeconds*100));
        warheadButton.Disabled=!ready||BattleSuspended||sim.Finished;
    }
    // The silo in the world: a concrete pad with two blast doors and a launch rail. The bay doors open and the
    // missile nose rises as the charge fills, so the building itself reads as a countdown.
    private void DrawMissileSilo(Unit unit,Vector2 p,Color color,Color tint)
    {
        if(FactionBuildingTexture(unit.Kind,unit.Faction)!=null)
        {
            DrawBuildingSprite(unit.Kind,p,Colors.White,unit.Faction);
            float amount=Mathf.Clamp(sim.NukeCharge(unit.Team)/Simulation.NukeChargeSeconds,0,1);
            var well=p+new Vector2(0,-21);float height=6+26*amount;
            var body=new Color("b8c1cb");var energy=new Color("ffd27a");
            DrawRect(new Rect2(well+new Vector2(-4,-height),new(8,height)),body);
            DrawLine(well+new Vector2(2,-height),well+new Vector2(2,0),body.Darkened(.25f),2,true);
            DrawColoredPolygon(new[]{well+new Vector2(-4,-height),well+new Vector2(4,-height),well+new Vector2(0,-height-8)},body);
            if(sim.NukeReady(unit.Team))DrawCircle(well+new Vector2(0,-height-10),2,new Color(energy,.5f+.3f*MathF.Sin(sim.Time*4)));
            DrawSuperweaponCharge(p,amount,color,energy);
        }
        else
        {
        var dark=color.Darkened(.6f);var steel=color.Darkened(.25f);
        DrawRect(new Rect2(p+new Vector2(-26,-14),new(52,22)),dark);
        DrawRect(new Rect2(p+new Vector2(-22,-12),new(20,16)),steel);
        DrawRect(new Rect2(p+new Vector2(2,-12),new(20,16)),steel);
        for(int rung=-24;rung<8;rung+=8)DrawLine(p+new Vector2(-30,rung+16),p+new Vector2(-24,rung+16),steel,1.5f,true);
        float charge=Mathf.Clamp(sim.NukeCharge(unit.Team)/Simulation.NukeChargeSeconds,0,1);
        bool ready=sim.NukeReady(unit.Team);
        var body=ready?new Color("ffd27a"):new Color("8c9099").Lerp(new Color("ffd27a"),charge);
        float rise=6+charge*26;
        DrawRect(new Rect2(p+new Vector2(-6,-rise-14),new(12,26)),body);
        DrawColoredPolygon(new[]{p+new Vector2(-6,-rise-14),p+new Vector2(6,-rise-14),p+new Vector2(0,-rise-26)},body);
        if(ready)
        {
            float pulse=.5f+.5f*MathF.Sin(sim.Time*4f);
            DrawCircle(p+new Vector2(0,-rise-30),3+pulse*2,new Color(1,.85f,.5f,.7f*pulse));
        }
        }
        foreach(var shell in sim.Shells.Where(v=>v.Warhead&&v.Team==unit.Team&&v.Fired<=sim.Time&&v.Impact>sim.Time))
        {
            // The missile itself: a bright dot climbing from the silo towards the marked target.
            float progress=Mathf.Clamp((sim.Time-shell.Fired)/(shell.Impact-shell.Fired),0,1);
            var from=Project(shell.From);var to=Project(shell.To);
            var at=from.Lerp(to,progress)+new Vector2(0,-60*(1-progress));
            DrawLine(from,at,new Color(1,.8f,.45f,.5f),2,true);
            DrawCircle(at,4,new Color(1,.95f,.8f));
        }
    }
    private void DrawWarheads()
    {
        if(!running)return;
        // The impact marker is drawn for both sides, so an incoming warhead the player cannot see is still
        // legible: a countdown ring over the target while the missile is in the air.
        foreach(var shell in sim.Shells.Where(s=>s.Warhead&&s.Fired<=sim.Time&&s.Impact>sim.Time))
        {
            var color=shell.Team==LocalOwner?new Color("ffd27a"):new Color("ff8a6a");
            var ring=Enumerable.Range(0,65).Select(i=>Project(shell.To+Vector2.FromAngle(i*Mathf.Tau/64)*Simulation.NukeRadius)).ToArray();
            DrawPolyline(ring,color,2,true);
            float progress=Mathf.Clamp((sim.Time-shell.Fired)/(shell.Impact-shell.Fired),0,1);
            var inner=Enumerable.Range(0,65).Select(i=>Project(shell.To+Vector2.FromAngle(i*Mathf.Tau/64)*Simulation.NukeRadius*(1-progress))).ToArray();
            DrawPolyline(inner,color,3,true);
            WorldLabel(Project(shell.To)+new Vector2(0,-40),Loc.T("WARHEAD INBOUND"),14,color);
        }
        foreach(var radiation in sim.Radiation)
        {
            float fade=Mathf.Clamp((radiation.Until-sim.Time)/Simulation.RadiationSeconds,0,1);
            EffectBasis(radiation.Center,out var center,out var ex,out var ey);
            // A contaminated edge with a slow shimmer; the field and its motes are under the units.
            var ring=EffectArt.Loop(center,ex,ey,Simulation.RadiationRadius,44);
            DrawPolyline(ring,new Color(.62f,.94f,.42f,.55f*fade),2f,true);
            for(int lick=0;lick<6;lick++)
            {
                float angle=lick*Mathf.Tau/6+sim.Time*.5f;
                var foot=EffectArt.At(center,ex,ey,Simulation.RadiationRadius,angle);
                DrawLine(foot,foot+new Vector2(0,-6-4*MathF.Sin(sim.Time*3+lick)),new Color(.72f,1,.6f,.3f*fade),1.4f,true);
            }
            if(ViewerVisible(radiation.Center))
                WorldLabel(center+new Vector2(0,-26),Loc.T("RADIATION"),12,new Color(.62f,.94f,.42f,Mathf.Max(.25f,fade)));
        }
        foreach(var blast in sim.Blasts)
        {
            float age=sim.Time-blast.At;float fade=Mathf.Clamp(1-age/1.2f,0,1);
            if(age<0||fade<=0)continue;
            EffectBasis(blast.Center,out var center,out var ex,out var ey);
            float tile=(ex.Length()+ey.Length())*.5f;
            // The ground plate belongs below the units; what rises above them is the fireball, dust and a second
            // shock ring.
            if(age<.4f)
            {
                float flash=1-age/.4f;
                DrawCircle(center-new Vector2(0,tile*.3f),blast.Radius*tile*(.35f+age*1.2f),new Color(1,.72f,.3f,.45f*flash));
                DrawCircle(center-new Vector2(0,tile*.45f),blast.Radius*tile*.22f,new Color(1,.95f,.76f,.8f*flash));
                DrawLine(center+new Vector2(0,-tile*.2f),center+new Vector2(0,-tile*(2.2f+1.6f*age)),new Color(1,.8f,.42f,.4f*flash),blast.Radius*tile*.5f,true);
            }
            DrawPolyline(EffectArt.Loop(center,ex,ey,blast.Radius*(1.2f+2.2f*age),44),new Color(1,.92f,.7f,fade*.85f),2.2f,true);
            for(int puff=0;puff<5;puff++)
            {
                float spread=(puff-2)*blast.Radius*.55f;
                var at=center+new Vector2(spread*tile,-age*46f-puff*4);
                DrawCircle(at,blast.Radius*tile*(.35f+.5f*age)*(.5f+.1f*puff),new Color(.17f,.16f,.15f,fade*(.26f-.03f*puff)));
            }
        }
        if(targetingWarhead&&mouse.X<BattleRight)
        {
            var at=Unproject(mouse);
            var ring=Enumerable.Range(0,65).Select(i=>Project(at+Vector2.FromAngle(i*Mathf.Tau/64)*Simulation.NukeRadius)).ToArray();
            DrawPolyline(ring,new Color("ecd186"),2,true);
            WorldLabel(Project(at)+new Vector2(0,-28),Loc.T("CLICK TO TARGET / WARHEAD"),13,new Color("ecd186"));
        }
    }
}
