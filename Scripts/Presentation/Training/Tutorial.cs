using Godot;
using System.Linq;
namespace SignalFront;
public partial class Main
{
    private TutorialProgress? tutorial;
    private bool tutorialReleased;
    private void StartTutorial()
    {
        if(models.ItemCount==0){connection.Text=Loc.T("Start Ollama and select a model before training.");return;}
        StartMatch();tutorial=new();tutorialReleased=false;tutorial.Initialize(sim);
        lastEvent=Loc.T("Guided training / no enemy attacks. Main menu exits training. Hover BUILD and RECRUIT buttons for roles, counters and service details.");
    }
    private void UpdateTutorial()=>tutorial?.Update(sim,selected,tutorialReleased,model==RulesOnlyModel);
    private void UpdateTutorialUI()
    {
        if(!running||tutorial==null||tutorial.Complete)return;
        hud.Text=Loc.F("TRAINING {0}/11 / {1}\nCREDITS ${2} / POWER {3}/{4}",tutorial.Stage+1,Loc.T(TutorialProgress.Titles[tutorial.Stage]),(int)sim.Teams[0].Credits,sim.Demand(0),sim.Supply(0));
        economyHint.Text=Loc.T(TutorialProgress.Titles[tutorial.Stage]);
        feed.Text=Loc.T(TutorialProgress.Instructions[tutorial.Stage]);
        if(tutorial.Stage==8)feed.Text=Loc.F("RECRUIT > {0}. Keep enough power for full-speed production.",Factions.UnitName(Kind.Tank,sim.Teams[0].Faction));
        if(tutorial.Stage==10&&model==RulesOnlyModel)feed.Text=Loc.T("Select an armed unit and press Q to release manual control. Local rules handle emergencies; issue movement and attack orders yourself in rules-only mode.");
    }
}
