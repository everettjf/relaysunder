// LayaBalanceAudit.cs — 运行 Laya 对局控制矩阵以记录平衡证据。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
using System.Text.Json;

namespace SignalFront;

// Deterministic rule-vs-rule control for Laya comparisons. Both sides have the
// same difficulty, credits and Balanced profile; swap factions and spawn slots.
public static class LayaBalanceAudit
{
    public static void Run(SceneTree tree)
    {
        try
        {
            var maps=OS.GetCmdlineUserArgs().Contains("--laya-balance-all-maps")?
                Enum.GetValues<ParticipantMap>().Where(m=>(int)m<5||WorldAtlas.Briefs[(int)m-5].Players==2).ToArray():new[]{ParticipantMap.Convergence};
            foreach(var map in maps)
            foreach(bool reverse in new[]{false,true})
            foreach(string plan in new[]{"none","armor","siege"})
            {
                var faction=reverse?Faction.Veil:Faction.Bastion;
                var opponent=reverse?Faction.Bastion:Faction.Veil;
                var participants=new MatchParticipants(new[]{
                    new ParticipantConfig(0,0,ParticipantController.Computer,faction,0,0)
                        {Model=new(){ProfileId="balance-audit",Roles=ModelRole.Strategy}},
                    new ParticipantConfig(1,1,ParticipantController.Computer,opponent,1,1)},battlefield:map);
                var sim=new Simulation(participants:participants,adaptiveParticipantLayout:true,
                    startingCredits:5000,wideOreFields:true);
                float nextPlan=0;
                while(!sim.Finished&&sim.Time<900)
                {
                    if(plan!="none"&&sim.Time>=nextPlan)
                    {
                        if(!sim.ApplyStrategy(0,1,plan,true))throw new Exception("Strategy control rejected");
                        nextPlan=sim.Time+40;
                    }
                    sim.TickHybridAi();sim.Tick(1f/30);
                }
                GD.Print("LAYA_RULE_CONTROL "+JsonSerializer.Serialize(new{map=map.ToString(),faction=faction.ToString(),
                    opponent=opponent.ToString(),plan,winner=sim.Winner,seconds=sim.Time,
                    credits=sim.Teams.Select(t=>t.Credits),units=Enumerable.Range(0,2).Select(sim.MobileCount),
                    produced=sim.Teams.Select(t=>t.Produced)}));
            }
            tree.Quit();
        }
        catch(Exception e){GD.PrintErr("LAYA_RULE_CONTROL_FAILED "+e);tree.Quit(1);}
    }
}
