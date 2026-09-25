// MatchParticipantsTests.cs — 回归验证：定义席位、联盟、出生点与控制器身份及其关系。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
using System.Linq;

namespace SignalFront;
/// <summary>回归验证：定义席位、联盟、出生点与控制器身份及其关系。</summary>
public static class MatchParticipantsTests
{
    /// <summary>回归验证：定义席位、联盟、出生点与控制器身份及其关系；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static void Run(Action<bool,string> check)
    {
        bool Rejects(Action action){try{action();return false;}catch(ArgumentException){return true;}}
        for(int opponents=1;opponents<=5;opponents++)
        {
            var config=MatchParticipants.OneAgainstComputers(opponents);
            check(config.Players.Count==opponents+1&&config.Players.Skip(1).All(p=>config.AreHostile(0,p.Id)&&config.AreAllied(1,p.Id)),
                $"1v{opponents} separates the human from one allied computer coalition");
        }
        var ffa=MatchParticipants.FreeForAll(6,false);
        check(ffa.Players.All(a=>ffa.Players.All(b=>ffa.AreHostile(a.Id,b.Id)==(a.Id!=b.Id))),"six-way FFA has no implicit computer alliance");
        check(ffa.Players.All(p=>p.Controller==ParticipantController.Computer),"zero-human computer spectator configuration");
        check(!ffa.AreHostile(-1,0)&&!ffa.AreAllied(0,6)&&!ffa.SharesVision(-1,-1),"invalid owners never gain relationship or vision rights");
        check(Rejects(()=>MatchParticipants.FreeForAll(7))&&Rejects(()=>MatchParticipants.OneAgainstComputers(0)),"participant presets enforce two to six seats");
        var source=MatchParticipants.OneAgainstComputers(2).Players.ToArray();
        var shared=new MatchParticipants(source,true);
        source[0]=source[0] with { AllianceId=1 };
        check(shared.AreHostile(0,1),"match configuration is isolated from caller array mutations");
        check(shared.SharesVision(1,2)&&!shared.SharesVision(0,2)&&!MatchParticipants.OneAgainstComputers(2).SharesVision(1,2),"allied vision requires an explicit match option");
        check(Rejects(()=>new MatchParticipants(source)),"all-allied matches are rejected");
        var valid=ffa.Players.ToArray();
        check(Rejects(()=>new MatchParticipants(valid.Select(p=>p with {Id=0}))),"duplicate owner IDs are rejected");
        check(Rejects(()=>new MatchParticipants(valid.Select(p=>p with {SpawnSlot=0})))&&Rejects(()=>new MatchParticipants(valid.Select(p=>p with {ColorSlot=0}))),"duplicate starts and colours are rejected");
        check(Rejects(()=>new MatchParticipants(valid.Select(p=>p with {Controller=ParticipantController.LocalHuman}))),"unsupported multiple local humans are rejected");
        var lateHuman=new MatchParticipants(new[]{
            new ParticipantConfig(0,0,ParticipantController.Computer,Faction.Bastion,0,0,OpponentDifficulty.Brutal),
            new ParticipantConfig(1,1,ParticipantController.LocalHuman,Faction.Veil,1,1)});
        var lateHumanWorld=new Simulation(participants:lateHuman);
        check(lateHumanWorld.LocalHumanOwner==1&&lateHumanWorld.DifficultyFor(0)==OpponentDifficulty.Brutal&&
            Difficulties.Get(OpponentDifficulty.Brutal).DirectorInterval<Difficulties.Get(OpponentDifficulty.Veteran).DirectorInterval,
            "second-seat human and brutal rule controller retain independent owners and pressure");
        var lateHumanRestore=Simulation.Restore(SaveGame.Decode(SaveGame.Encode(lateHumanWorld.Snapshot())));
        check(lateHumanRestore.LocalHumanOwner==1&&lateHumanRestore.DifficultyFor(0)==OpponentDifficulty.Brutal,
            "late human seat and brutal rule difficulty survive a save roundtrip");
        check(Rejects(()=>new MatchParticipants(valid.Select(p=>p with {Difficulty=(OpponentDifficulty)99}))),"invalid difficulty cannot enter match configuration");
        var three=new ParticipantLifecycle(MatchParticipants.FreeForAll(3,false));
        check(three.CanRunComputer(0)&&three.CanRunComputer(1)&&three.CanRunComputer(2)&&!three.CanIssueLocal(0),"all three AI owners can act independently without local input rights");
        three.EliminateBatch(new[]{1});
        check(three.Outcome==MatchOutcome.Ongoing&&!three.CanRunComputer(1)&&three.CanRunComputer(2),"one eliminated computer does not finish three-way FFA");
        check(Rejects(()=>three.EliminateBatch(new[]{0,9}))&&three.IsActive(0),"invalid elimination batch is atomic");
        three.EliminateBatch(new[]{0,2});
        check(three.Outcome==MatchOutcome.Draw&&three.WinningAlliance is null,"simultaneous last core losses produce a draw");
        var coalition=new ParticipantLifecycle(shared);
        check(coalition.CanIssueLocal(0)&&!coalition.CanControl(1,2)&&!coalition.CanIssueLocal(1),"alliance membership grants neither ally control nor human control of AI");
        coalition.EliminateBatch(new[]{1,1});
        check(coalition.Outcome==MatchOutcome.Ongoing&&coalition.IsActive(2),"duplicate losses are harmless and a surviving ally continues");
        coalition.EliminateBatch(new[]{0});
        check(coalition.Outcome==MatchOutcome.AllianceVictory&&coalition.WinningAlliance==1&&!coalition.CanRunComputer(2),"last surviving alliance wins and completed match stops commands");
        coalition.EliminateBatch(new[]{2});
        check(coalition.Outcome==MatchOutcome.AllianceVictory&&coalition.IsActive(2),"terminal result is stable against late callbacks");
        var humanAlly=new ParticipantLifecycle(new MatchParticipants(new[]{
            new ParticipantConfig(0,10,ParticipantController.LocalHuman,Faction.Veil,0,0),
            new ParticipantConfig(1,10,ParticipantController.Computer,Faction.Bastion,1,1),
            new ParticipantConfig(2,20,ParticipantController.Computer,Faction.Veil,2,2)}));
        humanAlly.EliminateBatch(new[]{0});
        check(humanAlly.Outcome==MatchOutcome.Ongoing&&!humanAlly.CanIssueLocal(0)&&humanAlly.CanRunComputer(1),"human elimination leaves allied computer fighting");
        humanAlly.EliminateBatch(new[]{2});
        check(humanAlly.WinningAlliance==10,"winning alliance identity is independent of dense owner indices and faction");
    }
}
