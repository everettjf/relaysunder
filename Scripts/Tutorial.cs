using Godot;
using System.Linq;
namespace SignalFront;
public sealed class TutorialProgress
{
    public int Stage {get;private set;}
    public bool Complete=>Stage>=Titles.Length;
    public static readonly string[] Titles={"Select your guards","Move your guards","Build power","Build a refinery","Deliver ore","Build barracks","Recruit infantry","Build a factory","Produce a tank","Secure the relay","Delegate to local AI"};
    public static readonly string[] Instructions={
        "Click a blue guard or press Tab to select your army. Selected units have a ring.",
        "Right-click clear ground a few tiles away. Your order overrides autonomous decisions.",
        "BUILD > Power plant. Place it near your core and wait for construction to finish.",
        "BUILD > Refinery. Place it near your core, clear of ore. Your harvester needs it to unload.",
        "Let the harvester return its cargo. Income rises only when ore is delivered to a refinery.",
        "BUILD > Barracks. Complete it to unlock rifle squads and rocket teams.",
        "RECRUIT > Rifle squad. Wait for it to leave the barracks; queued units cost credits immediately.",
        "BUILD > Vehicle factory. It requires completed barracks and consumes power.",
        "RECRUIT > Battle tank. Keep enough power for full-speed production.",
        "Select rifle squads and right-click the central RELAY. Hold nearby for 8 seconds to gain vision.",
        "Select an armed unit and press Q. Wait for a real local AI decision; inspect its source and reason."
    };
    public void Advance(Simulation sim,bool selected,bool moved,bool delegated)
    {
        if(Complete)return;
        bool done=Stage switch
        {
            0=>selected,1=>moved,2=>sim.Has(0,Kind.PowerPlant),3=>sim.Has(0,Kind.Refinery),4=>sim.Teams[0].Earned>=160,
            5=>sim.Has(0,Kind.Barracks),6=>sim.Units.Count(u=>u.Team==0&&u.Alive&&u.Kind==Kind.Infantry)>2,
            7=>sim.Has(0,Kind.Factory),8=>sim.Units.Any(u=>u.Team==0&&u.Ready&&u.Kind==Kind.Tank),9=>sim.RelayOwner==0,10=>delegated,_=>false
        };
        if(done)Stage++;
    }
}
public partial class Main
{
    private TutorialProgress? tutorial;
    private bool tutorialReleased;
    private System.Collections.Generic.Dictionary<int,Vector2> tutorialStarts=new();
    private void StartTutorial()
    {
        if(models.ItemCount==0){connection.Text=Loc.T("Start Ollama and select a model before training.");return;}
        StartMatch();tutorialStarts=sim.Units.Where(u=>u.Team==0&&u.Kind==Kind.Infantry).ToDictionary(u=>u.Id,u=>u.Position);tutorial=new();tutorialReleased=false;sim.ComputerEnabled=false;
        foreach(var u in sim.Units.Where(u=>u.Team==1&&!u.Building))u.Hp=0;
        foreach(var u in sim.Units.Where(u=>u.Team==0&&u.Armed&&!u.Building))sim.Order(u,"hold",-1,u.Position,"Training: waiting for your command",true);
        sim.RefreshVision();lastEvent=Loc.T("Guided training / no enemy attacks. Main menu exits training. Hover BUILD and RECRUIT buttons for roles, counters and service details.");
    }
    private void UpdateTutorial()
    {
        if(tutorial==null||sim.Finished)return;
        var chosen=sim.Units.Where(u=>selected.Contains(u.Id)&&u.Team==0&&u.Alive&&!u.Building).ToArray();
        bool moved=sim.Units.Any(u=>u.Team==0&&u.Kind==Kind.Infantry&&u.Source=="Player"&&tutorialStarts.TryGetValue(u.Id,out var start)&&u.Position.DistanceTo(start)>1.5f);
        tutorial.Advance(sim,chosen.Length>0,moved,tutorialReleased&&chosen.Any(u=>u.Armed&&(model==RulesOnlyModel?u.LockUntil<=sim.Time:u.Source=="Ollama"&&u.Decisions>0)));
        if(tutorial.Complete){sim.Finished=true;sim.Winner=0;sim.EndReason="Training complete: economy, combat production and AI control.";}
    }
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
