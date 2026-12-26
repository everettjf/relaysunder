// CoreAlert.cs — 显示本地玩家的主攻倒计时、可见敌情和核心受损警报，并清理会话缓存。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：Update、SetupCoreAlert、UpdateCoreAlert。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
namespace SignalFront;
/// <summary>核心受损警报的状态与时间判定。</summary>
public sealed class CoreDamageAlert
{
    private Simulation? world;
    private float previousHp,visibleUntil,nextSoundAt;
    public bool Visible(Simulation sim)=>world==sim&&!sim.Finished&&sim.Time<visibleUntil;
    // Presentation lifecycle reset; releases the previous world reference and
    // prevents damage/cooldown history from carrying into another session.
    public void Reset(){world=null;previousHp=visibleUntil=nextSoundAt=0;}
    public bool Update(Simulation sim)
    {
        if(sim.LocalHumanOwner is not { } owner){Reset();return false;}
        float hp=sim.Base(owner).Hp;
        if(world!=sim){world=sim;previousHp=hp;visibleUntil=nextSoundAt=0;return false;}
        bool damaged=hp<previousHp;previousHp=hp;
        if(!damaged||sim.Finished)return false;
        visibleUntil=sim.Time+6;
        if(sim.Time<nextSoundAt)return false;
        nextSoundAt=sim.Time+12;return true;
    }
}
// 本分文件负责：在游戏线程根据主攻时间、本方视野和核心生命显示警报；与同名 partial 类型共享状态。
public partial class Main
{
    private readonly CoreDamageAlert coreDamageAlert=new();
    private Simulation? threatWorld;
    private HomeThreat homeThreat;
    // First observed contact in this battle and the production state at that moment.
    private int? firstHomeContactTick;
    private bool barracksReadyAtContact;
    private float nextThreatCheck,nextThreatSound;
    private bool preparationAnnounced;
    private bool preparationStyle;
    private Button coreAlertButton=null!;
    private void SetupCoreAlert()
    {
        coreAlertButton=ButtonAt(ui,"CORE UNDER ATTACK / Locate",new(22,74),new(156,20),()=>
        {
            if(running&&!sim.Finished&&!IsParticipantSpectator&&sim.LocalHumanOwner is { } owner)
            {
                camera.Offset+=battleCenter-Project(sim.Base(owner).Position);
                lastEvent=homeThreat!=HomeThreat.None?DefenseGuidance.Counter(homeThreat):
                    coreDamageAlert.Visible(sim)?Loc.T("Your command core is taking damage. Move a reserve home."):
                    Loc.T("Prepare a reserve near your core. The opponent's main assault is approaching.");
            }
        });
        coreAlertButton.AddThemeFontSizeOverride("font_size",11);
        foreach(string state in new[]{"normal","hover","pressed","disabled"})
            coreAlertButton.AddThemeStyleboxOverride(state,new StyleBoxFlat{BgColor=new Color(state=="hover"?UiPalette.AlertHover:UiPalette.AlertSurface),ContentMarginLeft=8,ContentMarginRight=8,ContentMarginTop=2,ContentMarginBottom=2,CornerRadiusTopLeft=3,CornerRadiusTopRight=3,CornerRadiusBottomLeft=3,CornerRadiusBottomRight=3});
        coreAlertButton.Size=new(282,22);
        coreAlertButton.AddThemeColorOverride("font_color",red);
        coreAlertButton.TooltipText=Loc.T("Your command core is taking damage. Click to center the battlefield on it.");
        coreAlertButton.Visible=false;
    }
    // Game-thread UI state belongs only to the active local player. Observing a
    // participant seat (including participant replay) does not make it the player's base.
    private void ResetCoreAlerts()
    {
        coreDamageAlert.Reset();threatWorld=null;homeThreat=HomeThreat.None;
        nextThreatCheck=nextThreatSound=0;preparationAnnounced=false;
        SetCoreAlertPreparationStyle(false);
        if(coreAlertButton!=null)coreAlertButton.Visible=false;
    }
    private void SetCoreAlertPreparationStyle(bool active)
    {
        if(preparationStyle==active)return;
        preparationStyle=active;
        if(coreAlertButton!=null)coreAlertButton.AddThemeColorOverride("font_color",active?UiPalette.Accent:red);
    }
    private void UpdateCoreAlert()
    {
        if(!running||sim.Finished||IsParticipantSpectator||sim.LocalHumanOwner is not { } owner)
        {ResetCoreAlerts();return;}
        bool sound=coreDamageAlert.Update(sim);
        if(threatWorld!=sim){threatWorld=sim;homeThreat=HomeThreat.None;nextThreatCheck=nextThreatSound=0;preparationAnnounced=false;}
        if(sim.Time>=nextThreatCheck)
        {
            var previous=homeThreat;homeThreat=DefenseGuidance.Observe(sim,owner);nextThreatCheck=sim.Time+.5f;
            if (firstHomeContactTick==null && homeThreat!=HomeThreat.None)
            {
                firstHomeContactTick=sim.TickIndex;
                var economy=sim.Teams[owner];
                int lane=Simulation.StructureLane(Kind.Barracks);
                barracksReadyAtContact=economy.LaneKind[lane]==(int)Kind.Barracks && economy.LaneRemaining[lane]<=0;
            }
            if(homeThreat!=HomeThreat.None&&homeThreat!=previous&&sim.Time>=nextThreatSound)
            {sound=true;nextThreatSound=sim.Time+12;}
        }
        bool damaged=coreDamageAlert.Visible(sim);
        // The timed quick-match assault is public pacing information. Announce it before launch without
        // revealing units through fog; a live observed threat always takes precedence.
        bool preparing=sim.TerritorialOpening&&sim.ComputerEnabled&&sim.Mission==null&&
            sim.Time>=sim.AssaultTime-120&&sim.Time<sim.AssaultTime&&homeThreat==HomeThreat.None;
        bool preparationCue=preparing&&!preparationAnnounced&&!BattleSuspended;
        if(preparationCue)
        {
            preparationAnnounced=true;
            lastEvent=Loc.T("Main assault expected in two minutes. Keep a reserve near your core.");
        }
        SetCoreAlertPreparationStyle(preparing&&!damaged);
        coreAlertButton.Visible=!sim.Finished&&(damaged||homeThreat!=HomeThreat.None||preparing);
        coreAlertButton.Text=damaged?Loc.T("CORE UNDER ATTACK / Locate"):
            homeThreat!=HomeThreat.None?DefenseGuidance.Heading(homeThreat):
            Loc.F("ASSAULT IN {0}s / Locate",(int)System.Math.Ceiling(sim.AssaultTime-sim.Time));
        coreAlertButton.TooltipText=homeThreat!=HomeThreat.None?DefenseGuidance.Counter(homeThreat):
            damaged?Loc.T("Your command core is taking damage. Move a reserve home."):
            preparing?Loc.T("Prepare a reserve near your core. The opponent's main assault is approaching."):
            Loc.T("Your command core is taking damage. Click to center the battlefield on it.");
        if((sound||preparationCue)&&!BattleSuspended)
        {PlayCue("warning");if(sound)Announce("base_attack",sound:false);}
    }
}
