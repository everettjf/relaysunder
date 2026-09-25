// TutorialProgress.cs — 维护入门教学的初始化、目标判定和阶段转换。
// 学习顺序：Scripts/Application/Battle/BattleSession.cs → Commands/BattleCommand.cs → 当前文件。
// 使用方式：通过会话连接命令、查询或训练流程；保持编排与 Godot 控件、具体传输实现分离。
// 阅读入口：Initialize、Update、Advance。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System.Linq;
namespace SignalFront;
/// <summary>维护入门教学的初始化、目标判定和阶段转换。</summary>
public sealed class TutorialProgress
{
    private System.Collections.Generic.Dictionary<int,Vector2> starts=new();
    public void Initialize(Simulation world)
    {
        starts=world.Units.Where(u=>u.Team==0&&u.Kind==Kind.Infantry).ToDictionary(u=>u.Id,u=>u.Position);
        world.ComputerEnabled=false;
        foreach(var unit in world.Units.Where(u=>u.Team==1&&!u.Building))unit.Hp=0;
        foreach(var unit in world.Units.Where(u=>u.Team==0&&u.Armed&&!u.Building))
            world.Order(unit,"hold",-1,unit.Position,"Training: waiting for your command",true);
        world.RefreshVision();
    }
    public void Update(Simulation world,System.Collections.Generic.IReadOnlySet<int> selection,bool released,bool rulesOnly)
    {
        if(world.Finished)return;
        var chosen=world.Units.Where(u=>selection.Contains(u.Id)&&u.Team==0&&u.Alive&&!u.Building).ToArray();
        bool moved=world.Units.Any(u=>u.Team==0&&u.Kind==Kind.Infantry&&u.Source=="Player"&&starts.TryGetValue(u.Id,out var start)&&u.Position.DistanceTo(start)>1.5f);
        Advance(world,chosen.Length>0,moved,released&&chosen.Any(u=>u.Armed&&(rulesOnly?u.LockUntil<=world.Time:u.Source=="Ollama"&&u.Decisions>0)));
        if(Complete){world.Finished=true;world.Winner=0;world.EndReason="Training complete: economy, combat production and AI control.";}
    }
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
