// PhotonArrayTests.cs — 回归验证：推进光子阵列的目标选择与武器行为。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;
/// <summary>回归验证：推进光子阵列的目标选择与武器行为。</summary>
public static class PhotonArrayTests
{
    /// <summary>回归验证：推进光子阵列的目标选择与武器行为；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static void Run(Action<bool,string> check)
    {
        var sim=new Simulation(expandedMap:false){ComputerEnabled=false};sim.Rocks.Clear();sim.MutableUnits.RemoveAll(u=>!u.Building);
        sim.Teams[0].Credits=2000;
        check(sim.BuildRequirement(0,Kind.PhotonArray)!="","photon: requires completed factory");
        sim.Spawn(0,Kind.Factory,new(2,12));sim.Spawn(0,Kind.PowerPlant,new(2,15));
        check(sim.BuildRequirement(0,Kind.PhotonArray)=="","photon: factory unlocks construction");
        var tower=sim.Spawn(0,Kind.PhotonArray,new(8,8));
        sim.Spawn(0,Kind.PowerPlant,new(4,15));
        var target=sim.Spawn(1,Kind.Tank,new(12,8));sim.RefreshVision();
        float hp=target.Hp;
        for(int i=0;i<15;i++)sim.Tick(1f/30);
        check(target.Hp==hp&&tower.PhotonCharge>.4f,"photon: visible charge precedes damage");
        var restored=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(sim.Snapshot())));
        check(Math.Abs(restored.Get(tower.Id)!.PhotonCharge-tower.PhotonCharge)<.001f,"photon: save preserves charging progress");
        tower.DisabledUntil=sim.Time+1;sim.Tick(1f/30);
        check(tower.PhotonCharge==0&&target.Hp==hp,"photon: blackout interrupts charge without damage");
        tower.DisabledUntil=0;tower.Faction=Faction.Veil;
        for(int i=0;i<31;i++)sim.Tick(1f/30);
        check(target.Hp==hp-80&&tower.Cooldown>2.7f&&sim.Shots.Any(s=>s.Photon),"photon: charged beam damages armor and starts recovery");
        var visualBeam=sim.Shots.First(s=>s.Photon);
        tower.Faction=Faction.Bastion;
        check(visualBeam.SourceKind==Kind.PhotonArray&&visualBeam.SourceFaction==Faction.Veil,
            "photon: launch event retains source art after shooter faction changes");
        tower.Cooldown=0;sim.Tick(.4f);target.Position=new(16,8);sim.RefreshVision();sim.Tick(1f/30);
        check(tower.PhotonCharge==0,"photon: out-of-range target cancels charge");
        target.Position=new(12,8);sim.RefreshVision();sim.Tick(.4f);
        foreach(var power in sim.Units.Where(u=>u.Team==0&&u.Kind==Kind.PowerPlant))power.Hp=0;
        sim.Tick(1f/30);
        check(tower.PhotonCharge==0,"photon: insufficient power cancels charge");
        var drone=sim.Spawn(1,Kind.Hornet,new(10,8));
        check(!Combat.CanTarget(tower,drone),"photon: aircraft are a counter, not valid targets");
        var bad=sim.Snapshot();bad.Units.First(u=>u.Id==tower.Id).PhotonCharge=float.NaN;
        bool rejected=false;try{SaveGame.Decode(SaveGame.Encode(bad));}catch{rejected=true;}
        check(rejected,"photon: invalid saved charge rejected");
        var computer=new Simulation(expandedMap:false){ComputerEnabled=false,Time=200};
        computer.MutableUnits.RemoveAll(u=>u.Team==1&&u.Kind!=Kind.Base);
        computer.Teams[1].Credits=1000;
        computer.Spawn(1,Kind.Factory,new(18,12));
        computer.Spawn(1,Kind.Refinery,new(18,15));
        computer.Spawn(1,Kind.Harvester,new(17,15));
        computer.Spawn(1,Kind.Harvester,new(16,15));
        check(computer.PlannedPhotonDefense(1)==Kind.PowerPlant,"photon director: funds power before tower");
        var generator=computer.Spawn(1,Kind.PowerPlant,new(16,12));generator.Construction=5;
        check(computer.PlannedPhotonDefense(1)==null,"photon director: waits for pending power");
        generator.Construction=0;
        computer.Spawn(1,Kind.PowerPlant,new(14,12));
        check(computer.PlannedPhotonDefense(1)==Kind.PhotonArray,"photon director: healthy economy builds defense");
        computer.Teams[1].Credits=769;
        check(computer.PlannedPhotonDefense(1)==null,"photon director: protects operating reserve");
        computer.Teams[1].Credits=1000;
        computer.Spawn(1,Kind.PhotonArray,new(14,15)).Construction=18;
        check(computer.PlannedPhotonDefense(1)==null,"photon director: pending tower prevents duplicates");
    }
}
