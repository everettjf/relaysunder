using Godot;

namespace SignalFront;
public partial class Main
{
    private void AuditCoreAlertUi()
    {
        var previous=sim;var offset=camera.Offset;float zoom=camera.Zoom;
        try
        {
            sim=new Simulation{ComputerEnabled=false};UpdateCoreAlert();
            sim.Time=2;sim.Base(0).Hp-=20;UpdateCoreAlert();
            if(!coreAlertButton.Visible||!TopHudContains(coreAlertButton.GetGlobalRect().GetCenter()))throw new System.Exception("Core alert missing or not isolated from world labels");
            camera.Zoom=1.7f;camera.Offset=new(150,-90);coreAlertButton.EmitSignal(Button.SignalName.Pressed);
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
        finally{sim=previous;camera.Offset=offset;camera.Zoom=zoom;UpdateCoreAlert();}
    }
}
