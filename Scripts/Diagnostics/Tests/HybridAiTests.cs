// HybridAiTests.cs — 回归验证：在外部指挥之间运行本地反应，并释放过期模型待命。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
using Godot;
using System.Linq;
namespace SignalFront;
/// <summary>回归验证：在外部指挥之间运行本地反应，并释放过期模型待命。</summary>
public static class HybridAiTests
{
    /// <summary>回归验证：在外部指挥之间运行本地反应，并释放过期模型待命；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static void Run(Action<bool,string> check)
    {
        var coverage=new Simulation(expandedMap:false){ComputerEnabled=false};
        coverage.MutableUnits.Clear();coverage.Rocks.Clear();
        var observer=coverage.Spawn(0,Kind.Tank,new(16,10));
        coverage.Spawn(0,Kind.Tank,new(17,10));
        var firstThreat=coverage.Spawn(1,Kind.Tank,new(18,10));
        var secondThreat=coverage.Spawn(1,Kind.Tank,new(18,11));
        coverage.RefreshVision();
        check(BattleObservation.IncomingThreats(coverage,observer)==2&&BattleObservation.TargetsInRange(coverage,observer)==2&&
            BattleObservation.HasIncomingThreat(coverage,observer)&&BattleObservation.HasTargetInRange(coverage,observer),
            "existence queries detect coverage without reducing full observation counts");
        firstThreat.Hp=0;
        check(BattleObservation.HasIncomingThreat(coverage,observer)&&BattleObservation.HasTargetInRange(coverage,observer),
            "existence queries skip dead first contact and continue to the next valid hostile");
        secondThreat.Hp=0;
        check(!BattleObservation.HasIncomingThreat(coverage,observer)&&!BattleObservation.HasTargetInRange(coverage,observer),
            "existence queries exclude allies and removed threats without stale cached coverage");
        secondThreat.Hp=secondThreat.MaxHp;Array.Clear(coverage.Visible);
        check(!BattleObservation.HasIncomingThreat(coverage,observer)&&!BattleObservation.HasTargetInRange(coverage,observer),
            "existence queries honor lost visibility even when hostile units remain alive");
        var original=System.Text.Json.Nodes.JsonNode.Parse("[{\"id\":1,\"role\":\"Tank\",\"team\":0,\"speed\":2.5,\"hp\":20,\"maxHp\":100},{\"id\":2,\"role\":\"Tank\",\"team\":0,\"speed\":2.6,\"hp\":80,\"maxHp\":100}]")!;
        var factored=TacticsRequestBuilder.ShareRequestedFacts(original);
        var restoredFacts=factored["units"]!.DeepClone().AsArray();
        foreach(var unit in restoredFacts)foreach(var pair in factored["shared"]!.AsObject())unit![pair.Key]=pair.Value?.DeepClone();
        check(System.Text.Json.Nodes.JsonNode.DeepEquals(original,restoredFacts),"shared facts: exact reconstruction preserves mixed attributes and independent health");
        check(factored["shared"]!["speed"]==null&&factored["shared"]!["hp"]==null&&factored["shared"]!["role"]!.GetValue<string>()=="Tank","shared facts: only identical static attributes are shared");
        var supportReview=new Simulation(expandedMap:false){ComputerEnabled=false,Time=220};supportReview.MutableUnits.RemoveAll(u=>!u.Building);
        var rover=supportReview.Spawn(0,Kind.Medic,new(6,8));
        var aircraft=supportReview.Spawn(0,Kind.Hornet,new(7,8));
        supportReview.BeginAiRequest(rover);supportReview.Apply(rover.Id,rover.Revision,"hold",-1,"standby",true);
        aircraft.Hp=aircraft.MaxHp*.5f;
        check(supportReview.AiReviewReason(rover)=="","repair review: damaged aircraft cannot create an unserviceable patient request");
        var patient=supportReview.Spawn(0,Kind.Tank,new(7,9));patient.Hp=patient.MaxHp*.5f;
        check(supportReview.AiReviewReason(rover)=="Repair needs changed","repair review: damaged ground ally still requests reassessment");
        int standbyRevision=rover.Revision;supportReview.TickHybridAi();
        check(rover.Action=="repair"&&rover.Target==patient.Id&&!supportReview.Apply(rover.Id,standbyRevision,"hold",-1,"late standby",true),"repair review: local response targets serviceable ally and rejects stale standby");
        var rallySim=new Simulation(expandedMap:false){ComputerEnabled=false,Time=220};rallySim.Rocks.Clear();
        var raider=rallySim.Spawn(0,Kind.Hornet,new(4,8));
        rallySim.Order(raider,"move",-1,new Vector2(5,8),"Factory rally point");raider.Source="Rally";
        int rallyRevision=raider.Revision;rallySim.TickHybridAi();
        check(raider.Source=="Rally"&&raider.Revision==rallyRevision,"hybrid: unfinished rally is not interrupted by raid mission");
        for(int i=0;i<60;i++){rallySim.TickHybridAi();rallySim.Tick(1f/30);}
        check(raider.Source=="Rules"&&raider.Action=="advance"&&raider.Position.X>5,"hybrid: actual rally arrival continues into raid flight");
        rallySim.Order(raider,"move",-1,raider.Position,"Model destination");rallySim.TickHybridAi();
        check(raider.Source=="Ollama"&&raider.Action=="move","hybrid: completed model move is not mistaken for factory rally");
        rallySim.Order(raider,"move",-1,raider.Position,"Player destination",true);raider.Source="Rally";
        rallySim.TickHybridAi();
        check(raider.Action=="move"&&float.IsPositiveInfinity(raider.LockUntil),"hybrid: manual lock wins even with rally source");
        var blackout=new Simulation(expandedMap:false){ComputerEnabled=false,Time=220};blackout.Rocks.Clear();blackout.MutableUnits.RemoveAll(u=>!u.Building);
        var scout=blackout.Spawn(0,Kind.Wisp,new(16,10));scout.Hp=14;
        var defense=blackout.Spawn(1,Kind.Sentinel,new(19,10));defense.DisabledUntil=230;
        blackout.RefreshVision();blackout.TickHybridAi();
        check(BattleObservation.IncomingThreats(blackout,scout)==0&&!BattleObservation.HasIncomingThreat(blackout,scout)&&scout.Action=="hold","hybrid: disabled anti-air does not trigger emergency retreat");
        blackout.Tick(1f/30);
        check(scout.Hp==14,"hybrid: disabled threat sensing matches actual cease-fire");
        blackout.Time=230;blackout.TickHybridAi();
        check(BattleObservation.IncomingThreats(blackout,scout)==1&&BattleObservation.HasIncomingThreat(blackout,scout)&&scout.Action=="retreat","hybrid: defense reactivation restores threat and retreat");
        var sim=new Simulation(expandedMap:false){ComputerEnabled=false,Time=220};sim.Rocks.Clear();sim.MutableUnits.RemoveAll(u=>!u.Building);
        var drone=sim.Spawn(0,Kind.Hornet,new(4,8));sim.RefreshVision();
        int old=drone.Revision;sim.TickHybridAi();
        check(drone.Action=="advance"&&drone.Source=="Rules","hybrid: idle raider continues mission without model");
        check(!sim.Apply(drone.Id,old,"hold",-1,"late",true),"hybrid: old model reply cannot undo rule order");
        int revision=drone.Revision;sim.TickHybridAi();
        check(drone.Revision==revision,"hybrid: ongoing mission does not churn revisions");
        Vector2 start=drone.Position;for(int i=0;i<30;i++){sim.TickHybridAi();sim.Tick(1f/30);}
        check(drone.Position.DistanceTo(start)>.5f,"hybrid: raid order produces actual flight");
        sim.Order(drone,"hold",-1,drone.Position,"manual",true);sim.TickHybridAi();
        check(drone.Action=="hold"&&drone.Source=="Player","hybrid: player hold overrides standing raid");
        drone.LockUntil=0;drone.Position=new(16,10);drone.Hp=14;
        sim.Spawn(1,Kind.Sentinel,new(19,10));sim.RefreshVision();sim.TickHybridAi();
        check(drone.Action=="retreat"&&drone.Source=="Rules","hybrid: threatened tactical drone retreats immediately");
        check(!sim.Apply(drone.Id,drone.Revision,"advance",-1,"new raid",true,out var rejection)&&rejection=="Emergency retreat in progress","hybrid: even fresh model attack cannot interrupt rule retreat");
        check(sim.AiReviewReason(drone)=="","hybrid: retreating unit does not waste model queue slots");
        check(!sim.Apply(drone.Id,drone.Revision,"retreat",-1,"repeat",true)&&drone.Source=="Rules","hybrid: duplicate model retreat cannot clear local protection");
        var restored=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(sim.Snapshot())));
        var savedDrone=restored.Get(drone.Id)!;
        check(Simulation.RuleRetreatInProgress(savedDrone)&&restored.AiReviewReason(savedDrone)=="","hybrid: save/load preserves retreat protection");
        drone.Position=drone.Goal;drone.Path.Clear();sim.RefreshVision();
        check(sim.AiReviewReason(drone)!=""&&sim.Apply(drone.Id,drone.Revision,"hold",-1,"reassess",true),"hybrid: reaching safety returns unit to model review");
        drone.Position=new(16,10);sim.RefreshVision();sim.TickHybridAi();
        var basic=sim.Spawn(0,Kind.Wisp,new(16,10));basic.Hp=14;basic.AiLevel=0;sim.RefreshVision();sim.TickHybridAi();
        check(basic.Action!="retreat","hybrid: basic AI does not gain tactical retreat");
        var safe=sim.Spawn(0,Kind.Wisp,new(3,3));safe.Hp=14;sim.RefreshVision();sim.TickHybridAi();
        check(safe.Action!="retreat","hybrid: low health alone does not trigger emergency retreat");
        sim.Order(drone,"hold",-1,drone.Position,"manual",true);sim.TickHybridAi();
        check(drone.Action=="hold","hybrid: explicit player order also overrides emergency rule");
        sim.Time=60;var opening=sim.Spawn(0,Kind.Hornet,new(4,8));sim.RefreshVision();sim.TickHybridAi();
        check(opening.Action=="hold","hybrid: no raid during opening phase");
        var cautious=sim.Spawn(0,Kind.Wisp,new(16,10));cautious.Hp=cautious.MaxHp*.4f;cautious.RetreatPolicy=RetreatPolicy.Cautious;
        var aggressive=sim.Spawn(0,Kind.Wisp,new(16,10));aggressive.Hp=aggressive.MaxHp*.2f;aggressive.RetreatPolicy=RetreatPolicy.Aggressive;
        sim.RefreshVision();sim.TickHybridAi();
        check(cautious.Action=="retreat"&&aggressive.Action!="retreat","hybrid: independent policies change retreat threshold");
        var policies=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(sim.Snapshot())));
        check(policies.Get(cautious.Id)!.RetreatPolicy==RetreatPolicy.Cautious&&policies.Get(aggressive.Id)!.RetreatThreshold==.15f,"hybrid: per-unit retreat policy survives save/load");
        var policyReview=sim.Spawn(0,Kind.Wisp,new(3,3));sim.RefreshVision();sim.BeginAiRequest(policyReview);
        sim.Apply(policyReview.Id,policyReview.Revision,"hold",-1,"observing",true);
        check(sim.AiReviewReason(policyReview)=="","hybrid: stable policy does not trigger extra inference");
        sim.BeginAiRequest(policyReview);int requestedRevision=policyReview.Revision;
        policyReview.RetreatPolicy=RetreatPolicy.Cautious;policyReview.Revision++;
        check(!sim.Apply(policyReview.Id,requestedRevision,"scout",30000,"old policy",true)&&sim.AiReviewReason(policyReview)=="Retreat policy changed","hybrid: policy change rejects old reply and requests immediate review");
        var invalid=sim.Snapshot();invalid.Units.Single(u=>u.Id==cautious.Id).RetreatPolicy=(RetreatPolicy)99;
        bool rejected=false;try{SaveGame.Decode(SaveGame.Encode(invalid));}catch(System.IO.InvalidDataException){rejected=true;}
        check(rejected,"hybrid: invalid saved retreat policy rejected");
        var validity=new Simulation(expandedMap:false){ComputerEnabled=false};var a=validity.Spawn(0,Kind.Wisp,new(5,5));var b=validity.Spawn(0,Kind.Wisp,new(6,5));
        var batch=new System.Collections.Generic.Dictionary<int,int>{{a.Id,a.Revision},{b.Id,b.Revision}};
        check(!AiRequestValidity.AllObsolete(validity,batch),"AI cancellation: live batch is retained");
        validity.Order(a,"hold",-1,a.Position,"player",true);
        check(!AiRequestValidity.AllObsolete(validity,batch),"AI cancellation: one useful unit preserves entire request");
        b.Hp=0;
        check(AiRequestValidity.AllObsolete(validity,batch),"AI cancellation: manual override plus destroyed unit makes batch obsolete");
        check(!AiRequestValidity.AllObsolete(validity,new System.Collections.Generic.Dictionary<int,int>()),"AI cancellation: empty tracking is not a cancellation signal");
    }
}
