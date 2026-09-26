// UnitPresenceTests.cs — 回归验证单位战场表现的正常路径与边界条件。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：AuditMatch、Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;
/// <summary>回归验证单位战场表现的正常路径与边界条件。</summary>
public static class UnitPresenceTests
{
    public static void AuditMatch(SceneTree tree)
    {
        var config=new MatchParticipants(MatchParticipants.FreeForAll(6,false).Players.Select(p=>p with{RuleSet=(RuleSet)(p.Id%4)}));
        var world=new Simulation(participants:config);
        for(int tick=0;tick<42000&&!world.Finished;tick++)
        {
            world.TickHybridAi();world.Tick(1f/30);
            if(tick%3000==0)
            {
                GD.Print($"TRAFFIC_MATCH tick={tick} relay={world.RelayOwner} "+string.Join(" / ",Enumerable.Range(0,6).Select(owner=>$"{owner}:hp={world.Base(owner).Hp:F0},cash={world.Teams[owner].Credits:F0},units={world.Units.Count(u=>u.Ready&&u.Team==owner&&!u.Building)}")));
                System.IO.Directory.CreateDirectory(".build-cache");
                System.IO.File.WriteAllText(".build-cache/traffic-world.json",SaveGame.Encode(world.Snapshot()));
            }
        }
        GD.Print($"TRAFFIC_MATCH_RESULT finished={world.Finished} time={world.Time} winner={world.Winner}");tree.Quit(world.Finished?0:1);
    }
    /// <summary>回归验证单位战场表现的正常路径与边界条件；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static void Run(Action<bool,string> check)
    {
        Simulation Open()
        {
            var world=new Simulation(0,Faction.Bastion,Faction.Veil){ComputerEnabled=false};
            world.Rocks.Clear();world.MutableUnits.RemoveAll(u=>!u.Building);
            Array.Clear(world.Elevation);Array.Clear(world.RampCell);return world;
        }
        void Hold(Simulation world,Unit unit){world.Order(unit,"hold",-1,unit.Position,"Presence check",true);unit.Cooldown=1000;}
        void Step(Simulation world,int ticks){for(int i=0;i<ticks;i++)world.Tick(1f/30);}
        var crowd=Open();var center=new Vector2(crowd.Width/2,crowd.Height/2);
        var tanks=Enumerable.Range(0,6).Select(_=>crowd.Spawn(0,Kind.Tank,center)).ToArray();
        foreach(var tank in tanks)Hold(crowd,tank);
        Step(crowd,90);
        float nearest=tanks.SelectMany((a,i)=>tanks.Skip(i+1).Select(b=>a.Position.DistanceTo(b.Position))).Min();
        check(nearest>1.65f,"tank bodies separate from coincident spawns: "+nearest);
        check(tanks.All(u=>u.Action=="hold"&&float.IsPositiveInfinity(u.LockUntil)),"body separation preserves held orders");
        var construction=Open();
        var pushed=construction.Spawn(0,Kind.Tank,center+new Vector2(.4f,0));
        var pusher=construction.Spawn(0,Kind.Tank,center+new Vector2(-.3f,0));
        Hold(construction,pushed);Hold(construction,pusher);Step(construction,1);
        check(pushed.Position.X>center.X+.5f,"crowding uses free cells before construction");
        var blocker=construction.Spawn(0,Kind.PowerPlant,center+Vector2.Right);
        pushed.Position=center+new Vector2(.4f,0);pusher.Position=center+new Vector2(-.3f,0);
        Step(construction,1);
        check(Simulation.Cell(pushed.Position)!=Simulation.Cell(blocker.Position),"crowding respects a building added since its previous phase");
        blocker.Hp=0;pushed.Position=center+new Vector2(.4f,0);pusher.Position=center+new Vector2(-.3f,0);
        Step(construction,1);
        check(pushed.Position.X>center.X+.5f,"crowding releases a demolished building cell in the next phase");
        var traffic=Open();var left=traffic.Spawn(0,Kind.Tank,center+Vector2.Left*6);var right=traffic.Spawn(0,Kind.Tank,center+Vector2.Right*6);
        traffic.Order(left,"move",-1,center+Vector2.Right*6,"Crossing",true);traffic.Order(right,"move",-1,center+Vector2.Left*6,"Crossing",true);
        float gap=20;for(int i=0;i<900;i++){traffic.Tick(1f/30);gap=Math.Min(gap,left.Position.DistanceTo(right.Position));}
        check(gap>1.65f,"opposing tanks never drive through each other: "+gap);
        check(left.Position.X>center.X+5&&right.Position.X<center.X-5,"opposing tanks pass and finish their routes: "+left.Position+" / "+right.Position+" next="+left.Path.FirstOrDefault()+" / "+right.Path.FirstOrDefault());
        var formation=Open();var group=Enumerable.Range(0,20).Select(i=>formation.Spawn(0,Kind.Tank,center+new Vector2(-10+i%5*2,-10+i/5*2))).ToArray();
        var slots=formation.FormationSlots(group,center);
        check(slots.Count==group.Length&&slots.Values.SelectMany((a,i)=>slots.Values.Skip(i+1).Select(b=>a.DistanceTo(b))).Min()>=1.75f,"tank formation allocates destinations wider than vehicle bodies");
        var old=crowd.Snapshot();old.VehicleFootprints=false;old.PrismTechnology=false;
        check(!Simulation.Restore(SaveGame.Decode(SaveGame.Encode(old))).VehicleFootprints,"old replay retains legacy spacing");
        var tech=Open();tech.Teams[0].Credits=5000;
        var factory=tech.Spawn(0,Kind.Factory,center);
        check(!tech.Enqueue(0,Kind.PrismTank,factory.Id,out _),"prism tank requires completed photon technology");
        tech.Spawn(0,Kind.PhotonArray,center+Vector2.Left*4);
        check(tech.Enqueue(0,Kind.PrismTank,factory.Id,out _)&&factory.Queue.Single().Kind==Kind.PrismTank&&tech.Teams[0].Credits==4350,"Bastion queues a paid prism tank");
        var rivalFactory=tech.Spawn(1,Kind.Factory,center+Vector2.Right*4);tech.Spawn(1,Kind.PhotonArray,center+Vector2.Right*7);tech.Teams[1].Credits=5000;
        check(!tech.Enqueue(1,Kind.PrismTank,rivalFactory.Id,out _)&&!FactionRoster.Get(Faction.Resonance,Kind.PrismTank).Available,"prism tank remains exclusive to Bastion");
        var combat=Open();var prism=combat.Spawn(0,Kind.PrismTank,center+Vector2.Left*3);Hold(combat,prism);prism.Cooldown=0;
        var enemies=new[]{new Vector2(1,0),new Vector2(1,2),new Vector2(1,-2),new Vector2(3.2f,0)}.Select(p=>combat.Spawn(1,Kind.Tank,center+p)).ToArray();
        foreach(var enemy in enemies)Hold(combat,enemy);combat.RefreshVision();
        Step(combat,18);check(enemies.All(u=>u.Hp==u.MaxHp)&&prism.PhotonCharge>0,"prism visibly charges before damaging targets");
        var restored=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(combat.Snapshot())));
        Step(combat,15);Step(restored,15);
        check(enemies.Count(u=>u.Hp<u.MaxHp)==3,"prism hits one primary and at most two nearby enemies");
        check(combat.WorldHash()==restored.WorldHash(),"prism charge and branching volley survive save/restore deterministically");
        var cancelled=Open();var charging=cancelled.Spawn(0,Kind.PrismTank,center);Hold(cancelled,charging);charging.Cooldown=0;
        var vanishing=cancelled.Spawn(1,Kind.Tank,center+Vector2.Right*4);Hold(cancelled,vanishing);cancelled.RefreshVision();
        Step(cancelled,12);float charge=charging.PhotonCharge;vanishing.Position+=Vector2.Right*12;cancelled.RefreshVision();Step(cancelled,1);
        check(charge>0&&charging.PhotonCharge==0&&charging.PrismTarget==-1,"prism cancels stored charge when its target leaves range");
        var rally=Open();var parked=rally.Spawn(0,Kind.Tank,center);Hold(rally,parked);
        var arriving=rally.Spawn(0,Kind.Tank,center+Vector2.Left*4);rally.Order(arriving,"move",-1,center,"Shared rally");arriving.Source="Rally";
        Step(rally,300);check(arriving.Path.Count==0&&arriving.Position.DistanceTo(parked.Position)>1.65f,"shared rally finishes beside a parked vehicle without overlap");
        check(SoundSynthesis.ShotCue(new Shot(center,center+Vector2.One,false,0,SourceKind:Kind.PrismTank))=="photon","prism tank uses energy weapon audio");
        GD.Print("UNIT_PRESENCE_RULES_OK");
    }
}
