// StormUI.cs — 提供风暴技能按钮、选点与世界充能表现。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：SetupStormButton、BeginStorm、StormInput、UpdateStormButton。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;
// 本分文件负责：提供风暴技能按钮、选点与世界充能表现；与同名 partial 类型共享状态。
public partial class Main
{
    private Button stormButton=null!;
    private bool targetingStorm;
    private void SetupStormButton()
    {
        stormButton=ButtonAt(ui,"Storm conduit [V]",new(205,139),new(300,32),BeginStorm);
        stormButton.Visible=false;
        stormButton.TooltipText=Loc.T("A charged storm conduit can call a lightning storm: mark visible terrain, the area is struck for six seconds, ground units and buildings take damage and power there is knocked out. Aircraft are unaffected. Costs nothing but the five-minute charge.");
    }
    private void BeginStorm()
    {
        if(!running||paused||sim.Finished||tutorial!=null||navalTraining||drillMode)return;
        attackMove=false;targetingStorm=true;targetingSupport=false;placing=null;
        lastEvent=Loc.T("Click visible terrain to mark the storm. Esc cancels.");
    }
    private bool StormInput(InputEvent e)
    {
        if(!running||paused||sim.Finished)return false;
        if(e is InputEventKey key&&key.Pressed&&!key.Echo&&key.Keycode==Key.V){BeginStorm();return true;}
        if(!targetingStorm)return false;
        if(e is InputEventMouseMotion motion){mouse=motion.Position;return true;}
        if(e is InputEventKey cancel&&cancel.Pressed&&cancel.Keycode==Key.Escape){targetingStorm=false;return true;}
        if(e is InputEventMouseButton b&&b.Pressed)
        {
            if(b.ButtonIndex==MouseButton.Right){targetingStorm=false;return true;}
            if(b.ButtonIndex==MouseButton.Left&&b.Position.X<BattleRight&&b.Position.Y>95&&b.Position.Y<BattleBottom)
            {if(sim.Teams[LocalOwner].Faction==Faction.Resonance?battle.Commands.Execute(new PowerCommand(LocalOwner,BattlePower.SignalStorm,Unproject(b.Position)),out lastEvent):battle.Commands.Execute(new PowerCommand(LocalOwner,BattlePower.Storm,Unproject(b.Position)),out lastEvent)){targetingStorm=false;StormReadyChanged();}return true;}
        }
        return false;
    }
    private void UpdateStormButton()
    {
        if(stormButton==null)return;
        bool signal=sim.Teams[LocalOwner].Faction==Faction.Resonance;
        var spire=signal?sim.Units.Where(u=>u.Team==LocalOwner&&u.Kind==Kind.SignalSpire&&u.Alive).OrderByDescending(u=>u.SignalCharge).FirstOrDefault():null;
        bool present=running&&(signal?spire!=null:sim.StormConduit(LocalOwner)!=null);
        stormButton.Visible=present;
        if(!present){if(targetingStorm)targetingStorm=false;return;}
        bool ready=signal?sim.ReadySignalSpire(LocalOwner)!=null:sim.StormReady(LocalOwner);
        if(signal)
        {
            stormButton.Text=ready?Loc.T("Signal storm READY [V]"):Loc.F("Signal storm charging {0}% [V]",Math.Floor(spire!.SignalCharge/Simulation.SignalChargeSeconds*100));
            stormButton.TooltipText=Loc.T("Signal storm: 270-second charge, three-second warning, fourteen seconds of surface weapon suppression. Leave the radius or destroy the spire to counter it.");
        }
        else
        {
            stormButton.Text=ready?Loc.T("Storm READY [V]"):Loc.F("Storm charging {0}% [V]",Math.Floor(sim.StormCharge(LocalOwner)/Simulation.StormChargeSeconds*100));
            stormButton.TooltipText=Loc.T("A charged storm conduit can call a lightning storm: mark visible terrain, the area is struck for six seconds, ground units and buildings take damage and power there is knocked out. Aircraft are unaffected. Costs nothing but the five-minute charge.");
        }
        stormButton.Disabled=!ready||BattleSuspended||sim.Finished;
    }
    private void StormReadyChanged()=>UpdateStormButton();
    // The conduit drawn in the world: a lattice mast with a coil head that brightens as the charge fills, and
    // a spark that plays while a storm is in the air. Procedural, like the other newer structures.
    // The link from the mast to the marked ground: a wide soft channel with a hot core and a travelling bead,
    // so the beam reads as energy in flight rather than a thin survey line.
    private void DrawStormLink(Vector2 from,Color energy,StormStrike storm)
    {
        var to=Project(storm.Target);
        float live=storm.Pulses>0?1f:.6f;
        DrawLine(from,to,new Color(energy,.16f*live),9,true);
        DrawLine(from,to,new Color(energy,.42f*live),3,true);
        DrawLine(from,to,new Color(Colors.White,.5f*live),1,true);
        if(storm.Pulses<=0)return;
        // Beads run down the channel over the half second after each pulse.
        float age=sim.Time-(storm.NextPulse-Simulation.StormPulseInterval);
        if(age<0||age>.6f)return;
        for(int bead=0;bead<2;bead++)
        {
            float travel=EffectArt.Frac(age/.6f+bead*.5f);
            DrawCircle(from.Lerp(to,travel),3.2f*(1-age/.6f),new Color(energy,.8f*(1-age/.6f)));
        }
    }
    private void DrawStormConduit(Unit unit,Vector2 p,Color color,Color tint)
    {
        if(FactionBuildingTexture(unit.Kind,unit.Faction)!=null)
        {
            DrawBuildingBody(unit,p,Colors.White);
            float amount=Mathf.Clamp(sim.StormCharge(unit.Team)/Simulation.StormChargeSeconds,0,1);
            var energy=new Color("9fe8ff");var electrode=p+(ShapedAnchor(unit.Kind,unit.Faction,"electrode")??new Vector2(0,-93));
            bool powered=unit.Ready&&unit.DisabledUntil<=sim.Time&&sim.Efficiency(unit.Team)>=1;
            if(powered)
            {
                DrawCircle(electrode,2,new Color(energy,.3f+.6f*amount));
                if(sim.StormReady(unit.Team))DrawArc(electrode,5+2*MathF.Sin(sim.Time*3),0,Mathf.Tau,24,new Color(energy,.7f),1.5f,true);
            }
            foreach(var storm in sim.Storms.Where(v=>v.Caster==unit.Id))
                DrawStormLink(electrode,energy,storm);
            DrawSuperweaponCharge(p,amount,color,energy);return;
        }
        var dark=color.Darkened(.6f);var steel=color.Darkened(.25f);
        DrawRect(new Rect2(p+new Vector2(-16,8),new(32,12)),dark);
        DrawRect(new Rect2(p+new Vector2(-11,-40),new(6,50)),steel);
        DrawRect(new Rect2(p+new Vector2(5,-40),new(6,50)),steel);
        for(int rung=-36;rung<4;rung+=8)DrawLine(p+new Vector2(-9,rung),p+new Vector2(9,rung),steel,1.5f,true);
        float charge=Mathf.Clamp(sim.StormCharge(unit.Team)/Simulation.StormChargeSeconds,0,1);
        bool ready=sim.StormReady(unit.Team);
        var coil=ready?new Color("9fe8ff"):new Color("6f93b5").Lerp(new Color("9fe8ff"),charge);
        DrawArc(p+new Vector2(0,-52),11,0,Mathf.Tau,28,coil,2,true);
        DrawArc(p+new Vector2(0,-62),8,0,Mathf.Tau,24,coil,2,true);
        DrawCircle(p+new Vector2(0,-72),5,coil with{ A=(byte)(ready?230:120+charge*100) });
        if(ready)
        {
            float pulse=.5f+.5f*MathF.Sin(sim.Time*3f);
            DrawArc(p+new Vector2(0,-72),10+pulse*5,0,Mathf.Tau,24,coil with{ A=(byte)(90*pulse) },2,true);
        }
        foreach(var storm in sim.Storms.Where(v=>v.Caster==unit.Id))
            DrawStormLink(p+new Vector2(0,-72),coil,storm);
    }
    // The half of the storm that belongs above the troops: a dashed boundary that tightens and a ring that
    // closes on the marked area during the build-up, then jagged bolts that walk around the marker with an
    // impact flash on every pulse. The charged ground field is drawn underneath the units by DrawEffectGround,
    // which is what keeps the units inside the radius readable.
    private void DrawStorms()
    {
        if(!running)return;
        foreach(var storm in sim.Storms)
        {
            EffectBasis(storm.Target,out var center,out var ex,out var ey);
            bool ours=storm.Team==LocalOwner;
            var hot=ours?new Color("9fd4ff"):new Color("ffb08f");
            var glow=ours?new Color("5f8fd0"):new Color("d07f5f");
            bool visible=ViewerVisible(storm.Target);
            if(sim.Time<storm.Activates)
            {
                float progress=Mathf.Clamp((sim.Time-(storm.Activates-Simulation.StormBuildUp))/Simulation.StormBuildUp,0,1);
                EffectArt.DashedRim(this,center,ex,ey,Simulation.StormRadius,hot with{ A=(byte)(80+progress*130) },2,sim.Time*(.5f+progress*2.6f),14,.6f);
                var closing=EffectArt.Loop(center,ex,ey,Simulation.StormRadius*(1.02f-progress*.84f),48);
                DrawPolyline(closing,hot with{ A=(byte)(70+progress*150) },2.6f,true);
                // A gathering glow at the centre: the storm arrives from above, so the verticals lead the eye in.
                for(int i=0;i<3;i++)
                    DrawLine(center+new Vector2(0,-96+i*13),center+new Vector2(0,8),new Color(hot,(.07f+.05f*i)*(1-progress*.5f)),20-i*5.5f,true);
                if(visible)WorldLabel(center+new Vector2(0,-64),Loc.T("STORM INCOMING"),14,hot);
            }
            else
            {
                EffectArt.DashedRim(this,center,ex,ey,Simulation.StormRadius,hot with{ A=(byte)140 },2.2f,sim.Time*1.1f,18,.5f);
                // An arc crawling along the boundary keeps the field alive between pulses.
                var crawl=new Vector2[11];
                for(int i=0;i<crawl.Length;i++)
                    crawl[i]=EffectArt.At(center,ex,ey,Simulation.StormRadius*(.88f+.05f*MathF.Sin(sim.Time*4+i)),sim.Time*2.4f+i*.2f);
                DrawPolyline(crawl,new Color(hot,.65f),1.6f,true);
                if(storm.Pulses>0)
                {
                    float pulseAge=sim.Time-(storm.NextPulse-Simulation.StormPulseInterval);
                    int index=storm.Pulses;
                    var impact=EffectArt.At(center,ex,ey,Simulation.StormRadius*.45f,index*2.399f);
                    if(pulseAge>=0&&pulseAge<.6f)
                    {
                        EffectArt.Impact(this,impact,ex,ey,Simulation.StormRadius*.52f,hot,pulseAge,.6f);
                        float life=Mathf.Clamp(1-pulseAge/.42f,0,1);
                        var cloud=ours?new Color("2b3556"):new Color("4a2a22");
                        // The channel falls out of a charged cloud just above the target rather than from the
                        // top of the screen, and the cloud is drawn over its top so the bolt emerges from it.
                        var sky=impact+new Vector2(-12,-168);
                        var radial=(impact-center).Normalized();
                        var normal=new Vector2(-radial.Y,radial.X);
                        EffectArt.Bolt(this,sky,impact,glow,hot,index*13,1.5f*life+.6f);
                        EffectArt.Bolt(this,sky.Lerp(impact,.42f)+normal*10f,impact+new Vector2(-17,4),glow,hot,index*29+5,1f*life+.4f);
                        // A second, shorter strike elsewhere in the field: a storm, not a single fan.
                        var elsewhere=EffectArt.At(center,ex,ey,Simulation.StormRadius*.72f,index*2.399f+2.3f);
                        var otherSky=elsewhere+new Vector2(24,-146);
                        EffectArt.Bolt(this,otherSky,elsewhere,glow,hot,index*17+9,1.1f*life+.45f);
                        EffectArt.Cloud(this,otherSky+new Vector2(0,-2),hot,cloud,life*.7f,24);
                        EffectArt.Cloud(this,sky+new Vector2(0,-2),hot,cloud,life*.9f,42);
                    }
                }
                if(visible)WorldLabel(center+new Vector2(0,-74),Loc.T("LIGHTNING STORM"),14,hot);
            }
        }
        if(targetingStorm&&mouse.X<BattleRight)
        {
            var at=Unproject(mouse);
            EffectBasis(at,out var center,out var ex,out var ey);
            var color=new Color("ecd186");
            EffectArt.DashedRim(this,center,ex,ey,Simulation.StormRadius,color,2,sim.Time*1.4f,16,.55f);
            DrawPolyline(EffectArt.Loop(center,ex,ey,Simulation.StormRadius,48),color,1.6f,true);
            WorldLabel(center+new Vector2(0,-34),Loc.T("CLICK TO MARK / LIGHTNING STORM"),13,color);
        }
    }
}
