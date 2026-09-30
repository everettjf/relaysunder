// VeterancyTests.cs — 验证 revision 24 军衔：击杀计价晋升、老兵与精英的伤害/受伤倍率、精英自修、存档与旧规则隔离。
// 学习顺序：Scripts/Simulation/Veterancy.cs → Scripts/Simulation/DestructionFeedback.cs → 当前测试。
// 使用方式：自检入口以固定模拟步运行，不连接模型。
using Godot;
using System;
using System.Linq;
namespace SignalFront;
internal static class VeterancyTests
{
    private static Simulation World(int revision)
    {
        var s=new Simulation(participants:MatchParticipants.FreeForAll(2,true)){ComputerEnabled=false,ParticipantRulesRevision=revision};
        s.Rocks.Clear();s.Water.Clear();s.MutableUnits.Clear();
        s.Spawn(0,Kind.Base,new(1,1));s.Spawn(1,Kind.Base,new(40,40));return s;
    }
    private static void Step(Simulation s,int ticks){for(int i=0;i<ticks;i++)s.Tick(1f/30);}

    // A tank holding position next to weakened enemy tanks: it fires, kills and should be credited.
    private static Unit Fight(Simulation s,int victims)
    {
        var tank=s.Spawn(0,Kind.Tank,new(10,10));
        for(int i=0;i<victims;i++){var enemy=s.Spawn(1,Kind.Tank,tank.Position+Vector2.FromAngle(i*Mathf.Tau/victims)*2.6f);enemy.Hp=1;enemy.Cooldown=1000;}
        s.RefreshVision();s.Order(tank,"hold",-1,tank.Position,"Test hold",true);
        Step(s,600);
        return tank;
    }

    internal static void Run(Action<bool,string> check)
    {
        float cost=Content.Get(Kind.Tank).Cost;
        var s=World(24);var veteran=Fight(s,2);
        check(veteran.Experience>=2*cost-.01f&&s.Rank(veteran)==1,$"veterancy: two tank kills make a tank veteran (experience {veteran.Experience}, rank {s.Rank(veteran)})");
        s=World(24);var elite=Fight(s,4);
        check(s.Rank(elite)==2,$"veterancy: four tank kills make a tank elite (experience {elite.Experience})");
        var old=World(23);var rookie=Fight(old,2);
        check(rookie.Experience==0&&old.Rank(rookie)==0,"veterancy: revision 23 grants no experience");

        // Armor: identical hits land 10% and 20% lighter on veteran and elite units.
        s=World(24);
        var plain=s.Spawn(0,Kind.Tank,new(10,10));var vet=s.Spawn(0,Kind.Tank,new(12,10));var eli=s.Spawn(0,Kind.Tank,new(14,10));
        vet.Experience=cost*Simulation.VeteranRatio;eli.Experience=cost*Simulation.EliteRatio;
        float full=plain.Hp;
        s.ApplyDamage(plain,50,1);s.ApplyDamage(vet,50,1);s.ApplyDamage(eli,50,1);
        check(Math.Abs(full-plain.Hp-50)<.01f&&Math.Abs(full-vet.Hp-45)<.01f&&Math.Abs(full-eli.Hp-40)<.01f,"veterancy: veteran and elite take 10% and 20% less damage");
        float hurt=eli.Hp,hurtVet=vet.Hp;
        Step(s,60);
        check(eli.Hp>hurt&&Math.Abs(vet.Hp-hurtVet)<.01f,"veterancy: only elite units repair themselves");
        ulong hash=s.WorldHash();
        var restored=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(s.Snapshot())));
        check(restored.Get(eli.Id)!.Experience==eli.Experience&&restored.WorldHash()==hash,"veterancy: experience survives save and load and the world hash");
        old=World(23);var legacy=old.Spawn(0,Kind.Tank,new(10,10));hash=old.WorldHash();legacy.Experience=999;
        check(old.WorldHash()==hash&&old.Rank(legacy)==0,"veterancy: old hashes and ranks ignore the experience field");
    }
}
