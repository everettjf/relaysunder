using Godot;
using System;
namespace SignalFront;
public partial class Main
{
    private Label debriefReason=null!,debriefStats=null!;
    private Button debriefSkirmish=null!,debriefReplay=null!,debriefMenu=null!;
    private ColorRect debriefShade=null!;
    private void SetupDebrief()
    {
        debriefShade=new ColorRect{Color=new Color(0,0,0,.55f),Size=ScreenSize,Visible=false,MouseFilter=Control.MouseFilterEnum.Stop};ui.AddChild(debriefShade);
        result=Panel(ui,new(260,225),new(680,330),ink);result.Visible=false;
        LabelAt(result,"AFTER ACTION REPORT",new(36,24),new(608,20),11,muted);
        outcome=LabelAt(result,"",new(36,53),new(608,44),32);
        debriefReason=LabelAt(result,"",new(36,107),new(608,56),14,muted);
        debriefStats=LabelAt(result,"",new(36,180),new(608,44),13);
        debriefSkirmish=ButtonAt(result,"Start skirmish  →",new(36,244),new(608,40),StartSkirmishAfterTraining);
        debriefSkirmish.Visible=false;
        debriefReplay=ButtonAt(result,"Play again",new(36,254),new(292,40),()=>{if(navalTraining)StartNavalTraining();else if(tutorial!=null)StartTutorial();else if(drillMode)StartSiegeDrill();else StartMatch();});
        debriefMenu=ButtonAt(result,"Main menu",new(352,254),new(292,40),ShowMenu);
    }
    private void UpdateDebrief()
    {
        bool training=tutorial!=null||navalTraining||drillMode;
        bool graduate=training&&sim.Winner==0;
        outcome.Text=graduate?"TRAINING COMPLETE":sim.Winner==0?"VICTORY":sim.Winner==1?"DEFEAT":"DRAW";
        outcome.Modulate=sim.Winner==1?red:cyan;
        debriefReason.Text=sim.EndReason;
        debriefStats.Text=$"TIME  {(int)sim.Time/60:00}:{(int)sim.Time%60:00}     /     UNITS BUILT  {sim.Teams[0].Produced}\nCREDITS EARNED  ${sim.Teams[0].Earned:0}     /     MODEL ORDERS  {sim.Applied}";
        debriefSkirmish.Visible=graduate;
        debriefSkirmish.Text=$"Start skirmish / {Maps.All[sim.MapIndex].Name}  →";
        result.Size=new(680,graduate?380:330);
        debriefReplay.Position=new(36,graduate?304:254);debriefMenu.Position=new(352,graduate?304:254);
        debriefShade.MoveToFront();result.MoveToFront();
        ApplyResponsiveLayout();
    }
    private void StartSkirmishAfterTraining()
    {
        mapChoice.Select(sim.MapIndex);
        for(int i=0;i<models.ItemCount;i++)
            if(models.GetItemText(i)==model){models.Select(i);StartMatch();return;}
        models.AddItem(model);models.Select(models.ItemCount-1);StartMatch();
    }
}
