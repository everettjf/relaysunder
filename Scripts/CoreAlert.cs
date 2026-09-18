using Godot;
namespace SignalFront;
public sealed class CoreDamageAlert
{
    private Simulation? world;
    private float previousHp,visibleUntil,nextSoundAt;
    public bool Visible(Simulation sim)=>world==sim&&!sim.Finished&&sim.Time<visibleUntil;
    public bool Update(Simulation sim)
    {
        float hp=sim.Base(0).Hp;
        if(world!=sim){world=sim;previousHp=hp;visibleUntil=nextSoundAt=0;return false;}
        bool damaged=hp<previousHp;previousHp=hp;
        if(!damaged||sim.Finished)return false;
        visibleUntil=sim.Time+6;
        if(sim.Time<nextSoundAt)return false;
        nextSoundAt=sim.Time+12;return true;
    }
}
public partial class Main
{
    private readonly CoreDamageAlert coreDamageAlert=new();
    private Simulation? threatWorld;
    private HomeThreat homeThreat;
    private float nextThreatCheck,nextThreatSound;
    private Button coreAlertButton=null!;
    private void SetupCoreAlert()
    {
        coreAlertButton=ButtonAt(ui,"CORE UNDER ATTACK / Locate",new(22,74),new(156,20),()=>
        {
            if(running&&!sim.Finished)
            {
                battleOffset+=battleCenter-Project(sim.Base(0).Position);
                if(homeThreat!=HomeThreat.None)lastEvent=DefenseGuidance.Counter(homeThreat);
            }
        });
        coreAlertButton.AddThemeFontSizeOverride("font_size",11);
        foreach(string state in new[]{"normal","hover","pressed","disabled"})
            coreAlertButton.AddThemeStyleboxOverride(state,new StyleBoxFlat{BgColor=new Color(state=="hover"?"443540":"302832"),ContentMarginLeft=8,ContentMarginRight=8,ContentMarginTop=2,ContentMarginBottom=2,CornerRadiusTopLeft=3,CornerRadiusTopRight=3,CornerRadiusBottomLeft=3,CornerRadiusBottomRight=3});
        coreAlertButton.Size=new(282,22);
        coreAlertButton.AddThemeColorOverride("font_color",red);
        coreAlertButton.TooltipText=Loc.T("Your command core is taking damage. Click to center the battlefield on it.");
        coreAlertButton.Visible=false;
    }
    private void UpdateCoreAlert()
    {
        if(!running){coreAlertButton.Visible=false;return;}
        bool sound=coreDamageAlert.Update(sim);
        if(threatWorld!=sim){threatWorld=sim;homeThreat=HomeThreat.None;nextThreatCheck=nextThreatSound=0;}
        if(sim.Time>=nextThreatCheck)
        {
            var previous=homeThreat;homeThreat=DefenseGuidance.Observe(sim,0);nextThreatCheck=sim.Time+.5f;
            if(homeThreat!=HomeThreat.None&&homeThreat!=previous&&sim.Time>=nextThreatSound)
            {sound=true;nextThreatSound=sim.Time+12;}
        }
        bool damaged=coreDamageAlert.Visible(sim);
        coreAlertButton.Visible=!sim.Finished&&(damaged||homeThreat!=HomeThreat.None);
        coreAlertButton.Text=damaged?Loc.T("CORE UNDER ATTACK / Locate"):DefenseGuidance.Heading(homeThreat);
        coreAlertButton.TooltipText=homeThreat!=HomeThreat.None?DefenseGuidance.Counter(homeThreat):Loc.T("Your command core is taking damage. Click to center the battlefield on it.");
        if(sound&&!BattleSuspended)PlayCue("warning");
    }
    private void AuditCoreAlertUi()
    {
        var previous=sim;var offset=battleOffset;float zoom=battleZoom;
        try
        {
            sim=new Simulation{ComputerEnabled=false};UpdateCoreAlert();
            sim.Time=2;sim.Base(0).Hp-=20;UpdateCoreAlert();
            if(!coreAlertButton.Visible||!TopHudContains(coreAlertButton.GetGlobalRect().GetCenter()))throw new System.Exception("Core alert missing or not isolated from world labels");
            battleZoom=1.7f;battleOffset=new(150,-90);coreAlertButton.EmitSignal(Button.SignalName.Pressed);
            if(Project(sim.Base(0).Position).DistanceTo(battleCenter)>.01f)throw new System.Exception("Core alert did not center camera at current zoom");
            sim.Finished=true;UpdateCoreAlert();if(coreAlertButton.Visible)throw new System.Exception("Core alert obscures result");
            sim=new Simulation(3){ComputerEnabled=false};
            sim.Spawn(1,Kind.Hornet,sim.Base(0).Position+new Vector2(5,0));sim.RefreshVision();UpdateCoreAlert();
            if(!coreAlertButton.Visible||homeThreat!=HomeThreat.Aircraft||sim.Base(0).Hp!=sim.Base(0).MaxHp)
                throw new System.Exception("Visible air threat did not warn before core damage");
            coreAlertButton.EmitSignal(Button.SignalName.Pressed);
            if(lastEvent!=DefenseGuidance.Counter(HomeThreat.Aircraft))throw new System.Exception("Warning click omitted actionable counterplay");
            GD.Print("CORE_ALERT_UI_OK: damage warning, world-label exclusion, camera locate at zoom and result suppression");
        }
        finally{sim=previous;battleOffset=offset;battleZoom=zoom;UpdateCoreAlert();}
    }
}
