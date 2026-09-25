// SiegeTrainingScenario.cs — 构造攻城演练世界并维护演练进度。
// 学习顺序：Scripts/Application/Battle/BattleSession.cs → Commands/BattleCommand.cs → 当前文件。
// 使用方式：通过会话连接命令、查询或训练流程；保持编排与 Godot 控件、具体传输实现分离。
// 阅读入口：SiegeTrainingScenario、Advance。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System.Linq;
namespace SignalFront;

/// <summary>构造攻城演练世界并维护演练进度。</summary>
internal sealed class SiegeTrainingScenario
{
    public Simulation World { get; }
    public int TankId { get; }
    public int BatteryId { get; }
    public SiegeTrainingScenario(Faction player,Faction enemy)
    {
        World=new Simulation(0,player,enemy,expandedMap:false){ComputerEnabled=false};
        foreach(var unit in World.Units.Where(u=>!u.Building))unit.Hp=0;
        var tank=World.Spawn(0,Kind.Tank,new(7,9));var battery=World.Spawn(1,Kind.Artillery,new(11,9));
        World.Order(tank,"hold",-1,tank.Position,"Drill: dodge the marked impact",true);
        World.Order(battery,"hold",-1,battery.Position,"Training battery",true);
        TankId=tank.Id;BatteryId=battery.Id;World.RefreshVision();
    }
    public void Advance()
    {
        if(World.Finished)return;
        if(World.Get(TankId)==null||World.Get(BatteryId)==null)
        {
            World.Finished=true;World.Winner=World.Get(TankId)!=null?0:1;
            World.EndReason=World.Winner==0?"Drill complete: battery destroyed":"Drill failed: tank lost. Try closing the distance.";
        }
    }
}
